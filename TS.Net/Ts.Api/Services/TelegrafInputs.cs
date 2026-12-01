using System.Text;
using Microsoft.EntityFrameworkCore;
using Ts.Data;
using Ts.Domain;

namespace Ts.Api.Services;

/// <summary>
/// Файл входов агента сбора (Telegraf) по справочнику сигналов.
/// </summary>
/// <remarks>
/// Telegraf читает файл из смонтированной папки и перечитывает по изменению (<c>--watch-config poll</c>),
/// поэтому стартует и без модуля TS — по последнему записанному файлу.
/// Конфигурация <c>Telegraf:InputsFile</c> — путь к файлу, относительный — от папки модуля; пусто — файл не пишется.
/// </remarks>
public sealed class TelegrafInputs(IServiceScopeFactory scopes, IConfiguration configuration, IHostEnvironment environment)
{
    /// <summary>
    /// Самый частый publishing interval подписки, мс: точки несут время источника, слать пачки чаще незачем.
    /// </summary>
    private const int MinPublishingInterval = 1000;

    /// <summary>
    /// Узлов в одной подписке: каждая секция — свой клиент со своим потоком публикаций,
    /// одна большая подписка упирается в пропускную способность публикации и переполняет очереди узлов.
    /// </summary>
    private const int MaxNodesPerSubscription = 500;

    /// <summary>
    /// Уведомлений на одну отправку подписки: сервер ограничивает их число в ответе на публикацию,
    /// не влезшие ждут следующей отправки, хвост копится и переполняет очереди узлов.
    /// </summary>
    private const int MaxNotificationsPerPublish = 500;

    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Полный путь к файлу; <c>null</c> — путь не настроен.
    /// </summary>
    public string? FilePath => StandFiles.Resolve(configuration, environment, "Telegraf:InputsFile");

    /// <summary>
    /// Текст файла входов: подписка <c>inputs.opcua_listener</c> на пару «сервер + период», узел на сигнал.
    /// </summary>
    /// <remarks>
    /// Период сигнала — sampling interval: сервер проверяет значение с этим периодом и присылает только изменения.
    /// Изменения копятся в очереди узла до отправки пачки раз в publishing interval.
    /// Имя узла — ключ ряда сигнала: под ним starlark статической части пишет точку в <c>signalvalue</c>.
    /// </remarks>
    public async Task<string> BuildAsync(CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TsDbContext>();
        DateTime now = DateTime.Now;
        List<Signal> signals = await db.Signals.AsNoTracking()
            .Include(x => x.OpcServer)
            .Where(x => x.DateTo == null || x.DateTo > now)
            .OrderBy(x => x.OpcServer.Name)
            .ThenBy(x => x.Period)
            .ThenBy(x => x.MnemoCode)
            .ToListAsync(cancellationToken);

        var text = new StringBuilder()
            .AppendLine("# Входы агента сбора. Генерирует модуль TS из справочника сигналов —")
            .AppendLine("# не править: файл перезаписывается при старте модуля и изменении сигналов или серверов.")
            .AppendLine($"# {now:yyyy-MM-dd HH:mm:ss}");
        if (signals.Count == 0)
            return text.AppendLine("# Сигналов нет.").ToString();

        foreach (IGrouping<(Guid ServerId, int Period), Signal> group in signals.GroupBy(x => (x.OpcServerId, x.Period)))
        {
            OpcServer server = group.First().OpcServer;
            int period = group.Key.Period;
            int publishing = Math.Max(period, MinPublishingInterval);
            // Изменений за одну отправку — publishing / sampling; очередь впятеро больше, чтобы пережить
            // задержку публикации до ~5 отправок, но не меньше умолчания OPC UA
            int queueSize = Math.Max(10, 5 * publishing / period);
            // Узел даёт до publishing / sampling уведомлений за отправку: для 100 мс — 10, подписка — 50 узлов
            int nodesPerSubscription = Math.Max(1, Math.Min(MaxNodesPerSubscription, MaxNotificationsPerPublish * period / publishing));
            Signal[][] parts = group.Chunk(nodesPerSubscription).ToArray();
            for (int part = 0; part < parts.Length; part++)
                AppendSubscription(text, server, period, publishing, queueSize, parts[part], $"{part + 1}/{parts.Length}");
        }

        return text.ToString();
    }

    /// <summary>
    /// Перезаписывает файл входов.
    /// </summary>
    /// <returns>Полный путь к файлу; <c>null</c> — путь не настроен</returns>
    public async Task<string?> WriteAsync(CancellationToken cancellationToken = default)
    {
        string? path = FilePath;
        if (path == null)
            return null;

        // Под замком и построение, и запись: иначе файл старого состояния может лечь поверх нового
        await _gate.WaitAsync(cancellationToken);
        try
        {
            StandFiles.WriteAtomic(path, await BuildAsync(cancellationToken));
        }
        finally
        {
            _gate.Release();
        }

        return path;
    }

    /// <summary>
    /// Секция <c>inputs.opcua_listener</c> — одна подписка на сервере.
    /// </summary>
    private static void AppendSubscription(StringBuilder text, OpcServer server, int period, int publishing, int queueSize,
        IEnumerable<Signal> section, string part)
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
            if (!OpcNodeAddress.TryParse(signal.Address, out OpcNodeAddress? node))
            {
                text.AppendLine($"  # {signal.MnemoCode}: адрес не разобран — {signal.Address}");
                continue;
            }

            text.AppendLine($"  # {signal.MnemoCode}")
                .AppendLine("  [[inputs.opcua_listener.nodes]]")
                .AppendLine($"    name = {Quote(signal.Code.ToString()!)}")
                .AppendLine(node!.NamespaceUri != null
                    ? $"    namespace_uri = {Quote(node.NamespaceUri)}"
                    : $"    namespace = {Quote(node.NamespaceIndex!)}")
                .AppendLine($"    identifier_type = {Quote(node.IdentifierType)}")
                .AppendLine($"    identifier = {Quote(node.Identifier)}")
                .AppendLine("    [inputs.opcua_listener.nodes.monitoring_params]")
                .AppendLine($"      sampling_interval = \"{period}ms\"")
                .AppendLine($"      queue_size = {queueSize}")
                .AppendLine("      discard_oldest = true");
        }
    }

    /// <summary>
    /// Строка TOML в двойных кавычках.
    /// </summary>
    private static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
