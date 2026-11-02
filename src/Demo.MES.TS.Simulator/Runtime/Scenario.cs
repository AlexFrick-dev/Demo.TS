using Demo.MES.TS.Simulator.Model;

namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>
/// Сигналы, которые зависят от металла на линии (doc/domain/process.md, «Как сигналы реагируют на металл»).
/// Возвращает null, если сигнал от металла не зависит, — тогда берётся генератор номинала.
/// </summary>
public static class Scenario
{
    public static Gen? Create(Tag tag)
    {
        if (tag.Group == TagGroup.Alarms)
            return null;

        var a = tag.Source.Address;
        var s = tag.Signal;
        return tag.Source.Template.Name switch
        {
            "DriveMain" => DriveMain(a, s),
            "DriveBasic" => DriveBasic(a, s),
            "RollStand" => RollStand(a, s),
            "PiercerTech" => s switch
            {
                "ThrustForce" => Force("Piercer", 0, 1500),
                "RollForce" => Force("Piercer", 0, 3000),
                _ => null,
            },
            "StraightenerRoll" => s == "Force" ? Force("Straightener", 0, 150) : null,
            "PqfMandrel" => PqfMandrel(s),
            "StandCooling" => s == "OutTemp" ? StandCooling(a) : null,
            "MetalSensor" => MetalSensor(a),
            "UnitTracking" => UnitTracking(a, s),
            "Slot" => s == "PieceId" ? Slot(a) : null,
            "LineTracking" => s switch
            {
                "LastPieceId" => new LineGen((t, _) => Line.PieceId("RT02", Line.At("RT02", t).Index)),
                "RhythmAct" => new LineGen((_, r) => Noise(Line.Rhythm, 0.01, r)),
                "PiecesPerHour" => new LineGen((_, r) => Noise(3600 / Line.Rhythm, 0.01, r)),
                _ => null,
            },
            "Pyrometer" => Pyrometer(a, s),
            "HotGauge" => HotGauge(s, tag.Index),
            "BilletGauge" => s switch
            {
                "Length" => PerPiece("HotSaw", i => 3.5 + 0.015 * (2 * Hash(i, 1) - 1)),
                _ => PerPiece("HotSaw", i => 700 * (1 + 0.004 * (2 * Hash(i, 1) - 1))),
            },
            "FurnaceCommon" => FurnaceCommon(a, s),
            "HydroStation" => s is "Pressure" or "AccumPressure" ? HydroStation(a, s) : null,
            "Mechanism" => Mechanism(a, s),
            "SawTech" => SawTech(a, s),
            "UtChannel" or "EcChannel" => NdtChannel(s),
            "NdtCommon" => s == "TubeResult" ? PerPiece("NDT", i => Defective(i) ? 2 : 1) : null,
            "QcPost" => s == "Occupied" ? QcPost(a) : null,
            "Marker" => s == "Printing" ? Busy("QC", 20, 25) : null,
            "Pocket" => Pocket(a, s),
            _ => null,
        };
    }

    // ------------------------------------------------------------ Приводы и станы

    /// <summary>Этап и задержка захвата для привода валка: клети стана захватывают металл по очереди.</summary>
    static (string Key, double Delay)? RollStage(string address)
    {
        var parts = address.Split('.');
        var stand = parts.Length > 1 && parts[1].StartsWith("Stand") ? int.Parse(parts[1]["Stand".Length..]) : 1;
        return parts[0] switch
        {
            "Piercer" => ("Piercer", 0),
            "PQF" => ("PQF", (stand - 1) * 0.6),
            "Extractor" => ("Extractor", (stand - 1) * 0.8),
            "Sizer" => ("Sizer", (stand - 1) * 0.4),
            "Straightener" => ("Straightener", 0),
            _ => null,
        };
    }

