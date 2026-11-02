using System;
using Promatis.Core;

namespace Promatis.Demo.MES.TS.TS.Integration.Interface
{
    /// <summary>
    /// Измерение DCA — запись метода расчёта параметра с готовыми кодами и наименованиями ссылок
    /// </summary>
    /// <remarks>Идентичность — <see cref="UId"/>; тройка кодов служит для отображения</remarks>
    public class MeasurementMsg
    {
        /// <summary>
        /// Вид изменения: создать, обновить или удалить измерение
        /// </summary>
        public ChangeType ChangeType { get; set; }

        /// <summary>
        /// Идентификатор записи метода расчёта в DCA
        /// </summary>
        public Guid UId { get; set; }

        /// <summary>
        /// Мнемокод подразделения
        /// </summary>
        public string UnitCode { get; set; }

        /// <summary>
        /// Наименование подразделения
        /// </summary>
        public string UnitName { get; set; }

        /// <summary>
        /// Мнемокод технологической операции
        /// </summary>
        public string OperationCode { get; set; }

        /// <summary>
        /// Наименование технологической операции
        /// </summary>
        public string OperationName { get; set; }

        /// <summary>
        /// Мнемокод технологического параметра
        /// </summary>
        public string ParameterCode { get; set; }

        /// <summary>
        /// Наименование технологического параметра
        /// </summary>
        public string ParameterName { get; set; }

        /// <summary>
        /// Единица измерения параметра — подпись значения; пусто — не задана
        /// </summary>
        public string UnitMeasure { get; set; }

        /// <summary>
        /// Агрегат расчёта; <see cref="Interface.CalculationMethod.None"/> — сигнал не нужен
        /// </summary>
        public CalculationMethod CalculationMethod { get; set; }

        /// <inheritdoc />
        public override string ToString() => $"{ChangeType} {UId} {UnitCode}/{OperationCode}/{ParameterCode} {CalculationMethod}";
    }
}
