namespace Demo.MES.TS.Simulator.Model;

/// <summary>Сигнал шаблона. При <see cref="Count"/> больше 1 разворачивается в Name1…NameN.</summary>
public sealed record SignalDef(string Name, string Description, SignalType Type, string Unit, Period Period, int Count = 1);

/// <summary>Аварийный бит шаблона.</summary>
public sealed record AlarmDef(string Name, string Description, AlarmKind Kind)
{
    public Period Period => Kind == AlarmKind.Alarm ? Period.Ms500 : Period.Ms10000;
}

/// <summary>Шаблон узла оборудования: набор сигналов и аварий.</summary>
public sealed class Template(string name, TagGroup group, IReadOnlyList<SignalDef> signals, IReadOnlyList<AlarmDef>? alarms = null)
{
    public string Name { get; } = name;

    public TagGroup Group { get; } = group;

    public IReadOnlyList<SignalDef> Signals { get; } = signals;

    public IReadOnlyList<AlarmDef> Alarms { get; } = alarms ?? [];
}

/// <summary>Короткие конструкторы сигналов и аварий для описания шаблонов.</summary>
public static class Sig
{
    public static SignalDef A(string name, string description, string unit, Period period, int count = 1) =>
        new(name, description, SignalType.Analog, unit, period, count);

    public static SignalDef D(string name, string description, Period period, int count = 1) =>
        new(name, description, SignalType.Discrete, "", period, count);

    public static SignalDef I(string name, string description, Period period) =>
        new(name, description, SignalType.Integer, "", period);

    public static AlarmDef Alarm(string name, string description) => new(name, description, AlarmKind.Alarm);

    public static AlarmDef Warning(string name, string description) => new(name, description, AlarmKind.Warning);
}
