namespace Ts.Domain;

/// <summary>
/// Измерение DCA: подразделение, операция, параметр. Приходит по шине; <see cref="Id"/> — UId сообщения.
/// </summary>
public class Measurement
{
    public Guid Id { get; set; }

    public string UnitCode { get; set; } = "";

    public string? UnitName { get; set; }

    public string OperationCode { get; set; } = "";

    public string? OperationName { get; set; }

    public string ParameterCode { get; set; } = "";

    public string? ParameterName { get; set; }

    public string? UnitMeasure { get; set; }

    public CalculationMethod CalculationMethod { get; set; }

    public Guid? SignalId { get; set; }

    public Signal? Signal { get; set; }
}
