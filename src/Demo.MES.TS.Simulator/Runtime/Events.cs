using Demo.MES.TS.Simulator.Model;
using Demo.MES.TS.Simulator.Model.Plant;

namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>Действие события на сигнал: пока active(t), значение заменяется на apply(значение).</summary>
public sealed record Effect(Func<double, bool> Active, Func<double, double> Apply);

/// <summary>Генератор с наложенными эффектами событий.</summary>
public sealed class EventGen(Gen inner, Effect[] effects) : Gen
{
    public override double Next(double t, DateTime now, Random random)
    {
        var value = inner.Next(t, now, random);
        foreach (var effect in effects)
            if (effect.Active(t))
                value = effect.Apply(value);
        return value;
    }
}

/// <summary>
/// Как события из doc/domain/events.md меняют сигналы, и аварийные биты.
/// Аварийный бит горит, пока активно вызвавшее его событие: выброс параметра поднимает сигнал за порог
/// и зажигает бит одновременно, поэтому бит всегда согласован с графиком сигнала.
/// </summary>
public sealed class Events(EventSchedule schedule)
{
    /// <summary>Выброс параметра для аварии шаблона: какие сигналы и как уходят за порог.</summary>
    static readonly Dictionary<(string Template, string Alarm), (string[] Signals, Func<double, double> Apply)> Excursions = new()
    {
        [("DriveMain", "CurrentHigh")] = (["Current", "Torque"], v => v * 1.35),
        [("DriveMain", "WindingTempHigh")] = (["TempWinding"], v => v + 70),
        [("DriveMain", "BearingTempHigh")] = (["TempBearingDE"], v => v + 35),
        [("DriveMain", "VibrationHigh")] = (["Vibration"], v => v * 5),
        [("DriveBasic", "CurrentHigh")] = (["Current"], v => v * 1.3 + 20),
        [("Burner", "GasPressureLow")] = (["GasPressure"], v => v * 0.7),
        [("FurnaceZone", "TempDeviation")] = (["TempAct"], v => v + 40),
        [("FurnaceZone", "TempHigh")] = (["TempAct"], v => v + 70),
        [("FurnaceZone", "RatioOff")] = (["AirFlow"], v => v * 0.85),
        [("LiningThermocouple", "TempHigh")] = (["Temp"], v => v * 1.4),
        [("SkidPipe", "FlowLow")] = (["WaterFlow"], v => v * 0.6),
        [("SkidPipe", "WaterTempHigh")] = (["WaterTempOut"], v => v + 25),
        [("FurnaceCommon", "PressureHigh")] = (["Pressure"], v => v + 30),
        [("FurnaceCommon", "PressureLow")] = (["Pressure"], v => v - 25),
        [("FurnaceCommon", "O2Low")] = (["O2"], v => v * 0.3),
        [("FurnaceCommon", "CoHigh")] = (["CO"], v => v * 12),
        [("FurnaceCommon", "FlueGasTempHigh")] = (["FlueGasTemp"], v => v + 150),
        [("Gearbox", "OilTempHigh")] = (["OilTemp"], v => v + 30),
        [("Gearbox", "VibrationHigh")] = (["Vibration"], v => v * 4),
        [("RollBearing", "TempHigh")] = (["TempIn", "TempOut"], v => v + 35),
        [("RollStand", "ForceHigh")] = (["RollForce"], v => v * 1.3),
        [("RollStand", "GapDeviation")] = (["GapAct"], v => v + 0.5),
        [("StandCooling", "FlowLow")] = (["Flow"], v => v * 0.6),
        [("HydroStation", "PressureLow")] = (["Pressure", "AccumPressure"], v => v * 0.75),
        [("HydroStation", "OilTempHigh")] = (["OilTemp"], v => v + 20),
        [("HydroStation", "OilLevelLow")] = (["OilLevel"], v => v * 0.2),
        [("HydroPump", "PressureLow")] = (["OutPressure"], v => v * 0.7),
        [("LubeStation", "PressureLow")] = (["Pressure"], v => v * 0.7),
        [("LubeStation", "FlowLow")] = (["Flow"], v => v * 0.6),
        [("Pump", "PressureLow")] = (["OutPressure"], v => v * 0.7),
        [("PumpStation", "ReturnTempHigh")] = (["ReturnTemp"], v => v + 10),
        [("PumpStation", "TankLevelLow")] = (["TankLevel"], v => v * 0.25),
        [("CoolingCircuit", "FlowLow")] = (["Flow"], v => v * 0.6),
        [("CoolingCircuit", "TempHigh")] = (["OutTemp"], v => v + 25),
        [("PowerMeter", "Overload")] = (["I", "P", "Q"], v => v * 1.5),
        [("Transformer", "OilTempHigh")] = (["OilTemp"], v => v + 35),
        [("PlcCpu", "CycleTimeHigh")] = (["CycleTime"], v => v * 2.5),
        [("IoStation", "CabinetTempHigh")] = (["Temp"], v => v + 18),
        [("DriveCabinet", "TempHigh")] = (["Temp"], v => v + 16),
        [("Compressor", "TempHigh")] = (["Temp"], v => v + 20),
        [("AirHeader", "PressureLow")] = (["Pressure"], v => v * 0.8),
    };

