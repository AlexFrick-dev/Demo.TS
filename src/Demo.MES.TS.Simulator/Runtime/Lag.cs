using Demo.MES.TS.Simulator.Model;

namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>
/// Журнал задержек групп обновления: тик опоздал или запись заняла больше половины периода.
/// Вместе с задержкой — сборки мусора и их паузы с прошлой записи журнала, состояние пула потоков.
/// </summary>
public static class Lag
{
    static readonly object Sync = new();
    static int gen0 = GC.CollectionCount(0);
    static int gen1 = GC.CollectionCount(1);
    static int gen2 = GC.CollectionCount(2);
    static TimeSpan pause = GC.GetTotalPauseDuration();

    public static void Report(Period period, int tags, TimeSpan late, long skipped, TimeSpan generated, TimeSpan lockWait, TimeSpan held)
    {
        lock (Sync)
        {
            int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
            var p = GC.GetTotalPauseDuration();

            Console.WriteLine(
                $"{DateTime.Now:HH:mm:ss.fff} LAG {(int)period,5} мс, тегов {tags,5}: " +
                $"опоздание {late.TotalMilliseconds,6:0} мс, пропущено тиков {skipped,3}, " +
                $"генерация {generated.TotalMilliseconds,5:0} мс, ожидание блокировки {lockWait.TotalMilliseconds,5:0} мс, запись {held.TotalMilliseconds,5:0} мс; " +
                $"GC {g0 - gen0}/{g1 - gen1}/{g2 - gen2}, паузы {(p - pause).TotalMilliseconds:0} мс; " +
                $"пул потоков {ThreadPool.ThreadCount}, в очереди {ThreadPool.PendingWorkItemCount}");

            (gen0, gen1, gen2, pause) = (g0, g1, g2, p);
        }
    }
}
