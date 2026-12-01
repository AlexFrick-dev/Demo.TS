namespace Demo.MES.TS.Sandbox;

// Один проход от нижнего уровня до верхнего и обратно занимает минуту.
internal readonly record struct PumpingCycle(long ElapsedSeconds)
{
    long Cycle => ElapsedSeconds / 60;
    int Second => (int)(ElapsedSeconds % 60);
    public int DutyPump => (int)(Cycle % 2) + 1;
    bool Tripped => Cycle % 3 == 2 && Second >= 44;
    int SelectedPump => Tripped ? 3 - DutyPump : DutyPump;

    public bool Fault(int pump) => Tripped && pump == DutyPump;
    public bool RunCmd(int pump) => Second >= 30 && pump == SelectedPump;
    public bool Running(int pump) => RunCmd(pump) && Second >= (Tripped ? 47 : 33);
    public int State(int pump) => Fault(pump) ? 4 : Running(pump) ? 2 : RunCmd(pump) ? 1 : 0;
    public double Flow => Running(SelectedPump) ? (Tripped ? 29.5 : 24.0) : 0.0;
    public double Current(int pump) => Running(pump) ? 5.8 + pump * 0.2 : 0.0;

    public double Level => Second switch
    {
        < 33 => 20 + 2 * Second,
        _ when !Tripped => 86 - (Second - 33) * 66.0 / 27,
        // Пока резерв запускается, приток продолжает поднимать уровень.
        < 47 => LevelAtTrip + (Second - 44) * 2,
        _ => 20 + (LevelAtTrip + 6 - 20) * (60 - Second) / 13,
    };

    const double LevelAtTrip = 86 - 11 * 66.0 / 27;
}
