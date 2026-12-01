using Microsoft.EntityFrameworkCore;
using Ts.Api.Hubs;
using Ts.Api.Infrastructure;
using Ts.Api.Services;
using Ts.Api.SignalTemplates;
using Ts.Bus;
using Ts.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Ts")));

builder.Services
    .AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    // Имена полей JSON — как у свойств DTO: UI размечает ошибки формы по ним
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.PropertyNamingPolicy = null);
builder.Services.AddSignalR();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<OpcUaClients>();
builder.Services.AddSingleton<TelegrafInputs>();
builder.Services.AddSingleton<SignalSetDashboards>();
builder.Services.AddSingleton<StandOutputs>();
builder.Services.AddSingleton<SignalTemplateScan>();
builder.Services.AddHostedService<SignalTemplateScheduler>();
builder.Services.AddScoped<MeasurementEventHandler>();
builder.Services.AddHostedService<BusListener>();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<TsDbContext>("ts-db");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TsDbContext>();
    await TsDatabase.MigrateAsync(db, app.Logger);
}

// Файлы стенда — из справочника при старте: switch-data.ps1 очищает входы Telegraf, модуль их восстанавливает
await app.Services.GetRequiredService<StandOutputs>().RefreshAsync(StandOutput.All);

// Собранный UI (TS.Net/UI → wwwroot); маршруты SPA, не совпавшие с API, отдают index.html
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapHub<TsHub>("/hubs/ts");
app.MapHealthChecks("/health");
// Неизвестный метод API — 404, а не страница SPA
app.MapFallback("/api/{**rest}", () => Results.NotFound(new { Message = "Нет такого метода API" }));
app.MapFallbackToFile("index.html");

app.Run();
