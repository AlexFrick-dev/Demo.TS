using System.Runtime.Serialization;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Настройки ссылок на Grafana
    /// </summary>
    [DataContract]
    public class GrafanaSettingsDTO
    {
        /// <summary>
        /// Адрес Grafana без завершающего слэша; пусто — ссылки не показываются
        /// </summary>
        [DataMember]
        public string Url { get; set; }

        /// <summary>
        /// uid дашборда рядов сигналов
        /// </summary>
        [DataMember]
        public string SignalsDashboard { get; set; }

        /// <summary>
        /// uid дашборда измерений: отбор по подразделению, операции, параметру
        /// </summary>
        [DataMember]
        public string MeasurementsDashboard { get; set; }
    }
}
