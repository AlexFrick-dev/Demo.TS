using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Дашборды Grafana по наборам сигналов: файл на набор в папке provisioning
    /// </summary>
    /// <remarks>
    /// Папку читает provider «Наборы» (deploy/grafana/provisioning/dashboards); после записи модуль просит Grafana перечитать её.
    /// Раскладка — из базы TS; ряды панели Grafana читает по её идентификатору, поэтому имена и состав рядов в запросах живые,
    /// а файл нужен для раскладки и заголовков. Файлы чужих и удалённых наборов (<c>set-*.json</c>) стираются.
    /// appSettings <c>Grafana.SetsDir</c> — папка, относительная — от папки модуля; пусто — файлы не пишутся.
    /// </remarks>
    public static class SignalSetDashboards
    {
        private const string FilePrefix = "set-";

        private const string Datasource = "ts-stand-tsdb";

        /// <summary>
        /// Сигналов в заголовке по умолчанию: больше — число
        /// </summary>
        private const int TitleSignals = 3;

        private static readonly object Sync = new object();

        /// <summary>
        /// Перезаписывает файлы дашбордов всех наборов
        /// </summary>
        /// <returns>Полный путь к папке; <c>null</c> — папка не настроена</returns>
        public static string Write()
        {
            string dir = GetDir();
            if (dir == null)
                return null;

            List<SignalSetDTO> sets;
            Dictionary<long, string> names;
            using (UnitOfWork.StartReadOnly())
            {
                sets = SignalSets.Load();
                List<long> codes = sets.SelectMany(x => x.Panels).SelectMany(x => x.SignalCodes).Distinct().ToList();
                names = codes.Count == 0
                    ? new Dictionary<long, string>()
                    : Resolve<IRepository<Signal>>().Query
                        .Where(x => codes.Contains(x.Code.Value))
                        .Select(x => new { Code = x.Code.Value, x.Name })
                        .ToList()
                        .ToDictionary(x => x.Code, x => x.Name);
            }

            bool changed = false;
            lock (Sync)
            {
                Directory.CreateDirectory(dir);
                var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (SignalSetDTO set in sets)
                {
                    string path = Path.Combine(dir, set.DashboardUid + ".json");
                    string content = Build(set, names).ToString(Formatting.Indented);
                    written.Add(path);

                    // Неизменный файл не трогаем: Grafana поднимает версию дашборда на каждую перезапись
                    if (File.Exists(path) && File.ReadAllText(path, Encoding.UTF8) == content)
                        continue;

                    string temp = path + ".tmp";
                    File.WriteAllText(temp, content, new UTF8Encoding(false));
                    if (File.Exists(path))
                        File.Replace(temp, path, null);
                    else
                        File.Move(temp, path);
                    changed = true;
                }

                foreach (string stale in Directory.GetFiles(dir, FilePrefix + "*.json").Where(x => !written.Contains(x)))
                {
                    File.Delete(stale);
                    changed = true;
                }
            }

            if (changed)
                Reload();

            return dir;
        }

        /// <summary>
        /// Просит Grafana перечитать provisioning дашбордов
        /// </summary>
        /// <remarks>
        /// Сама Grafana изменений не видит: файлы пишутся с хоста Windows в bind mount, события файловой системы
        /// в контейнер не доходят, а опроса папки у file-провайдера Grafana 13 нет. Эндпоинт — только для администратора:
        /// appSettings <c>Grafana.AdminUser</c>, <c>Grafana.AdminPassword</c>; адрес — <c>Grafana.Url</c>. Пусто — без перечитывания:
        /// дашборды обновятся при рестарте Grafana.
        /// </remarks>
        private static void Reload()
        {
            string url = ConfigurationManager.AppSettings["Grafana.Url"]?.Trim().TrimEnd('/');
            string user = ConfigurationManager.AppSettings["Grafana.AdminUser"];
            string password = ConfigurationManager.AppSettings["Grafana.AdminPassword"];
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(user))
                return;

            using (var client = new WebClient())
            {
                client.Encoding = Encoding.UTF8;
                client.Headers[HttpRequestHeader.Authorization] =
                    "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password));
                client.UploadString(url + "/api/admin/provisioning/dashboards/reload", "POST", "");
            }
        }

        /// <summary>
        /// JSON дашборда набора
        /// </summary>
        public static JObject Build(SignalSetDTO set, IReadOnlyDictionary<long, string> names)
        {
            var panels = new JArray();
            int x = 0, y = 0, rowHeight = 0, id = 1;

            // Поток по сетке: панель, не влезшая в остаток ряда, начинает новый ряд под самой высокой панелью ряда
            foreach (SignalSetPanelDTO panel in set.Panels)
            {
                int width = Math.Max(1, Math.Min(SignalSetPanel.GridWidth, panel.Width));
                if (x + width > SignalSetPanel.GridWidth)
                {
                    x = 0;
                    y += rowHeight;
                    rowHeight = 0;
                }

                JObject json = panel.Kind == SignalSetPanelKind.Table ? TablePanel(panel) : GraphPanel(panel);
                json["id"] = id++;
                json["title"] = TitleOf(panel, names);
                json["datasource"] = DatasourceRef();
                json["gridPos"] = new JObject { ["x"] = x, ["y"] = y, ["w"] = width, ["h"] = panel.Height };
                panels.Add(json);

                x += width;
                rowHeight = Math.Max(rowHeight, panel.Height);
            }

            return new JObject
            {
                ["uid"] = set.DashboardUid,
                ["title"] = set.Name,
                ["description"] = set.Description ?? "Набор сигналов модуля TS. Файл генерирует модуль — не править.",
                ["tags"] = new JArray("ts-stand", "ts-set"),
                ["timezone"] = "browser",
                ["editable"] = false,
                ["graphTooltip"] = 1,
                ["refresh"] = "5s",
                ["time"] = new JObject { ["from"] = "now-15m", ["to"] = "now" },
                ["timepicker"] = new JObject { ["refresh_intervals"] = new JArray("5s", "10s", "30s", "1m", "5m") },
                ["schemaVersion"] = 39,
                ["panels"] = panels,
            };
        }

        private static string TitleOf(SignalSetPanelDTO panel, IReadOnlyDictionary<long, string> names)
        {
            if (!string.IsNullOrWhiteSpace(panel.Title))
                return panel.Title;
            if (panel.SignalCodes.Count == 0)
                return "Нет сигналов";
            if (panel.SignalCodes.Count > TitleSignals)
                return $"{panel.SignalCodes.Count} сигналов";
            return string.Join(", ", panel.SignalCodes.Select(c => names.TryGetValue(c, out string name) ? name : c.ToString()));
        }

        private static JObject GraphPanel(SignalSetPanelDTO panel) => new JObject
        {
            ["type"] = "timeseries",
            ["targets"] = new JArray(Target("time_series", $@"-- locf тянул бы последнее значение в будущее, когда окно заходит за «сейчас»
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
ORDER BY 1")),
            ["options"] = new JObject
            {
                ["legend"] = new JObject { ["displayMode"] = "list", ["placement"] = "bottom", ["showLegend"] = true },
                ["tooltip"] = new JObject { ["mode"] = "multi", ["sort"] = "none" },
            },
            ["fieldConfig"] = new JObject
            {
                ["defaults"] = new JObject
                {
                    ["custom"] = new JObject
                    {
                        ["lineWidth"] = 2,
                        ["fillOpacity"] = 0,
                        ["showPoints"] = "never",
                        ["spanNulls"] = false,
                        ["lineInterpolation"] = "stepAfter",
                    },
                    ["color"] = new JObject { ["mode"] = "palette-classic" },
                },
                ["overrides"] = new JArray(),
            },
        };

        private static JObject TablePanel(SignalSetPanelDTO panel) => new JObject
        {
            ["type"] = "table",
            ["targets"] = new JArray(Target("table", $@"SELECT s.name AS ""Сигнал"",
       s.mnemocode AS ""Мнемокод"",
       v.value AS ""Значение"",
       v.time AS ""Время""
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
ORDER BY i.position")),
            ["options"] = new JObject { ["showHeader"] = true, ["cellHeight"] = "sm" },
            ["fieldConfig"] = new JObject
            {
                ["defaults"] = new JObject { ["custom"] = new JObject { ["align"] = "auto" } },
                ["overrides"] = new JArray(
                    Override("Значение", "decimals", 2),
                    Override("Время", "unit", "dateTimeAsLocal")),
            },
        };

        private static JObject Target(string format, string sql) => new JObject
        {
            ["refId"] = "A",
            ["datasource"] = DatasourceRef(),
            ["editorMode"] = "code",
            ["rawQuery"] = true,
            ["format"] = format,
            ["rawSql"] = sql.Replace("\r\n", "\n"),
        };

        private static JObject Override(string field, string property, JToken value) => new JObject
        {
            ["matcher"] = new JObject { ["id"] = "byName", ["options"] = field },
            ["properties"] = new JArray(new JObject { ["id"] = property, ["value"] = value }),
        };

        private static JObject DatasourceRef() => new JObject { ["type"] = "grafana-postgresql-datasource", ["uid"] = Datasource };

        private static string GetDir()
        {
            string dir = ConfigurationManager.AppSettings["Grafana.SetsDir"];
            if (string.IsNullOrWhiteSpace(dir))
                return null;

            string moduleDir = Path.GetDirectoryName(typeof(SignalSetDashboards).Assembly.Location);
            return Path.GetFullPath(Path.Combine(moduleDir, dir));
        }
    }
}
