using System.Configuration;
using System.Web.Http;
using Promatis.Controllers;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Адрес Grafana для ссылок из UI
    /// </summary>
    /// <remarks>
    /// appSettings: <c>Grafana.Url</c> — адрес Grafana так, как её видит браузер; пусто — ссылок нет;
    /// <c>Grafana.MeasurementsDashboard</c> — uid дашборда измерений;
    /// <c>Grafana.SignalsDashboard</c> — uid дашборда рядов сигналов.
    /// </remarks>
    [AllowAnonymous]
    public class GrafanaController : ApiControllerBase
    {
        private const string DefaultSignalsDashboard = "ts-stand-signals";
        private const string DefaultMeasurementsDashboard = "ts-stand-measurements";

        /// <summary>
        /// Настройки ссылок на Grafana
        /// </summary>
        [HttpGet]
        public GrafanaSettingsDTO GetSettings() => new GrafanaSettingsDTO
        {
            Url = ConfigurationManager.AppSettings["Grafana.Url"]?.Trim().TrimEnd('/'),
            SignalsDashboard = ConfigurationManager.AppSettings["Grafana.SignalsDashboard"] ?? DefaultSignalsDashboard,
            MeasurementsDashboard = ConfigurationManager.AppSettings["Grafana.MeasurementsDashboard"] ?? DefaultMeasurementsDashboard,
        };
    }
}
