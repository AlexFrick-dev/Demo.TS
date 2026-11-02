using Demo.MES.TS.Simulator.Model;

namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>
/// Генераторы установившегося режима по номиналам из doc/domain/nominals.md.
/// Металла на линии пока нет: приводы станов на холостом ходу, усилия нулевые.
/// </summary>
public sealed class Nominals(int seed)
{
    static readonly DateTime Epoch = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Сигналы, для которых правило не найдено и взят 0.</summary>
    public List<string> Unmapped { get; } = [];

    public Gen Create(Tag tag)
    {
        if (tag.Group == TagGroup.Alarms)
            return Off;

        var ctx = new Ctx(tag, new Random(HashCode.Combine(seed, Stable(tag.Source.Address))));
        var gen = ctx.Template switch
        {
            "DriveMain" => DriveMain(ctx),
            "DriveBasic" => DriveBasic(ctx),
            "FurnaceZone" => FurnaceZone(ctx),
            "Thermocouple" => ctx.Signal == "Temp" ? ctx.Noisy(ZoneTemp(ctx.Address) + ctx.Spread(15)) : Off,
            "LiningThermocouple" => ctx.Noisy(ZoneTemp(ctx.Address) * 0.25),
            "Burner" => Burner(ctx),
            "SkidPipe" => ctx.Signal switch { "WaterFlow" => ctx.Noisy(20), "WaterTempOut" => ctx.Noisy(40), _ => Off },
            "FurnaceCommon" => FurnaceCommon(ctx),
            "Slot" => Slot(ctx),
            "MetalSensor" or "UnitTracking" => Off,
            "LineTracking" => ctx.Signal switch
            {
                "PiecesInLine" => C(150), "RhythmAct" => C(40), "PiecesPerHour" => C(90), "LastPieceId" => C(1000), _ => null,
            },
            "RollStand" => RollStand(ctx),
            "RollBearing" => ctx.Noisy(BearingTemp(ctx.Address) + (ctx.Signal == "TempOut" ? 2 : 0)),
            "Gearbox" => Gearbox(ctx),
            "PiercerTech" => PiercerTech(ctx),
            "PqfMandrel" => ctx.Signal switch { "MandrelTemp" => ctx.Noisy(150), "MandrelId" => C(1), _ => Off },
            "StraightenerRoll" => ctx.Signal switch { "PosAct" => ctx.Noisy(165), "AngleSet" => C(30), _ => Off },
            "MillProgram" => ctx.Signal switch { "OdSet" => C(168.3), "WallSet" => C(8.0), "ProgramNo" => C(101), "Mode" => C(1), _ => null },
            "StandCooling" => ctx.Signal switch
            {
                "Flow" => ctx.Noisy(80), "Pressure" => ctx.Noisy(6), "OutTemp" => ctx.Noisy(35), "ValveOpen" => On, _ => null,
            },
            "PumpStation" => PumpStation(ctx),
            "Pump" => Pump(ctx, pumps: 4, pressure: 6.5),
            "CoolingTowerCell" => ctx.Signal switch
            {
                "FanRunning" => ctx.Number <= 2 ? On : Off, "OutTemp" => ctx.Noisy(28), _ => Off,
            },
            "CoolingCircuit" => ctx.Signal switch
            {
                "Flow" => ctx.Noisy(ctx.Address.StartsWith("PQF.") ? 40 : 15),
                "OutTemp" => ctx.Noisy(ctx.Address.StartsWith("PQF.") ? 50 : 40),
                _ => null,
            },
            "HydroStation" => HydroStation(ctx),
            "HydroPump" => Pump(ctx, pumps: 3, pressure: HydroPressure(ctx.Address)),
            "LubeStation" => ctx.Signal switch
            {
                "Pressure" => ctx.Noisy(4), "OilTemp" => ctx.Noisy(40), "Flow" => ctx.Noisy(200), "OilLevel" => ctx.Noisy(80), _ => Off,
            },
            "LubePump" => ctx.Signal == "Running" && ctx.Number == 1 ? On : Off,
            "LubePoint" => On,
            "Pyrometer" => ctx.Signal == "Temp" ? ctx.Noisy(300) : Off,
            "HotGauge" => HotGauge(ctx),
            "BilletGauge" => ctx.Signal == "Length" ? ctx.Noisy(3.5) : ctx.Noisy(700),
            "Mechanism" => ctx.Signal == "PosHome" ? On : Off,
            "SafetyZone" => ctx.Signal == "EStop" ? Off : On,
            "LocalPost" => Off,
            "SawTech" => ctx.Signal switch
            {
                "CutLengthSet" => C(SawLength(ctx.Address)),
                "CutLengthAct" => ctx.Noisy(SawLength(ctx.Address)),
                "BladeWear" => C(Math.Round(ctx.Range(10, 80))),
                _ => null,
            },
            "UtChannel" => ctx.Signal == "Amplitude" ? ctx.Noisy(5) : Off,
            "EcChannel" => ctx.Signal == "Signal" ? ctx.Noisy(5) : Off,
            "NdtCommon" => ctx.Signal switch
            {
                "Mode" or "TubeResult" => C(1), "CalibOk" => On, "CouplantFlow" => ctx.Noisy(30),
                "CouplantTemp" => ctx.Noisy(25), "RotationSpeed" => ctx.Noisy(120), _ => null,
            },
            "QcPost" => ctx.Signal == "Occupied" ? Off : C(1),
            "Marker" => ctx.Signal switch { "Printing" => Off, "InkLevel" => ctx.Noisy(70), _ => On },
            "Pocket" => ctx.Signal switch { "TubeCount" => C(10), "PackWeight" => C(4270), _ => Off },
            "PowerMeter" => PowerMeter(ctx),
            "Breaker" => ctx.Signal == "Closed" ? On : Off,
            "Transformer" => ctx.Noisy(ctx.Signal == "OilTemp" ? 55 : 70),
            "GasHeader" => ctx.Signal switch
            {
                "Pressure" => ctx.Noisy(100), "Flow" => ctx.Noisy(5800), "Temp" => ctx.Noisy(15),
                "Counter" => ctx.Counter(5800), "ShutoffOpen" => On, _ => null,
            },
            "GasDetector" => ctx.Signal == "Concentration" ? ctx.Noisy(0.3) : Off,
            "Compressor" => ctx.Signal switch
            {
                "Running" => ctx.Number <= 2 ? On : Off, "OutPressure" => ctx.Noisy(ctx.Number <= 2 ? 7.0 : 0),
                "Temp" => ctx.Noisy(ctx.Number <= 2 ? 80 : 30), _ => Off,
            },
            "AirHeader" => ctx.Signal switch { "Pressure" => ctx.Noisy(6), "Flow" => ctx.Noisy(40), "DewPoint" => ctx.Noisy(3), _ => null },
            "VentFan" => ctx.Signal == "Running" ? On : Off,
            "ClimatePoint" => ctx.Signal == "AirTemp"
                ? new ClockGen(now => 25 + 5 * Math.Sin(2 * Math.PI * (now.ToLocalTime().TimeOfDay.TotalHours - 9) / 24))
                : ctx.Noisy(40),
            "PlcCpu" => ctx.Signal switch
            {
                "Run" => On, "CycleTime" => ctx.Noisy(20), "Load" => ctx.Noisy(40), "MemoryUsed" => ctx.Noisy(60), _ => Off,
            },
            "IoStation" => ctx.Signal switch
            {
                "Online" => On, "Temp" => ctx.Noisy(ctx.Address.StartsWith("PLC1.") || ctx.Address.StartsWith("PLC2.") ? 38 : 30), _ => Off,
            },
            "DriveCabinet" => ctx.Signal == "Temp" ? ctx.Noisy(32) : On,
            "IoModule" => Off,
            "SwitchPort" => On,
            "DriveCounters" => ctx.Signal == "Hours"
                ? ctx.Counter(1, 0.7)
                : C(Math.Round(ctx.Range(500, 5000))),
            "UnitState" => ctx.Signal switch
            {
                "Mode" or "State" => C(1),
                "PiecesShift" => new ClockGen(now => Math.Floor(SinceShiftStart(now).TotalHours * 90)),
                "PiecesTotal" => ctx.Counter(90, 0.8),
                "DowntimeShift" => C(0),
                _ => null,
            },
            "StandCounters" => ctx.Signal == "TonsRolled"
                ? new ClockGen(now => SinceRollChange(now).TotalHours * 63)
                : new ClockGen(now => Math.Floor(SinceRollChange(now).TotalHours * 90)),
            "ShiftInfo" => ctx.Signal switch
            {
                "ShiftNo" => new ClockGen(now => ShiftNo(now)),
                "OrderNo" => C(5001),
                "OutputTons" => new ClockGen(now => SinceShiftStart(now).TotalHours * 60),
                "OutputPieces" => new ClockGen(now => Math.Floor(SinceShiftStart(now).TotalHours * 180)),
                "Downtime" => C(0),
                _ => null,
            },
            "EquipmentHours" => ctx.Counter(1, 0.7),
            _ => null,
        };

        if (gen is not null)
            return gen;

        Unmapped.Add(tag.NodeId);
        return Off;
    }

