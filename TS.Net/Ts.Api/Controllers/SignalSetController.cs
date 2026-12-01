using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ts.Api.Infrastructure;
using Ts.Api.Services;
using Ts.Data;
using Ts.Domain;

namespace Ts.Api.Controllers;

public class SignalSetDto
{
    public Guid UId { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    /// <summary>
    /// uid дашборда набора в Grafana.
    /// </summary>
    public string? DashboardUid { get; set; }

    /// <summary>
    /// Коды сигналов набора, в том числе не разложенные по панелям.
    /// </summary>
    public List<long> SignalCodes { get; set; } = [];

    public List<SignalSetPanelDto> Panels { get; set; } = [];
}

public class SignalSetPanelDto
{
    /// <summary>
    /// Панель в базе — для запросов дашборда; UI её не видит: панели пересоздаются при сохранении.
    /// </summary>
    [JsonIgnore]
    public Guid UId { get; set; }

    public string? Title { get; set; }

    public SignalSetPanelKind Kind { get; set; }

    /// <summary>
    /// Ширина в колонках сетки Grafana.
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Высота в рядах сетки Grafana.
    /// </summary>
    public int Height { get; set; }

    public int? X { get; set; }

    public int? Y { get; set; }

    /// <summary>
    /// Коды сигналов панели по порядку.
    /// </summary>
    public List<long> SignalCodes { get; set; } = [];
}

/// <summary>
/// Наборы сигналов: по набору модуль строит дашборд Grafana.
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
[RefreshStand(StandOutput.Dashboards)]
public class SignalSetController(TsDbContext db) : ControllerBase
{
    public const int MaxHeight = 40;

    public static string DashboardUid(Guid uid) => "set-" + uid.ToString("N");

    [HttpGet]
    public Task<List<SignalSetDto>> GetList(CancellationToken cancellationToken) => LoadAsync(db, cancellationToken);

    /// <summary>
    /// Все наборы с панелями и сигналами.
    /// </summary>
    public static async Task<List<SignalSetDto>> LoadAsync(TsDbContext db, CancellationToken cancellationToken)
    {
        List<SignalSetDto> sets = await db.SignalSets.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new SignalSetDto { UId = x.Id, Name = x.Name, Description = x.Description })
            .ToListAsync(cancellationToken);
        var panels = await db.SignalSetPanels.AsNoTracking()
            .Select(x => new { x.Id, x.SignalSetId, x.Position, x.Title, x.Kind, x.Width, x.Height, x.X, x.Y })
            .ToListAsync(cancellationToken);
        var items = await db.SignalSetItems.AsNoTracking()
            .Select(x => new { x.SignalSetId, x.PanelId, x.Position, Code = x.Signal.Code!.Value })
            .ToListAsync(cancellationToken);

        ILookup<Guid, long> panelCodes = items
            .Where(x => x.PanelId != null)
            .OrderBy(x => x.Position)
            .ToLookup(x => x.PanelId!.Value, x => x.Code);
        ILookup<Guid, long> setCodes = items.ToLookup(x => x.SignalSetId, x => x.Code);
        ILookup<Guid, SignalSetPanelDto> setPanels = panels
            .OrderBy(x => x.Position)
            .ToLookup(x => x.SignalSetId, x => new SignalSetPanelDto
            {
                UId = x.Id,
                Title = x.Title,
                Kind = x.Kind,
                Width = x.Width,
                // Старый размер «Очень низкая» хранился как два ряда.
                Height = x.Height == 2 ? 3 : x.Height,
                X = x.X,
                Y = x.Y,
                SignalCodes = panelCodes[x.Id].ToList(),
            });

        foreach (SignalSetDto set in sets)
        {
            set.DashboardUid = DashboardUid(set.UId);
            set.Panels = setPanels[set.UId].ToList();
            int x = 0, y = 0, rowHeight = 0;
            foreach (SignalSetPanelDto panel in set.Panels)
            {
                if (panel.X.HasValue && panel.Y.HasValue)
                    continue;
                if (x + panel.Width > SignalSetPanel.GridWidth)
                {
                    x = 0;
                    y += rowHeight;
                    rowHeight = 0;
                }
                panel.X = x;
                panel.Y = y;
                x += panel.Width;
                rowHeight = Math.Max(rowHeight, panel.Height);
            }
            set.SignalCodes = setCodes[set.UId].ToList();
        }

        return sets;
    }

