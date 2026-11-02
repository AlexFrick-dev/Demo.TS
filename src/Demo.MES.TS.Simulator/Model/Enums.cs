namespace Demo.MES.TS.Simulator.Model;

/// <summary>Тип значения сигнала.</summary>
public enum SignalType
{
    /// <summary>Аналоговый — Double.</summary>
    Analog,

    /// <summary>Дискретный — Boolean.</summary>
    Discrete,

    /// <summary>Целочисленный код — Int32.</summary>
    Integer,
}

/// <summary>Период обновления сигнала, мс.</summary>
public enum Period
{
    Ms100 = 100,
    Ms500 = 500,
    Ms1000 = 1000,
    Ms10000 = 10000,
}

/// <summary>Группа в адресном пространстве OPC UA — тип оборудования.</summary>
public enum TagGroup
{
    Drives,
    Furnaces,
    Stands,
    Cooling,
    Hydraulics,
    Mechanisms,
    Finishing,
    Measurement,
    Tracking,
    Energy,
    Utilities,
    Alarms,
    Diagnostics,
    Counters,
}

/// <summary>Вид аварийного бита.</summary>
public enum AlarmKind
{
    /// <summary>Авария: останов или блокировка, опрос 500 мс.</summary>
    Alarm,

    /// <summary>Предупреждение: отклонение без останова, опрос 10 000 мс.</summary>
    Warning,
}
