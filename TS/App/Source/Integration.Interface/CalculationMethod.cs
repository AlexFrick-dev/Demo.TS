namespace Promatis.Demo.MES.TS.TS.Integration.Interface
{
    /// <summary>
    /// Агрегат, которым TS считает значение измерения по ряду сигнала
    /// </summary>
    /// <remarks>
    /// Числа совпадают с <c>Promatis.MES.Domain.Interface.CalculationMethod</c>: DCA передаёт своё значение приведением.
    /// Свой тип — чтобы TS не тянул MES-пакеты. В JSON шины — число.
    /// </remarks>
    public enum CalculationMethod
    {
        /// <summary>
        /// Не считается: сигнал измерению не нужен
        /// </summary>
        None = -1,

        /// <summary>
        /// Максимум за окно
        /// </summary>
        Max = 0,

        /// <summary>
        /// Минимум за окно
        /// </summary>
        Min = 1,

        /// <summary>
        /// Среднее, взвешенное по времени действия значений
        /// </summary>
        Avg = 2,

        /// <summary>
        /// Значение на начало окна
        /// </summary>
        First = 3,

        /// <summary>
        /// Значение на конец окна
        /// </summary>
        Last = 4,

        /// <summary>
        /// Все точки окна
        /// </summary>
        All = 5,
    }
}
