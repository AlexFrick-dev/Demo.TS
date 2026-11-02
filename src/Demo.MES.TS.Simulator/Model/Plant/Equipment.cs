using static Demo.MES.TS.Simulator.Model.Addr;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Справочник оборудования участка: коды агрегатов, клети, валки, приводы. См. doc/domain/README.md.</summary>
public static class Equipment
{
    /// <summary>Агрегаты по ходу металла.</summary>
    public static readonly string[] Units =
    [
        "BilletYard", "WBF", "HotSaw", "HoldFurnace", "Centering", "Piercer", "PQF", "Extractor", "ReheatFurnace",
        "Sizer", "HotGauge", "CoolBed", "ColdSaw", "Straightener", "NDT", "QC", "TubeYard",
    ];

    /// <summary>Станы и правильная машина.</summary>
    public static readonly string[] Mills = ["Piercer", "PQF", "Extractor", "Sizer", "Straightener"];

    public static readonly string[] Furnaces = ["WBF", "HoldFurnace", "ReheatFurnace"];

    public static readonly string[] RollerTables = [.. Seq("RT", 15, 2)];

    public static readonly string[] Transfers = [.. Seq("TR", 6, 2)];

    public static readonly string[] PqfStands = [.. Seq("PQF.Stand", 5, 2)];

    public static readonly string[] ExtractorStands = [.. Seq("Extractor.Stand", 3, 2)];

    public static readonly string[] SizerStands = [.. Seq("Sizer.Stand", 12, 2)];

    /// <summary>Трёхвалковые клети: PQF, извлекательно-калибровочный, калибровочный.</summary>
    public static readonly string[] RollStands = [.. PqfStands, .. ExtractorStands, .. SizerStands];

    public static readonly string[] PiercerRolls = [.. Seq("Piercer.Roll", 2)];

    public static readonly string[] PqfRolls = [.. Seq(PqfStands, "Roll", 3)];

    public static readonly string[] ExtractorRolls = [.. Seq(ExtractorStands, "Roll", 3)];

    public static readonly string[] SizerRolls = [.. Seq(SizerStands, "Roll", 3)];

    public static readonly string[] StraightenerRolls = [.. Seq("Straightener.Roll", 6)];

    /// <summary>Все валки станов и правильной машины.</summary>
    public static readonly string[] Rolls = [.. PiercerRolls, .. PqfRolls, .. ExtractorRolls, .. SizerRolls, .. StraightenerRolls];

    /// <summary>Узлы со счётчиками клети: клети станов, прошивной стан, правильная машина.</summary>
    public static readonly string[] StandNodes = ["Piercer", .. RollStands, "Straightener"];

    /// <summary>Приводы DriveMain — двигатель деформирует металл.</summary>
    public static readonly string[] MainDrives = [.. PiercerRolls, .. PqfRolls, "PQF.MandrelHold", .. SizerRolls, .. StraightenerRolls];

    /// <summary>Приводы DriveBasic — транспорт, печи, пилы, механизмы.</summary>
    public static readonly string[] BasicDrives =
    [
        .. RollerTables, .. Transfers,
        "WBF.BeamLift", "WBF.BeamTravel", "WBF.Charger", "WBF.Discharger", "WBF.FlueFan", "WBF.AirFan1", "WBF.AirFan2",
        "HotSaw.Blade", "HotSaw.Feed", "HotSaw.Clamp",
        "HoldFurnace.BeamLift", "HoldFurnace.BeamTravel", "HoldFurnace.FlueFan", "HoldFurnace.AirFan",
        "Centering.Spindle", "Centering.Feed",
        "Piercer.Pusher", "Piercer.ThrustBar",
        .. ExtractorRolls,
        "ReheatFurnace.BeamLift", "ReheatFurnace.BeamTravel", "ReheatFurnace.FlueFan", "ReheatFurnace.AirFan",
        "HotGauge.HeadRotation",
        "CoolBed.RakeLift", "CoolBed.RakeTravel",
        "ColdSaw.Saw1.Blade", "ColdSaw.Saw2.Blade", "ColdSaw.Saw1.Feed", "ColdSaw.Saw2.Feed",
        "NDT.TubeRotation", "NDT.Feed",
    ];

    public static readonly string[] Drives = [.. MainDrives, .. BasicDrives];

    /// <summary>Гидростанции.</summary>
    public static readonly string[] HydroStations =
        [.. Sub(["Piercer", "PQF", "Extractor", "Sizer", "Straightener", "HotSaw", "ColdSaw", "WBF", "HoldFurnace", "ReheatFurnace", "CoolBed"], "Hydro")];

    public static readonly string[] LubeStations = [.. Sub(Mills, "Lube")];

    public static readonly string[] WaterStations = [.. Seq("WaterStation", 4)];

    /// <summary>Зоны печей: (печь, число зон, термопар на зону, горелок на зону).</summary>
    public static readonly (string Furnace, int Zones, int Thermocouples, int Burners)[] FurnaceZones =
    [
        ("WBF", 16, 6, 10),
        ("HoldFurnace", 4, 4, 6),
        ("ReheatFurnace", 6, 4, 8),
    ];

    public static IEnumerable<string> Zones(string furnace, int count) => Seq(furnace + ".Zone", count, 2);

    public static readonly string[] Burners =
        [.. FurnaceZones.SelectMany(f => Seq(Zones(f.Furnace, f.Zones), "Burner", f.Burners, 2))];

    /// <summary>ПЛК: (имя, станций ввода-вывода, модулей).</summary>
    public static readonly (string Name, int Stations, int Modules)[] Plcs =
    [
        ("PLC1", 16, 110),
        ("PLC2", 10, 70),
        ("PLC3", 10, 70),
        ("PLC4", 14, 100),
        ("PLC5", 12, 85),
        ("PLC6", 12, 80),
        ("PLC7", 8, 45),
        ("PLC8", 5, 40),
    ];
}
