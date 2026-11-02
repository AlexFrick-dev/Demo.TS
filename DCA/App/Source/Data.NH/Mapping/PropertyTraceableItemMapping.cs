namespace Promatis.Demo.MES.TS.DCA.Data.NH
{
    /// <summary>
    /// Маппинг свойств объекта прослеживания
    /// </summary>
    /// <remarks>
    /// Закрывает обобщённый маппинг свойств для <see cref="Promatis.MES.Domain.TraceableItemBase"/>:
    /// без него пакетный маппинг объекта прослеживания ссылается на незамапленный класс
    /// </remarks>
    public sealed class PropertyTraceableItemMapping : Promatis.Data.NH.Mappings.PropertyMapping<Promatis.MES.Domain.TraceableItemBase>
    {
    }
}
