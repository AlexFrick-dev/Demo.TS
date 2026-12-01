namespace Ts.Api.Infrastructure;

/// <summary>
/// Результат операции: успех и текст для пользователя.
/// </summary>
public class OperationResult
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    public static OperationResult Success() => new() { IsSuccess = true };

    public static OperationResult Fail(string message) => new() { Message = message };
}

/// <summary>
/// Результат сохранения: ключ записи и ошибки по полям формы.
/// </summary>
public class SavingResult : OperationResult
{
    public Guid UId { get; set; }

    /// <summary>
    /// Поле DTO → текст ошибки; ошибок нет — <c>null</c>.
    /// </summary>
    public Dictionary<string, string>? ValidationErrors { get; set; }

    public static SavingResult Saved(Guid uid) => new() { IsSuccess = true, UId = uid };

    public static new SavingResult Fail(string message) => new() { Message = message };

    /// <summary>
    /// Пустой результат проверки: успех, пока не добавлена ошибка.
    /// </summary>
    public static SavingResult Valid() => new() { IsSuccess = true };

    /// <summary>
    /// Добавляет ошибку поля; несколько ошибок одного поля — через «; ».
    /// </summary>
    public void AddError(string field, string message)
    {
        IsSuccess = false;
        ValidationErrors ??= [];
        ValidationErrors[field] = ValidationErrors.TryGetValue(field, out string? existing)
            ? existing + "; " + message
            : message;
    }
}
