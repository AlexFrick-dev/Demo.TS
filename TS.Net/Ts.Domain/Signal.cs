namespace Ts.Domain;

/// <summary>
/// Сигнал: тег сервера OPC UA. <see cref="Reference.Code"/> — ключ ряда в <c>signalvalue</c>.
/// </summary>
public class Signal : Reference
{
    public Guid OpcServerId { get; set; }

    public OpcServer OpcServer { get; set; } = null!;

    public string Address { get; set; } = "";

    public string? StateMappingsJson { get; set; }

    /// <summary>
    /// Период опроса, мс.
    /// </summary>
    public int Period { get; set; }

    /// <summary>
    /// Шаблон, которым создан сигнал; <c>null</c> — сигнал заведён вручную.
    /// </summary>
    public Guid? TemplateId { get; set; }

    public SignalTemplate? Template { get; set; }
}
