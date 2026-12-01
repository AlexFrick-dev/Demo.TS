using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ts.Api.Infrastructure;
using Ts.Api.SignalTemplates;
using Ts.Data;
using Ts.Domain;

namespace Ts.Api.Controllers;

public class SignalTemplateDto
{
    public Guid UId { get; set; }

    public string? Name { get; set; }

    /// <summary>
    /// Путь от Objects: уровни через /, со звёздочками и захватами.
    /// </summary>
    public string? Path { get; set; }

    public string? MnemoMask { get; set; }

    public string? NameMask { get; set; }

    /// <summary>
    /// Типы значений через запятую; пусто — любые.
    /// </summary>
    public string? DataTypes { get; set; }

    /// <summary>
    /// Исключаемые имена через точку с запятой, со звёздочками.
    /// </summary>
    public string? Exclude { get; set; }

    public int Period { get; set; }

    public bool PeriodFromNode { get; set; }

    /// <summary>
    /// Серверы, к которым шаблон применён.
    /// </summary>
    public List<Guid> ServerUIds { get; set; } = [];

    /// <summary>
    /// Сколько сигналов создано шаблоном.
    /// </summary>
    public int SignalCount { get; set; }
}

public class SignalTemplateOrderDto
{
    public Guid ServerUId { get; set; }

    /// <summary>
    /// Шаблоны сервера в новом порядке; не названные — в конец, в прежнем порядке.
    /// </summary>
    public List<Guid> TemplateUIds { get; set; } = [];
}

public class SignalTemplateAdoptDto
{
    public Guid TemplateUId { get; set; }

    /// <summary>
    /// Ручные сигналы, которые переходят к шаблону.
    /// </summary>
    public List<Guid> SignalUIds { get; set; } = [];
}

/// <summary>
/// Шаблоны сигналов и их порядок на серверах.
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
public class SignalTemplateController(TsDbContext db, SignalTemplateScan scan) : ControllerBase
{
    /// <summary>
    /// План шаблона из формы на сервере — ничего не пишет.
    /// </summary>
    [HttpPost]
    public Task<TemplateScanDto> Preview(SignalTemplatePreviewDto dto, CancellationToken cancellationToken)
        => dto.Template == null
            ? Task.FromResult(new TemplateScanDto { Message = "Нет данных шаблона" })
            : scan.PreviewAsync(dto.ServerUId, dto.Template, cancellationToken);

    /// <summary>
    /// Обход всех шаблонов сервера; <paramref name="apply"/> — записать изменения.
    /// </summary>
    [HttpPost]
    public Task<TemplateScanDto> Scan(Guid serverUId, bool apply, CancellationToken cancellationToken)
        => scan.RunAsync(serverUId, apply, cancellationToken);

    [HttpGet]
    public async Task<List<SignalTemplateDto>> GetList(CancellationToken cancellationToken)
    {
        List<SignalTemplateDto> list = await db.SignalTemplates.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new SignalTemplateDto
            {
                UId = x.Id,
                Name = x.Name,
                Path = x.Path,
                MnemoMask = x.MnemoMask,
                NameMask = x.NameMask,
                DataTypes = x.DataTypes,
                Exclude = x.Exclude,
                Period = x.Settings.Period,
                PeriodFromNode = x.Settings.PeriodFromNode,
            })
            .ToListAsync(cancellationToken);

        ILookup<Guid, Guid> servers = (await db.OpcServerTemplates.AsNoTracking()
                .Select(x => new { x.TemplateId, x.OpcServerId })
                .ToListAsync(cancellationToken))
            .ToLookup(x => x.TemplateId, x => x.OpcServerId);
        Dictionary<Guid, int> counts = await db.Signals.AsNoTracking()
            .Where(x => x.TemplateId != null)
            .GroupBy(x => x.TemplateId!.Value)
            .ToDictionaryAsync(x => x.Key, x => x.Count(), cancellationToken);

        foreach (SignalTemplateDto dto in list)
        {
            dto.ServerUIds = servers[dto.UId].ToList();
            dto.SignalCount = counts.GetValueOrDefault(dto.UId);
        }

