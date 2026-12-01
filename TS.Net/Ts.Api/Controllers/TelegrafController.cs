using Microsoft.AspNetCore.Mvc;
using Ts.Api.Services;

namespace Ts.Api.Controllers;

/// <summary>
/// Конфигурация агента временных рядов.
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
public class TelegrafController(TelegrafInputs inputs) : ControllerBase
{
    /// <summary>
    /// Тот же текст, что в файле входов, — для диагностики.
    /// </summary>
    [HttpGet]
    public async Task<ContentResult> GetConfig(CancellationToken cancellationToken)
        => Content(await inputs.BuildAsync(cancellationToken), "text/plain; charset=utf-8");

    /// <summary>
    /// Перезаписывает файл входов.
    /// </summary>
    /// <returns>Путь к файлу; пусто — путь не настроен</returns>
    [HttpPost]
    public Task<string?> WriteConfig(CancellationToken cancellationToken) => inputs.WriteAsync(cancellationToken);
}
