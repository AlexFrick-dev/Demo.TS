using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Охлаждение и водооборот. См. doc/domain/cooling.md.</summary>
public static class Cooling
{
    public static readonly Template StandCooling = new("StandCooling", TagGroup.Cooling,
    [
        A("Flow", "расход воды", "м³/ч", Period.Ms1000),
        A("Pressure", "давление воды", "бар", Period.Ms1000),
        A("OutTemp", "температура воды на сливе", "°C", Period.Ms1000),
        D("ValveOpen", "клапан открыт", Period.Ms10000),
    ],
    [
        Warning("FlowLow", "мал расход воды на валки"),
    ]);

    public static readonly Template PumpStation = new("PumpStation", TagGroup.Cooling,
    [
        A("SupplyPressure", "давление подачи", "бар", Period.Ms1000),
        A("SupplyFlow", "расход подачи", "м³/ч", Period.Ms1000),
        A("SupplyTemp", "температура подачи", "°C", Period.Ms1000),
        A("ReturnTemp", "температура возврата", "°C", Period.Ms1000),
        A("TankLevel", "уровень в резервуаре", "%", Period.Ms10000),
    ],
    [
        Warning("ReturnTempHigh", "перегрев оборотной воды"),
        Warning("TankLevelLow", "низкий уровень в резервуаре"),
    ]);

    public static readonly Template Pump = new("Pump", TagGroup.Cooling,
    [
        D("Running", "в работе", Period.Ms500),
        D("Fault", "авария", Period.Ms10000),
        A("OutPressure", "давление на выходе", "бар", Period.Ms1000),
    ],
    [
        Warning("PressureLow", "насос не держит давление"),
    ]);

    public static readonly Template CoolingTowerCell = new("CoolingTowerCell", TagGroup.Cooling,
    [
        D("FanRunning", "вентилятор в работе", Period.Ms500),
        D("FanFault", "авария вентилятора", Period.Ms10000),
        A("OutTemp", "температура воды на выходе", "°C", Period.Ms1000),
    ]);

    public static readonly Template CoolingCircuit = new("CoolingCircuit", TagGroup.Cooling,
    [
        A("Flow", "расход воды", "м³/ч", Period.Ms1000),
        A("OutTemp", "температура на выходе", "°C", Period.Ms1000),
    ],
    [
        Warning("FlowLow", "мал расход воды"),
        Warning("TempHigh", "перегрев воды"),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Sub(["Piercer", .. Equipment.RollStands], "Cooling"), StandCooling);
        m.Add(Equipment.WaterStations, PumpStation);
        m.Add(Seq(Equipment.WaterStations, "Pump", 4), Pump);
        m.Add(Seq("CoolingTower.Cell", 4), CoolingTowerCell);
        m.Add(Seq("WBF.Circuit", 8, 2), CoolingCircuit);
        m.Add(Seq("HoldFurnace.Circuit", 4, 2), CoolingCircuit);
        m.Add(Seq("ReheatFurnace.Circuit", 6, 2), CoolingCircuit);
        m.Add(Seq("PQF.MandrelCooling", 4), CoolingCircuit);
    }
}