    /// <summary>Цели случайных событий из модели участка.</summary>
    public static EventTargets Targets(PlantModel model)
    {
        string[] Of(string template) => [.. model.Instances.Where(i => i.Template.Name == template).Select(i => i.Address)];

        return new EventTargets(
            MainDrives: Equipment.MainDrives,
            BasicDrives: Equipment.BasicDrives,
            Mechanisms: Of("Mechanism"),
            Units: Equipment.Units,
            Burners: Equipment.Burners,
            Excursions: [.. model.Instances.SelectMany(i => i.Template.Alarms
                .Where(a => Excursions.ContainsKey((i.Template.Name, a.Name)))
                .Select(a => (i.Address, a.Name)))],
            FilterStations: [.. Equipment.HydroStations, .. Equipment.LubeStations],
            Thermocouples: Of("Thermocouple"),
            Pumps: [.. model.Instances.Where(i => i.Template.Name is "Pump" or "HydroPump" && !IsStandby(i.Address)).Select(i => i.Address)],
            IoStations: Of("IoStation"),
            IoModules: Of("IoModule"),
            GasDetectors: Of("GasDetector"),
            Breakers: Of("Breaker"));
    }

    /// <summary>Резервный насос — последний в группе: насос 4 водооборота, насос 3 гидростанции.</summary>
    static bool IsStandby(string pump) => pump.EndsWith(pump.StartsWith("WaterStation") ? "Pump4" : "Pump3");

    public Gen Wrap(Tag tag, Gen gen)
    {
        if (tag.Group == TagGroup.Alarms)
            return Alarm(tag);

        var replaced = Replace(tag);
        if (replaced is not null)
            return replaced;

        var effects = Effects(tag).ToArray();
        return effects.Length == 0 ? gen : new EventGen(gen, effects);
    }

    Gen Alarm(Tag tag)
    {
        var address = tag.Source.Address;
        Func<double, bool> active = (tag.Source.Template.Name, tag.Signal) switch
        {
            ("Burner", "FlameLoss") => t => On(EventType.FlameLoss, address, t),
            ("Mechanism", "Timeout") => t => On(EventType.MechanismTimeout, address, t),
            _ => t => schedule.Active(EventType.Excursion, address, t, tag.Signal) is not null,
        };
        return new LineGen((t, _) => active(t) ? 1 : 0);
    }

    /// <summary>Сигналы, которые события задают целиком: сменные простои, программа стана.</summary>
    Gen? Replace(Tag tag) => (tag.Source.Template.Name, tag.Signal) switch
    {
        ("UnitState", "DowntimeShift") or ("ShiftInfo", "Downtime") => new TimeGen((t, now) =>
        {
            var local = now.ToLocalTime();
            var sinceShift = local.TimeOfDay.TotalHours % 8 * 3600;
            return Math.Round(schedule.StoppedBetween(t - sinceShift, t) / 60, 1);
        }),
        ("UnitState", "State") => new LineGen((t, _) => Line.Stopped(t) ? 2 : 1),
        ("MillProgram", "ProgramNo") => new TimeGen((_, now) => 101 + SortChanges(now) % 3),
        ("ShiftInfo", "OrderNo") => new TimeGen((_, now) => 5001 + SortChanges(now) % 1000),
        _ => null,
    };

    /// <summary>Число смен сортамента: в 00:00 и 16:00 каждые сутки.</summary>
    static long SortChanges(DateTime now)
    {
        var local = now.ToLocalTime();
        return (long)(local.Date - new DateTime(2024, 1, 1)).TotalDays * 2 + (local.Hour >= 16 ? 1 : 0);
    }