    /// <summary>Нагрузка под металлом, доля номинала: бросок при захвате, плато, спад при выходе; без металла — null.</summary>
    static double? Load(string key, double t, double delay)
    {
        var pass = Line.At(key, t, delay);
        if (!pass.Busy)
            return null;

        var remaining = Line.Get(key).Duration - delay - pass.Seconds;
        if (pass.Seconds < 0.3)
            return 1.1;
        if (remaining < 0.3)
            return 0.4;
        return 0.75 + 0.05 * Math.Sin(pass.Seconds * 3);
    }

    static Gen? DriveMain(string address, string signal)
    {
        var (key, delay) = RollStage(address) ?? ("PQF", 0);
        var (p, _, i, n) = Nominals.Rating(address);
        const double idle = 0.17;
        return signal switch
        {
            "Current" => new LineGen((t, r) => Noise((Load(key, t, delay) ?? idle) * i, 0.02, r)),
            "Torque" => new LineGen((t, r) => Noise((Load(key, t, delay) ?? idle) * 100, 0.02, r)),
            "Power" => new LineGen((t, r) => Noise((Load(key, t, delay) ?? idle) * p * 0.8, 0.02, r)),
            "SpeedAct" => new LineGen((t, r) =>
            {
                var pass = Line.At(key, t, delay);
                var dip = pass.Busy ? 0.04 * Math.Exp(-pass.Seconds / 0.4) : 0;
                return Noise(0.8 * n * (1 - dip), 0.003, r);
            }),
            _ => null,
        };
    }

    static Gen? DriveBasic(string address, string signal)
    {
        var (_, _, i, n) = Nominals.Rating(address);

        // Механизм с циклом: двигается только в своём окне.
        if (Windows.ContainsKey(address))
        {
            return signal switch
            {
                "Running" => new LineGen((t, _) => Active(address, t) ? 1 : 0),
                "SpeedAct" => new LineGen((t, r) => Active(address, t) ? Noise(n, 0.003, r) : 0),
                "Current" => new LineGen((t, r) => Active(address, t) ? Noise(0.6 * i, 0.02, r) : 0),
                _ => null,
            };
        }

        // Непрерывно работающие приводы, которые нагружаются металлом.
        Func<double, bool>? loaded = address switch
        {
            _ when address.StartsWith("RT") => t => Line.At(address, t).Busy,
            _ when address.StartsWith("Extractor.Stand") => t => Line.At("Extractor", t, RollStage(address)!.Value.Delay).Busy,
            "HotSaw.Blade" => t => InWindow("HotSaw", t, 3, 11),
            "ColdSaw.Saw1.Blade" => t => InWindow("ColdSaw", t, 2, 12),
            "ColdSaw.Saw2.Blade" => t => InWindow("ColdSaw", t, 17, 27),
            _ => null,
        };

        if (loaded is null)
            return null;

        var (idle, load) = address.StartsWith("Extractor") ? (0.2, 0.6) : address.StartsWith("RT") ? (0.2, 0.45) : (0.25, 0.8);
        return signal == "Current" ? new LineGen((t, r) => Noise((loaded(t) ? load : idle) * i, 0.02, r)) : null;
    }

    static Gen? RollStand(string address, string signal)
    {
        var (key, delay) = RollStage(address)!.Value;
        var (force, pressure, relief) = key switch
        {
            "PQF" => (2000.0, 200.0, 0.3),
            "Extractor" => (800.0, 180.0, 0.2),
            _ => (400.0, 160.0, 0.1),
        };
        var gap = Nominals.GapSet(address);

        return signal switch
        {
            "RollForce" => Force(key, delay, force),
            "GapAct" => new LineGen((t, r) => gap + (Line.At(key, t, delay).Busy ? relief : 0) + 0.02 * (2 * r.NextDouble() - 1)),
            "HydroPressure" => new LineGen((t, r) => Noise((Line.At(key, t, delay).Busy ? 1 : 0.6) * pressure, 0.01, r)),
            _ => null,
        };
    }

    /// <summary>Усилие: ноль без металла, под металлом — по профилю нагрузки.</summary>
    static Gen Force(string key, double delay, double nominal) =>
        new LineGen((t, r) => Load(key, t, delay) is { } load ? Noise(nominal * load / 0.75, 0.03, r) : 0);

