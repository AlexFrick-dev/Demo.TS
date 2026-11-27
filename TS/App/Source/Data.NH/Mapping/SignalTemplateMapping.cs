using Promatis.Data.NH;
using Promatis.Data.NH.Extensions;
using Promatis.Data.NH.Mappings;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Data.NH
{
    /// <summary>
    /// Маппинг шаблона сигналов; настройки сигнала — столбцы той же таблицы
    /// </summary>
    public sealed class SignalTemplateMapping : DomainObjectMapping<SignalTemplate>
    {
        public SignalTemplateMapping()
        {
            Table(NameBuilder.TableName<SignalTemplate>());
            Property(x => x.Name, m => m.NotNullable(true));
            Property(x => x.Path, m => m.NotNullable(true));
            Property(x => x.MnemoMask);
            Property(x => x.NameMask);
            Property(x => x.DataTypes);
            Property(x => x.Exclude);
            Component(x => x.Settings, c =>
            {
                c.Property(x => x.Period, m =>
                {
                    m.Column("period");
                    m.NotNullable(true);
                });
                c.Property(x => x.PeriodFromNode, m =>
                {
                    m.Column("periodfromnode");
                    m.NotNullable(true);
                });
            });
        }
    }

    /// <summary>
    /// Маппинг шаблона, применённого к серверу
    /// </summary>
    public sealed class OpcServerTemplateMapping : DomainObjectMapping<OpcServerTemplate>
    {
        public OpcServerTemplateMapping()
        {
            Table(NameBuilder.TableName<OpcServerTemplate>());
            ManyToOne(x => x.OpcServer, m =>
            {
                m.Setup(nameof(OpcServerTemplate), nameof(OpcServerTemplate.OpcServer));
                m.NotNullable(true);
            });
            ManyToOne(x => x.Template, m =>
            {
                m.Setup(nameof(OpcServerTemplate), nameof(OpcServerTemplate.Template));
                m.NotNullable(true);
            });
            Property(x => x.Position, m => m.NotNullable(true));
        }
    }
}
