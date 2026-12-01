using Ts.OpcUa;

namespace Ts.Api.Services;

/// <summary>
/// Клиент OPC UA модуля.
/// </summary>
public sealed class OpcUaClients
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public OpcUaClient Create()
        => new(Timeout);
}
