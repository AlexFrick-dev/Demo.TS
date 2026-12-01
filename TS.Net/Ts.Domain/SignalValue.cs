namespace Ts.Domain;

/// <summary>
/// Точка ряда. Пишет Telegraf, модуль только читает.
/// </summary>
public class SignalValue
{
    public DateTime Time { get; set; }

    /// <summary>
    /// Код сигнала — <see cref="Reference.Code"/>.
    /// </summary>
    public long Signal { get; set; }

    public double Value { get; set; }

    public short? Quality { get; set; }
}
