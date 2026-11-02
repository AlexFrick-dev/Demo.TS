using Promatis.Data.NH;
using Promatis.Data.NH.Mappings;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Data.NH
{
    /// <summary>
    /// Маппинг сервера OPC UA
    /// </summary>
    public sealed class OpcServerMapping : ReferenceBaseMapping<OpcServer>
    {
        public OpcServerMapping()
        {
            Table(NameBuilder.TableName<OpcServer>());
            Property(x => x.Endpoint, m => m.NotNullable(true));
        }
    }
}