    // ------------------------------------------------------------ Приводы

    static Gen? DriveMain(Ctx ctx)
    {
        var (p, _, i, n) = Rating(ctx.Address);
        const double idle = 0.17;
        return ctx.Signal switch
        {
            "SpeedSet" => C(0.8 * n),
            "SpeedAct" => ctx.Noisy(0.8 * n),
            "Current" => ctx.Noisy(idle * i),
            "Torque" => ctx.Noisy(idle * 100),
            "Power" => ctx.Noisy(idle * p),
            "TempWinding" => ctx.Noisy(70),
            "TempBearingDE" or "TempBearingNDE" => ctx.Noisy(55),
            "Vibration" => ctx.Noisy(1.5),
            "Running" => On,
            "Fault" or "FaultCode" => Off,
            _ => null,
        };
    }

    static Gen? DriveBasic(Ctx ctx)
    {
        var (_, _, i, n) = Rating(ctx.Address);
        var running = IsContinuous(ctx.Address);
        var load = ctx.Address.Contains("Fan") ? 0.7 : 0.2;
        return ctx.Signal switch
        {
            "SpeedAct" => ctx.Noisy(running ? n : 0),
            "Current" => ctx.Noisy(running ? load * i : 0),
            "Running" => running ? On : Off,
            "Fault" => Off,
            _ => null,
        };
    }

