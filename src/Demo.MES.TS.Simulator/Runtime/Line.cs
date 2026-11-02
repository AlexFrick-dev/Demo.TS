namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>Этап пути металла: смещение от начала потока, время в агрегате, период повторения.</summary>
public sealed record Stage(string Key, double Start, double Duration, double Period);

/// <summary>Металл на этапе: занят ли агрегат, доля прохода 0…1, секунды от начала прохода, порядковый номер куска.</summary>
public readonly record struct Pass(bool Busy, double Fraction, double Seconds, long Index);

/// <summary>
/// Расписание металла по линии из doc/domain/process.md при постоянном ритме.
/// Заготовки идут с ритмом печи 80 с, после пилы горячего реза — куски с ритмом линии 40 с.
/// Время линии отсчитывается так, что к старту симулятора линия уже заполнена.
/// </summary>
public static class Line
{
    public const double Rhythm = 40;
    public const double FurnaceRhythm = 80;

    /// <summary>Сдвиг времени линии: сквозной путь металла короче, к старту все агрегаты заняты.</summary>
    const double Warmup = 20000;

    /// <summary>Номер первой заготовки.</summary>
    public const long FirstBillet = 1000;

    static readonly Dictionary<string, Stage> Stages = Build();

    static Dictionary<string, Stage> Build()
    {
        var stages = new Dictionary<string, Stage>();
        var offset = 0.0;

        void Add(string key, double duration, double period)
        {
            stages.Add(key, new Stage(key, offset, duration, period));
            offset += duration;
        }

        // Заготовки: склад → нагревательная печь → пила.
        Add("RT01", 15, FurnaceRhythm);
        Add("WBF", 60 * FurnaceRhythm, FurnaceRhythm);
        Add("RT02", 10, FurnaceRhythm);

        // Куски после пилы горячего реза.
        Add("HotSaw", 12, Rhythm);
        Add("RT03", 10, Rhythm);
        Add("HoldFurnace", 16 * Rhythm, Rhythm);
        Add("RT04", 8, Rhythm);
        Add("Centering", 8, Rhythm);
        Add("RT05", 6, Rhythm);
        Add("TR01", 6, Rhythm);
        Add("Piercer", 10, Rhythm);
        Add("RT06", 8, Rhythm);
        Add("TR02", 7, Rhythm);
        Add("PQF", 6, Rhythm);
        Add("Extractor", 7, Rhythm);
        Add("RT07", 10, Rhythm);
        Add("ReheatFurnace", 24 * Rhythm, Rhythm);
        Add("RT08", 8, Rhythm);
        Add("Sizer", 8, Rhythm);
        Add("RT09", 5, Rhythm);
        Add("HotGauge", 8, Rhythm);
        Add("RT10", 5, Rhythm);
        Add("TR03", 5, Rhythm);
        Add("CoolBed", 40 * Rhythm, Rhythm);
        Add("TR04", 7, Rhythm);
        Add("RT11", 8, Rhythm);
        Add("ColdSaw", 30, Rhythm);
        Add("RT12", 10, Rhythm);
        Add("Straightener", 28, Rhythm);
        Add("RT13", 10, Rhythm);
        Add("NDT", 30, Rhythm);
        Add("RT14", 8, Rhythm);
        Add("TR05", 7, Rhythm);
        Add("QC", 30, Rhythm);
        Add("RT15", 5, Rhythm);
        Add("TR06", 5, Rhythm);
        Add("TubeYard", 5, Rhythm);
        return stages;
    }

    /// <summary>Расписание событий: простои останавливают часы линии.</summary>
    public static EventSchedule? Schedule { get; set; }

    public static bool Has(string key) => Stages.ContainsKey(key);

    public static Stage Get(string key) => Stages[key];

    /// <summary>Время линии по времени симулятора.</summary>
    public static double Time(double t) => (Schedule?.LineTime(t) ?? t) + Warmup;

    /// <summary>Линия стоит.</summary>
    public static bool Stopped(double t) => Schedule?.Stopped(t) ?? false;

    /// <summary>Металл на этапе. delay — сдвиг внутри этапа (клети стана захватывают металл по очереди).</summary>
    public static Pass At(string key, double t, double delay = 0)
    {
        var stage = Stages[key];
        var x = Time(t) - stage.Start - delay;
        if (x < 0)
            return default;

        var index = (long)Math.Floor(x / stage.Period);
        var phase = x - index * stage.Period;
        var duration = stage.Duration - delay;
        if (stage.Duration >= stage.Period)
            return new Pass(true, phase / stage.Period, phase, index);

        // В простой металл с транспорта и станов уходит в буферы: печи и холодильник.
        if (Stopped(t))
            return new Pass(false, 0, phase, index);

        return phase < duration ? new Pass(true, phase / duration, phase, index) : new Pass(false, 0, phase, index);
    }

    /// <summary>Номер металла по порядковому номеру на этапе: заготовка 1234, куски 123410 и 123420.</summary>
    public static long PieceId(string key, long index) =>
        Stages[key].Period == FurnaceRhythm
            ? FirstBillet + index
            : (FirstBillet + index / 2) * 100 + (index % 2 + 1) * 10;

    /// <summary>Порядковый номер куска, занимающего место slot (1 — у посада) в печи или на холодильнике.</summary>
    public static long SlotIndex(string key, double t, int slot)
    {
        var stage = Stages[key];
        var entering = (long)Math.Floor((Time(t) - stage.Start) / stage.Period);
        return entering - (slot - 1);
    }
}
