using System.Diagnostics;
using Demo.MES.TS.Simulator.Model;
using Demo.MES.TS.Simulator.Server;
using Opc.Ua;

namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>
/// Группы обновления: на каждый период свой цикл на выделенном потоке, в тике пересчитываются и записываются все теги группы.
/// SourceTimestamp — время генерации значения.
/// </summary>
public sealed class Simulation
{
    readonly SimulatorNodeManager nodeManager;
    readonly Dictionary<Period, UpdateGroup> groups = [];
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly int seed;

    public Simulation(PlantModel model, SimulatorNodeManager nodeManager, Nominals nominals, Events events, int seed)
    {
        this.nodeManager = nodeManager;
        this.seed = seed;

        foreach (var tag in model.Tags())
        {
            if (!groups.TryGetValue(tag.Period, out var group))
                groups.Add(tag.Period, group = new UpdateGroup(tag.Period));

            group.Items.Add(new Item(nodeManager.Variables[tag.NodeId], tag.Type, events.Wrap(tag, Scenario.Create(tag) ?? nominals.Create(tag))));
        }
    }

    /// <summary>Время симулятора, с.</summary>
    public double Elapsed => clock.Elapsed.TotalSeconds;

    /// <summary>
    /// Запускает группы обновления — каждую на выделенном потоке.
    /// На пуле потоков цикл ждёт свободный поток вместе с запросами сервера OPC UA:
    /// при десятках сессий клиентов тики 100 мс опаздывали на 0,5 с и пропадали.
    /// </summary>
    public Task RunAsync(CancellationToken ct) =>
        Task.WhenAll(groups.Values.Select(group => RunOnThread($"Группа {(int)group.Period} мс", () => RunGroup(group, ct))));

    static Task RunOnThread(string name, Action body)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                body();
                done.SetResult();
            }
            catch (Exception e)
            {
                done.SetException(e);
            }
        })
        {
            Name = name,
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
        };
        thread.Start();
        return done.Task;
    }

    /// <summary>
    /// Цикл группы: тик n — start + n × период. Опоздавший тик выполняется сразу, пропущенные не догоняются —
    /// их значения устарели бы раньше, чем дойдут до клиента; выброс пишется в журнал задержек.
    /// </summary>
    void RunGroup(UpdateGroup group, CancellationToken ct)
    {
        var random = new Random(HashCode.Combine(seed, (int)group.Period));
        var period = TimeSpan.FromMilliseconds((int)group.Period);
        var start = clock.Elapsed;
        var next = 0L;

        do
        {
            var now = DateTime.UtcNow;
            var t = clock.Elapsed.TotalSeconds;

            var sinceStart = clock.Elapsed - start;
            var late = sinceStart - next * period;
            var current = Math.Max(next, (long)(sinceStart / period));
            var skipped = current - next;
            next = current + 1;

            var generate = Stopwatch.GetTimestamp();
            foreach (var item in group.Items)
                item.Value = Convert(item.Type, item.Gen.Next(t, now, random));
            var generated = Stopwatch.GetElapsedTime(generate);

            var (lockWait, held) = nodeManager.Write(group.Items.Select(item => (item.Variable, item.Value)), now);

            if (late > period / 2 || generated + lockWait + held > period / 2)
                Lag.Report(group.Period, group.Items.Count, late, skipped, generated, lockWait, held);
        }
        while (!WaitUntil(start + next * period, ct));
    }

    /// <summary>Ждёт момента по часам симулятора; true — остановка.</summary>
    bool WaitUntil(TimeSpan moment, CancellationToken ct)
    {
        var remaining = moment - clock.Elapsed;
        return remaining > TimeSpan.Zero ? ct.WaitHandle.WaitOne(remaining) : ct.IsCancellationRequested;
    }

    static object Convert(SignalType type, double value) => type switch
    {
        SignalType.Analog => Math.Round(value, 3),
        SignalType.Discrete => value >= 0.5,
        _ => (int)Math.Round(value),
    };

    sealed class UpdateGroup(Period period)
    {
        public Period Period { get; } = period;

        public List<Item> Items { get; } = [];
    }

    sealed class Item(BaseDataVariableState variable, SignalType type, Gen gen)
    {
        public BaseDataVariableState Variable { get; } = variable;

        public SignalType Type { get; } = type;

        public Gen Gen { get; } = gen;

        public object Value { get; set; } = 0.0;
    }
}