    IEnumerable<Effect> Effects(Tag tag)
    {
        var template = tag.Source.Template.Name;
        var address = tag.Source.Address;
        var signal = tag.Signal;

        // Выброс параметра.
        foreach (var alarm in tag.Source.Template.Alarms)
        {
            if (Excursions.TryGetValue((template, alarm.Name), out var excursion) && excursion.Signals.Contains(signal))
            {
                var name = alarm.Name;
                yield return new Effect(t => schedule.Active(EventType.Excursion, address, t, name) is not null, excursion.Apply);
            }
        }

        // Отказы оборудования.
        var fault = (template, signal) switch
        {
            ("DriveMain" or "DriveBasic", "Fault") => Set(EventType.DriveFault, address, 1),
            ("DriveMain", "FaultCode") => Set(EventType.DriveFault, address, 100 + address.Sum(c => c) % 900),
            ("DriveMain" or "DriveBasic", "Running" or "SpeedAct" or "Current" or "Torque" or "Power") => Set(EventType.DriveFault, address, 0),
            ("Mechanism", "Cmd") => Set(EventType.MechanismTimeout, address, 1),
            ("Mechanism", "PosWork" or "PosHome") => Set(EventType.MechanismTimeout, address, 0),
            ("SafetyZone", "EStop") => Set(EventType.EmergencyStop, Unit(address), 1),
            ("SafetyZone", "Released") => Set(EventType.EmergencyStop, Unit(address), 0),
            ("Burner", "Flame") => Set(EventType.FlameLoss, address, 0),
            ("Thermocouple", "Broken") => Set(EventType.ThermocoupleBroken, address, 1),
            ("Thermocouple", "Temp") => Set(EventType.ThermocoupleBroken, address, 1370),
            ("HydroStation", "FilterClogged") when tag.Index == 1 => Set(EventType.FilterClogged, address, 1),
            ("LubeStation", "FilterClogged") => Set(EventType.FilterClogged, address, 1),
            ("Pump" or "HydroPump", "Fault") => Set(EventType.PumpFault, address, 1),
            ("Pump" or "HydroPump", "Running" or "OutPressure") when !IsStandby(address) => Set(EventType.PumpFault, address, 0),
            ("IoStation", "Online") => Set(EventType.IoStationOffline, address, 0),
            ("IoStation", "Fault") => Set(EventType.IoStationOffline, address, 1),
            ("IoModule", "Fault") => Set(EventType.IoModuleFault, address, 1),
            ("GasDetector", "Concentration") => Set(EventType.GasLeak, address, 25),
            ("GasDetector", "Alarm") => Set(EventType.GasLeak, address, 1),
            ("Breaker", "Closed") => Set(EventType.BreakerTrip, address, 0),
            ("Breaker", "Tripped") => Set(EventType.BreakerTrip, address, 1),
            ("NdtCommon", "Mode") => Set(EventType.NdtCalibration, "NDT", 2),
            ("NdtCommon", "CalibOk") => Set(EventType.NdtCalibration, "NDT", 0),
            _ => null,
        };
        if (fault is not null)
            yield return fault;

        // Резервный насос включается, когда в группе отказал основной.
        if (template is "Pump" or "HydroPump" && IsStandby(address) && signal is "Running" or "OutPressure")
        {
            var station = address[..address.LastIndexOf('.')];
            var count = address.StartsWith("WaterStation") ? 4 : 3;
            var siblings = Enumerable.Range(1, count - 1).Select(i => $"{station}.Pump{i}").ToArray();
            var pressure = address.StartsWith("WaterStation") ? 6.5 : Nominals.HydroPressure(address);
            var value = signal == "Running" ? 1 : pressure;
            yield return new Effect(t => siblings.Any(p => On(EventType.PumpFault, p, t)), _ => value);
        }

        // Простой линии: производительность падает, после 10 минут печи переходят на выдержку.
        var stop = (template, signal) switch
        {
            ("FurnaceZone", "GasFlow" or "AirFlow" or "GasValvePos" or "AirValvePos") or ("Burner", "GasFlow" or "AirFlow")
                or ("FurnaceCommon", "GasTotalFlow") => new Effect(Holding, v => v * 0.7),
            ("FurnaceCommon", "Mode") => new Effect(Holding, _ => 2),
            ("FurnaceCommon", "Throughput") or ("LineTracking", "PiecesPerHour") => new Effect(Line.Stopped, _ => 0),
            _ => null,
        };
        if (stop is not null)
            yield return stop;
    }

    bool Holding(double t) => schedule.StopStart(t) is { } start && t - start > 600;

    bool On(EventType type, string target, double t) => schedule.Active(type, target, t) is not null;

    Effect Set(EventType type, string target, double value) => new(t => On(type, target, t), _ => value);

    static string Unit(string address) => address[..address.IndexOf('.')];
}
