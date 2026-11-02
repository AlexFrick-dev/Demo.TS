using Promatis.Data.NH;
using Promatis.Data.NH.Extensions;
using Promatis.Data.NH.Mappings;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Data.NH
{
    /// <summary>
    /// Маппинг измерения
    /// </summary>
    public sealed class MeasurementMapping : DomainObjectMapping<Measurement>
    {
        public MeasurementMapping()
        {
            Table(NameBuilder.TableName<Measurement>());
            Property(x => x.UnitCode, m => m.NotNullable(true));
            Property(x => x.UnitName);
            Property(x => x.OperationCode, m => m.NotNullable(true));
            Property(x => x.OperationName);
            Property(x => x.ParameterCode, m => m.NotNullable(true));
            Property(x => x.ParameterName);
            Property(x => x.UnitMeasure);
            Property(x => x.CalculationMethod, m => m.NotNullable(true));
            ManyToOne(x => x.Signal, m => m.Setup(nameof(Measurement), nameof(Measurement.Signal)));
        }
    }
}
