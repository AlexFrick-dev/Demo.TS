using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Приводы. См. doc/domain/drives.md.</summary>
public static class Drives
{
    public static readonly Template DriveMain = new("DriveMain", TagGroup.Drives,
    [
        A("SpeedSet", "задание скорости", "об/мин", Period.Ms10000),
        A("SpeedAct", "фактическая скорость", "об/мин", Period.Ms500),
        A("Current", "ток", "А", Period.Ms100),
        A("Torque", "момент", "%", Period.Ms100),
        A("Power", "мощность", "кВт", Period.Ms1000),
        A("TempWinding", "температура обмотки, фаза 1…3", "°C", Period.Ms10000, 3),
        A("TempBearingDE", "температура подшипника, приводная сторона", "°C", Period.Ms10000),
        A("TempBearingNDE", "температура подшипника, свободная сторона", "°C", Period.Ms10000),
        A("Vibration", "вибрация", "мм/с", Period.Ms1000),
        D("Running", "в работе", Period.Ms500),
        D("Fault", "авария", Period.Ms500),
        I("FaultCode", "код аварии", Period.Ms10000),
    ],
    [
        Warning("CurrentHigh", "ток выше допустимого"),
        Warning("WindingTempHigh", "перегрев обмотки"),
        Warning("BearingTempHigh", "перегрев подшипника"),
        Warning("VibrationHigh", "повышенная вибрация"),
    ]);

    public static readonly Template DriveBasic = new("DriveBasic", TagGroup.Drives,
    [
        A("SpeedAct", "фактическая скорость", "об/мин", Period.Ms500),
        A("Current", "ток", "А", Period.Ms500),
        D("Running", "в работе", Period.Ms500),
        D("Fault", "авария", Period.Ms500),
    ],
    [
        Warning("CurrentHigh", "ток выше допустимого"),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Equipment.MainDrives, DriveMain);
        m.Add(Equipment.BasicDrives, DriveBasic);
    }
}
