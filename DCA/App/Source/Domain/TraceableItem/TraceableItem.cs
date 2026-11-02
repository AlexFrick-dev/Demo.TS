namespace Promatis.Demo.MES.TS.DCA.Domain
{
    /// <summary>
    /// Объект прослеживания стенда
    /// </summary>
    /// <remarks>Закрывает абстрактный пакетный тип: NHibernate требует замапленного наследника</remarks>
    public class TraceableItem : Promatis.MES.DCA.Domain.TraceableItemBase
    {
        protected TraceableItem()
        {
        }
    }
}
