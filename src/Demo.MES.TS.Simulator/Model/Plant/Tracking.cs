using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Трекинг металла. См. doc/domain/tracking.md.</summary>
public static class Tracking
{
    public static readonly Template Slot = new("Slot", TagGroup.Tracking,
    [
        D("Occupied", "место занято", Period.Ms500),
        I("PieceId", "номер заготовки / трубы", Period.Ms10000),
        A("TempCalc", "расчётная температура металла", "°C", Period.Ms10000),
    ]);

    public static readonly Template MetalSensor = new("MetalSensor", TagGroup.Tracking,
    [
        D("Present", "металл в зоне датчика", Period.Ms500),
    ]);

    public static readonly Template UnitTracking = new("UnitTracking", TagGroup.Tracking,
    [
        I("PieceId", "номер металла на агрегате", Period.Ms500),
        D("Busy", "агрегат занят металлом", Period.Ms500),
    ]);

    public static readonly Template LineTracking = new("LineTracking", TagGroup.Tracking,
    [
        I("PiecesInLine", "кусков на линии", Period.Ms10000),
        A("RhythmAct", "фактический ритм", "с", Period.Ms10000),
        A("PiecesPerHour", "производительность", "шт/ч", Period.Ms10000),
        I("LastPieceId", "последний выданный номер", Period.Ms10000),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Seq("WBF.Slot", 60, 2), Slot);
        m.Add(Seq("HoldFurnace.Slot", 16, 2), Slot);
        m.Add(Seq("ReheatFurnace.Slot", 24, 2), Slot);
        m.Add(Seq("CoolBed.Slot", 40, 2), Slot);

        m.Add(Seq(Equipment.RollerTables, "MS", 4), MetalSensor);
        m.Add(Seq(Equipment.Transfers, "MS", 2), MetalSensor);
        m.Add(Sub(["Piercer", .. Equipment.RollStands, "Straightener"], "MS"), MetalSensor);

        m.Add(Equipment.Units, UnitTracking);
        m.Add("Area", LineTracking);
    }
}
