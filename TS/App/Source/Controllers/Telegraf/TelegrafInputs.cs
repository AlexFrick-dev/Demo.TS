using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Файл входов агента сбора (Telegraf) по справочнику сигналов
    /// </summary>
    /// <remarks>
    /// Telegraf читает файл из смонтированной папки и перечитывает по изменению (<c>--watch-config poll</c>),
    /// поэтому стартует и без модуля TS — по последнему записанному файлу.
    /// appSettings <c>Telegraf.InputsFile</c> — путь к файлу, относительный — от папки модуля; пусто — файл не пишется.
    /// </remarks>
    public static class TelegrafInputs
    {
        /// <summary>
        /// Самый частый publishing interval подписки, мс: точки несут время источника, слать пачки чаще незачем
        /// </summary>
        private const int MinPublishingInterval = 1000;

        /// <summary>
        /// Узлов в одной подписке: каждая секция — свой клиент со своим потоком публикаций,
        /// одна большая подписка упирается в пропускную способность публикации и переполняет очереди узлов
        /// </summary>
        private const int MaxNodesPerSubscription = 500;

        /// <summary>
        /// Уведомлений на одну отправку подписки: сервер ограничивает их число в ответе на публикацию,
        /// не влезшие ждут следующей отправки, хвост копится и переполняет очереди узлов
        /// </summary>
        private const int MaxNotificationsPerPublish = 500;

        private static readonly object Sync = new object();

        /// <summary>
        /// Текст файла входов: подписка <c>inputs.opcua_listener</c> на пару «сервер + период», узел на сигнал
        /// </summary>
        /// <remarks>
        /// Период сигнала — sampling interval: сервер проверяет значение с этим периодом и присылает только изменения.
        /// Изменения копятся в очереди узла до отправки пачки раз в publishing interval.
        /// Имя узла — ключ ряда сигнала: под ним starlark статической части пишет точку в <c>signalvalue</c>.
        /// </remarks>
        public static string Build()
        {
            List<Signal> signals;
            Dictionary<Guid, OpcServer> servers;
            using (UnitOfWork.StartReadOnly())
            {
                // Серверы — одним запросом: ленивая загрузка по сигналу на тысячах сигналов даёт запрос на каждый
                servers = Resolve<IRepository<OpcServer>>().Query.ToList().ToDictionary(x => x.UId);

                DateTime now = DateTime.Now;
                signals = Resolve<IRepository<Signal>>().Query
                    .Where(x => x.DateTo == null || x.DateTo > now)
                    .OrderBy(x => x.OpcServer.Name)
                    .ThenBy(x => x.Period)
                    .ThenBy(x => x.MnemoCode)
                    .ToList();
            }

            var text = new StringBuilder()
                .AppendLine("# Входы агента сбора. Генерирует модуль TS из справочника сигналов —")
                .AppendLine("# не править: файл перезаписывается при старте модуля и изменении сигналов или серверов.")
                .AppendLine($"# {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            if (signals.Count == 0)
                return text.AppendLine("# Сигналов нет.").ToString();

            // Группировка по UId: UId прокси сервера читается без загрузки, а сами прокси одного сервера могут различаться
            foreach (IGrouping<(Guid ServerUId, int Period), Signal> group in signals.GroupBy(x => (x.OpcServer.UId, x.Period)))
            {
                OpcServer server = servers[group.Key.ServerUId];
                int period = group.Key.Period;
                int publishing = Math.Max(period, MinPublishingInterval);

                // Изменений за одну отправку — publishing / sampling; очередь впятеро больше, чтобы пережить
                // задержку публикации до ~5 отправок, но не меньше умолчания OPC UA
                int queueSize = Math.Max(10, 5 * publishing / period);

                // Узел даёт до publishing / sampling уведомлений за отправку: для 100 мс — 10, подписка — 50 узлов
                int nodesPerSubscription = Math.Max(1, Math.Min(MaxNodesPerSubscription, MaxNotificationsPerPublish * period / publishing));

                List<Signal>[] parts = group
                    .Select((signal, index) => (signal, index))
                    .GroupBy(x => x.index / nodesPerSubscription, x => x.signal)
                    .Select(x => x.ToList())
                    .ToArray();

                for (int part = 0; part < parts.Length; part++)
                {
                    AppendSubscription(text, server, period, publishing, queueSize, parts[part], $"{part + 1}/{parts.Length}");
                }
            }

            return text.ToString();
        }

        /// <summary>
        /// Секция <c>inputs.opcua_listener</c> — одна подписка на сервере
        /// </summary>
        private static void AppendSubscription(StringBuilder text, OpcServer server, int period, int publishing, int queueSize, List<Signal> section, string part)
        {
            text.AppendLine()
                .AppendLine($"# {server.Name}, {period} мс, часть {part}")
                .AppendLine("[[inputs.opcua_listener]]")
                // Недоступный сервер не роняет агент: вход переподключается, остальные собирают
                .AppendLine("  startup_error_behavior = \"retry\"")
                .AppendLine($"  endpoint = {Quote(server.Endpoint)}")
                .AppendLine($"  subscription_interval = \"{publishing}ms\"")
                .AppendLine("  security_policy = \"None\"")
                .AppendLine("  security_mode = \"None\"")
                .AppendLine("  auth_method = \"Anonymous\"")
                .AppendLine("  timestamp = \"source\"");

            foreach (Signal signal in section)
            {
                text.AppendLine();
                if (!OpcNodeAddress.TryParse(signal.Address, out OpcNodeAddress node))
                {
                    text.AppendLine($"  # {signal.MnemoCode}: адрес не разобран — {signal.Address}");
                    continue;
                }

                text.AppendLine($"  # {signal.MnemoCode}")
                    .AppendLine("  [[inputs.opcua_listener.nodes]]")
                    .AppendLine($"    name = {Quote(signal.Code.ToString())}")
                    .AppendLine(node.NamespaceUri != null
                        ? $"    namespace_uri = {Quote(node.NamespaceUri)}"
                        : $"    namespace = {Quote(node.NamespaceIndex)}")
                    .AppendLine($"    identifier_type = {Quote(node.IdentifierType)}")
                    .AppendLine($"    identifier = {Quote(node.Identifier)}")
                    .AppendLine("    [inputs.opcua_listener.nodes.monitoring_params]")
                    .AppendLine($"      sampling_interval = \"{period}ms\"")
                    .AppendLine($"      queue_size = {queueSize}")
                    .AppendLine("      discard_oldest = true");
            }
        }

        /// <summary>
        /// Перезаписывает файл входов атомарно: временный файл рядом и замена
        /// </summary>
        /// <returns>Полный путь к файлу; <c>null</c> — путь не настроен</returns>
        public static string Write()
        {
            string path = GetPath();
            if (path == null)
                return null;

            string content = Build();

            lock (Sync)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));

                string temp = path + ".tmp";
                File.WriteAllText(temp, content, new UTF8Encoding(false));

                if (File.Exists(path))
                    File.Replace(temp, path, null);
                else
                    File.Move(temp, path);
            }

            return path;
        }

        private static string GetPath()
        {
            string path = ConfigurationManager.AppSettings["Telegraf.InputsFile"];
            if (string.IsNullOrWhiteSpace(path))
                return null;

            string moduleDir = Path.GetDirectoryName(typeof(TelegrafInputs).Assembly.Location);
            return Path.GetFullPath(Path.Combine(moduleDir, path));
        }

        /// <summary>
        /// Строка TOML в двойных кавычках
        /// </summary>
        private static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
