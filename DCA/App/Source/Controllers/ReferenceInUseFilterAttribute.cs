using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Web.Http.Filters;
using Npgsql;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Превращает нарушение внешнего ключа в ответ 409 «запись используется»
    /// </summary>
    /// <remarks>Удаление справочника, на который ссылаются, иначе даёт 500 с трассировкой</remarks>
    public sealed class ReferenceInUseFilterAttribute : ExceptionFilterAttribute
    {
        private const string ForeignKeyViolation = "23503";

        /// <summary>
        /// Где используется запись — по таблице, которая на неё ссылается
        /// </summary>
        private static readonly Dictionary<string, string> UsedIn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["operation"] = "операциях",
            ["operationvalue"] = "значениях операций",
            ["technologicaloperation"] = "дочерних технологических операциях",
            ["technologicaloperationparameter"] = "параметрах технологических операций",
            ["technologicaloperationunit"] = "технологических операциях на подразделениях",
            ["technologicalparameter"] = "технологических параметрах",
            ["technologicalparametercalcmethod"] = "методах расчёта",
            ["technologicalparametervalue"] = "значениях технологических параметров",
            ["traceableitem"] = "объектах прослеживания",
            ["unit"] = "подразделениях",
            ["unitrelation"] = "связях подразделений",
        };

        /// <inheritdoc />
        public override void OnException(HttpActionExecutedContext context)
        {
            PostgresException pg = FindPostgresException(context.Exception);
            if (pg == null || pg.SqlState != ForeignKeyViolation)
                return;

            // При удалении TableName — таблица, которая ссылается на удаляемую запись.
            string message = pg.TableName != null && UsedIn.TryGetValue(pg.TableName, out string place)
                ? $"Нельзя удалить: запись используется в {place}"
                : "Нельзя удалить: запись используется";

            context.Response = context.Request.CreateResponse(HttpStatusCode.Conflict, new { Message = message });
        }

        private static PostgresException FindPostgresException(Exception exception)
        {
            for (Exception e = exception; e != null; e = e.InnerException)
            {
                if (e is PostgresException pg)
                    return pg;
            }

            return null;
        }
    }
}
