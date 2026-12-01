namespace Ts.Domain;

/// <summary>
/// Панель дашборда набора сигналов.
/// </summary>
public class SignalSetPanel
{
    /// <summary>
    /// Ширина сетки дашборда Grafana.
    /// </summary>
    public const int GridWidth = 24;

    public Guid Id { get; set; }

    public Guid SignalSetId { get; set; }

    public SignalSet SignalSet { get; set; } = null!;

    public int Position { get; set; }

    public string? Title { get; set; }

    public SignalSetPanelKind Kind { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public int? X { get; set; }

    public int? Y { get; set; }
}