    /// <summary>Номинал привода: мощность кВт, напряжение В, ток А, обороты об/мин.</summary>
    public static (double P, double U, double I, double N) Rating(string drive) => drive switch
    {
        _ when drive.StartsWith("Piercer.Roll") => (3000, 3300, 560, 600),
        _ when drive.StartsWith("PQF.Stand") => (1500, 3300, 280, 900),
        "PQF.MandrelHold" => (1000, 690, 900, 1000),
        _ when drive.StartsWith("Sizer.Stand") => (250, 690, 240, 1500),
        _ when drive.StartsWith("Straightener.Roll") => (75, 400, 140, 1500),
        _ when drive.StartsWith("Extractor.Stand") => (400, 690, 380, 1000),
        _ when drive.StartsWith("RT") => (37, 400, 70, 1000),
        _ when drive.StartsWith("TR") => (22, 400, 42, 1000),
        _ when drive.EndsWith("FlueFan") => (250, 400, 450, 1000),
        _ when drive.Contains("AirFan") => (160, 400, 290, 1500),
        _ when drive.Contains("Beam") || drive.Contains("Rake") => (90, 400, 165, 1000),
        _ when drive.EndsWith("Charger") || drive.EndsWith("Discharger") => (55, 400, 100, 1000),
        _ when drive.EndsWith("Blade") => (110, 400, 200, 1500),
        _ => (30, 400, 55, 1500),
    };

    /// <summary>Приводы, которые работают непрерывно; остальные — механизмы, двигаются циклами.</summary>
    static bool IsContinuous(string drive) =>
        drive.StartsWith("RT") || drive.Contains("Fan") || drive.EndsWith("Blade") || drive.StartsWith("Extractor.Stand")
        || drive.EndsWith("Rotation");

    // ------------------------------------------------------------ Печи

    static readonly Dictionary<string, (int Zones, int Burners, double Gas)> FurnaceData = new()
    {
        ["WBF"] = (16, 10, 4000),
        ["HoldFurnace"] = (4, 6, 600),
        ["ReheatFurnace"] = (6, 8, 1200),
    };

    /// <summary>Печь и номер зоны из адреса вида WBF.Zone03[.TC1].</summary>
    static (string Furnace, int Zone) ParseZone(string address)
    {
        var parts = address.Split('.');
        return (parts[0], int.Parse(parts[1]["Zone".Length..]));
    }

