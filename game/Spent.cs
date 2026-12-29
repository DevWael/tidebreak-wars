using System.Diagnostics;

namespace TidebreakWars.Game;

/// <summary>
/// Where the time of the processor goes while a picture is made. The speed test and Stalls switch it on; else each mark is one look at
/// a switch. A part ends where the next one begins, so nothing is counted twice, and what is inside another part is taken out of it.
/// </summary>
public static class Spent
{
    public enum Part { World, Land, Units, Buildings, Effects, Life, Panels, Rest }
    public static readonly string[] Names = ["reading the world", "land, sea and weather", "units", "buildings", "effects and marks", "life", "panels", "orders and sounds"]; // no text

    public static bool On { get; private set; }
    private static readonly double[] _spent = new double[Names.Length];
    private static int _now = -1;
    private static long _since, _ticking, _ticks, _longest;

    public static void Switch(bool on)
    {
        (On, _now) = (on || _kept, -1);
        Array.Clear(_spent);
        TakeRules();
    }

    // ---- For Stalls, which looks at every match ----

    private static readonly double[] _sum = new double[Names.Length]; // the same, and never emptied
    private static bool _kept;
    /// <summary>Development only: also counts the memory that each part asks for, in bytes.</summary>
    internal static bool Weighs { get; set; }
    internal static readonly long[] Asked = new long[Names.Length];
    private static long _asked;
    private static long _worst;
    /// <summary>From now on it is always on.</summary>
    public static void Keep() => On = _kept = true;
    /// <summary>The scripts are done: what the engine does now belongs to no part.</summary>
    public static void Rest() { if (On) { Go(-1); } }
    /// <summary>The ms of each part since the program began.</summary>
    public static void Sum(double[] into) => _sum.CopyTo(into, 0);
    /// <summary>The longest tick of the rules since the last time, in ms.</summary>
    public static double TakeLongest() => Interlocked.Exchange(ref _worst, 0) * 1000.0 / Stopwatch.Frequency;

    /// <summary>What comes now belongs to this part.</summary>
    public static void To(Part part) { if (On) Go((int)part); }

    /// <summary>The same until the end of the block. Then the part around it goes on.</summary>
    public static Block Of(Part part)
    {
        var block = new Block(On ? _now : null);
        To(part);
        return block;
    }

    /// <summary>One tick of the rules, which runs beside the drawing.</summary>
    public static Tick OfRules() => new(On ? Stopwatch.GetTimestamp() : 0);

    private static void Go(int part)
    {
        long now = Stopwatch.GetTimestamp();
        if (_now >= 0) { double ms = Stopwatch.GetElapsedTime(_since, now).TotalMilliseconds; _spent[_now] += ms; _sum[_now] += ms; }
        if (Weighs)
        {
            long asked = GC.GetAllocatedBytesForCurrentThread();
            if (_now >= 0) Asked[_now] += asked - _asked;
            _asked = asked;
        }
        (_now, _since) = (part, now);
    }

    /// <summary>The ms of each part since the last time.</summary>
    public static void Take(double[] into)
    {
        _spent.CopyTo(into, 0);
        Array.Clear(_spent);
    }

    /// <summary>The ticks of the rules since the last time: how many, ms on average, and the longest.</summary>
    public static (long Count, double Average, double Longest) TakeRules()
    {
        (long all, long count, long longest) = (Interlocked.Exchange(ref _ticking, 0), Interlocked.Exchange(ref _ticks, 0), Interlocked.Exchange(ref _longest, 0));
        double ms = 1000.0 / Stopwatch.Frequency;
        return (count, count == 0 ? 0 : all * ms / count, longest * ms);
    }

    public readonly ref struct Block(int? before)
    {
        public void Dispose() { if (before is { } part && On) Go(part); }
    }

    public readonly ref struct Tick(long from)
    {
        public void Dispose()
        {
            if (from == 0) return;
            long took = Stopwatch.GetTimestamp() - from;
            Interlocked.Add(ref _ticking, took);
            Interlocked.Increment(ref _ticks);
            if (took > Interlocked.Read(ref _worst)) Interlocked.Exchange(ref _worst, took);
            if (took > Interlocked.Read(ref _longest)) Interlocked.Exchange(ref _longest, took); // only one tick runs at a time
        }
    }
}
