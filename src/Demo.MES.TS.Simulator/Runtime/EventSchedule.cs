using System.Collections.Concurrent;

namespace Demo.MES.TS.Simulator.Runtime;

public enum EventType
{
    // Останавливают линию.
    LineStop,
    DriveFault,
    MechanismTimeout,
    EmergencyStop,
    RollChange,
    SizerChange,

    // Не останавливают линию.
    FlameLoss,
    Excursion,
    FilterClogged,
    ThermocoupleBroken,
    PumpFault,
    IoStationOffline,
    IoModuleFault,
    GasLeak,
    BreakerTrip,
    NdtCalibration,
}

/// <summary>Событие: тип, цель (адрес узла), авария для выброса параметра, интервал во времени симулятора, с.</summary>
public sealed record SimEvent(EventType Type, string Target, string? Alarm, double Start, double End);

/// <summary>Кандидаты в цели случайных событий — адреса узлов модели.</summary>
public sealed record EventTargets(
    string[] MainDrives,
    string[] BasicDrives,
    string[] Mechanisms,
    string[] Units,
    string[] Burners,
    (string Address, string Alarm)[] Excursions,
    string[] FilterStations,
    string[] Thermocouples,
    string[] Pumps,
    string[] IoStations,
    string[] IoModules,
    string[] GasDetectors,
    string[] Breakers);

/// <summary>
/// Расписание событий из doc/domain/events.md. Генерируется блоками по суткам времени симулятора,
/// детерминированно от seed и номера суток, поэтому значение любого тега остаётся функцией времени.
/// </summary>
public sealed class EventSchedule(EventTargets targets, int seed, double rate, DateTime startLocal)
{
    const double Day = 86400;

    static readonly HashSet<EventType> Stopping =
        [EventType.LineStop, EventType.DriveFault, EventType.MechanismTimeout, EventType.EmergencyStop, EventType.RollChange, EventType.SizerChange];

    readonly ConcurrentDictionary<long, Block> blocks = new();
    readonly ConcurrentDictionary<long, double> stoppedBefore = new();
    readonly ConcurrentDictionary<long, List<(double From, double To)>> stops = new();

    public DateTime StartLocal { get; } = startLocal;

    /// <summary>Активное событие данного типа для цели, если есть.</summary>
    public SimEvent? Active(EventType type, string target, double t, string? alarm = null)
    {
        var day = DayOf(t);
        for (var d = day; d >= Math.Max(0, day - 1); d--)
        {
            if (!Get(d).ByTarget.TryGetValue((type, target), out var events))
                continue;
            foreach (var e in events)
                if (e.Start <= t && t < e.End && (alarm is null || e.Alarm == alarm))
                    return e;
        }

        return null;
    }

    /// <summary>Линия стоит: идёт событие, останавливающее линию.</summary>
    public bool Stopped(double t) => StopStart(t) is not null;

    /// <summary>Начало текущего простоя или null, если линия работает.</summary>
    public double? StopStart(double t)
    {
        var day = DayOf(t);
        double? start = null;
        foreach (var (from, to) in Stops(day))
            if (from <= t && t < to)
                start = Math.Min(start ?? from, from);
        return start;
    }

    /// <summary>Время линии: время симулятора за вычетом простоев.</summary>
    public double LineTime(double t) => t - StoppedUntil(t);

    /// <summary>Длительность простоя в интервале [from, to), с.</summary>
    public double StoppedBetween(double from, double to) => to <= from ? 0 : StoppedUntil(to) - StoppedUntil(Math.Max(0, from));

    /// <summary>Суммарный простой от старта до t.</summary>
    double StoppedUntil(double t)
    {
        var day = DayOf(t);
        return StoppedBefore(day) + Overlap(Stops(day), day * Day, t);
    }

    /// <summary>События, начавшиеся в интервале [from, to) — для журнала.</summary>
    public IEnumerable<SimEvent> StartedBetween(double from, double to)
    {
        for (var d = DayOf(Math.Max(0, from)); d <= DayOf(to); d++)
            foreach (var e in Get(d).All)
                if (e.Start >= from && e.Start < to)
                    yield return e;
    }

    static long DayOf(double t) => (long)Math.Floor(Math.Max(0, t) / Day);

    /// <summary>Суммарный простой за сутки до day, с кэшем по суткам.</summary>
    double StoppedBefore(long day) => day <= 0
        ? 0
        : stoppedBefore.GetOrAdd(day, d => StoppedBefore(d - 1) + Overlap(Stops(d - 1), (d - 1) * Day, d * Day));

    /// <summary>Объединённые интервалы простоя событий, начавшихся в сутки day и day − 1.</summary>
    List<(double From, double To)> Stops(long day) => stops.GetOrAdd(day, MergeStops);

