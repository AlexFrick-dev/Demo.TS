namespace Ts.Domain;

/// <summary>
/// Метод расчёта технологического параметра. Значения — как в сообщениях DCA.
/// </summary>
public enum CalculationMethod
{
    /// <summary>Не считается: сигнал измерению не нужен</summary>
    None = -1,

    /// <summary>Максимум за окно</summary>
    Max = 0,

    /// <summary>Минимум за окно</summary>
    Min = 1,

    /// <summary>Среднее за окно</summary>
    Avg = 2,

    /// <summary>Первое значение окна</summary>
    First = 3,

    /// <summary>Последнее значение окна</summary>
    Last = 4,

    /// <summary>Все значения окна</summary>
    All = 5,
}
