using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Общецеховые системы. См. doc/domain/utilities.md.</summary>
public static class Utilities
{
    public static readonly Template GasHeader = new("GasHeader", TagGroup.Utilities,
    [
        A("Pressure", "давление", "кПа", Period.Ms1000),
        A("Flow", "расход", "м³/ч", Period.Ms1000),
        A("Temp", "температура газа", "°C", Period.Ms1000),
        A("Counter", "счётчик газа", "м³", Period.Ms10000),
        D("ShutoffOpen", "отсечной клапан открыт", Period.Ms10000),
    ]);

    public static readonly Template GasDetector = new("GasDetector", TagGroup.Utilities,
    [
        A("Concentration", "концентрация", "% НКПР", Period.Ms1000),
        D("Alarm", "превышение порога", Period.Ms10000),
    ]);

    public static readonly Template Compressor = new("Compressor", TagGroup.Utilities,
    [
        D("Running", "в работе", Period.Ms500),
        D("Fault", "авария", Period.Ms10000),
        A("OutPressure", "давление на выходе", "бар", Period.Ms1000),
        A("Temp", "температура", "°C", Period.Ms10000),
    ],
    [
        Warning("TempHigh", "перегрев компрессора"),
    ]);

    public static readonly Template AirHeader = new("AirHeader", TagGroup.Utilities,
    [
        A("Pressure", "давление", "бар", Period.Ms1000),
        A("Flow", "расход", "м³/мин", Period.Ms1000),
        A("DewPoint", "точка росы", "°C", Period.Ms10000),
    ],
    [
        Warning("PressureLow", "низкое давление воздуха"),
    ]);

    public static readonly Template VentFan = new("VentFan", TagGroup.Utilities,
    [
        D("Running", "в работе", Period.Ms10000),
        D("Fault", "авария", Period.Ms10000),
    ]);

    public static readonly Template ClimatePoint = new("ClimatePoint", TagGroup.Utilities,
    [
        A("AirTemp", "температура воздуха", "°C", Period.Ms10000),
        A("Humidity", "влажность", "%", Period.Ms10000),
    ]);

    public static readonly string[] Compressors = [.. Seq("Shop.Air.Comp", 3)];

    public static void Build(PlantModel m)
    {
        m.Add("Shop.Gas", GasHeader);
        m.Add(Seq("Shop.Gas.Detector", 20, 2), GasDetector);
        m.Add(Compressors, Compressor);
        m.Add("Shop.Air", AirHeader);
        m.Add(Seq("Shop.Vent.Fan", 12, 2), VentFan);
        m.Add(Seq("Shop.Climate.P", 10, 2), ClimatePoint);
    }
}
