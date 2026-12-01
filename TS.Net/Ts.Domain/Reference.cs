namespace Ts.Domain;

/// <summary>
/// Справочная запись: код, наименования, срок действия, мнемокод.
/// </summary>
public abstract class Reference
{
    public Guid Id { get; set; }

    public long? Code { get; set; }

    public string? ShortName { get; set; }

    public string Name { get; set; } = "";

    public DateTime? DateFrom { get; set; }

    public DateTime? DateTo { get; set; }

    public int? ExternalId { get; set; }

    public string? MnemoCode { get; set; }

    public bool? IsImmutable { get; set; }
}
