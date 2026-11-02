using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Уровень мнемокода — русское название узла дерева сигналов
    /// </summary>
    /// <remarks>
    /// <see cref="ReferenceBase.MnemoCode"/> — путь уровня от корня: <c>WBF.ZONE01</c>;
    /// <see cref="ReferenceBase.Name"/> — название последнего сегмента пути: «Зона 1».
    /// Ключ — путь, а не сегмент: один сегмент в разных местах значит разное (<c>NET.SW01.P01</c> — порт,
    /// <c>SHOP.CLIMATE.P01</c> — точка замера). Сигналы на уровень не ссылаются — связь по префиксу мнемокода.
    /// </remarks>
    public class MnemoLevel : ReferenceBase
    {
        protected MnemoLevel()
        {
        }
    }
}
