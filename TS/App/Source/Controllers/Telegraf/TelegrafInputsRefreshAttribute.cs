using System;
using System.Web.Http.Filters;
using Promatis.Core.Logging;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Перезаписывает файл входов Telegraf после изменения сигналов или серверов OPC UA
    /// </summary>
    /// <remarks>
    /// Вешается на <c>Save</c> и <c>Remove</c>. Файл строится из базы целиком, поэтому перезапись после
    /// отказа валидации безвредна. Ошибка записи файла не роняет ответ: изменение уже закоммичено.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TelegrafInputsRefreshAttribute : ActionFilterAttribute
    {
        /// <inheritdoc />
        public override void OnActionExecuted(HttpActionExecutedContext context)
        {
            string action = context.ActionContext.ActionDescriptor.ActionName;
            if (context.Exception != null || action != "Save" && action != "Remove")
                return;

            try
            {
                TelegrafInputs.Write();
            }
            catch (Exception ex)
            {
                Resolve<ILogger>().Error(ex, "Не удалось записать файл входов Telegraf");
            }
        }
    }
}
