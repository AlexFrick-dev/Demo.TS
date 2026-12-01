using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Npgsql;

namespace Ts.Api.Infrastructure;

/// <summary>
/// Ошибка контроллера → ответ <c>{ Message }</c>, который UI показывает пользователю.
/// </summary>
/// <remarks>
/// Нарушение внешнего ключа (удаление записи, на которую ссылаются) — 409 «запись используется»; остальное — 500 без трассировки.
/// </remarks>
public sealed class ApiExceptionFilter(ILogger<ApiExceptionFilter> logger) : IExceptionFilter
{
    private const string ForeignKeyViolation = "23503";

    /// <summary>
    /// Где используется запись — по таблице, которая на неё ссылается.
    /// </summary>
    private static readonly Dictionary<string, string> UsedIn = new(StringComparer.OrdinalIgnoreCase)
    {
        ["signal"] = "сигналах",
        ["measurement"] = "измерениях",
    };

    public void OnException(ExceptionContext context)
    {
        PostgresException? pg = FindPostgresException(context.Exception);
        if (pg?.SqlState == ForeignKeyViolation)
        {
            string message = pg.TableName != null && UsedIn.TryGetValue(pg.TableName, out string? place)
                ? $"Нельзя удалить: запись используется в {place}"
                : "Нельзя удалить: запись используется";
            context.Result = new ConflictObjectResult(new { Message = message });
            context.ExceptionHandled = true;
            return;
        }

        logger.LogError(context.Exception, "Ошибка запроса {Path}", context.HttpContext.Request.Path);
        context.Result = new ObjectResult(new { Message = context.Exception.Message }) { StatusCode = StatusCodes.Status500InternalServerError };
        context.ExceptionHandled = true;
    }

    private static PostgresException? FindPostgresException(Exception? exception)
    {
        for (Exception? e = exception; e != null; e = e.InnerException)
        {
            if (e is PostgresException pg)
                return pg;
        }

        return null;
    }
}
