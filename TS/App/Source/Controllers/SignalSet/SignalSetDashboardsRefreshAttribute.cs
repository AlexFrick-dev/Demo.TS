using System;
using System.Web.Http.Filters;
using Promatis.Core.Logging;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Перезаписывает дашборды наборов сигналов после изменения наборов или сигналов
    /// </summary>
    /// <remarks>
    /// Вешается на контроллеры с <c>Save</c> и <c>Remove</c>: у наборов меняется раскладка, у сигналов — имена
    /// в заголовках панелей. Ошибка записи не роняет ответ: изменение уже закоммичено.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class SignalSetDashboardsRefreshAttribute : ActionFilterAttribute
    {
        /// <inheritdoc />
        public override void OnActionExecuted(HttpActionExecutedContext context)
        {
            string action = context.ActionContext.ActionDescriptor.ActionName;
            if (context.Exception != null || action != "Save" && action != "Remove")
                return;

            try
            {
                SignalSetDashboards.Write();
            }
            catch (Exception ex)
            {
                Resolve<ILogger>().Error(ex, "Не удалось записать дашборды наборов сигналов");
            }
        }
    }
}
