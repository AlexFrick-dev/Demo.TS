using NHibernate.Mapping.ByCode.Conformist;
using Promatis.Data.NH.Extensions;
using Promatis.Demo.MES.TS.DCA.Domain;

namespace Promatis.Demo.MES.TS.DCA.Data.NH
{
    /// <summary>
    /// Маппинг технологического параметра стенда
    /// </summary>
    public sealed class TechnologicalParameterMapping : SubclassMapping<TechnologicalParameter>
    {
        public TechnologicalParameterMapping()
        {
            ManyToOne(x => x.UnitMeasure, m => m.Setup("TechnologicalParameter", nameof(TechnologicalParameter.UnitMeasure)));
        }
    }
}
