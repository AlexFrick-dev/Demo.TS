using Promatis.Data.NH;
using Promatis.Data.NH.Extensions;
using Promatis.Data.NH.Mappings;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Data.NH
{
    /// <summary>
    /// Маппинг набора сигналов
    /// </summary>
    public sealed class SignalSetMapping : DomainObjectMapping<SignalSet>
    {
        public SignalSetMapping()
        {
            Table(NameBuilder.TableName<SignalSet>());
            Property(x => x.Name, m => m.NotNullable(true));
            Property(x => x.Description);
        }
    }

    /// <summary>
    /// Маппинг панели набора сигналов
    /// </summary>
    public sealed class SignalSetPanelMapping : DomainObjectMapping<SignalSetPanel>
    {
        public SignalSetPanelMapping()
        {
            Table(NameBuilder.TableName<SignalSetPanel>());
            ManyToOne(x => x.SignalSet, m =>
            {
                m.Setup(nameof(SignalSetPanel), nameof(SignalSetPanel.SignalSet));
                m.NotNullable(true);
            });
            Property(x => x.Position, m => m.NotNullable(true));
            Property(x => x.Title);
            Property(x => x.Kind, m => m.NotNullable(true));
            Property(x => x.Width, m => m.NotNullable(true));
            Property(x => x.Height, m => m.NotNullable(true));
        }
    }

    /// <summary>
    /// Маппинг сигнала набора
    /// </summary>
    public sealed class SignalSetItemMapping : DomainObjectMapping<SignalSetItem>
    {
        public SignalSetItemMapping()
        {
            Table(NameBuilder.TableName<SignalSetItem>());
            ManyToOne(x => x.SignalSet, m =>
            {
                m.Setup(nameof(SignalSetItem), nameof(SignalSetItem.SignalSet));
                m.NotNullable(true);
            });
            ManyToOne(x => x.Panel, m => m.Setup(nameof(SignalSetItem), nameof(SignalSetItem.Panel)));
            ManyToOne(x => x.Signal, m =>
            {
                m.Setup(nameof(SignalSetItem), nameof(SignalSetItem.Signal));
                m.NotNullable(true);
            });
            Property(x => x.Position, m => m.NotNullable(true));
        }
    }
}
