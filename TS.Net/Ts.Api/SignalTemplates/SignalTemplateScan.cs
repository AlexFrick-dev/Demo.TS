using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Opc.Ua;
using Ts.Api.Controllers;
using Ts.Api.Services;
using Ts.Data;
using Ts.Domain;
using Ts.OpcUa;

namespace Ts.Api.SignalTemplates;

/// <summary>
/// Обход шаблонов сервера: находит узлы по шаблонам и приводит к ним справочник сигналов.
/// </summary>
/// <remarks>
/// <para>
/// Сигнал шаблона, чей узел шаблон ловит, получает мнемокод, описание и настройки по шаблону; не ловит — отвязывается
/// и становится ручным, ряд и история остаются. Новый узел заводит первый по порядку шаблон сервера. Ручной сигнал
/// и сигнал другого шаблона не трогаются; мнемокод, занятый другим сигналом, — узел пропускается.
/// </para>
/// <para>
/// Обходы идут по одному: фоновый по таймеру и ручной из UI не пересекаются, ключи рядов выдаются без гонки.
/// </para>
/// </remarks>
public sealed class SignalTemplateScan(
    IServiceScopeFactory scopes,
    OpcUaClients clients,
    StandOutputs stand,
    ILogger<SignalTemplateScan> logger)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Обходит все шаблоны сервера по порядку.
    /// </summary>
    /// <param name="apply">Записать изменения; иначе — только план</param>
    public Task<TemplateScanDto> RunAsync(Guid serverUId, bool apply, CancellationToken cancellationToken = default)
        => ExclusiveAsync(serverUId, null, apply, cancellationToken);

    /// <summary>
    /// План одного шаблона на сервере — шаблон из формы, сохранять не нужно; другие шаблоны сервера не учитываются.
    /// </summary>
    public Task<TemplateScanDto> PreviewAsync(Guid serverUId, SignalTemplateDto template, CancellationToken cancellationToken = default)
        => ExclusiveAsync(serverUId, template, false, cancellationToken);

    /// <summary>
    /// Обходит шаблоны всех серверов, к которым они применены, и записывает изменения.
    /// </summary>
    /// <remarks>Для таймера: сбой сервера пишется в журнал и не мешает остальным.</remarks>
    public async Task RunAllAsync(CancellationToken cancellationToken = default)
    {
        List<Guid> servers;
        using (IServiceScope scope = scopes.CreateScope())
        {
            servers = await scope.ServiceProvider.GetRequiredService<TsDbContext>().OpcServerTemplates
                .Select(x => x.OpcServerId).Distinct().ToListAsync(cancellationToken);
        }

        await RunServersAsync(servers, cancellationToken);
    }

    /// <summary>
    /// Обходит серверы и записывает изменения; итог — в журнал.
    /// </summary>
    public async Task RunServersAsync(IEnumerable<Guid> servers, CancellationToken cancellationToken = default)
    {
        foreach (Guid server in servers)
        {
            try
            {
                TemplateScanDto result = await RunAsync(server, true, cancellationToken);
                if (!result.IsSuccess)
                    logger.LogWarning("Шаблоны сигналов, сервер {Server}: {Message}", result.ServerName ?? server.ToString(), result.Message);
                else if (result.Applied)
                    logger.LogInformation("Шаблоны сигналов, сервер {Server}: {Summary}", result.ServerName, Summary(result));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Обход шаблонов сигналов сервера {Server} не удался", server);
            }
        }
    }

    /// <summary>
    /// Обход в фоне после изменения шаблона: ответ UI не ждёт OPC UA, итог — в журнале.
    /// </summary>
    public void RunInBackground(IReadOnlyCollection<Guid> servers)
    {
        if (servers.Count > 0)
            _ = Task.Run(() => RunServersAsync(servers));
    }

    /// <summary>
    /// Строка меняет справочник.
    /// </summary>
    public static bool IsChange(TemplateScanRowDto row)
        => row.Status is TemplateScanStatus.Create or TemplateScanStatus.Update or TemplateScanStatus.Unbind;

    /// <summary>
    /// «заведено 3, изменено 1, отвязано 0, описаний уровней 2».
    /// </summary>
    public static string Summary(TemplateScanDto result)
        => $"заведено {result.Rows.Count(x => x.Status == TemplateScanStatus.Create)}, " +
           $"изменено {result.Rows.Count(x => x.Status == TemplateScanStatus.Update)}, " +
           $"отвязано {result.Rows.Count(x => x.Status == TemplateScanStatus.Unbind)}, " +
           $"описаний уровней {result.Levels.Count}";

    /// <summary>
    /// Узел в справочнике от шаблона: его уровни шаблон описывает.
    /// </summary>
    private static bool IsOwned(TemplateScanRowDto row)
        => row.Status is TemplateScanStatus.Create or TemplateScanStatus.Update or TemplateScanStatus.Same;

    private async Task<TemplateScanDto> ExclusiveAsync(Guid serverUId, SignalTemplateDto? draft, bool apply, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            using IServiceScope scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TsDbContext>();
            Snapshot? snapshot = await LoadAsync(db, serverUId, draft, cancellationToken);
            if (snapshot == null)
                return new TemplateScanDto { Message = "Сервер не найден" };

            TemplateScanDto result = await ScanAsync(db, snapshot, apply, cancellationToken);
            if (result.Applied)
                await stand.RefreshAsync(StandOutput.All, cancellationToken);
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<TemplateScanDto> ScanAsync(TsDbContext db, Snapshot snapshot, bool apply, CancellationToken cancellationToken)
    {
        var result = new TemplateScanDto { ServerName = snapshot.ServerName };
        if (snapshot.Templates.Count == 0)
        {
            result.IsSuccess = true;
            result.Message = "К серверу не применён ни один шаблон";
            return result;
        }

        Stopwatch watch = Stopwatch.StartNew();
        OpcUaClient client = clients.Create();
        var found = new List<(Spec Template, IReadOnlyList<OpcUaFoundNode> Nodes)>();
        foreach (Spec spec in snapshot.Templates)
        {
            if (spec.Pattern == null)
            {
                result.Message = $"Шаблон «{spec.Name}» не разобран: {spec.Error}";
                return result;
            }

            try
            {
                found.Add((spec, await client.FindAsync(snapshot.Endpoint, spec.Pattern.Filters(), cancellationToken)));
            }
            catch (Exception e) when (e is ServiceResultException or TimeoutException)
            {
                result.Message = e.Message;
                result.ElapsedMs = watch.ElapsedMilliseconds;
                return result;
            }
        }

        result.Rows = Plan(snapshot, found);
        result.Levels = PlanLevels(snapshot, result.Rows);
        result.IsSuccess = true;
        if (apply && (result.Rows.Any(IsChange) || result.Levels.Count > 0))
        {
            await ApplyAsync(db, snapshot, result, cancellationToken);
            result.Applied = true;
        }

        result.ElapsedMs = watch.ElapsedMilliseconds;
        return result;
    }

    // Уровни, которым шаблон даст описание: новый уровень или неправленый — описание равно сегменту.
    // Один уровень у нескольких шаблонов — описание первого по порядку
    private static List<TemplateLevelDto> PlanLevels(Snapshot snapshot, List<TemplateScanRowDto> rows)
    {
        var wanted = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (TemplateScanRowDto row in rows.Where(IsOwned))
        {
            foreach (var (path, name) in row.LevelNames)
                wanted.TryAdd(path, name);
        }

        var levels = new List<TemplateLevelDto>();
        foreach (var (path, name) in wanted.OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            bool exists = snapshot.Levels.TryGetValue(path, out string? current);
            if (!exists || current == MnemoLevels.Segment(path) && current != name)
                levels.Add(new TemplateLevelDto { MnemoCode = path, Name = name, OldName = current });
        }

        return levels;
    }

    // Решение по каждому найденному узлу и по сигналам шаблонов, чьи узлы не найдены
    private static List<TemplateScanRowDto> Plan(Snapshot snapshot, List<(Spec Template, IReadOnlyList<OpcUaFoundNode> Nodes)> found)
    {
        var rows = new List<TemplateScanRowDto>();
        // Адрес мог быть введён вручную с индексом пространства — сигнал ищется по обеим формам
        var byAddress = new Dictionary<string, SignalInfo>(StringComparer.Ordinal);
        foreach (SignalInfo signal in snapshot.Signals)
            byAddress[signal.Address] = signal;

        // Мнемокод → сигнал или новый узел; Guid.Empty — новый узел этого обхода
        var mnemoOwners = new Dictionary<string, Guid>(snapshot.MnemoCodes, StringComparer.Ordinal);
        var claimed = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((Spec spec, IReadOnlyList<OpcUaFoundNode> nodes) in found)
        {
            var matched = new HashSet<Guid>();
            foreach (OpcUaFoundNode node in nodes.OrderBy(x => string.Join("/", x.Path), StringComparer.OrdinalIgnoreCase))
            {
                Dictionary<string, string>? captures = spec.Pattern!.Match(node.Path);
                if (captures == null)
                    continue;

                string mnemo = spec.Pattern.MnemoCode(node.Path, captures);
                var row = new TemplateScanRowDto
                {
                    TemplateUId = spec.UId,
                    TemplateName = spec.Name,
                    Path = string.Join("/", node.Path),
                    Address = node.Node.NodeId,
                    MnemoCode = mnemo,
                    Name = spec.Pattern.Name(mnemo, captures, node.Node),
                    Period = spec.Settings.PeriodFor(node.Node.MinimumSamplingInterval),
                    LevelNames = spec.Pattern.LevelNames(mnemo, captures),
                };
                rows.Add(row);

                if (!byAddress.TryGetValue(node.Node.NodeId, out SignalInfo? signal))
                    byAddress.TryGetValue(node.IndexedNodeId, out signal);
                if (signal != null)
                {
                    row.SignalUId = signal.UId;
                    row.Address = signal.Address;
                    if (signal.TemplateUId == spec.UId && spec.UId != Guid.Empty)
                    {
                        matched.Add(signal.UId);
                        PlanOwned(row, signal, mnemoOwners);
                    }
                    else if (signal.TemplateUId == null)
                    {
                        row.Status = TemplateScanStatus.Manual;
                        row.Note = $"Заведён вручную: {signal.MnemoCode}";
                    }
                    else
                    {
                        row.Status = TemplateScanStatus.OtherTemplate;
                        row.Note = $"Сигнал шаблона «{signal.TemplateName}»: {signal.MnemoCode}";
                    }

                    continue;
                }

                if (claimed.TryGetValue(node.Node.NodeId, out string? owner))
                {
                    row.Status = TemplateScanStatus.Claimed;
                    row.Note = $"Узел заводит шаблон «{owner}» — он выше по порядку";
                }
                else if (!MnemoLevels.IsPath(mnemo))
                {
                    row.Status = TemplateScanStatus.Conflict;
                    row.Note = "Мнемокод не годится: пустой уровень или нет символов";
                }
                else if (mnemoOwners.TryGetValue(mnemo, out Guid mnemoOwner))
                {
                    row.Status = TemplateScanStatus.Conflict;
                    row.Note = mnemoOwner == Guid.Empty
                        ? "Такой же мнемокод у другого нового узла"
                        : "Мнемокод занят другим сигналом";
                }
                else
                {
                    row.Status = TemplateScanStatus.Create;
                    mnemoOwners[mnemo] = Guid.Empty;
                    claimed[node.Node.NodeId] = spec.Name;
                }
            }

            // Сигналы шаблона, которые он больше не ловит
            foreach (SignalInfo lost in snapshot.Signals.Where(x => x.TemplateUId == spec.UId && spec.UId != Guid.Empty && !matched.Contains(x.UId)))
            {
                rows.Add(new TemplateScanRowDto
                {
                    Status = TemplateScanStatus.Unbind,
                    TemplateUId = spec.UId,
                    TemplateName = spec.Name,
                    Address = lost.Address,
                    MnemoCode = lost.MnemoCode,
                    Name = lost.Name,
                    Period = lost.Period,
                    SignalUId = lost.UId,
                    Note = "Узел не подходит под шаблон или пропал с сервера — сигнал станет ручным",
                });
            }
        }

        return rows;
    }

    // Сигнал шаблона: что изменится; новый мнемокод, занятый другим сигналом, — конфликт, сигнал не меняется
    private static void PlanOwned(TemplateScanRowDto row, SignalInfo signal, Dictionary<string, Guid> mnemoOwners)
    {
        var changes = new List<string>();
        if (row.MnemoCode != signal.MnemoCode)
        {
            if (!MnemoLevels.IsPath(row.MnemoCode))
            {
                row.Status = TemplateScanStatus.Conflict;
                row.Note = "Новый мнемокод не годится — сигнал не меняется";
                return;
            }

            if (mnemoOwners.TryGetValue(row.MnemoCode!, out Guid owner) && owner != signal.UId)
            {
                row.Status = TemplateScanStatus.Conflict;
                row.Note = $"Новый мнемокод занят — сигнал остаётся {signal.MnemoCode}";
                return;
            }

            mnemoOwners.Remove(signal.MnemoCode);
            mnemoOwners[row.MnemoCode!] = signal.UId;
            changes.Add($"мнемокод {signal.MnemoCode}");
        }

        if (row.Name != signal.Name)
            changes.Add($"описание «{signal.Name}»");
        if (row.Period != signal.Period)
            changes.Add($"период {signal.Period} мс");

        row.Status = changes.Count == 0 ? TemplateScanStatus.Same : TemplateScanStatus.Update;
        row.Note = changes.Count == 0 ? null : "Было: " + string.Join(", ", changes);
    }

    private static async Task ApplyAsync(TsDbContext db, Snapshot snapshot, TemplateScanDto result, CancellationToken cancellationToken)
    {
        List<TemplateScanRowDto> rows = result.Rows;
        long code = await db.Signals.MaxAsync(x => x.Code, cancellationToken) ?? 0;
        List<Guid> touched = rows.Where(x => IsChange(x) && x.SignalUId != null).Select(x => x.SignalUId!.Value).ToList();
        Dictionary<Guid, Signal> signals = await db.Signals.Where(x => touched.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);

        foreach (TemplateScanRowDto row in rows.Where(IsChange))
        {
            if (row.Status == TemplateScanStatus.Create)
            {
                db.Signals.Add(new Signal
                {
                    Id = Guid.NewGuid(),
                    Code = ++code,
                    MnemoCode = row.MnemoCode,
                    Name = row.Name!,
                    OpcServerId = snapshot.ServerUId,
                    Address = row.Address!,
                    Period = row.Period,
                    TemplateId = row.TemplateUId,
                });
                continue;
            }

            if (!signals.TryGetValue(row.SignalUId!.Value, out Signal? signal))
                continue;

            if (row.Status == TemplateScanStatus.Unbind)
            {
                signal.TemplateId = null;
                continue;
            }

            signal.MnemoCode = row.MnemoCode;
            signal.Name = row.Name!;
            signal.Period = row.Period;
        }

        await MnemoLevels.EnsureAsync(db,
            rows.Where(x => x.Status is TemplateScanStatus.Create or TemplateScanStatus.Update).Select(x => x.MnemoCode!),
            result.Levels.ToDictionary(x => x.MnemoCode, x => x.Name),
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    // Сервер, шаблоны и сигналы сервера одним чтением; draft — превью шаблона из формы вместо шаблонов сервера
    private static async Task<Snapshot?> LoadAsync(TsDbContext db, Guid serverUId, SignalTemplateDto? draft, CancellationToken cancellationToken)
    {
        OpcServer? server = await db.OpcServers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == serverUId, cancellationToken);
        if (server == null)
            return null;

        var snapshot = new Snapshot(server.Id, server.Name, server.Endpoint);
        if (draft != null)
        {
            var settings = new SignalSettings { Period = draft.Period, PeriodFromNode = draft.PeriodFromNode };
            snapshot.Templates.Add(Spec.Of(draft.UId, draft.Name?.Trim() ?? "", draft.Path, draft.MnemoMask, draft.NameMask,
                draft.DataTypes, draft.Exclude, settings));
        }
        else
        {
            List<SignalTemplate> templates = await db.OpcServerTemplates.AsNoTracking()
                .Where(x => x.OpcServerId == serverUId)
                .OrderBy(x => x.Position)
                .Select(x => x.Template)
                .ToListAsync(cancellationToken);
            foreach (SignalTemplate t in templates)
                snapshot.Templates.Add(Spec.Of(t.Id, t.Name, t.Path, t.MnemoMask, t.NameMask, t.DataTypes, t.Exclude, t.Settings));
        }

        snapshot.Signals = await db.Signals.AsNoTracking()
            .Where(x => x.OpcServerId == serverUId)
            .Select(x => new SignalInfo(x.Id, x.MnemoCode!, x.Name, x.Address, x.Period, x.TemplateId,
                x.Template == null ? null : x.Template.Name))
            .ToListAsync(cancellationToken);
        snapshot.Levels = (await db.MnemoLevels.AsNoTracking()
                .Where(x => x.MnemoCode != null)
                .Select(x => new { x.MnemoCode, x.Name })
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.MnemoCode!)
            .ToDictionary(x => x.Key, x => x.First().Name);
        snapshot.MnemoCodes = (await db.Signals.AsNoTracking()
                .Where(x => x.MnemoCode != null)
                .Select(x => new { x.MnemoCode, x.Id })
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.MnemoCode!)
            .ToDictionary(x => x.Key, x => x.First().Id);
        return snapshot;
    }

    private sealed class Snapshot(Guid serverUId, string serverName, string endpoint)
    {
        public Guid ServerUId { get; } = serverUId;

        public string ServerName { get; } = serverName;

        public string Endpoint { get; } = endpoint;

        public List<Spec> Templates { get; } = [];

        public List<SignalInfo> Signals { get; set; } = [];

        public Dictionary<string, Guid> MnemoCodes { get; set; } = [];

        public Dictionary<string, string> Levels { get; set; } = [];
    }

    private sealed record Spec(Guid UId, string Name, TemplatePattern? Pattern, string Error, SignalSettings Settings)
    {
        public static Spec Of(Guid uid, string name, string? path, string? mnemoMask, string? nameMask, string? dataTypes, string? exclude,
            SignalSettings settings)
        {
            TemplatePattern? pattern = TemplatePattern.Parse(path, mnemoMask, nameMask, dataTypes, exclude, out Dictionary<string, string> errors);
            return new Spec(uid, name, pattern, string.Join("; ", errors.Values), settings);
        }
    }

    private sealed record SignalInfo(Guid UId, string MnemoCode, string Name, string Address, int Period, Guid? TemplateUId, string? TemplateName);
}

/// <summary>
/// Обход шаблонов сигналов по таймеру: новые узлы серверов заводятся без участия человека.
/// </summary>
/// <remarks>Конфигурация <c>SignalTemplates:ScanMinutes</c>; 0 — таймер выключен. Первый обход — через 30 с после старта.</remarks>
public sealed class SignalTemplateScheduler(SignalTemplateScan scan, IConfiguration configuration, ILogger<SignalTemplateScheduler> logger)
    : BackgroundService
{
    private const double DefaultMinutes = 5;
    private static readonly TimeSpan FirstDelay = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        double minutes = configuration.GetValue("SignalTemplates:ScanMinutes", DefaultMinutes);
        if (minutes <= 0)
        {
            logger.LogInformation("Обход шаблонов сигналов по таймеру выключен (SignalTemplates:ScanMinutes = 0)");
            return;
        }

        TimeSpan period = TimeSpan.FromMinutes(minutes);
        logger.LogInformation("Обход шаблонов сигналов: каждые {Minutes} мин", minutes);
        try
        {
            await Task.Delay(FirstDelay, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await scan.RunAllAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Обход шаблонов сигналов не удался");
                }

                await Task.Delay(period, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
