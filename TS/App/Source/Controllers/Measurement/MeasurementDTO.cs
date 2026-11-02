using System.Runtime.Serialization;
using Promatis.Controllers.Interface;
using Promatis.Demo.MES.TS.TS.Integration.Interface;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Объект передачи данных измерения
    /// </summary>
    /// <remarks>С клиента принимается только <see cref="SignalMnemoCode"/>: остальное приходит от DCA</remarks>
    [DataContract]
    public class MeasurementDTO : DTOBase
    {
        /// <summary>
        /// Мнемокод подразделения
        /// </summary>
        [DataMember]
        public string UnitCode { get; set; }

        /// <summary>
        /// Наименование подразделения
        /// </summary>
        [DataMember]
        public string UnitName { get; set; }

        /// <summary>
        /// Мнемокод технологической операции
        /// </summary>
        [DataMember]
        public string OperationCode { get; set; }

        /// <summary>
        /// Наименование технологической операции
        /// </summary>
        [DataMember]
        public string OperationName { get; set; }

        /// <summary>
        /// Мнемокод технологического параметра
        /// </summary>
        [DataMember]
        public string ParameterCode { get; set; }

        /// <summary>
        /// Наименование технологического параметра
        /// </summary>
        [DataMember]
        public string ParameterName { get; set; }

        /// <summary>
        /// Единица измерения
        /// </summary>
        [DataMember]
        public string UnitMeasure { get; set; }

        /// <summary>
        /// Агрегат расчёта; в JSON — число
        /// </summary>
        [DataMember]
        public CalculationMethod CalculationMethod { get; set; }

        /// <summary>
        /// Мнемокод сигнала; пусто — сигнал не задан
        /// </summary>
        [DataMember]
        public string SignalMnemoCode { get; set; }

        /// <summary>
        /// Ключ ряда сигнала — для ссылок на Grafana
        /// </summary>
        [DataMember]
        public long? SignalCode { get; set; }

        /// <summary>
        /// Наименование сигнала — для отображения
        /// </summary>
        [DataMember]
        public string SignalName { get; set; }
    }
}
