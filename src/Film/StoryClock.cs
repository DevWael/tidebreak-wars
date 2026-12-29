using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>Which moment of a match is on the map at which second of its story. Any match takes twenty seconds; where much was lost, and where it turned, the time goes slower. For the eye only.</summary>
public sealed class StoryClock
{
    public const double Lasts = 20;
    private const double Dull = 1, Lively = 2.2, Decided = 3.4; // how much of the twenty seconds a second of the match gets
    private readonly double[] _until;                         // for each second of the match: when it is over, in seconds of the story
    private readonly int _ticks;

    public StoryClock(int ticks, Chart.Loss[] losses, Tipping.Point? point)
    {
        _ticks = Math.Max(1, ticks);
        int count = _ticks / Tide.TicksPerSecond + 1, near = Math.Max(4, count / 60);
        var lost = new double[count];
        foreach (Chart.Loss loss in losses)
            for (int n = Math.Max(0, loss.Tick / Tide.TicksPerSecond - near); n <= Math.Min(count - 1, loss.Tick / Tide.TicksPerSecond + near); n++) lost[n] += loss.Worth;
        double most = Math.Max(1, lost.Max()), sum = 0;
        _until = new double[count];
        for (int n = 0; n < count; n++)
        {
            sum += Dull + Lively * Math.Sqrt(lost[n] / most);
            if (point is { } turn)
            {
                double far = Math.Abs(n - turn.Tick / (double)Tide.TicksPerSecond) / (2 * near);
                sum += Decided * Math.Max(0, 1 - far);
            }
            _until[n] = sum;
        }
        for (int n = 0; n < count; n++) _until[n] *= Lasts / sum;
    }

    public double TickAt(double seconds)
    {
        if (seconds <= 0) return 0;
        if (seconds >= Lasts) return _ticks;
        int n = Array.BinarySearch(_until, seconds);
        if (n < 0) n = ~n;
        double from = n == 0 ? 0 : _until[n - 1], part = (seconds - from) / Math.Max(1e-9, _until[n] - from);
        return Math.Min(_ticks, (n + part) * _ticks / _until.Length);
    }

    public double SecondsAt(double tick)
    {
        double at = Math.Clamp(tick / _ticks, 0, 1) * _until.Length;
        int n = Math.Min(_until.Length - 1, (int)at);
        double from = n == 0 ? 0 : _until[n - 1];
        return from + (_until[n] - from) * Math.Min(1, at - n);
    }
}
