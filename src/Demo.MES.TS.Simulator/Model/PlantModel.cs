namespace Demo.MES.TS.Simulator.Model;

/// <summary>Экземпляр шаблона в узле оборудования. Адрес — обозначение из модели участка, например PQF.Stand02.Roll1.</summary>
public sealed record Instance(string Address, Template Template)
{
    /// <summary>Имя экземпляра в адресном пространстве: точки заменены на подчёркивания.</summary>
    public string NodeName => Address.Replace('.', '_');
}

/// <summary>
/// Тег OPC UA. Source — экземпляр, из которого тег получен; Signal — имя сигнала или аварии в шаблоне,
/// Index — номер для сигналов с Count больше 1 (TempWinding1…3), иначе 0.
/// </summary>
public sealed record Tag(TagGroup Group, Instance Source, string Signal, int Index, string Description, SignalType Type, string Unit, Period Period)
{
    public string Instance => Source.NodeName;

    public string Name => Index == 0 ? Signal : Signal + Index;

    public string NodeId => $"{Group}.{Instance}.{Name}";
}

/// <summary>Модель участка: все экземпляры шаблонов.</summary>
public sealed class PlantModel
{
    readonly List<Instance> instances = [];

    public IReadOnlyList<Instance> Instances => instances;

    public void Add(string address, Template template) => instances.Add(new Instance(address, template));

    public void Add(IEnumerable<string> addresses, Template template)
    {
        foreach (var address in addresses)
            Add(address, template);
    }

    /// <summary>Все теги: сигналы шаблонов и аварийные биты (в группе Alarms).</summary>
    public IEnumerable<Tag> Tags()
    {
        foreach (var instance in instances)
        {
            var template = instance.Template;
            foreach (var signal in template.Signals)
            {
                for (var i = 1; i <= signal.Count; i++)
                {
                    var index = signal.Count == 1 ? 0 : i;
                    yield return new Tag(template.Group, instance, signal.Name, index, signal.Description, signal.Type, signal.Unit, signal.Period);
                }
            }

            foreach (var alarm in template.Alarms)
                yield return new Tag(TagGroup.Alarms, instance, alarm.Name, 0, alarm.Description, SignalType.Discrete, "", alarm.Period);
        }
    }
}

/// <summary>Построение списков адресов.</summary>
public static class Addr
{
    /// <summary>prefix1…prefixN, номер дополняется нулями до width знаков.</summary>
    public static IEnumerable<string> Seq(string prefix, int count, int width = 1) =>
        Enumerable.Range(1, count).Select(i => prefix + i.ToString("D" + width));

    /// <summary>Для каждого родителя — дочерние узлы parent.prefix1…parent.prefixN.</summary>
    public static IEnumerable<string> Seq(IEnumerable<string> parents, string prefix, int count, int width = 1) =>
        parents.SelectMany(parent => Seq(parent + "." + prefix, count, width));

    /// <summary>Добавляет суффикс к каждому адресу.</summary>
    public static IEnumerable<string> Sub(IEnumerable<string> parents, string child) =>
        parents.Select(parent => parent + "." + child);
}