    /// <summary>Задание температуры зоны.</summary>
    static double ZoneTemp(string address)
    {
        var (furnace, zone) = ParseZone(address);
        return furnace switch
        {
            "WBF" => ((zone - 1) % 8 + 1) switch { 1 => 950, 2 => 1050, 3 => 1200, 4 => 1260, 5 => 1300, _ => 1280 },
            "HoldFurnace" => 1260,
            _ => zone <= 2 ? 950 : 1000,
        };
    }

    /// <summary>Расход газа на зону: расход печи делится по зонам пропорционально заданию.</summary>
    static double ZoneGas(string address)
    {
        var (furnace, _) = ParseZone(address);
        var data = FurnaceData[furnace];
        var total = Enumerable.Range(1, data.Zones).Sum(z => ZoneTemp($"{furnace}.Zone{z:D2}"));
        return data.Gas * ZoneTemp(address) / total;
    }

    const double AirPerGas = 9.5 * 1.10;

    static Gen? FurnaceZone(Ctx ctx) => ctx.Signal switch
    {
        "TempAct" => ctx.Noisy(ZoneTemp(ctx.Address)),
        "TempSet" => C(ZoneTemp(ctx.Address)),
        "GasFlow" => ctx.Noisy(ZoneGas(ctx.Address)),
        "AirFlow" => ctx.Noisy(ZoneGas(ctx.Address) * AirPerGas),
        "GasValvePos" or "AirValvePos" => ctx.Noisy(55),
        "AirGasRatio" => C(1.10),
        "Mode" => C(1),
        _ => null,
    };

    static Gen? Burner(Ctx ctx)
    {
        var gas = ZoneGas(ctx.Address) / FurnaceData[ParseZone(ctx.Address).Furnace].Burners;
        return ctx.Signal switch
        {
            "GasFlow" => ctx.Noisy(gas),
            "AirFlow" => ctx.Noisy(gas * AirPerGas),
            "GasPressure" => ctx.Noisy(8),
            "GasValveOpen" or "Flame" => On,
            "Fault" => Off,
            _ => null,
        };
    }

    static Gen? FurnaceCommon(Ctx ctx)
    {
        var gas = FurnaceData[ctx.Address].Gas;
        return ctx.Signal switch
        {
            "Pressure" => ctx.Noisy(10),
            "DamperPos" => ctx.Noisy(45),
            "FlueGasTemp" => ctx.Noisy(800),
            "O2" => ctx.Noisy(2.5),
            "CO" => ctx.Noisy(50),
            "RecupAirIn" => ctx.Noisy(25),
            "RecupAirOut" => ctx.Noisy(450),
            "RecupGasIn" => ctx.Noisy(800),
            "GasTotalFlow" => ctx.Noisy(gas),
            "GasCounter" => ctx.Counter(gas),
            "GasHeaderPressure" => ctx.Noisy(15),
            "AirHeaderPressure" => ctx.Noisy(6),
            "ChargeDoorOpen" or "DischargeDoorOpen" => Off,
            "PurgeDone" => On,
            "Mode" => C(1),
            "Throughput" => ctx.Noisy(63),
            _ => null,
        };
    }

    // ------------------------------------------------------------ Трекинг

    static Gen? Slot(Ctx ctx)
    {
        var parts = ctx.Address.Split('.');
        var slot = int.Parse(parts[1]["Slot".Length..]);
        var (count, from, to) = parts[0] switch
        {
            "WBF" => (60, 20.0, 1250.0),
            "HoldFurnace" => (16, 1230.0, 1250.0),
            "ReheatFurnace" => (24, 850.0, 980.0),
            _ => (40, 900.0, 80.0),
        };

        return ctx.Signal switch
        {
            "Occupied" => On,
            "PieceId" => C(1000 + slot),
            "TempCalc" => C(Math.Round(from + (to - from) * slot / count)),
            _ => null,
        };
    }

    // ------------------------------------------------------------ Станы

    /// <summary>Задание зазора клети: калибры уменьшаются по ходу стана к готовому диаметру.</summary>
    internal static double GapSet(string stand)
    {
        var parts = stand.Split('.');
        var k = int.Parse(parts[1]["Stand".Length..]);
        return parts[0] switch
        {
            "PQF" => 185 - 2 * k,
            "Extractor" => 178.5 - 0.5 * k,
            _ => Math.Round(178 - (178 - 168.3) * k / 12, 2),
        };
    }

