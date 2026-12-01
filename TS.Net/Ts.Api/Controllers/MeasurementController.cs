using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ts.Api.Infrastructure;
using Ts.Data;
using Ts.Domain;

namespace Ts.Api.Controllers;

public class MeasurementDto
{
    public Guid UId { get; set; }

    public string? UnitCode { get; set; }

    public string? UnitName { get; set; }

    public string? OperationCode { get; set; }

    public string? OperationName { get; set; }

    public string? ParameterCode { get; set; }

    public string? ParameterName { get; set; }

    public string? UnitMeasure { get; set; }

    public CalculationMethod CalculationMethod { get; set; }

    /// <summary>
    /// Мнемокод связанного сигнала; пусто — связи нет.
    /// </summary>
    public string? SignalMnemoCode { get; set; }

    public long? SignalCode { get; set; }

    public string? SignalName { get; set; }
}

/// <summary>
/// Измерения DCA: создаёт и удаляет шина, в UI только связь с сигналом.
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
public class MeasurementController(TsDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<MeasurementDto>> GetList(CancellationToken cancellationToken)
        => db.Measurements.AsNoTracking()
            .OrderBy(x => x.UnitCode).ThenBy(x => x.OperationCode).ThenBy(x => x.ParameterCode)
            .Select(x => new MeasurementDto
            {
                UId = x.Id,
                UnitCode = x.UnitCode,
                UnitName = x.UnitName,
                OperationCode = x.OperationCode,
                OperationName = x.OperationName,
                ParameterCode = x.ParameterCode,
                ParameterName = x.ParameterName,
                UnitMeasure = x.UnitMeasure,
                CalculationMethod = x.CalculationMethod,
                SignalMnemoCode = x.Signal == null ? null : x.Signal.MnemoCode,
                SignalCode = x.Signal == null ? null : x.Signal.Code,
                SignalName = x.Signal == null ? null : x.Signal.Name,
            })
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Связывает измерение с сигналом по мнемокоду; пустой мнемокод — снять связь.
    /// </summary>
    [HttpPost]
    public async Task<SavingResult> Save(MeasurementDto dto, CancellationToken cancellationToken)
    {
        Measurement? entity = await db.Measurements.FindAsync([dto.UId], cancellationToken);
        if (entity == null)
            return SavingResult.Fail("Измерение не найдено — его могли удалить в DCA");

        string? mnemoCode = dto.SignalMnemoCode?.Trim();
        Signal? signal = null;
        if (!string.IsNullOrEmpty(mnemoCode))
        {
            var result = SavingResult.Valid();
            if (entity.CalculationMethod == CalculationMethod.None)
                result.AddError(nameof(dto.SignalMnemoCode), "Метод расчёта не задан — сигнал не нужен");
            else if ((signal = await db.Signals.FirstOrDefaultAsync(x => x.MnemoCode == mnemoCode, cancellationToken)) == null)
                result.AddError(nameof(dto.SignalMnemoCode), $"Сигнал {mnemoCode} не найден");
            if (!result.IsSuccess)
                return result;
        }

        entity.SignalId = signal?.Id;
        await db.SaveChangesAsync(cancellationToken);
        return SavingResult.Saved(entity.Id);
    }
}
