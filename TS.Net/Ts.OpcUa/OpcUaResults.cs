namespace Ts.OpcUa;

/// <summary>
/// Узел, найденный обходом по уровням шаблона.
/// </summary>
public class OpcUaFoundNode
{
    public OpcUaNode Node { get; set; } = new();

    /// <summary>
    /// BrowseName от Objects до узла.
    /// </summary>
    public string[] Path { get; set; } = [];

    /// <summary>
    /// NodeId с индексом пространства имён (<c>ns=…</c>) — как его знает сервер сейчас.
    /// </summary>
    public string IndexedNodeId { get; set; } = "";
}

/// <summary>
/// Сведения о сервере OPC UA из проверки соединения.
/// </summary>
public class OpcUaServerInfo
{
    public string? ProductName { get; set; }

    public string? SoftwareVersion { get; set; }

    public string? State { get; set; }

    public string? SecurityPolicy { get; set; }

    public string? SecurityMode { get; set; }
}

/// <summary>
/// Прочитанное значение узла.
/// </summary>
public class OpcUaTagValue
{
    public string? Value { get; set; }

    public string? DataType { get; set; }

    public bool IsGood { get; set; }

    public string? Status { get; set; }

    public DateTime? SourceTimestamp { get; set; }
}
