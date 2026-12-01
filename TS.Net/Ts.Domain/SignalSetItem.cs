namespace Ts.Domain;

/// <summary>
/// Сигнал в наборе; <see cref="PanelId"/> = <c>null</c> — сигнал в наборе, но не на панели.
/// </summary>
public class SignalSetItem
{
    public Guid Id { get; set; }

    public Guid SignalSetId { get; set; }

    public SignalSet SignalSet { get; set; } = null!;

    public Guid? PanelId { get; set; }

    public SignalSetPanel? Panel { get; set; }

    public Guid SignalId { get; set; }

    public Signal Signal { get; set; } = null!;

    public int Position { get; set; }
}
