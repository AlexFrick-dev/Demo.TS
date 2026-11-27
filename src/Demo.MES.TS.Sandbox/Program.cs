using System.Net;
using Demo.MES.TS.Sandbox;
using Opc.Ua;
using Opc.Ua.Configuration;

// Песочница OPC UA: небольшое дерево для обкатки шаблонов сигналов модуля TS.
// SANDBOX_GROW_SECONDS — раз в столько секунд в зоне печи появляется горелка, а набрав максимум, горелки по одной пропадают; 0 — дерево не меняется.
var port = int.TryParse(Environment.GetEnvironmentVariable("SANDBOX_PORT"), out var p) ? p : 4842;
var host = Environment.GetEnvironmentVariable("SANDBOX_HOST") is { Length: > 0 } h ? h : Dns.GetHostName();
var grow = int.TryParse(Environment.GetEnvironmentVariable("SANDBOX_GROW_SECONDS"), out var g) ? g : 60;
var endpoint = $"opc.tcp://{host}:{port}";

var application = new ApplicationInstance
{
    ApplicationName = "Demo.MES.TS Sandbox",
    ApplicationType = ApplicationType.Server,
};

var pki = Path.Combine(AppContext.BaseDirectory, "pki");

await application
    .Build("urn:atissa:demo:ts:sandbox:app", "urn:atissa:demo:ts")
    .AsServer([endpoint])
    .AddUnsecurePolicyNone()
    .AddUserTokenPolicy(UserTokenType.Anonymous)
    .AddSecurityConfiguration(
        ApplicationConfigurationBuilder.CreateDefaultApplicationCertificates(
            "CN=Demo.MES.TS Sandbox", CertificateStoreType.Directory, Path.Combine(pki, "own")),
        pki)
    .SetAutoAcceptUntrustedCertificates(true)
    .CreateAsync();

await application.CheckApplicationInstanceCertificatesAsync(true);

var server = new SandboxServer();
await application.StartAsync(server);
var nodes = server.NodeManager!;
Console.WriteLine($"Песочница запущена: {endpoint}, переменных: {nodes.Count}");
Console.WriteLine(grow > 0 ? $"Горелки меняются раз в {grow} с" : "Дерево не меняется");

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
AppDomain.CurrentDomain.ProcessExit += (_, _) => stop.Cancel();

await Task.WhenAll(UpdateAsync(stop.Token), ChangeTreeAsync(stop.Token));
server.Stop();

async Task UpdateAsync(CancellationToken ct)
{
    using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
    try
    {
        while (await timer.WaitForNextTickAsync(ct))
            nodes.Update(DateTime.UtcNow);
    }
    catch (OperationCanceledException)
    {
    }
}

// Растёт до максимума, затем убывает до минимума — и снова
async Task ChangeTreeAsync(CancellationToken ct)
{
    if (grow <= 0)
        return;

    var growing = true;
    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(grow));
    try
    {
        while (await timer.WaitForNextTickAsync(ct))
        {
            var changed = growing ? nodes.Grow() : nodes.Shrink();
            if (changed is null)
            {
                growing = !growing;
                changed = growing ? nodes.Grow() : nodes.Shrink();
            }

            if (changed is not null)
                Console.WriteLine($"{DateTime.Now:HH:mm:ss} {(growing ? "+" : "-")} {changed}, переменных: {nodes.Count}");
        }
    }
    catch (OperationCanceledException)
    {
    }
}
