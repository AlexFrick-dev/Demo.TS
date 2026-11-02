using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Измерения металла. См. doc/domain/measurement.md.</summary>
public static class Measurement
{
    public static readonly Template Pyrometer = new("Pyrometer", TagGroup.Measurement,
    [
        A("Temp", "температура металла", "°C", Period.Ms500),
        D("Valid", "металл в поле зрения", Period.Ms500),
    ]);

    public static readonly Template HotGauge = new("HotGauge", TagGroup.Measurement,
    [
        A("OD", "диаметр по оси 1…4", "мм", Period.Ms500, 4),
        A("Wall", "стенка в точке 1…8", "мм", Period.Ms500, 8),
        A("Ovality", "овальность", "%", Period.Ms500),
        A("Eccentricity", "эксцентриситет", "%", Period.Ms500),
        A("TubeTemp", "температура трубы", "°C", Period.Ms500),
        D("Valid", "труба в измерителе", Period.Ms500),
        A("Length", "длина трубы", "м", Period.Ms10000),
        A("OdAvg", "средний диаметр трубы", "мм", Period.Ms10000),
        A("WallAvg", "средняя стенка трубы", "мм", Period.Ms10000),
        A("WallMin", "минимальная стенка", "мм", Period.Ms10000),
        A("WallMax", "максимальная стенка", "мм", Period.Ms10000),
        D("Pass", "труба в допуске", Period.Ms10000),
        I("Status", "состояние измерителя", Period.Ms10000),
    ]);

    public static readonly Template BilletGauge = new("BilletGauge", TagGroup.Measurement,
    [
        A("Length", "длина заготовки", "м", Period.Ms10000),
        A("Weight", "масса заготовки", "кг", Period.Ms10000),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(
        [
            "WBF.Pyro", "HoldFurnace.Pyro", "ReheatFurnace.Pyro", "HotSaw.Pyro", "Piercer.PyroIn", "Piercer.PyroOut",
            "PQF.Pyro", "Extractor.Pyro", "Sizer.Pyro", "CoolBed.PyroIn", "CoolBed.PyroOut", "ColdSaw.Pyro",
        ], Pyrometer);
        m.Add("HotGauge", HotGauge);
        m.Add("HotSaw.Gauge", BilletGauge);
    }
}