    List<(double From, double To)> MergeStops(long day)
    {
        var intervals = Get(day).Stops.Concat(day > 0 ? Get(day - 1).Stops : []).OrderBy(i => i.From).ToList();
        var merged = new List<(double From, double To)>();
        foreach (var (from, to) in intervals)
        {
            if (merged.Count > 0 && from <= merged[^1].To)
                merged[^1] = (merged[^1].From, Math.Max(merged[^1].To, to));
            else
                merged.Add((from, to));
        }

        return merged;
    }

    static double Overlap(List<(double From, double To)> intervals, double from, double to) =>
        intervals.Sum(i => Math.Max(0, Math.Min(i.To, to) - Math.Max(i.From, from)));

    Block Get(long day) => blocks.GetOrAdd(day, Generate);

    Block Generate(long day)
    {
        var events = new List<SimEvent>();
        var from = day * Day;

        // Случайные события: пуассоновский поток, частота в сутки × множитель.
        void Random(EventType type, double perDay, double minDuration, double maxDuration, Func<Random, (string Target, string? Alarm)> target)
        {
            if (perDay * rate <= 0)
                return;

            var random = new Random(HashCode.Combine(seed, day, (int)type));
            var t = from;
            while (true)
            {
                t += -Math.Log(1 - random.NextDouble()) * Day / (perDay * rate);
                if (t >= from + Day)
                    break;
                var (name, alarm) = target(random);
                events.Add(new SimEvent(type, name, alarm, t, t + minDuration + (maxDuration - minDuration) * random.NextDouble()));
            }
        }

        static (string, string?) Pick(Random random, string[] list) => (list[random.Next(list.Length)], null);

        Random(EventType.LineStop, 9, 300, 900, _ => ("Area", null));
        Random(EventType.DriveFault, 1.0 / 7, 1200, 3600, r => Pick(r, targets.MainDrives));
        Random(EventType.DriveFault, 0.5, 300, 1200, r => Pick(r, targets.BasicDrives));
        Random(EventType.MechanismTimeout, 3, 60, 120, r => Pick(r, targets.Mechanisms));
        Random(EventType.EmergencyStop, 1, 120, 300, r => Pick(r, targets.Units));
        Random(EventType.FlameLoss, 24, 30, 30, r => Pick(r, targets.Burners));
        Random(EventType.Excursion, 144, 60, 300, r =>
        {
            var (address, alarm) = targets.Excursions[r.Next(targets.Excursions.Length)];
            return (address, alarm);
        });
        Random(EventType.FilterClogged, 1, 7200, 7200, r => Pick(r, targets.FilterStations));
        Random(EventType.ThermocoupleBroken, 1.0 / 7, 14400, 14400, r => Pick(r, targets.Thermocouples));
        Random(EventType.PumpFault, 0.5, 3600, 3600, r => Pick(r, targets.Pumps));
        Random(EventType.IoStationOffline, 1, 10, 30, r => Pick(r, targets.IoStations));
        Random(EventType.IoModuleFault, 1, 3600, 3600, r => Pick(r, targets.IoModules));
        Random(EventType.GasLeak, 1.0 / 7, 300, 300, r => Pick(r, targets.GasDetectors));
        Random(EventType.BreakerTrip, 1.0 / 7, 600, 600, r => Pick(r, targets.Breakers));

        // Плановые события по местному времени.
        void Planned(EventType type, double hour, double duration, string target)
        {
            var date = StartLocal.Date.AddDays(day - 1);
            for (var i = 0; i < 3; i++, date = date.AddDays(1))
            {
                var start = (date.AddHours(hour) - StartLocal).TotalSeconds;
                if (start >= from && start < from + Day)
                    events.Add(new SimEvent(type, target, null, start, start + duration));
            }
        }

        Planned(EventType.RollChange, 8, 2700, "PQF");
        Planned(EventType.SizerChange, 0, 1800, "Sizer");
        Planned(EventType.SizerChange, 16, 1800, "Sizer");
        Planned(EventType.NdtCalibration, 1, 600, "NDT");
        Planned(EventType.NdtCalibration, 9, 600, "NDT");
        Planned(EventType.NdtCalibration, 17, 600, "NDT");

        return new Block(events);
    }

    sealed class Block
    {
        public Block(List<SimEvent> events)
        {
            All = events;
            ByTarget = events.GroupBy(e => (e.Type, e.Target)).ToDictionary(g => g.Key, g => g.ToList());
            Stops = [.. events.Where(e => Stopping.Contains(e.Type)).Select(e => (e.Start, e.End))];
        }

        public List<SimEvent> All { get; }

        public Dictionary<(EventType, string), List<SimEvent>> ByTarget { get; }

        public List<(double From, double To)> Stops { get; }
    }
}
