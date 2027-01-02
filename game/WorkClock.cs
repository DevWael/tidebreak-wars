using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TidebreakWars.Game;

/// <summary>
/// How long the thread that asks has worked and how long it has waited. A busy computer takes the processor away from a
/// program: that makes everything longer by the clock, but not the work. So a limit for the work holds on every computer.
/// </summary>
public readonly struct WorkClock
{
    private readonly long _began;
    private readonly double _worked;

    private WorkClock(long began, double worked) => (_began, _worked) = (began, worked);
    public static WorkClock Start() => new(Stopwatch.GetTimestamp(), Worked());

    /// <summary>ms by the clock.</summary>
    public double Took => Stopwatch.GetElapsedTime(_began).TotalMilliseconds;
    /// <summary>ms of work of this thread. Where the system does not tell, the same as <see cref="Took"/>.</summary>
    public double Work => _worked < 0 ? Took : Worked() - _worked;

    [StructLayout(LayoutKind.Sequential)]
    private struct Moment { public nint Seconds, Parts; }

    [DllImport("libc", EntryPoint = "clock_gettime")]
    private static extern int GetTime(int clock, out Moment time);

    [DllImport("libc", EntryPoint = "getrusage")]
    private static extern int GetUse(int who, [Out] long[] use);
    private static readonly long[] _use = new long[18];

    /// <summary>Development only, on Linux: how often this thread has waited for something, and how often the system has taken the processor away from it.</summary>
    internal static (long Own, long Forced) Waits() => OperatingSystem.IsLinux() && GetUse(1, _use) == 0 ? (_use[16], _use[17]) : default;

    private static double Worked()
    {
        int own = OperatingSystem.IsLinux() ? 3 : OperatingSystem.IsMacOS() ? 16 : -1; // the clock of a thread
        return own >= 0 && GetTime(own, out Moment time) == 0 ? time.Seconds * 1e3 + time.Parts / 1e6 : -1;
    }
}
