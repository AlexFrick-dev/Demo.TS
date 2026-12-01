using Ts.OpcUa;

namespace Ts.Api.Services;

/// <summary>
/// Клиент OPC UA модуля с настройками из конфигурации.
/// </summary>
/// <remarks>
/// <c>OpcUa:HostAliases</c> — подмена хоста адреса сервера: имя из справочника → имя, по которому сервер виден модулю
/// (<c>simulator</c> → <c>localhost</c>, когда сервер в docker-сети агента сбора).
/// </remarks>
public sealed class OpcUaClients(IConfiguration configuration)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public OpcUaClient Create()
        => new(Timeout, OpcUaClient.HostAliases(
            configuration.GetSection("OpcUa:HostAliases").GetChildren().Select(x => KeyValuePair.Create(x.Key, x.Value))));
}