    /// <summary>
    /// Сохраняет набор целиком: панели создаются заново, сигналы набора правятся на месте.
    /// </summary>
    [HttpPost]
    public async Task<SavingResult> Save(SignalSetDto dto, CancellationToken cancellationToken)
    {
        (SavingResult result, Dictionary<long, Signal> signals) = await ValidateAsync(dto, cancellationToken);
        if (!result.IsSuccess)
            return result;

        SignalSet? set;
        List<SignalSetPanel> oldPanels = [];
        Dictionary<long, SignalSetItem> oldItems = [];
        if (dto.UId == Guid.Empty)
        {
            set = new SignalSet { Id = Guid.NewGuid() };
            db.SignalSets.Add(set);
        }
        else
        {
            set = await db.SignalSets.FindAsync([dto.UId], cancellationToken);
            if (set == null)
                return SavingResult.Fail("Набор не найден — его могли удалить");
            oldPanels = await db.SignalSetPanels.Where(x => x.SignalSetId == set.Id).ToListAsync(cancellationToken);
            oldItems = await db.SignalSetItems.Include(x => x.Signal).Where(x => x.SignalSetId == set.Id)
                .ToDictionaryAsync(x => x.Signal.Code!.Value, cancellationToken);
        }

        set.Name = dto.Name!.Trim();
        set.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        var placement = new Dictionary<long, (SignalSetPanel Panel, int Position)>();
        for (int i = 0; i < dto.Panels.Count; i++)
        {
            SignalSetPanelDto source = dto.Panels[i];
            var panel = new SignalSetPanel
            {
                Id = Guid.NewGuid(),
                SignalSetId = set.Id,
                Position = i,
                Title = string.IsNullOrWhiteSpace(source.Title) ? null : source.Title.Trim(),
                Kind = source.Kind,
                Width = source.Width,
                Height = source.Height,
                X = source.X,
                Y = source.Y,
            };
            db.SignalSetPanels.Add(panel);
            for (int j = 0; j < source.SignalCodes.Count; j++)
                placement[source.SignalCodes[j]] = (panel, j);
        }

        foreach (long code in dto.SignalCodes)
        {
            if (!oldItems.TryGetValue(code, out SignalSetItem? item))
            {
                item = new SignalSetItem { Id = Guid.NewGuid(), SignalSetId = set.Id, SignalId = signals[code].Id };
                db.SignalSetItems.Add(item);
            }

            bool placed = placement.TryGetValue(code, out var place);
            item.Panel = placed ? place.Panel : null;
            item.Position = placed ? place.Position : 0;
        }

        var keep = dto.SignalCodes.ToHashSet();
        db.SignalSetItems.RemoveRange(oldItems.Where(x => !keep.Contains(x.Key)).Select(x => x.Value));
        // Сигналы со старых панелей уже перецеплены — каскад удаления панели их не заденет
        db.SignalSetPanels.RemoveRange(oldPanels);

        await db.SaveChangesAsync(cancellationToken);
        return SavingResult.Saved(set.Id);
    }

    [HttpGet]
    public async Task<SavingResult> Remove(Guid uid, CancellationToken cancellationToken)
    {
        // Панели и сигналы набора база удаляет каскадом
        await db.SignalSets.Where(x => x.Id == uid).ExecuteDeleteAsync(cancellationToken);
        return SavingResult.Saved(uid);
    }

    private async Task<(SavingResult, Dictionary<long, Signal>)> ValidateAsync(SignalSetDto dto, CancellationToken cancellationToken)
    {
        var result = SavingResult.Valid();
        dto.Panels ??= [];
        string? name = dto.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            result.AddError(nameof(dto.Name), "Название обязательно");

        for (int i = 0; i < dto.Panels.Count; i++)
        {
            SignalSetPanelDto panel = dto.Panels[i] ??= new SignalSetPanelDto();
            panel.SignalCodes = (panel.SignalCodes ?? []).Distinct().ToList();
            string where = $"Панель {i + 1}";
            if (!Enum.IsDefined(panel.Kind))
                result.AddError(nameof(dto.Panels), $"{where}: вид не задан");
            if (panel.Width < 1 || panel.Width > SignalSetPanel.GridWidth)
                result.AddError(nameof(dto.Panels), $"{where}: ширина — от 1 до {SignalSetPanel.GridWidth} колонок");
            if (panel.Height < 2 || panel.Height > MaxHeight)
                result.AddError(nameof(dto.Panels), $"{where}: высота — от 2 до {MaxHeight} рядов");
            if (panel.X.HasValue != panel.Y.HasValue)
                result.AddError(nameof(dto.Panels), $"{where}: координаты заданы не полностью");
            if (panel.X is < 0 || panel.Y is < 0 || panel.X + panel.Width > SignalSetPanel.GridWidth)
                result.AddError(nameof(dto.Panels), $"{where}: положение выходит за границы сетки");
        }

        for (int i = 0; i < dto.Panels.Count; i++)
        for (int j = i + 1; j < dto.Panels.Count; j++)
        {
            var a = dto.Panels[i];
            var b = dto.Panels[j];
            if (a.X.HasValue && b.X.HasValue &&
                a.X < b.X + b.Width && b.X < a.X + a.Width &&
                a.Y < b.Y + b.Height && b.Y < a.Y + a.Height)
                result.AddError(nameof(dto.Panels), $"Панели {i + 1} и {j + 1} пересекаются");
        }

        dto.SignalCodes = (dto.SignalCodes ?? []).Distinct().ToList();
        var pool = dto.SignalCodes.ToHashSet();
        var placed = new HashSet<long>();
        foreach (long code in dto.Panels.SelectMany(x => x.SignalCodes))
        {
            if (!pool.Contains(code))
                result.AddError(nameof(dto.Panels), $"Сигнал {code} на панели, но не в наборе");
            else if (!placed.Add(code))
                result.AddError(nameof(dto.Panels), $"Сигнал {code} лежит на нескольких панелях");
        }

        if (!string.IsNullOrEmpty(name) && await db.SignalSets.AnyAsync(x => x.Name == name && x.Id != dto.UId, cancellationToken))
            result.AddError(nameof(dto.Name), $"Набор «{name}» уже есть");

        List<long?> codes = dto.SignalCodes.Select(x => (long?)x).ToList();
        Dictionary<long, Signal> signals = codes.Count == 0
            ? []
            : await db.Signals.AsNoTracking().Where(x => codes.Contains(x.Code)).ToDictionaryAsync(x => x.Code!.Value, cancellationToken);
        List<long> missing = dto.SignalCodes.Where(x => !signals.ContainsKey(x)).ToList();
        if (missing.Count > 0)
            result.AddError(nameof(dto.Panels), $"Сигналы не найдены: {string.Join(", ", missing)} — их могли удалить");

        return (result, signals);
    }
}
