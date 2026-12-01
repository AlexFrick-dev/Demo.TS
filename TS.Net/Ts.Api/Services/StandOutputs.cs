using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Ts.Api.Services;

/// <summary>
/// Что модуль строит из справочника для контейнеров стенда.
/// </summary>
[Flags]
public enum StandOutput
{
    /// <summary>Файл входов Telegraf: сигналы и серверы</summary>
    TelegrafInputs = 1,

    /// <summary>Дашборды наборов сигналов: раскладка наборов и имена сигналов</summary>
    Dashboards = 2,

    All = TelegrafInputs | Dashboards,
}

/// <summary>
/// Перезапись файлов стенда после изменения справочника. Сбой записи пишется в журнал и не отменяет изменение.
/// </summary>
public sealed class StandOutputs(TelegrafInputs telegraf, SignalSetDashboards dashboards, ILogger<StandOutputs> logger)
{
    public async Task RefreshAsync(StandOutput outputs, CancellationToken cancellationToken = default)
    {
        if (outputs.HasFlag(StandOutput.TelegrafInputs))
        {
            try
            {
                string? path = await telegraf.WriteAsync(cancellationToken);
                if (path == null)
                    logger.LogWarning("Telegraf:InputsFile не задан — файл входов Telegraf не пишется");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Не удалось записать файл входов Telegraf");
            }
        }

        if (outputs.HasFlag(StandOutput.Dashboards))
        {
            try
            {
                string? dir = await dashboards.WriteAsync(cancellationToken);
                if (dir == null)
                    logger.LogWarning("Grafana:SetsDir не задан — дашборды наборов сигналов не пишутся");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Не удалось записать дашборды наборов сигналов");
            }
        }
    }
}

/// <summary>
/// После успешных <c>Save</c> и <c>Remove</c> контроллера перезаписывает файлы стенда.
/// </summary>
/// <remarks>Файлы строятся из базы целиком, поэтому перезапись после отказа проверки безвредна.</remarks>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RefreshStandAttribute(StandOutput outputs) : Attribute, IFilterFactory
{
    public bool IsReusable => true;

    public IFilterMetadata CreateInstance(IServiceProvider serviceProvider)
        => new Filter(outputs, serviceProvider.GetRequiredService<StandOutputs>());

    private sealed class Filter(StandOutput outputs, StandOutputs stand) : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            ActionExecutedContext executed = await next();
            string? action = context.RouteData.Values["action"] as string;
            if (executed.Exception == null && action is "Save" or "Remove")
                await stand.RefreshAsync(outputs);
        }
    }
}
