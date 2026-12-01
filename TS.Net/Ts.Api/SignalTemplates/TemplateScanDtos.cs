using System.Text.Json.Serialization;
using Ts.Api.Controllers;

namespace Ts.Api.SignalTemplates;

/// <summary>
/// Решение обхода по узлу или сигналу.
/// </summary>
public enum TemplateScanStatus
{
    /// <summary>Новый узел — шаблон заведёт сигнал</summary>
    Create = 0,

    /// <summary>Сигнал шаблона изменится</summary>
    Update = 1,

    /// <summary>Сигнал шаблона без изменений</summary>
    Same = 2,

    /// <summary>Узел заведён вручную — шаблон его не трогает</summary>
    Manual = 3,

    /// <summary>Узел принадлежит другому шаблону</summary>
    OtherTemplate = 4,

    /// <summary>Узел заводит шаблон выше по порядку</summary>
    Claimed = 5,

    /// <summary>Мнемокод занят или не годится — узел пропускается</summary>
    Conflict = 6,

    /// <summary>Шаблон больше не ловит узел — сигнал станет ручным</summary>
    Unbind = 7,
}

public class TemplateScanDto
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    /// <summary>
    /// Изменения записаны в справочник.
    /// </summary>
    public bool Applied { get; set; }

    public string? ServerName { get; set; }

    public List<TemplateScanRowDto> Rows { get; set; } = [];

    /// <summary>
    /// Уровни мнемокода, которые получат описание от шаблона.
    /// </summary>
    public List<TemplateLevelDto> Levels { get; set; } = [];

    public long ElapsedMs { get; set; }
}

public class TemplateLevelDto
{
    public string MnemoCode { get; set; } = "";

    public string Name { get; set; } = "";

    /// <summary>
    /// Текущее описание; нового уровня — <c>null</c>.
    /// </summary>
    public string? OldName { get; set; }
}

public class TemplateScanRowDto
{
    public TemplateScanStatus Status { get; set; }

    public Guid TemplateUId { get; set; }

    public string? TemplateName { get; set; }

    /// <summary>
    /// BrowseName от Objects через /.
    /// </summary>
    public string? Path { get; set; }

    public string? Address { get; set; }

    public string? MnemoCode { get; set; }

    public string? Name { get; set; }

    public int Period { get; set; }

    /// <summary>
    /// Сигнал справочника на этом узле; новый узел — <c>null</c>.
    /// </summary>
    public Guid? SignalUId { get; set; }

    public string? Note { get; set; }

    /// <summary>
    /// Описания уровней мнемокода от шаблона — для плана уровней.
    /// </summary>
    [JsonIgnore]
    public Dictionary<string, string> LevelNames { get; set; } = [];
}

public class SignalTemplatePreviewDto
{
    public SignalTemplateDto? Template { get; set; }

    public Guid ServerUId { get; set; }
}
