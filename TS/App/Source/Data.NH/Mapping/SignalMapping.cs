using Promatis.Data.NH;
using Promatis.Data.NH.Extensions;
using Promatis.Data.NH.Mappings;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Data.NH
{
    /// <summary>
    /// Маппинг сигнала
    /// </summary>
    public sealed class SignalMapping : ReferenceBaseMapping<Signal>
    {
        public SignalMapping()
        {
            Table(NameBuilder.TableName<Signal>());
            ManyToOne(x => x.OpcServer, m =>
            {
                m.Setup(nameof(Signal), nameof(Signal.OpcServer));
                m.NotNullable(true);
            });
            Property(x => x.Address, m => m.NotNullable(true));
            Property(x => x.Period, m => m.NotNullable(true));
            ManyToOne(x => x.Template, m => m.Setup(nameof(Signal), nameof(Signal.Template)));
        }
    }
}
