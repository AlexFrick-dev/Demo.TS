using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ts.Data;
using Ts.Domain;

namespace Ts.Bus;

/// <summary>
/// Событие DCA об измерении: метод расчёта технологического параметра для подразделения и операции.
/// </summary>
public class MeasurementMsg
{
    public const string EventName = "TS_Measurement";

    public ChangeType ChangeType { get; set; }

    /// <summary>
    /// Ключ измерения в DCA — он же ключ записи в TS.
    /// </summary>
    public Guid UId { get; set; }

    public string? UnitCode { get; set; }

    public string? UnitName { get; set; }

    public string? OperationCode { get; set; }

    public string? OperationName { get; set; }

    public string? ParameterCode { get; set; }

    public string? ParameterName { get; set; }

    public string? UnitMeasure { get; set; }

    public CalculationMethod CalculationMethod { get; set; }

    public override string ToString() => $"{ChangeType} {UId} {UnitCode}/{OperationCode}/{ParameterCode} {CalculationMethod}";
}

/// <summary>
/// Приём измерения DCA: создание, правка или удаление записи по ключу измерения.
/// </summary>
/// <remarks>Повтор того же сообщения даёт то же состояние: запись ищется по ключу, а не добавляется вслепую.</remarks>
public sealed class MeasurementEventHandler(TsDbContext db, ILogger<MeasurementEventHandler> logger)
{
    public async Task HandleAsync(MeasurementMsg message, CancellationToken cancellationToken)
    {
        Measurement? entity = await db.Measurements.FirstOrDefaultAsync(x => x.Id == message.UId, cancellationToken);
        if (message.ChangeType == ChangeType.Delete)
        {
            if (entity != null)
                db.Measurements.Remove(entity);
        }
        else
        {
            if (entity == null)
            {
                entity = new Measurement { Id = message.UId };
                db.Measurements.Add(entity);
            }

            entity.UnitCode = message.UnitCode ?? "";
            entity.UnitName = message.UnitName;
            entity.OperationCode = message.OperationCode ?? "";
            entity.OperationName = message.OperationName;
            entity.ParameterCode = message.ParameterCode ?? "";
            entity.ParameterName = message.ParameterName;
            entity.UnitMeasure = message.UnitMeasure;
            entity.CalculationMethod = message.CalculationMethod;
            // Измерению без метода расчёта сигнал не нужен
            if (message.CalculationMethod == CalculationMethod.None)
                entity.SignalId = null;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Измерение DCA принято: {Message}", message);
    }
}
