using NHibernate.Mapping.ByCode.Conformist;
using Promatis.Demo.MES.TS.DCA.Domain;

namespace Promatis.Demo.MES.TS.DCA.Data.NH
{
    /// <summary>
    /// Маппинг объекта прослеживания стенда
    /// </summary>
    /// <remarks>Закрывает абстрактный <see cref="Promatis.MES.DCA.Domain.TraceableItemBase"/></remarks>
    public sealed class TraceableItemMapping : SubclassMapping<TraceableItem>
    {
    }
}
