using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Печи. См. doc/domain/furnaces.md.</summary>
public static class Furnaces
{
    public static readonly Template FurnaceZone = new("FurnaceZone", TagGroup.Furnaces,
    [
        A("TempAct", "температура зоны", "°C", Period.Ms1000),
        A("TempSet", "задание температуры", "°C", Period.Ms10000),
        A("GasFlow", "расход газа на зону", "м³/ч", Period.Ms1000),
        A("AirFlow", "расход воздуха на зону", "м³/ч", Period.Ms1000),
        A("GasValvePos", "положение клапана газа", "%", Period.Ms1000),
        A("AirValvePos", "положение клапана воздуха", "%", Period.Ms1000),
        A("AirGasRatio", "коэффициент избытка воздуха", "", Period.Ms10000),
        I("Mode", "режим регулятора", Period.Ms10000),
    ],
    [
        Warning("TempDeviation", "отклонение от задания"),
        Warning("TempHigh", "перегрев зоны"),
        Warning("RatioOff", "нарушение соотношения газ/воздух"),
    ]);

    public static readonly Template Thermocouple = new("Thermocouple", TagGroup.Furnaces,
    [
        A("Temp", "температура", "°C", Period.Ms1000),
        D("Broken", "обрыв термопары", Period.Ms10000),
    ]);

    public static readonly Template Burner = new("Burner", TagGroup.Furnaces,
    [
        A("GasFlow", "расход газа", "м³/ч", Period.Ms1000),
        A("AirFlow", "расход воздуха", "м³/ч", Period.Ms1000),
        A("GasPressure", "давление газа перед горелкой", "кПа", Period.Ms1000),
        D("GasValveOpen", "клапан газа открыт", Period.Ms500),
        D("Flame", "контроль пламени", Period.Ms500),
        D("Fault", "авария горелки", Period.Ms10000),
    ],
    [
        Alarm("FlameLoss", "погасание пламени"),
        Warning("GasPressureLow", "низкое давление газа"),
    ]);

    public static readonly Template LiningThermocouple = new("LiningThermocouple", TagGroup.Furnaces,
    [
        A("Temp", "температура футеровки", "°C", Period.Ms1000),
    ],
    [
        Warning("TempHigh", "перегрев футеровки"),
    ]);

    public static readonly Template SkidPipe = new("SkidPipe", TagGroup.Furnaces,
    [
        A("WaterFlow", "расход воды", "м³/ч", Period.Ms1000),
        A("WaterTempOut", "температура воды на выходе", "°C", Period.Ms1000),
        D("Leak", "утечка", Period.Ms10000),
    ],
    [
        Alarm("FlowLow", "мал расход воды"),
        Warning("WaterTempHigh", "перегрев воды"),
    ]);

    public static readonly Template FurnaceCommon = new("FurnaceCommon", TagGroup.Furnaces,
    [
        A("Pressure", "давление в рабочем пространстве", "Па", Period.Ms500),
        A("DamperPos", "положение дымового шибера", "%", Period.Ms1000),
        A("FlueGasTemp", "температура дымовых газов", "°C", Period.Ms1000),
        A("O2", "кислород в дымовых газах", "%", Period.Ms1000),
        A("CO", "CO в дымовых газах", "ppm", Period.Ms1000),
        A("RecupAirIn", "воздух на входе рекуператора", "°C", Period.Ms1000),
        A("RecupAirOut", "воздух на выходе рекуператора", "°C", Period.Ms1000),
        A("RecupGasIn", "дымовые газы на входе рекуператора", "°C", Period.Ms1000),
        A("GasTotalFlow", "суммарный расход газа", "м³/ч", Period.Ms1000),
        A("GasCounter", "счётчик газа", "м³", Period.Ms10000),
        A("GasHeaderPressure", "давление газа в коллекторе", "кПа", Period.Ms10000),
        A("AirHeaderPressure", "давление воздуха в коллекторе", "кПа", Period.Ms10000),
        D("ChargeDoorOpen", "окно посада открыто", Period.Ms500),
        D("DischargeDoorOpen", "окно выдачи открыто", Period.Ms500),
        D("PurgeDone", "продувка выполнена", Period.Ms10000),
        I("Mode", "режим печи", Period.Ms10000),
        A("Throughput", "производительность", "т/ч", Period.Ms10000),
    ],
    [
        Warning("PressureHigh", "высокое давление в печи"),
        Warning("PressureLow", "разрежение в печи"),
        Warning("O2Low", "мало кислорода"),
        Warning("CoHigh", "высокий CO"),
        Warning("FlueGasTempHigh", "перегрев дымовых газов"),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(Equipment.Furnaces, FurnaceCommon);
        foreach (var (furnace, zoneCount, thermocouples, burners) in Equipment.FurnaceZones)
        {
            var zones = Equipment.Zones(furnace, zoneCount).ToArray();
            m.Add(zones, FurnaceZone);
            m.Add(Seq(zones, "TC", thermocouples), Thermocouple);
            m.Add(Seq(zones, "Burner", burners, 2), Burner);
            m.Add(Seq(zones, "Lining", 4), LiningThermocouple);
        }

        m.Add(Seq("WBF.Skid", 24, 2), SkidPipe);
        m.Add(Seq("ReheatFurnace.Skid", 8, 2), SkidPipe);
    }
}
