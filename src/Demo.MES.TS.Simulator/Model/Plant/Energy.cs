using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Энергоучёт. См. doc/domain/energy.md.</summary>
public static class Energy
{
    public static readonly Template PowerMeter = new("PowerMeter", TagGroup.Energy,
    [
        A("U", "напряжение фазы 1…3", "В", Period.Ms1000, 3),
        A("I", "ток фазы 1…3", "А", Period.Ms1000, 3),
        A("P", "активная мощность", "кВт", Period.Ms1000),
        A("Q", "реактивная мощность", "квар", Period.Ms1000),
        A("CosPhi", "коэффициент мощности", "", Period.Ms10000),
        A("Energy", "активная энергия", "кВт·ч", Period.Ms10000),
        A("Freq", "частота", "Гц", Period.Ms10000),
    ],
    [
        Warning("Overload", "перегрузка присоединения"),
    ]);

    public static readonly Template Breaker = new("Breaker", TagGroup.Energy,
    [
        D("Closed", "включён", Period.Ms10000),
        D("Tripped", "отключён защитой", Period.Ms10000),
    ]);

    public static readonly Template Transformer = new("Transformer", TagGroup.Energy,
    [
        A("OilTemp", "температура масла", "°C", Period.Ms10000),
        A("WindingTemp", "температура обмотки", "°C", Period.Ms10000),
    ],
    [
        Warning("OilTempHigh", "перегрев масла"),
    ]);

    public static void Build(PlantModel m)
    {
        var transformers = Seq("Shop.Substation.T", 6).ToArray();

        m.Add(Sub(Equipment.MainDrives, "Meter"), PowerMeter);
        m.Add(Sub(Equipment.Units, "AuxMeter"), PowerMeter);
        m.Add(Sub(Seq("Shop.Substation.Input", 2), "Meter"), PowerMeter);
        m.Add(Sub(transformers, "Meter"), PowerMeter);
        m.Add(Sub(Seq("Shop.Substation.Section", 10, 2), "Meter"), PowerMeter);
        m.Add(Seq("Shop.Substation.QF", 30, 2), Breaker);
        m.Add(transformers, Transformer);
    }
}