    static Gen? RollStand(Ctx ctx)
    {
        var gap = GapSet(ctx.Address);
        var pressure = ctx.Address.StartsWith("PQF.") ? 200 : ctx.Address.StartsWith("Extractor.") ? 180 : 160;
        return ctx.Signal switch
        {
            "RollForce" => C(0),
            "GapSet" => C(gap),
            "GapAct" => ctx.Noisy(gap),
            "RollPos" => ctx.Noisy(gap / 2),
            "HydroPressure" => ctx.Noisy(0.6 * pressure),
            _ => null,
        };
    }

    static double BearingTemp(string address) => address.Split('.')[0] switch
    {
        "Piercer" or "PQF" => 55,
        "Straightener" => 45,
        _ => 50,
    };

    static Gen? Gearbox(Ctx ctx)
    {
        var (oil, vibration) = ctx.Address.Split('.')[0] switch
        {
            "Sizer" => (45.0, 1.5),
            "Straightener" => (40.0, 1.0),
            _ => (50.0, 2.0),
        };

        return ctx.Signal switch
        {
            "OilTemp" => ctx.Noisy(oil),
            "Vibration" => ctx.Noisy(vibration),
            "BearingTemp" => ctx.Noisy(oil + 5),
            _ => null,
        };
    }

    static Gen? PiercerTech(Ctx ctx) => ctx.Signal switch
    {
        "RollGapAct" => ctx.Noisy(150),
        "RollGapSet" => C(150),
        "FeedAngle" => C(10),
        "GuideShoePos" => ctx.Noisy(190),
        "PlugPos" => ctx.Noisy(120),
        "ThrustForce" or "RollForce" => C(0),
        "PlugId" => C(1),
        _ => null,
    };

    // ------------------------------------------------------------ Охлаждение и гидравлика

    static Gen? PumpStation(Ctx ctx)
    {
        var flow = ctx.Number switch { 1 => 1800, 2 => 1200, 3 => 900, _ => 200 };
        return ctx.Signal switch
        {
            "SupplyPressure" => ctx.Noisy(6),
            "SupplyFlow" => ctx.Noisy(flow),
            "SupplyTemp" => ctx.Noisy(30),
            "ReturnTemp" => ctx.Noisy(40),
            "TankLevel" => ctx.Noisy(70),
            _ => null,
        };
    }

    /// <summary>Насос: последний в группе — резервный.</summary>
    static Gen? Pump(Ctx ctx, int pumps, double pressure)
    {
        var running = ctx.Number < pumps;
        return ctx.Signal switch
        {
            "Running" => running ? On : Off,
            "Fault" => Off,
            "OutPressure" => ctx.Noisy(running ? pressure : 0),
            _ => null,
        };
    }

    static bool IsMillHydro(string address) => address.Split('.')[0] is "Piercer" or "PQF" or "Extractor" or "Sizer" or "Straightener";

    internal static double HydroPressure(string address) => IsMillHydro(address) ? 200 : 120;

    static Gen? HydroStation(Ctx ctx) => ctx.Signal switch
    {
        "Pressure" => ctx.Noisy(HydroPressure(ctx.Address)),
        "AccumPressure" => ctx.Noisy(HydroPressure(ctx.Address) - 10),
        "OilTemp" => ctx.Noisy(45),
        "OilLevel" => ctx.Noisy(75),
        "CoolerOn" => On,
        "FilterClogged" or "HeaterOn" => Off,
        _ => null,
    };

    // ------------------------------------------------------------ Измерения и отделка

    static Gen? HotGauge(Ctx ctx) => ctx.Signal switch
    {
        "OD" or "OdAvg" => C(168.3),
        "Wall" or "WallAvg" => C(8.0),
        "WallMin" => C(7.7),
        "WallMax" => C(8.3),
        "Ovality" => C(0.5),
        "Eccentricity" => C(2),
        "TubeTemp" => C(900),
        "Length" => C(28),
        "Pass" => On,
        "Valid" => Off,
        "Status" => C(1),
        _ => null,
    };

    static double SawLength(string address) => address == "HotSaw" ? 3500 : 13500;

    // ------------------------------------------------------------ Энергоучёт

    static Gen? PowerMeter(Ctx ctx)
    {
        var (u, p) = MeterLoad(ctx.Address);
        var i = p * 1000 / (Math.Sqrt(3) * u * 0.92);
        return ctx.Signal switch
        {
            "U" => ctx.Noisy(u),
            "I" => ctx.Noisy(i),
            "P" => ctx.Noisy(p),
            "Q" => ctx.Noisy(p * 0.426),
            "CosPhi" => C(0.92),
            "Energy" => ctx.Counter(p),
            "Freq" => ctx.Noisy(50),
            _ => null,
        };
    }

