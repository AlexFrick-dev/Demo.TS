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
            Dictionary<long, SignalInfo> signals;
            using (IServiceScope scope = scopes.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<TsDbContext>();
                sets = await SignalSetController.LoadAsync(db, cancellationToken);
                List<long?> codes = sets.SelectMany(x => x.Panels).SelectMany(x => x.SignalCodes).Distinct().Select(x => (long?)x).ToList();
                signals = codes.Count == 0
                    ? []
                    : await db.Signals.AsNoTracking()
                        .Where(x => codes.Contains(x.Code))
                        .Select(x => new { x.Code, x.Name, x.StateMappingsJson })
                        .ToDictionaryAsync(x => x.Code!.Value, x => new SignalInfo(x.Name,
                            SignalStateMapping.Read(x.StateMappingsJson)), cancellationToken);
            }

            Directory.CreateDirectory(dir);
            var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SignalSetDto set in sets)
            {
                string path = Path.Combine(dir, set.DashboardUid + ".json");
                string content = Build(set, signals).ToJsonString(JsonOptions);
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
        string? url = configuration["Grafana:ApiUrl"]?.Trim().TrimEnd('/')
            ?? configuration["Grafana:Url"]?.Trim().TrimEnd('/');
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
    private static JsonObject Build(SignalSetDto set, IReadOnlyDictionary<long, SignalInfo> signals)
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

            JsonObject json = panel.Kind switch
            {
                SignalSetPanelKind.Table => TablePanel(panel),
                SignalSetPanelKind.Stat => StatPanel(panel, signals),
                SignalSetPanelKind.Gauge => IndicatorPanel(panel, "gauge"),
                SignalSetPanelKind.BarGauge => IndicatorPanel(panel, "bargauge"),
                SignalSetPanelKind.StateTimeline => StateTimelinePanel(panel, signals),
                _ => GraphPanel(panel),
            };
            json["id"] = id++;
            json["title"] = TitleOf(panel, signals);
            json["datasource"] = DatasourceRef();
            json["gridPos"] = new JsonObject { ["x"] = panel.X ?? x, ["y"] = panel.Y ?? y, ["w"] = width, ["h"] = panel.Height };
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

    private sealed record SignalInfo(string Name, SignalStateMapping[] Mappings);

    private static string TitleOf(SignalSetPanelDto panel, IReadOnlyDictionary<long, SignalInfo> signals)
    {
        if (!string.IsNullOrWhiteSpace(panel.Title))
            return panel.Title;
        if (panel.SignalCodes.Count == 0)
            return "Нет сигналов";
        if (panel.SignalCodes.Count > TitleSignals)
            return $"{panel.SignalCodes.Count} сигналов";
        return string.Join(", ", panel.SignalCodes.Select(c => signals.TryGetValue(c, out var signal) ? signal.Name : c.ToString()));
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
            JOIN (SELECT s.code, s.name
                  FROM ts.signalsetitem i
                  JOIN ts.signal s ON s.id = i.signal_id
                  WHERE i.panel_id = '{panel.UId}') p ON p.code = v.signal
            WHERE $__timeFilter(v.time)
              AND coalesce(v.quality, 0) < 2
            GROUP BY 1, 2, p.code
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

    private static JsonObject IndicatorPanel(SignalSetPanelDto panel, string type, bool separateSignals = false) => new()
    {
        ["type"] = type,
        ["targets"] = separateSignals
            ? new JsonArray(panel.SignalCodes.Select(code => IndicatorTarget(panel, code)).ToArray())
            : new JsonArray(IndicatorTarget(panel)),
    };

    private static JsonObject IndicatorTarget(SignalSetPanelDto panel, long? code = null)
    {
        string codeFilter = code == null ? "" : $" AND s.code = {code.Value}";
        // Сигнал OPC UA мог не меняться с начала диапазона.
        string timeFilter = panel.Kind is SignalSetPanelKind.Stat or SignalSetPanelKind.Gauge
            ? "time <= $__timeTo()::timestamptz"
            : "$__timeFilter(time)";
        return Target("time_series", $"""
            SELECT $__timeTo()::timestamptz AS time,
                   s.name AS metric, v.value
            FROM ts.signalsetitem i
            JOIN ts.signal s ON s.id = i.signal_id
            LEFT JOIN LATERAL (
                SELECT value FROM ts.signalvalue
                WHERE signal = s.code AND {timeFilter} AND coalesce(quality, 0) < 2
                ORDER BY time DESC LIMIT 1
            ) v ON true
            WHERE i.panel_id = '{panel.UId}'{codeFilter}
            ORDER BY i.position
            """, code == null ? "A" : $"S{code.Value}");
    }

    private static JsonObject StatPanel(SignalSetPanelDto panel, IReadOnlyDictionary<long, SignalInfo> signals)
    {
        JsonObject json = IndicatorPanel(panel, "stat", separateSignals: true);
        json["options"] = new JsonObject { ["colorMode"] = "value" };
        json["fieldConfig"] = new JsonObject
        {
            ["defaults"] = new JsonObject(),
            ["overrides"] = StateOverrides(panel, signals),
        };
        return json;
    }

    private static JsonObject StateTimelinePanel(SignalSetPanelDto panel, IReadOnlyDictionary<long, SignalInfo> signals) => new()
    {
        ["type"] = "state-timeline",
        ["targets"] = new JsonArray(panel.SignalCodes.Select(code => Target("time_series", $"""
            SELECT v.time, s.name AS metric,
                   CASE WHEN coalesce(v.quality, 0) < 2 THEN v.value END AS value
            FROM ts.signalsetitem i
            JOIN ts.signal s ON s.id = i.signal_id
            CROSS JOIN LATERAL (
                SELECT time, value, quality FROM ts.signalvalue
                WHERE signal = s.code AND $__timeFilter(time)
                UNION ALL
                SELECT $__timeFrom()::timestamptz, prior.value, prior.quality
                FROM (
                    SELECT time, value, quality FROM ts.signalvalue
                    WHERE signal = s.code AND time <= $__timeFrom()
                    ORDER BY time DESC LIMIT 1
                ) prior WHERE prior.time < $__timeFrom()
            ) v
            WHERE i.panel_id = '{panel.UId}' AND s.code = {code}
            ORDER BY v.time, i.position
            """, $"S{code}")).ToArray()),
        ["options"] = new JsonObject
        {
            ["mergeValues"] = true,
            ["rowHeight"] = 0.9,
            ["legend"] = new JsonObject { ["showLegend"] = false },
        },
        ["fieldConfig"] = new JsonObject
        {
            ["defaults"] = new JsonObject { ["custom"] = new JsonObject { ["axisPlacement"] = "hidden" } },
            ["overrides"] = StateOverrides(panel, signals),
        },
    };

    private static JsonArray StateOverrides(SignalSetPanelDto panel, IReadOnlyDictionary<long, SignalInfo> signals)
    {
        var overrides = new JsonArray();
        foreach (long code in panel.SignalCodes)
        {
            if (!signals.TryGetValue(code, out var signal) || signal.Mappings.Length == 0)
                continue;

            var options = new JsonObject();
            foreach (var mapping in signal.Mappings)
                options[mapping.Code.ToString(System.Globalization.CultureInfo.InvariantCulture)] =
                    new JsonObject { ["text"] = mapping.Label, ["color"] = mapping.Color };

            var mappings = new JsonArray(new JsonObject { ["type"] = "value", ["options"] = options });
            overrides.Add(Override($"S{code}", "mappings", mappings, "byFrameRefID"));
        }
        return overrides;
    }

    private static JsonObject TablePanel(SignalSetPanelDto panel) => new()
    {
        ["type"] = "table",
        ["targets"] = new JsonArray(Target("table", $"""
            SELECT s.name AS "Сигнал",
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

    private static JsonObject Target(string format, string sql, string refId = "A") => new()
    {
        ["refId"] = refId,
        ["datasource"] = DatasourceRef(),
        ["editorMode"] = "code",
        ["rawQuery"] = true,
        ["format"] = format,
        ["rawSql"] = sql.Replace("\r\n", "\n"),
    };

    private static JsonObject Override(string field, string property, JsonNode value, string matcher = "byName") => new()
    {
        ["matcher"] = new JsonObject { ["id"] = matcher, ["options"] = field },
        ["properties"] = new JsonArray(new JsonObject { ["id"] = property, ["value"] = value }),
    };

    private static JsonObject DatasourceRef() => new() { ["type"] = "grafana-postgresql-datasource", ["uid"] = Datasource };
}