    static Gen? PqfMandrel(string signal) => signal switch
    {
        "MandrelPos" => new LineGen((t, _) =>
        {
            var insert = Line.At("TR02", t);
            if (insert.Busy)
                return 25000 * insert.Fraction;
            if (Line.At("PQF", t).Busy)
                return 25000;
            var extract = Line.At("Extractor", t);
            return extract.Busy ? 25000 * (1 - extract.Fraction) : 0;
        }),
        "MandrelTemp" => new LineGen((t, r) => Noise(150 + 250 * Math.Exp(-Line.At("PQF", t).Seconds / 15), 0.004, r)),
        "LubeOn" => new LineGen((t, _) => Line.At("TR02", t) is { Busy: true, Fraction: < 0.3 } ? 1 : 0),
        "MandrelId" => new LineGen((t, _) => 1 + Line.At("PQF", t).Index % 8),
        _ => null,
    };

    static Gen StandCooling(string address)
    {
        var stand = address[..^".Cooling".Length];
        var (key, delay) = RollStage(stand)!.Value;
        return new LineGen((t, r) => Noise(Line.At(key, t, delay).Busy ? 45 : 35, 0.004, r));
    }

    // ------------------------------------------------------------ Трекинг и измерения

    static Gen MetalSensor(string address)
    {
        var node = address[..address.LastIndexOf('.')];
        var sensor = address[(address.LastIndexOf('.') + 1)..];

        // Датчик в клети стана или правильной машины.
        if (RollStage(node) is { } roll && (node.Contains(".Stand") || node is "Piercer" or "Straightener"))
            return new LineGen((t, _) => Line.At(roll.Key, t, roll.Delay).Busy ? 1 : 0);

        // Датчики по длине рольганга или поперечного транспорта: металл проходит их по очереди.
        var number = int.Parse(sensor["MS".Length..]);
        var count = node.StartsWith("RT") ? 4 : 2;
        var from = (number - 1) / (double)count;
        var to = from + 1.6 / count;
        return new LineGen((t, _) => Line.At(node, t) is { Busy: true } pass && pass.Fraction >= from && pass.Fraction < to ? 1 : 0);
    }

    static string UnitStage(string unit) => unit == "BilletYard" ? "RT01" : unit;

    static Gen? UnitTracking(string unit, string signal)
    {
        var key = UnitStage(unit);
        return signal switch
        {
            "Busy" => new LineGen((t, _) => Line.At(key, t).Busy ? 1 : 0),
            "PieceId" => new LineGen((t, _) => Line.PieceId(key, Line.At(key, t).Index)),
            _ => null,
        };
    }

    static Gen Slot(string address)
    {
        var parts = address.Split('.');
        var slot = int.Parse(parts[1]["Slot".Length..]);
        return new LineGen((t, _) => Line.PieceId(parts[0], Line.SlotIndex(parts[0], t, slot)));
    }

    static readonly Dictionary<string, (string Key, double Temp)> Pyrometers = new()
    {
        ["WBF.Pyro"] = ("RT02", 1250),
        ["HoldFurnace.Pyro"] = ("RT04", 1250),
        ["ReheatFurnace.Pyro"] = ("RT08", 980),
        ["HotSaw.Pyro"] = ("HotSaw", 1230),
        ["Piercer.PyroIn"] = ("TR01", 1240),
        ["Piercer.PyroOut"] = ("RT06", 1200),
        ["PQF.Pyro"] = ("Extractor", 1100),
        ["Extractor.Pyro"] = ("RT07", 1000),
        ["Sizer.Pyro"] = ("RT09", 950),
        ["CoolBed.PyroIn"] = ("TR03", 900),
        ["CoolBed.PyroOut"] = ("TR04", 80),
        ["ColdSaw.Pyro"] = ("RT11", 80),
    };

