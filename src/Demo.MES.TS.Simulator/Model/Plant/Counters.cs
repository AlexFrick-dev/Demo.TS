using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Счётчики и состояния. См. doc/domain/counters.md.</summary>
public static class Counters
{
    public static readonly Template DriveCounters = new("DriveCounters", TagGroup.Counters,
    [
        A("Hours", "моточасы", "ч", Period.Ms10000),
        I("Starts", "число пусков", Period.Ms10000),
    ]);

    public static readonly Template UnitState = new("UnitState", TagGroup.Counters,
    [
        I("Mode", "режим", Period.Ms10000),
        I("State", "состояние", Period.Ms10000),
        I("PiecesShift", "штук за смену", Period.Ms10000),
        I("PiecesTotal", "штук всего", Period.Ms10000),
        A("DowntimeShift", "простой за смену", "мин", Period.Ms10000),
    ]);

    public static readonly Template StandCounters = new("StandCounters", TagGroup.Counters,
    [
        A("TonsRolled", "прокатано с перевалки", "т", Period.Ms10000),
        I("PiecesRolled", "штук с перевалки", Period.Ms10000),
    ]);

    public static readonly Template ShiftInfo = new("ShiftInfo", TagGroup.Counters,
    [
        I("ShiftNo", "номер смены", Period.Ms10000),
        I("OrderNo", "номер заказа", Period.Ms10000),
        A("OutputTons", "выпуск за смену", "т", Period.Ms10000),
        I("OutputPieces", "выпуск за смену", Period.Ms10000),
        A("Downtime", "простой за смену", "мин", Period.Ms10000),
    ]);

    public static readonly Template EquipmentHours = new("EquipmentHours", TagGroup.Counters,
    [
        A("Hours", "часы работы", "ч", Period.Ms10000),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Sub(Equipment.Drives, "Counters"), DriveCounters);
        m.Add(Sub(Equipment.Units, "State"), UnitState);
        m.Add(Sub(Equipment.StandNodes, "Counters"), StandCounters);
        m.Add("Area.Shift", ShiftInfo);

        m.Add(Sub(Equipment.Burners, "Hours"), EquipmentHours);
        m.Add(Sub(Seq(Equipment.HydroStations, "Pump", 3), "Hours"), EquipmentHours);
        m.Add(Sub(Seq(Equipment.LubeStations, "Pump", 2), "Hours"), EquipmentHours);
        m.Add(Sub(Seq(Equipment.WaterStations, "Pump", 4), "Hours"), EquipmentHours);
        m.Add(Sub(Utilities.Compressors, "Hours"), EquipmentHours);
    }
}
