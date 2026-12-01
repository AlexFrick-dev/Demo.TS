using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Ts.Api.Controllers;
using Ts.Data;
using Ts.Domain;

namespace Ts.Api.Services;

/// <summary>
/// Дашборды Grafana по наборам сигналов: файл на набор в папке provisioning.
/// </summary>
/// <remarks>
/// Папку читает provider «Наборы» (deploy/grafana/provisioning/dashboards); после записи модуль просит Grafana перечитать её.
/// Раскладка — из базы TS; ряды панели Grafana читает по её идентификатору, поэтому имена и состав рядов в запросах живые,
/// а файл нужен для раскладки и заголовков. Файлы чужих и удалённых наборов (<c>set-*.json</c>) стираются.
/// Конфигурация <c>Grafana:SetsDir</c> — папка, относительная — от папки модуля; пусто — файлы не пишутся.
/// </remarks>
public sealed class SignalSetDashboards(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IHostEnvironment environment,
    IHttpClientFactory httpClients,
    ILogger<SignalSetDashboards> logger)
{
    private const string FilePrefix = "set-";
    private const string Datasource = "ts-stand-tsdb";

    /// <summary>
    /// Сигналов в заголовке по умолчанию: больше — число.
    /// </summary>
    private const int TitleSignals = 3;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        // Кириллица в файле как есть, а не \uXXXX
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Перезаписывает файлы дашбордов всех наборов.
    /// </summary>
    /// <returns>Полный путь к папке; <c>null</c> — папка не настроена</returns>
    public async Task<string?> WriteAsync(CancellationToken cancellationToken = default)
    {
        string? dir = StandFiles.Resolve(configuration, environment, "Grafana:SetsDir");
        if (dir == null)
            return null;

        bool changed = false;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            List<SignalSetDto> sets;
            Dictionary<long, string> names;
            using (IServiceScope scope = scopes.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<TsDbContext>();
                sets = await SignalSetController.LoadAsync(db, cancellationToken);
                List<long?> codes = sets.SelectMany(x => x.Panels).SelectMany(x => x.SignalCodes).Distinct().Select(x => (long?)x).ToList();
                names = codes.Count == 0
                    ? []
                    : await db.Signals.AsNoTracking()
                        .Where(x => codes.Contains(x.Code))
                        .ToDictionaryAsync(x => x.Code!.Value, x => x.Name, cancellationToken);
            }

            Directory.CreateDirectory(dir);
            var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SignalSetDto set in sets)
            {
                string path = Path.Combine(dir, set.DashboardUid + ".json");
                string content = Build(set, names).ToJsonString(JsonOptions);
                written.Add(path);
                // Неизменный файл не трогаем: Grafana поднимает версию дашборда на каждую перезапись
                if (File.Exists(path) && await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken) == content)
                    continue;
                StandFiles.WriteAtomic(path, content);
                changed = true;
            }

            foreach (string stale in Directory.GetFiles(dir, FilePrefix + "*.json").Where(x => !written.Contains(x)))
            {
                File.Delete(stale);
                changed = true;
            }
        }
        finally
        {
            _gate.Release();
        }

        if (changed)
            await ReloadAsync(cancellationToken);
        return dir;
    }

    /// <summary>
    /// Просит Grafana перечитать provisioning дашбордов.
    /// </summary>
    /// <remarks>
    /// Сама Grafana изменений не видит: файлы пишутся с хоста Windows в bind mount, события файловой системы
    /// в контейнер не доходят, а опроса папки у file-провайдера Grafana 13 нет. Эндпоинт — только для администратора:
    /// <c>Grafana:AdminUser</c>, <c>Grafana:AdminPassword</c>; адрес — <c>Grafana:Url</c>. Пусто — без перечитывания:
    /// дашборды обновятся при рестарте Grafana.
    /// </remarks>
    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        string? url = configuration["Grafana:Url"]?.Trim().TrimEnd('/');
        string? user = configuration["Grafana:AdminUser"];
        string? password = configuration["Grafana:AdminPassword"];
        if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(user))
            return;

        using var request = new HttpRequestMessage(HttpMethod.Post, url + "/api/admin/provisioning/dashboards/reload");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password)));
        using HttpResponseMessage response = await httpClients.CreateClient().SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            logger.LogWarning("Grafana не перечитала дашборды: {Status}", (int)response.StatusCode);
    }

    /// <summary>
    /// JSON дашборда набора.
    /// </summary>
    public static JsonObject Build(SignalSetDto set, IReadOnlyDictionary<long, string> names)
    {
        var panels = new JsonArray();
        int x = 0, y = 0, rowHeight = 0, id = 1;
        // Поток по сетке: панель, не влезшая в остаток ряда, начинает новый ряд под самой высокой панелью ряда
        foreach (SignalSetPanelDto panel in set.Panels)
        {
            int width = Math.Clamp(panel.Width, 1, SignalSetPanel.GridWidth);
            if (x + width > SignalSetPanel.GridWidth)
            {
                x = 0;
                y += rowHeight;
                rowHeight = 0;
            }

            JsonObject json = panel.Kind == SignalSetPanelKind.Table ? TablePanel(panel) : GraphPanel(panel);
            json["id"] = id++;
            json["title"] = TitleOf(panel, names);
            json["datasource"] = DatasourceRef();
            json["gridPos"] = new JsonObject { ["x"] = x, ["y"] = y, ["w"] = width, ["h"] = panel.Height };
            panels.Add(json);
            x += width;
            rowHeight = Math.Max(rowHeight, panel.Height);
        }

        return new JsonObject
        {
            ["uid"] = set.DashboardUid,
            ["title"] = set.Name,
            ["description"] = set.Description ?? "Набор сигналов модуля TS. Файл генерирует модуль — не править.",
            ["tags"] = new JsonArray("ts-stand", "ts-set"),
            ["timezone"] = "browser",
            ["editable"] = false,
            ["graphTooltip"] = 1,
            ["refresh"] = "5s",
            ["time"] = new JsonObject { ["from"] = "now-15m", ["to"] = "now" },
            ["timepicker"] = new JsonObject { ["refresh_intervals"] = new JsonArray("5s", "10s", "30s", "1m", "5m") },
            ["schemaVersion"] = 39,
            ["panels"] = panels,
        };
    }

    private static string TitleOf(SignalSetPanelDto panel, IReadOnlyDictionary<long, string> names)
    {
        if (!string.IsNullOrWhiteSpace(panel.Title))
            return panel.Title;
        if (panel.SignalCodes.Count == 0)
            return "Нет сигналов";
        if (panel.SignalCodes.Count > TitleSignals)
            return $"{panel.SignalCodes.Count} сигналов";
        return string.Join(", ", panel.SignalCodes.Select(c => names.TryGetValue(c, out string? name) ? name : c.ToString()));
    }

    private static JsonObject GraphPanel(SignalSetPanelDto panel) => new()
    {
        ["type"] = "timeseries",
        ["targets"] = new JsonArray(Target("time_series", $"""
            -- locf тянул бы последнее значение в будущее, когда окно заходит за «сейчас»
            SELECT * FROM (
            SELECT time_bucket_gapfill(($__interval_ms || ' ms')::interval, v.time) AS time,
                   p.name AS metric,
                   locf(avg(v.value)) AS value
            FROM ts.signalvalue v
            JOIN (SELECT s.code, s.name || ' · ' || s.mnemocode AS name
                  FROM ts.signalsetitem i
                  JOIN ts.signal s ON s.id = i.signal_id
                  WHERE i.panel_id = '{panel.UId}') p ON p.code = v.signal
            WHERE $__timeFilter(v.time)
              AND coalesce(v.quality, 0) < 2
            GROUP BY 1, 2
            ) g
            WHERE g.time <= now()
            ORDER BY 1
            """)),
        ["options"] = new JsonObject
        {
            ["legend"] = new JsonObject { ["displayMode"] = "list", ["placement"] = "bottom", ["showLegend"] = true },
            ["tooltip"] = new JsonObject { ["mode"] = "multi", ["sort"] = "none" },
        },
        ["fieldConfig"] = new JsonObject
        {
            ["defaults"] = new JsonObject
            {
                ["custom"] = new JsonObject
                {
                    ["lineWidth"] = 2,
                    ["fillOpacity"] = 0,
                    ["showPoints"] = "never",
                    ["spanNulls"] = false,
                    ["lineInterpolation"] = "stepAfter",
                },
                ["color"] = new JsonObject { ["mode"] = "palette-classic" },
            },
            ["overrides"] = new JsonArray(),
        },
    };

    private static JsonObject TablePanel(SignalSetPanelDto panel) => new()
    {
        ["type"] = "table",
        ["targets"] = new JsonArray(Target("table", $"""
            SELECT s.name AS "Сигнал",
                   s.mnemocode AS "Мнемокод",
                   v.value AS "Значение",
                   v.time AS "Время"
            FROM ts.signalsetitem i
            JOIN ts.signal s ON s.id = i.signal_id
            LEFT JOIN LATERAL (
                SELECT value, time
                FROM ts.signalvalue
                WHERE signal = s.code AND time > now() - interval '1 day'
                ORDER BY time DESC
                LIMIT 1
            ) v ON true
            WHERE i.panel_id = '{panel.UId}'
            ORDER BY i.position
            """)),
        ["options"] = new JsonObject { ["showHeader"] = true, ["cellHeight"] = "sm" },
        ["fieldConfig"] = new JsonObject
        {
            ["defaults"] = new JsonObject { ["custom"] = new JsonObject { ["align"] = "auto" } },
            ["overrides"] = new JsonArray(
                Override("Значение", "decimals", 2),
                Override("Время", "unit", "dateTimeAsLocal")),
        },
    };

    private static JsonObject Target(string format, string sql) => new()
    {
        ["refId"] = "A",
        ["datasource"] = DatasourceRef(),
        ["editorMode"] = "code",
        ["rawQuery"] = true,
        ["format"] = format,
        ["rawSql"] = sql.Replace("\r\n", "\n"),
    };

    private static JsonObject Override(string field, string property, JsonNode value) => new()
    {
        ["matcher"] = new JsonObject { ["id"] = "byName", ["options"] = field },
        ["properties"] = new JsonArray(new JsonObject { ["id"] = property, ["value"] = value }),
    };

    private static JsonObject DatasourceRef() => new() { ["type"] = "grafana-postgresql-datasource", ["uid"] = Datasource };
}