    static Gen? Pyrometer(string address, string signal)
    {
        var (key, temp) = Pyrometers[address];
        return signal switch
        {
            "Valid" => new LineGen((t, _) => Line.At(key, t).Busy && temp >= 400 ? 1 : 0),
            "Temp" => new LineGen((t, r) => Noise(Line.At(key, t).Busy && temp >= 400 ? temp : 300, 0.004, r)),
            _ => null,
        };
    }

    static Gen? HotGauge(string signal, int index) => signal switch
    {
        "Valid" => Busy("HotGauge", 0, 8),
        "OD" => Measured(168.3, 0.6, index),
        "Wall" => Measured(8.0, 0.5, index),
        "Ovality" => Measured(0.5, 0.4, 1),
        "Eccentricity" => Measured(2, 1.5, 2),
        "TubeTemp" => Measured(900, 15, 3),
        "Length" => PerPiece("HotGauge", i => 28 + 0.4 * (2 * Hash(i, 4) - 1)),
        "OdAvg" => PerPiece("HotGauge", i => 168.3 + 0.2 * (2 * Hash(i, 5) - 1)),
        "WallAvg" => PerPiece("HotGauge", i => 8.0 + 0.15 * (2 * Hash(i, 6) - 1)),
        "WallMin" => PerPiece("HotGauge", i => GaugeFail(i) ? 7.3 : 7.6 + 0.1 * Hash(i, 7)),
        "WallMax" => PerPiece("HotGauge", i => 8.3 + 0.1 * Hash(i, 8)),
        "Pass" => PerPiece("HotGauge", i => GaugeFail(i) ? 0 : 1),
        _ => null,
    };

    /// <summary>Значение под измерителем меняется по длине трубы, без трубы — держится последнее.</summary>
    static Gen Measured(double nominal, double tolerance, int salt) => new LineGen((t, r) =>
    {
        var pass = Line.At("HotGauge", t);
        var seconds = pass.Busy ? pass.Seconds : Line.Get("HotGauge").Duration;
        return nominal + 0.4 * tolerance * Math.Sin(seconds * 0.8 + salt + Hash(pass.Index, salt) * 6) + (pass.Busy ? 0.05 * tolerance * (2 * r.NextDouble() - 1) : 0);
    });

    // ------------------------------------------------------------ Механизмы

    /// <summary>Окна движения механизмов: этап и интервалы в секундах от начала прохода металла.</summary>
    static readonly Dictionary<string, (string Key, (double From, double To)[] Intervals)> Windows = new()
    {
        ["WBF.BeamLift"] = ("WBF", [(0, 5), (12, 17)]),
        ["WBF.BeamTravel"] = ("WBF", [(5, 12), (17, 24)]),
        ["HoldFurnace.BeamLift"] = ("HoldFurnace", [(0, 4), (10, 14)]),
        ["HoldFurnace.BeamTravel"] = ("HoldFurnace", [(4, 10), (14, 20)]),
        ["ReheatFurnace.BeamLift"] = ("ReheatFurnace", [(0, 4), (10, 14)]),
        ["ReheatFurnace.BeamTravel"] = ("ReheatFurnace", [(4, 10), (14, 20)]),
        ["CoolBed.RakeLift"] = ("CoolBed", [(0, 4), (10, 14)]),
        ["CoolBed.RakeTravel"] = ("CoolBed", [(4, 10), (14, 20)]),
        ["WBF.Charger"] = ("RT01", [(10, 15)]),
        ["WBF.Discharger"] = ("RT02", [(0, 5)]),
        ["ReheatFurnace.Charger"] = ("RT07", [(6, 10)]),
        ["ReheatFurnace.Discharger"] = ("RT08", [(0, 4)]),
        ["HotSaw.Feed"] = ("HotSaw", [(0, 3)]),
        ["HotSaw.Clamp"] = ("HotSaw", [(0, 12)]),
        ["Centering.Spindle"] = ("Centering", [(1, 7)]),
        ["Centering.Feed"] = ("Centering", [(0, 6)]),
        ["Centering.Clamp"] = ("Centering", [(0, 8)]),
        ["Piercer.Pusher"] = ("Piercer", [(0, 3)]),
        ["Piercer.ThrustBar"] = ("Piercer", [(0, 10)]),
        ["Piercer.TroughTilt"] = ("TR01", [(0, 6)]),
        ["PQF.MandrelInsert"] = ("TR02", [(0, 7)]),
        ["ColdSaw.Saw1.Feed"] = ("ColdSaw", [(0, 14)]),
        ["ColdSaw.Saw1.Clamp"] = ("ColdSaw", [(0, 14)]),
        ["ColdSaw.Saw2.Feed"] = ("ColdSaw", [(15, 29)]),
        ["ColdSaw.Saw2.Clamp"] = ("ColdSaw", [(15, 29)]),
        ["NDT.Feed"] = ("NDT", [(0, 30)]),
        ["NDT.HeadLower"] = ("NDT", [(1, 29)]),
        ["QC.Marking.Head"] = ("QC", [(20, 25)]),
        ["TR01"] = ("TR01", [(0, 6)]),
        ["TR02"] = ("TR02", [(0, 7)]),
        ["TR03"] = ("TR03", [(0, 5)]),
        ["TR04"] = ("TR04", [(0, 7)]),
        ["TR05"] = ("TR05", [(0, 7)]),
        ["TR06"] = ("TR06", [(0, 5)]),
    };

