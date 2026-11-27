namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Вид панели набора
    /// </summary>
    public enum SignalSetPanelKind
    {
        /// <summary>
        /// График: ряды сигналов панели на одной оси времени
        /// </summary>
        Graph = 1,

        /// <summary>
        /// Таблица последних значений сигналов панели
        /// </summary>
        Table = 2,
    }
}
