using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Пилы, контроль и отделка. См. doc/domain/finishing.md.</summary>
public static class Finishing
{
    public static readonly Template SawTech = new("SawTech", TagGroup.Finishing,
    [
        A("CutLengthSet", "задание длины реза", "мм", Period.Ms10000),
        A("CutLengthAct", "фактическая длина реза", "мм", Period.Ms10000),
        A("BladeWear", "износ диска", "%", Period.Ms10000),
    ]);

    public static readonly Template UtChannel = new("UtChannel", TagGroup.Finishing,
    [
        A("Amplitude", "амплитуда сигнала", "%", Period.Ms500),
        D("Defect", "дефект обнаружен", Period.Ms500),
    ]);

    public static readonly Template EcChannel = new("EcChannel", TagGroup.Finishing,
    [
        A("Signal", "сигнал канала", "%", Period.Ms500),
        D("Defect", "дефект обнаружен", Period.Ms500),
    ]);

    public static readonly Template NdtCommon = new("NdtCommon", TagGroup.Finishing,
    [
        I("Mode", "режим установки", Period.Ms10000),
        D("CalibOk", "калибровка действительна", Period.Ms10000),
        A("CouplantFlow", "расход контактной жидкости", "л/мин", Period.Ms1000),
        A("CouplantTemp", "температура контактной жидкости", "°C", Period.Ms1000),
        A("RotationSpeed", "скорость вращения трубы", "об/мин", Period.Ms1000),
        I("TubeResult", "результат по трубе", Period.Ms10000),
    ]);

    public static readonly Template QcPost = new("QcPost", TagGroup.Finishing,
    [
        D("Occupied", "труба на посту", Period.Ms500),
        I("Decision", "решение контролёра", Period.Ms10000),
        I("Status", "состояние поста", Period.Ms10000),
    ]);

    public static readonly Template Marker = new("Marker", TagGroup.Finishing,
    [
        D("Printing", "идёт маркировка", Period.Ms500),
        D("Ready", "готова", Period.Ms10000),
        A("InkLevel", "уровень краски", "%", Period.Ms10000),
        D("LastMarkOk", "последняя маркировка успешна", Period.Ms10000),
    ]);

    public static readonly Template Pocket = new("Pocket", TagGroup.Finishing,
    [
        I("TubeCount", "труб в кармане", Period.Ms10000),
        A("PackWeight", "масса пакета", "кг", Period.Ms10000),
        D("PackReady", "пакет готов", Period.Ms500),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(["HotSaw", "ColdSaw.Saw1", "ColdSaw.Saw2"], SawTech);
        m.Add(Seq("NDT.UT", 16, 2), UtChannel);
        m.Add(Seq("NDT.EC", 4), EcChannel);
        m.Add("NDT", NdtCommon);
        m.Add(Seq("QC.Post", 3), QcPost);
        m.Add("QC.Marking", Marker);
        m.Add(Seq("TubeYard.Pocket", 2), Pocket);
    }
}