        return list;
    }

    /// <summary>
    /// Шаблоны сервера в порядке применения.
    /// </summary>
    [HttpGet]
    public Task<List<Guid>> GetOrder(Guid serverUId, CancellationToken cancellationToken)
        => db.OpcServerTemplates.AsNoTracking()
            .Where(x => x.OpcServerId == serverUId)
            .OrderBy(x => x.Position)
            .Select(x => x.TemplateId)
            .ToListAsync(cancellationToken);

    [HttpPost]
    public async Task<SavingResult> Save(SignalTemplateDto dto, CancellationToken cancellationToken)
    {
        SavingResult result = await ValidateAsync(dto, cancellationToken);
        if (!result.IsSuccess)
            return result;

        SignalTemplate? template;
        List<OpcServerTemplate> oldLinks = [];
        if (dto.UId == Guid.Empty)
        {
            template = new SignalTemplate { Id = Guid.NewGuid() };
            db.SignalTemplates.Add(template);
        }
        else
        {
            template = await db.SignalTemplates.FindAsync([dto.UId], cancellationToken);
            if (template == null)
                return SavingResult.Fail("Шаблон не найден — его могли удалить");
            oldLinks = await db.OpcServerTemplates.Where(x => x.TemplateId == template.Id).ToListAsync(cancellationToken);
        }

        template.Name = dto.Name!.Trim();
        template.Path = dto.Path!.Trim();
        template.MnemoMask = Blank(dto.MnemoMask);
        template.NameMask = Blank(dto.NameMask);
        template.DataTypes = Blank(dto.DataTypes);
        template.Exclude = Blank(dto.Exclude);
        template.Settings.Period = dto.Period;
        template.Settings.PeriodFromNode = dto.PeriodFromNode;

        var wanted = dto.ServerUIds.ToHashSet();
        db.OpcServerTemplates.RemoveRange(oldLinks.Where(x => !wanted.Contains(x.OpcServerId)));
        var present = oldLinks.Select(x => x.OpcServerId).ToHashSet();
        foreach (Guid serverUId in dto.ServerUIds.Where(x => !present.Contains(x)))
        {
            int position = await db.OpcServerTemplates.Where(x => x.OpcServerId == serverUId).MaxAsync(x => (int?)x.Position, cancellationToken) ?? -1;
            db.OpcServerTemplates.Add(new OpcServerTemplate
            {
                Id = Guid.NewGuid(),
                OpcServerId = serverUId,
                TemplateId = template.Id,
                Position = position + 1,
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // Серверы шаблона — новые и снятые: на снятых его сигналы отвяжутся
        scan.RunInBackground(dto.ServerUIds.Union(oldLinks.Select(x => x.OpcServerId)).ToList());
        return SavingResult.Saved(template.Id);
    }

    [HttpGet]
    public async Task<SavingResult> Remove(Guid uid, CancellationToken cancellationToken)
    {
        // Привязки к серверам база удаляет каскадом, сигналы шаблона становятся ручными
        await db.SignalTemplates.Where(x => x.Id == uid).ExecuteDeleteAsync(cancellationToken);
        return SavingResult.Saved(uid);
    }

    [HttpPost]
    public async Task<SavingResult> Reorder(SignalTemplateOrderDto dto, CancellationToken cancellationToken)
    {
        List<OpcServerTemplate> links = await db.OpcServerTemplates
            .Where(x => x.OpcServerId == dto.ServerUId)
            .ToListAsync(cancellationToken);
        Dictionary<Guid, int> order = (dto.TemplateUIds ?? []).Distinct().Select((x, i) => (x, i)).ToDictionary(x => x.x, x => x.i);

        int position = 0;
        foreach (OpcServerTemplate link in links
            .OrderBy(x => order.TryGetValue(x.TemplateId, out int i) ? i : int.MaxValue)
            .ThenBy(x => x.Position))
        {
            link.Position = position++;
        }

        await db.SaveChangesAsync(cancellationToken);
        return SavingResult.Saved(dto.ServerUId);
    }

    /// <summary>
    /// Ручные сигналы переходят к шаблону.
    /// </summary>
    [HttpPost]
    public async Task<SavingResult> Adopt(SignalTemplateAdoptDto dto, CancellationToken cancellationToken)
    {
        List<Guid> uids = dto.SignalUIds ?? [];
        if (!await db.SignalTemplates.AnyAsync(x => x.Id == dto.TemplateUId, cancellationToken))
            return SavingResult.Fail("Шаблон не найден — его могли удалить");

        List<Guid> servers = await db.Signals
            .Where(x => uids.Contains(x.Id) && x.TemplateId == null)
            .Select(x => x.OpcServerId)
            .Distinct()
            .ToListAsync(cancellationToken);
        await db.Signals
            .Where(x => uids.Contains(x.Id) && x.TemplateId == null)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.TemplateId, dto.TemplateUId), cancellationToken);

        scan.RunInBackground(servers);
        return SavingResult.Saved(dto.TemplateUId);
    }

    private async Task<SavingResult> ValidateAsync(SignalTemplateDto dto, CancellationToken cancellationToken)
    {
        var result = SavingResult.Valid();
        dto.ServerUIds = (dto.ServerUIds ?? []).Distinct().ToList();
        string? name = dto.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            result.AddError(nameof(dto.Name), "Название обязательно");

        TemplatePattern.Parse(dto.Path, dto.MnemoMask, dto.NameMask, dto.DataTypes, dto.Exclude, out Dictionary<string, string> errors);
        foreach (var (field, error) in errors)
            result.AddError(field, error);

        if (!SignalPeriods.All.Contains(dto.Period))
            result.AddError(nameof(dto.Period), $"Период — одно из значений: {string.Join(", ", SignalPeriods.All)} мс");

        if (!string.IsNullOrEmpty(name) && await db.SignalTemplates.AnyAsync(x => x.Name == name && x.Id != dto.UId, cancellationToken))
            result.AddError(nameof(dto.Name), $"Шаблон «{name}» уже есть");

        List<Guid> servers = dto.ServerUIds;
        if (servers.Count > 0 && await db.OpcServers.CountAsync(x => servers.Contains(x.Id), cancellationToken) != servers.Count)
            result.AddError(nameof(dto.ServerUIds), "Не все серверы найдены — их могли удалить");

        return result;
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