    static bool InWindow(string key, double t, double from, double to)
    {
        var pass = Line.At(key, t);
        return pass.Busy && pass.Seconds >= from && pass.Seconds < to;
    }

    internal static bool Active(string mechanism, double t)
    {
        if (Line.Stopped(t))
            return false;

        if (mechanism.EndsWith(".Stop"))
        {
            // Упор поднимается в конце рольганга, когда металл подходит к агрегату.
            var key = mechanism[..^".Stop".Length];
            var duration = Line.Get(key).Duration;
            return InWindow(key, t, duration - 3, duration);
        }

        if (mechanism.StartsWith("TubeYard.Gate"))
        {
            // Затвор кармана открывается при выдаче пакета — каждые 10 кусков (20 труб), карманы по очереди.
            var pass = Line.At("TubeYard", t);
            var gate = mechanism.EndsWith('1') ? 0 : 1;
            return pass.Busy && pass.Index % 10 == 9 && pass.Index / 10 % 2 == gate;
        }

        if (!Windows.TryGetValue(mechanism, out var window))
            return false;

        foreach (var (from, to) in window.Intervals)
            if (InWindow(window.Key, t, from, to))
                return true;
        return false;
    }

    static Gen? Mechanism(string address, string signal) => signal switch
    {
        "Cmd" => new LineGen((t, _) => Active(address, t) ? 1 : 0),
        "PosWork" => new LineGen((t, _) => Active(address, t - 1) && Active(address, t) ? 1 : 0),
        "PosHome" => new LineGen((t, _) => Active(address, t) || Active(address, t - 1) ? 0 : 1),
        _ => null,
    };

    /// <summary>Просадка давления гидростанции, пока движется механизм её агрегата.</summary>
    static Gen HydroStation(string address, string signal)
    {
        var unit = address[..^".Hydro".Length];
        var mill = unit is "Piercer" or "PQF" or "Extractor" or "Sizer" or "Straightener";
        var nominal = (mill ? 200 : 120) - (signal == "AccumPressure" ? 10 : 0);
        var dip = mill ? 0.10 : 0.15;
        var mechanisms = Windows.Keys.Where(m => m.StartsWith(unit + ".")).ToArray();
        return new LineGen((t, r) => Noise(nominal * (mechanisms.Any(m => Active(m, t)) ? 1 - dip : 1), 0.01, r));
    }

