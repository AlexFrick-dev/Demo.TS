namespace Ts.Domain;

/// <summary>
/// Настройки сигналов, создаваемых шаблоном.
/// </summary>
public class SignalSettings
{
    public int Period { get; set; }

    /// <summary>
    /// Период берётся из интервала публикации узла OPC UA, если он задан.
    /// </summary>
    public bool PeriodFromNode { get; set; }

    /// <summary>
    /// Период сигнала: ближайший допустимый не меньше интервала узла, иначе <see cref="Period"/>.
    /// </summary>
    public int PeriodFor(double? nodeInterval)
    {
        if (!PeriodFromNode || nodeInterval == null || nodeInterval <= 0)
            return Period;

        int result = 0;
        foreach (int period in SignalPeriods.All)
        {
            result = period;
            if (period >= nodeInterval)
                break;
        }
        return result;
    }
}
