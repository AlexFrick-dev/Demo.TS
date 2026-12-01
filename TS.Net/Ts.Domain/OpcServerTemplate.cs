namespace Ts.Domain;

/// <summary>
/// Шаблон, применённый к серверу OPC UA.
/// </summary>
public class OpcServerTemplate
{
    public Guid Id { get; set; }

    public Guid OpcServerId { get; set; }

    public OpcServer OpcServer { get; set; } = null!;

    public Guid TemplateId { get; set; }

    public SignalTemplate Template { get; set; } = null!;

    public int Position { get; set; }
}
