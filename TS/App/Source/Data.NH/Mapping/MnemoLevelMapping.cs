using Promatis.Data.NH;
using Promatis.Data.NH.Mappings;
using Promatis.Demo.MES.TS.TS.Domain;

namespace Promatis.Demo.MES.TS.TS.Data.NH
{
    /// <summary>
    /// Маппинг уровня мнемокода
    /// </summary>
    public sealed class MnemoLevelMapping : ReferenceBaseMapping<MnemoLevel>
    {
        public MnemoLevelMapping()
        {
            Table(NameBuilder.TableName<MnemoLevel>());
        }
    }
}
