using System;
using Promatis.Demo.MES.TS.TS.Integration.Interface;
using Promatis.Domain;

namespace Promatis.Demo.MES.TS.TS.Domain
{
    /// <summary>
    /// Измерение DCA — что TS будет считать по ряду сигнала
    /// </summary>
    /// <remarks>
    /// Приходит по шине готовым: <see cref="DomainObject.UId"/> — идентификатор метода расчёта в DCA, коды и наименования —
    /// для отображения. В TS к измерению добавляется только <see cref="Signal"/>.
    /// </remarks>
    public class Measurement : DomainObject
    {
        protected Measurement()
        {
        }

        protected internal Measurement(Guid uid) : base(uid)
        {
        }

        /// <summary>
        /// Мнемокод подразделения
        /// </summary>
        public virtual string UnitCode { get; set; }

        /// <summary>
        /// Наименование подразделения
        /// </summary>
        public virtual string UnitName { get; set; }

        /// <summary>
        /// Мнемокод технологической операции
        /// </summary>
        public virtual string OperationCode { get; set; }

        /// <summary>
        /// Наименование технологической операции
        /// </summary>
        public virtual string OperationName { get; set; }

        /// <summary>
        /// Мнемокод технологического параметра
        /// </summary>
        public virtual string ParameterCode { get; set; }

        /// <summary>
        /// Наименование технологического параметра
        /// </summary>
        public virtual string ParameterName { get; set; }

        /// <summary>
        /// Единица измерения — подпись значения
        /// </summary>
        public virtual string UnitMeasure { get; set; }

        /// <summary>
        /// Агрегат расчёта
        /// </summary>
        public virtual CalculationMethod CalculationMethod { get; set; }

        /// <summary>
        /// Сигнал, по ряду которого считается значение; не задан — значения нет
        /// </summary>
        public virtual Signal Signal { get; set; }
    }
}
