namespace Demo.MES.TS.Sandbox;

internal readonly record struct MovementCycle(double ElapsedSeconds)
{
    const double CycleSeconds = 20;
    const double RollerStop = 6;
    const double TransferStart = 8;
    const double PipeLifted = 9;
    const double PipePlaced = 12;

    double Second => ElapsedSeconds % CycleSeconds;

    public bool RollerRunning => Second < RollerStop;
    public bool PipeAtRollerCenter => Second is >= 3 and < PipeLifted;
    public bool PipeAtRollerEnd => Second is >= RollerStop and < PipeLifted;
    public bool TransferRunning => Second is >= TransferStart and < PipePlaced;
    public bool PipeAtConveyor => Second is >= PipePlaced and < 16;
    public bool ConveyorRunning => Second is >= 13 and < 18;

    public double RollerSpeed => Speed(Second, start: 0, stop: RollerStop, rampSeconds: 2, nominal: 1.5);
    public double TransferSpeed => Speed(Second, start: TransferStart, stop: PipePlaced, rampSeconds: 1.5, nominal: 0.8);

    static double Speed(double second, double start, double stop, double rampSeconds, double nominal)
    {
        double progress = Math.Clamp(Math.Min(second - start, stop - second) / rampSeconds, 0, 1);
        // S-образный профиль сглаживает переходы между разгоном, рабочей скоростью и торможением.
        return Math.Round(nominal * progress * progress * (3 - 2 * progress), 3);
    }
}
