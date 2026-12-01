namespace Ts.Domain;

/// <summary>
/// Адрес узла OPC UA, разложенный на поля узла <c>inputs.opcua</c> Telegraf.
/// </summary>
/// <remarks>Понимает <c>nsu=&lt;uri&gt;;&lt;t&gt;=&lt;id&gt;</c> и <c>ns=&lt;индекс&gt;;&lt;t&gt;=&lt;id&gt;</c>, где t — s, i, g или b.</remarks>
public sealed class OpcNodeAddress
{
    public const string FormatHint = "ns=<индекс>;s=<id> или nsu=<uri>;s=<id>";

    private OpcNodeAddress()
    {
    }

    /// <summary>
    /// URI пространства имён; <c>null</c> — задан индекс.
    /// </summary>
    public string? NamespaceUri { get; private init; }

    /// <summary>
    /// Индекс пространства имён; <c>null</c> — задан URI.
    /// </summary>
    public string? NamespaceIndex { get; private init; }

    /// <summary>
    /// Тип идентификатора: s, i, g или b.
    /// </summary>
    public string IdentifierType { get; private init; } = "";

    public string Identifier { get; private init; } = "";

    public static bool TryParse(string? address, out OpcNodeAddress? node)
    {
        node = null;
        if (string.IsNullOrWhiteSpace(address))
            return false;

        // URI может содержать «;» только теоретически — делим по последнему разделителю перед идентификатором
        int separator = address.LastIndexOf(';');
        if (separator < 0)
            return false;

        string ns = address[..separator].Trim();
        string id = address[(separator + 1)..].Trim();
        if (id.Length < 3 || id[1] != '=' || !"sigb".Contains(id[0]))
            return false;

        string? uri = null;
        string? index = null;
        if (ns.StartsWith("nsu="))
            uri = ns[4..];
        else if (ns.StartsWith("ns=") && int.TryParse(ns[3..], out _))
            index = ns[3..];
        else
            return false;

        string identifier = id[2..];
        if (identifier.Length == 0 || (uri ?? index)!.Length == 0)
            return false;

        node = new OpcNodeAddress { NamespaceUri = uri, NamespaceIndex = index, IdentifierType = id[..1], Identifier = identifier };
        return true;
    }
}