    static Gen? FurnaceCommon(string furnace, string signal)
    {
        Func<double, bool> charge = furnace switch
        {
            "WBF" => t => Active("WBF.Charger", t),
            "ReheatFurnace" => t => Active("ReheatFurnace.Charger", t),
            _ => t => InWindow("RT03", t, 6, 10),
        };
        Func<double, bool> discharge = furnace switch
        {
            "WBF" => t => Active("WBF.Discharger", t),
            "ReheatFurnace" => t => Active("ReheatFurnace.Discharger", t),
            _ => t => InWindow("RT04", t, 0, 4),
        };

        return signal switch
        {
            "ChargeDoorOpen" => new LineGen((t, _) => charge(t) ? 1 : 0),
            "DischargeDoorOpen" => new LineGen((t, _) => discharge(t) ? 1 : 0),
            "Pressure" => new LineGen((t, r) => (charge(t) || discharge(t) ? -10 : 10) + 3 * (2 * r.NextDouble() - 1)),
            _ => null,
        };
    }

    // ------------------------------------------------------------ Пилы и отделка

    static Gen? SawTech(string address, string signal)
    {
        var (key, length) = address == "HotSaw" ? ("HotSaw", 3500.0) : ("ColdSaw", 13500.0);
        var start = 100 * Hash(address.Length, 9);
        return signal switch
        {
            "CutLengthAct" => PerPiece(key, i => length + 3 * (2 * Hash(i, address.Length) - 1)),
            "BladeWear" => PerPiece(key, i => Math.Round((start + i * 0.05) % 100, 1)),
            _ => null,
        };
    }

    static bool Defective(long index) => Hash(index, 10) < 0.02;

    static bool GaugeFail(long index) => Hash(index, 11) < 0.01;

    static Gen? NdtChannel(string signal) => signal switch
    {
        "Amplitude" or "Signal" => new LineGen((t, r) =>
        {
            var pass = Line.At("NDT", t);
            var peak = pass.Busy && Defective(pass.Index) && pass.Seconds is >= 12 and < 14;
            return Noise(peak ? 60 : pass.Busy ? 8 : 3, 0.3, r);
        }),
        "Defect" => new LineGen((t, _) => Line.At("NDT", t) is { Busy: true, Seconds: >= 12 } pass && Defective(pass.Index) ? 1 : 0),
        _ => null,
    };

    static Gen QcPost(string address)
    {
        var post = int.Parse(address[^1..]) - 1;
        return new LineGen((t, _) =>
        {
            var pass = Line.At("QC", t);
            var tube = pass.Index * 2 + (pass.Seconds < 15 ? 0 : 1);
            return pass.Busy && tube % 3 == post ? 1 : 0;
        });
    }

    static Gen? Pocket(string address, string signal)
    {
        var pocket = int.Parse(address[^1..]) - 1;

        // Труб в кармане: 2 трубы на кусок, пакет — 20 труб, карманы заполняются по очереди.
        double Count(double t)
        {
            var tubes = 2 * (Line.At("TubeYard", t).Index + 1);
            var pack = tubes / 20;
            return pack % 2 == pocket ? tubes % 20 : 0;
        }

        return signal switch
        {
            "TubeCount" => new LineGen((t, _) => Count(t)),
            "PackWeight" => new LineGen((t, _) => Count(t) * 427),
            "PackReady" => new LineGen((t, _) => Count(t) >= 18 ? 1 : 0),
            _ => null,
        };
    }

    // ------------------------------------------------------------ Помощники

    static Gen Busy(string key, double from, double to) => new LineGen((t, _) => InWindow(key, t, from, to) ? 1 : 0);

    /// <summary>Значение по куску: меняется при входе каждого нового куска на этап.</summary>
    static Gen PerPiece(string key, Func<long, double> value) => new LineGen((t, _) => value(Line.At(key, t).Index));

    static double Noise(double value, double relative, Random random) => value * (1 + relative * (2 * random.NextDouble() - 1));

    /// <summary>Детерминированное псевдослучайное число 0…1 по номеру куска.</summary>
    static double Hash(long index, int salt)
    {
        unchecked
        {
            var x = (ulong)index * 0x9E3779B97F4A7C15UL ^ (ulong)salt * 0xBF58476D1CE4E5B9UL;
            x ^= x >> 31;
            x *= 0x94D049BB133111EBUL;
            x ^= x >> 29;
            return (x >> 11) * (1.0 / (1UL << 53));
        }
    }
}
