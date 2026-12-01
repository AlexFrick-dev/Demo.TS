namespace Ts.Domain;

/// <summary>
/// Шаблон сигналов: по пути и маскам планировщик заводит сигналы с серверов, к которым шаблон применён.
/// </summary>
public class SignalTemplate
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public string Path { get; set; } = "";

    public string? MnemoMask { get; set; }

    public string? NameMask { get; set; }

    public string? DataTypes { get; set; }

    public string? Exclude { get; set; }

    public SignalSettings Settings { get; set; } = new();
}
