namespace Demo.MES.TS.Simulator.Runtime;

/// <summary>Генератор значения сигнала. t — секунды от старта симулятора, now — текущее время.</summary>
public abstract class Gen
{
    public abstract double Next(double t, DateTime now, Random random);
}

/// <summary>Постоянное значение.</summary>
public sealed class ConstGen(double value) : Gen
{
    public override double Next(double t, DateTime now, Random random) => value;
}

/// <summary>Номинал + равномерный шум ±noise + медленный дрейф (синус с периодом driftPeriod, с).</summary>
public sealed class NoisyGen(double nominal, double noise, double drift, double driftPeriod, double phase) : Gen
{
    public override double Next(double t, DateTime now, Random random) =>
        nominal
        + (drift == 0 ? 0 : drift * Math.Sin(2 * Math.PI * t / driftPeriod + phase))
        + (noise == 0 ? 0 : noise * (2 * random.NextDouble() - 1));
}

/// <summary>Накопительный счётчик: начальное значение + ratePerHour × время работы симулятора.</summary>
public sealed class CounterGen(double start, double ratePerHour) : Gen
{
    public override double Next(double t, DateTime now, Random random) => start + ratePerHour * t / 3600;
}

/// <summary>Значение от времени суток (номер смены, суточный ход температуры).</summary>
public sealed class ClockGen(Func<DateTime, double> value) : Gen
{
    public override double Next(double t, DateTime now, Random random) => value(now);
}

/// <summary>Значение по формуле от времени симулятора — для сигналов, которые зависят от металла на линии.</summary>
public sealed class LineGen(Func<double, Random, double> value) : Gen
{
    public override double Next(double t, DateTime now, Random random) => value(t, random);
}

/// <summary>Значение по времени симулятора и местному времени — для сменных счётчиков с учётом простоев.</summary>
public sealed class TimeGen(Func<double, DateTime, double> value) : Gen
{
    public override double Next(double t, DateTime now, Random random) => value(t, now);
}
