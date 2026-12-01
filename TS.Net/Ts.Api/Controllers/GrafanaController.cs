using Microsoft.AspNetCore.Mvc;

namespace Ts.Api.Controllers;

public class GrafanaSettingsDto
{
    /// <summary>
    /// Адрес Grafana так, как её видит браузер, без завершающего слэша; пусто — ссылки не показываются.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// uid дашборда рядов сигналов.
    /// </summary>
    public string? SignalsDashboard { get; set; }

    /// <summary>
    /// uid дашборда измерений.
    /// </summary>
    public string? MeasurementsDashboard { get; set; }
}

/// <summary>
/// Адрес Grafana для ссылок из UI.
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
public class GrafanaController(IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public GrafanaSettingsDto GetSettings() => new()
    {
        Url = configuration["Grafana:Url"]?.Trim().TrimEnd('/'),
        SignalsDashboard = configuration["Grafana:SignalsDashboard"] ?? "ts-stand-signals",
        MeasurementsDashboard = configuration["Grafana:MeasurementsDashboard"] ?? "ts-stand-measurements",
    };
}
