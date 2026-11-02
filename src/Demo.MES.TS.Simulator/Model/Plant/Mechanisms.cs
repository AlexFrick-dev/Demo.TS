using static Demo.MES.TS.Simulator.Model.Addr;
using static Demo.MES.TS.Simulator.Model.Sig;

namespace Demo.MES.TS.Simulator.Model.Plant;

/// <summary>Механизмы и безопасность. См. doc/domain/mechanisms.md.</summary>
public static class Mechanisms
{
    public static readonly Template Mechanism = new("Mechanism", TagGroup.Mechanisms,
    [
        D("PosHome", "исходное положение", Period.Ms500),
        D("PosWork", "рабочее положение", Period.Ms500),
        D("Cmd", "команда на перемещение", Period.Ms500),
    ],
    [
        Alarm("Timeout", "механизм не дошёл до положения"),
    ]);

    public static readonly Template SafetyZone = new("SafetyZone", TagGroup.Mechanisms,
    [
        D("EStop", "аварийный останов нажат", Period.Ms500),
        D("GuardClosed", "ограждение закрыто", Period.Ms500),
        D("Released", "зона деблокирована для работы", Period.Ms500),
    ]);

    public static readonly Template LocalPost = new("LocalPost", TagGroup.Mechanisms,
    [
        D("LocalMode", "местное управление", Period.Ms500),
        D("Request", "запрос оператора", Period.Ms500),
    ]);

    public static void Build(PlantModel m)
    {
        m.Add(
        [
            "WBF.BeamLift", "WBF.BeamTravel", "WBF.Charger", "WBF.Discharger",
            "HoldFurnace.BeamLift", "HoldFurnace.BeamTravel",
            "ReheatFurnace.BeamLift", "ReheatFurnace.BeamTravel", "ReheatFurnace.Charger", "ReheatFurnace.Discharger",
            "HotSaw.Feed", "HotSaw.Clamp",
            "ColdSaw.Saw1.Feed", "ColdSaw.Saw2.Feed", "ColdSaw.Saw1.Clamp", "ColdSaw.Saw2.Clamp",
            "Centering.Feed", "Centering.Clamp",
            "Piercer.Pusher", "Piercer.ThrustBar", "Piercer.TroughTilt",
            "PQF.MandrelInsert",
            "CoolBed.RakeLift", "CoolBed.RakeTravel",
            "NDT.Feed", "NDT.HeadLower",
            "QC.Marking.Head",
            .. Equipment.Transfers,
            .. Sub(Equipment.RollerTables, "Stop"),
            .. Seq("TubeYard.Gate", 2),
        ], Mechanism);

        m.Add(Sub(Equipment.Units, "Safety"), SafetyZone);

        m.Add(
        [
            .. Seq("WBF.LocalPost", 2), "HoldFurnace.LocalPost1", .. Seq("ReheatFurnace.LocalPost", 2),
            "HotSaw.LocalPost1", "Centering.LocalPost1", .. Seq("Piercer.LocalPost", 2), .. Seq("PQF.LocalPost", 2),
            "Extractor.LocalPost1", .. Seq("Sizer.LocalPost", 2), "CoolBed.LocalPost1",
            "ColdSaw.Saw1.LocalPost", "ColdSaw.Saw2.LocalPost",
            "Straightener.LocalPost1", "NDT.LocalPost1", "QC.LocalPost1",
        ], LocalPost);
    }
}
