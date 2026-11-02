using System.Net;
using Demo.MES.TS.Simulator.Model;
using Demo.MES.TS.Simulator.Model.Plant;
using Demo.MES.TS.Simulator.Runtime;
using Demo.MES.TS.Simulator.Server;
using Opc.Ua;
using Opc.Ua.Configuration;

var port = int.TryParse(Environment.GetEnvironmentVariable("SIM_PORT"), out var p) ? p : 4841;
var host = Environment.GetEnvironmentVariable("SIM_HOST") is { Length: > 0 } h ? h : Dns.GetHostName();
var seed = int.TryParse(Environment.GetEnvironmentVariable("SIM_SEED"), out var s) ? s : 42;
var eventRate = double.TryParse(Environment.GetEnvironmentVariable("SIM_EVENT_RATE"), System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 1;
var endpoint = $"opc.tcp://{host}:{port}";

var model = Plant.Build();
PrintSummary(model.Tags().ToList());

var application = new ApplicationInstance
{
    ApplicationName = "Demo.MES.TS Simulator",
    ApplicationType = ApplicationType.Server,
};

var pki = Path.Combine(AppContext.BaseDirectory, "pki");

await application
    .Build("urn:atissa:demo:ts:simulator:app", "urn:atissa:demo:ts")
    .AsServer([endpoint])
    .AddUnsecurePolicyNone()
    .AddUserTokenPolicy(UserTokenType.Anonymous)
    .AddSecurityConfiguration(
        ApplicationConfigurationBuilder.CreateDefaultApplicationCertificates(
            "CN=Demo.MES.TS Simulator", CertificateStoreType.Directory, Path.Combine(pki, "own")),
        pki)
    .SetAutoAcceptUntrustedCertificates(true)
    .CreateAsync();

await application.CheckApplicationInstanceCertificatesAsync(true);

var server = new SimulatorServer(model);
await application.StartAsync(server);
Console.WriteLine($"Сервер запущен: {endpoint}, переменных: {server.NodeManager!.Variables.Count}");

var schedule = new EventSchedule(Events.Targets(model), seed, eventRate, DateTime.Now);
Line.Schedule = schedule;

var nominals = new Nominals(seed);
var simulation = new Simulation(model, server.NodeManager, nominals, new Events(schedule), seed);
if (nominals.Unmapped.Count > 0)
    Console.WriteLine($"Без номинала (0): {nominals.Unmapped.Count}, например {string.Join(", ", nominals.Unmapped.Take(5))}");

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
AppDomain.CurrentDomain.ProcessExit += (_, _) => stop.Cancel();

await Task.WhenAll(simulation.RunAsync(stop.Token), LogEventsAsync(stop.Token));
server.Stop();

// Журнал событий: раз в секунду печатает начавшиеся события.
async Task LogEventsAsync(CancellationToken ct)
{
    var from = 0.0;
    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
    try
    {
        while (await timer.WaitForNextTickAsync(ct))
        {
            var to = simulation.Elapsed;
            foreach (var e in schedule.StartedBetween(from, to))
                Console.WriteLine($"{DateTime.Now:HH:mm:ss} {e.Type,-18} {e.Target}{(e.Alarm is null ? "" : "." + e.Alarm)} на {e.End - e.Start:0} с");
            from = to;
        }
    }
    catch (OperationCanceledException)
    {
    }
}

static void PrintSummary(IReadOnlyList<Tag> tags)
{
    var periods = Enum.GetValues<Period>();

    Console.WriteLine($"{"Группа",-12}" + string.Concat(periods.Select(p => $"{(int)p,8}")) + $"{"Всего",8}");
    foreach (var group in Enum.GetValues<TagGroup>())
    {
        var inGroup = tags.Where(t => t.Group == group).ToList();
        Console.WriteLine($"{group,-12}" + string.Concat(periods.Select(p => $"{inGroup.Count(t => t.Period == p),8}")) + $"{inGroup.Count,8}");
    }

    Console.WriteLine($"{"Итого",-12}" + string.Concat(periods.Select(p => $"{tags.Count(t => t.Period == p),8}")) + $"{tags.Count,8}");

    var duplicates = tags.GroupBy(t => t.NodeId).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
    if (duplicates.Count > 0)
        Console.WriteLine($"Повторяющиеся NodeId: {duplicates.Count}, например {string.Join(", ", duplicates.Take(5))}");
}
