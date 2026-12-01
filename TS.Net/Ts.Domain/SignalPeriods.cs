namespace Ts.Domain;

/// <summary>
/// Допустимые периоды опроса сигналов, мс.
/// </summary>
public static class SignalPeriods
{
    public static readonly IReadOnlyList<int> All = [100, 500, 1000, 10000];
}
