using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Гидравлика и смазка. См. doc/domain/hydraulics.md.</summary>
public static class Hydraulics
{
    public static readonly Template HydroStation = new("HydroStation", TagGroup.Hydraulics,
    [
        A("Pressure", "давление в системе", "бар", Period.Ms1000),
        A("AccumPressure", "давление в аккумуляторе", "бар", Period.Ms1000),
        A("OilTemp", "температура масла", "°C", Period.Ms1000),
        A("OilLevel", "уровень масла", "%", Period.Ms10000),
        D("FilterClogged", "засорение фильтра 1…3", Period.Ms10000, 3),
        D("HeaterOn", "нагреватель масла", Period.Ms10000),
        D("CoolerOn", "охладитель масла", Period.Ms10000),
    ],
    [
        Warning("PressureLow", "низкое давление"),
        Warning("OilTempHigh", "перегрев масла"),
        Warning("OilLevelLow", "низкий уровень масла"),
    ]);

    public static readonly Template HydroPump = new("HydroPump", TagGroup.Hydraulics,
    [
        D("Running", "в работе", Period.Ms500),
        D("Fault", "авария", Period.Ms10000),
        A("OutPressure", "давление на выходе", "бар", Period.Ms1000),
    ],
    [
        Warning("PressureLow", "насос не держит давление"),
    ]);

    public static readonly Template LubeStation = new("LubeStation", TagGroup.Hydraulics,
    [
        A("Pressure", "давление масла", "бар", Period.Ms1000),
        A("OilTemp", "температура масла", "°C", Period.Ms1000),
        A("Flow", "расход масла", "л/мин", Period.Ms1000),
        A("OilLevel", "уровень масла", "%", Period.Ms10000),
        D("FilterClogged", "засорение фильтра", Period.Ms10000),
    ],
    [
        Warning("PressureLow", "низкое давление смазки"),
        Warning("FlowLow", "мал расход смазки"),
    ]);

    public static readonly Template LubePump = new("LubePump", TagGroup.Hydraulics,
    [
        D("Running", "в работе", Period.Ms500),
        D("Fault", "авария", Period.Ms10000),
    ]);

    public static readonly Template LubePoint = new("LubePoint", TagGroup.Hydraulics,
    [
        D("FlowOk", "смазка поступает", Period.Ms10000),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Equipment.HydroStations, HydroStation);
        m.Add(Seq(Equipment.HydroStations, "Pump", 3), HydroPump);
        m.Add(Equipment.LubeStations, LubeStation);
        m.Add(Seq(Equipment.LubeStations, "Pump", 2), LubePump);
        m.Add(Seq(Equipment.Rolls, "Lube", 2), LubePoint);
    }
}
