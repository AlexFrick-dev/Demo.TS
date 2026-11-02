using System.Web.Http;
using Promatis.Controllers;
using Promatis.Controllers.Interface;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.DCA.Controllers
{
    /// <summary>
    /// Базовый контроллер справочников стенда
    /// </summary>
    /// <remarks>
    /// Стенд без авторизации — снимает <c>[Authorize]</c> базового <see cref="ApiControllerBase"/>.
    /// Удаление используемой записи — 409 вместо 500.
    /// </remarks>
    [AllowAnonymous]
    [ReferenceInUseFilter]
    public abstract class StandControllerBase<TEntity, TDTO> : ControllerBase<TEntity, TDTO>
        where TEntity : DomainObject
        where TDTO : DTOBase, new()
    {
    }
}
