namespace Ts.Domain;

/// <summary>
/// Набор сигналов: по нему модуль генерирует дашборд Grafana.
/// </summary>
public class SignalSet
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }
}