    /// <summary>Напряжение, В, и нагрузка присоединения, кВт.</summary>
    static (double U, double P) MeterLoad(string meter)
    {
        if (meter.EndsWith(".AuxMeter"))
            return (400, 120);

        var parent = meter[..^".Meter".Length];
        if (parent.StartsWith("Shop.Substation.Input"))
            return (10000, 12000);
        if (parent.StartsWith("Shop.Substation.T"))
            return (400, 1500);
        if (parent.StartsWith("Shop.Substation.Section"))
            return (400, 600);

        var (p, u, _, _) = Rating(parent);
        return (u, 0.17 * p);
    }

    // ------------------------------------------------------------ Время смен

    static TimeSpan SinceShiftStart(DateTime now)
    {
        var local = now.ToLocalTime();
        return TimeSpan.FromHours(local.TimeOfDay.TotalHours % 8);
    }

    static double ShiftNo(DateTime now) => now.ToLocalTime().Hour switch { >= 8 and < 16 => 1, >= 16 => 2, _ => 3 };

    /// <summary>Время от последней перевалки — каждый день в 08:00.</summary>
    static TimeSpan SinceRollChange(DateTime now)
    {
        var local = now.ToLocalTime();
        var change = local.Date.AddHours(8);
        return local >= change ? local - change : local - change.AddDays(-1);
    }

    // ------------------------------------------------------------ Помощники

    static readonly Gen On = new ConstGen(1);
    static readonly Gen Off = new ConstGen(0);

    static Gen C(double value) => new ConstGen(value);

    /// <summary>Стабильный между запусками хэш строки (string.GetHashCode рандомизирован).</summary>
    static int Stable(string text)
    {
        unchecked
        {
            var hash = 17;
            foreach (var c in text)
                hash = hash * 31 + c;
            return hash;
        }
    }

    sealed class Ctx(Tag tag, Random random)
    {
        public string Template => tag.Source.Template.Name;

        public string Address => tag.Source.Address;

        public string Signal => tag.Signal;

        /// <summary>Номер в конце последнего сегмента адреса: Pump3 → 3, Comp1 → 1.</summary>
        public int Number
        {
            get
            {
                var last = Address[(Address.LastIndexOf('.') + 1)..];
                var digits = new string([.. last.Reverse().TakeWhile(char.IsDigit).Reverse()]);
                return digits.Length > 0 ? int.Parse(digits) : 0;
            }
        }

        /// <summary>Случайное постоянное смещение экземпляра в пределах ±value.</summary>
        public double Spread(double value) => value * (2 * random.NextDouble() - 1);

        public double Range(double from, double to) => from + (to - from) * random.NextDouble();

        /// <summary>Номинал с шумом и дрейфом по единице измерения сигнала (doc/domain/nominals.md, «Шум»).</summary>
        public Gen Noisy(double nominal)
        {
            var noise = tag.Unit switch
            {
                "°C" => 0.004 * nominal,
                "м³/ч" or "л/мин" or "м³/мин" or "А" or "%" or "кВт" or "квар" or "т/ч" or "шт/ч" => 0.02 * nominal,
                "бар" or "кПа" => 0.01 * nominal,
                "Па" => 3,
                "об/мин" => 0.003 * nominal,
                "мм" => 0.02,
                "мм/с" or "ppm" => 0.1 * nominal,
                "кН" => 0.03 * nominal,
                "В" => 0.005 * nominal,
                "Гц" => 0.02,
                "% НКПР" => 0.1,
                "мс" => 0.05 * nominal,
                _ => 0,
            };

            var drift = tag.Unit == "°C" && nominal < 200 ? 2 : 0;
            return new NoisyGen(nominal, noise, drift, Range(2400, 4800), Range(0, 2 * Math.PI));
        }

        /// <summary>Накопительный счётчик: стартует с ratePerHour × часов с 2024-01-01 × duty, растёт с ratePerHour.</summary>
        public Gen Counter(double ratePerHour, double duty = 1)
        {
            var hours = (DateTime.UtcNow - Epoch).TotalHours;
            return new CounterGen(Math.Round(ratePerHour * hours * duty * Range(0.8, 1.2)), ratePerHour);
        }
    }
}
