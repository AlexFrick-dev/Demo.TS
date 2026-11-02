using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Технология станов. См. doc/domain/stands.md.</summary>
public static class Stands
{
    public static readonly Template RollStand = new("RollStand", TagGroup.Stands,
    [
        A("RollForce", "усилие прокатки", "кН", Period.Ms500),
        A("GapSet", "задание зазора", "мм", Period.Ms10000),
        A("GapAct", "фактический зазор", "мм", Period.Ms1000),
        A("RollPos", "положение валка 1…3", "мм", Period.Ms1000, 3),
        A("HydroPressure", "давление в цилиндрах нажимного устройства", "бар", Period.Ms1000),
    ],
    [
        Warning("ForceHigh", "усилие выше допустимого"),
        Warning("GapDeviation", "отклонение зазора"),
    ]);

    public static readonly Template RollBearing = new("RollBearing", TagGroup.Stands,
    [
        A("TempIn", "температура подшипника, сторона входа", "°C", Period.Ms1000),
        A("TempOut", "температура подшипника, сторона выхода", "°C", Period.Ms1000),
    ],
    [
        Warning("TempHigh", "перегрев подшипника"),
    ]);

    public static readonly Template Gearbox = new("Gearbox", TagGroup.Stands,
    [
        A("OilTemp", "температура масла", "°C", Period.Ms1000),
        A("Vibration", "вибрация", "мм/с", Period.Ms1000),
        A("BearingTemp", "температура подшипника 1…2", "°C", Period.Ms1000, 2),
    ],
    [
        Warning("OilTempHigh", "перегрев масла"),
        Warning("VibrationHigh", "повышенная вибрация"),
    ]);

    public static readonly Template PiercerTech = new("PiercerTech", TagGroup.Stands,
    [
        A("RollGapAct", "зазор между валками", "мм", Period.Ms1000),
        A("RollGapSet", "задание зазора", "мм", Period.Ms10000),
        A("FeedAngle", "угол подачи", "°", Period.Ms10000),
        A("GuideShoePos", "положение линейки 1…2", "мм", Period.Ms1000, 2),
        A("PlugPos", "положение оправки", "мм", Period.Ms1000),
        A("ThrustForce", "усилие на упорном стержне", "кН", Period.Ms500),
        A("RollForce", "усилие на валке 1…2", "кН", Period.Ms500, 2),
        I("PlugId", "номер оправки", Period.Ms10000),
    ]);

    public static readonly Template PqfMandrel = new("PqfMandrel", TagGroup.Stands,
    [
        A("MandrelPos", "положение оправки", "мм", Period.Ms500),
        A("MandrelTemp", "температура оправки", "°C", Period.Ms1000),
        D("LubeOn", "смазка оправки", Period.Ms500),
        I("MandrelId", "номер оправки в работе", Period.Ms10000),
    ]);

    public static readonly Template StraightenerRoll = new("StraightenerRoll", TagGroup.Stands,
    [
        A("PosAct", "положение валка", "мм", Period.Ms1000),
        A("AngleSet", "угол валка", "°", Period.Ms10000),
        A("Force", "усилие правки", "кН", Period.Ms500),
    ]);

    public static readonly Template MillProgram = new("MillProgram", TagGroup.Stands,
    [
        A("OdSet", "заданный диаметр", "мм", Period.Ms10000),
        A("WallSet", "заданная стенка", "мм", Period.Ms10000),
        I("ProgramNo", "номер программы", Period.Ms10000),
        I("Mode", "режим стана", Period.Ms10000),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Equipment.RollStands, RollStand);
        m.Add(Sub(Equipment.Rolls, "Bearing"), RollBearing);
        m.Add(Sub(Equipment.MainDrives, "Gearbox"), Gearbox);
        m.Add("Piercer", PiercerTech);
        m.Add("PQF.Mandrel", PqfMandrel);
        m.Add(Equipment.StraightenerRolls, StraightenerRoll);
        m.Add(Equipment.Mills, MillProgram);
    }
}
