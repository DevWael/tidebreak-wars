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
    /// <summary>The longest tick of the rules since the last time, in ms, and what most of it was.</summary>
    public static (double Took, string Of) TakeLongest() { lock (_steps) { var longest = Longest(); (_worst, _worstOf) = (0, ""); return longest; } }
    /// <summary>The same, and it stays.</summary>
    public static (double Took, string Of) Longest() { lock (_steps) return (_worst * 1000.0 / Stopwatch.Frequency, _worstOf); }

    // The parts of the tick that runs now, as the rules name them. Only the thread of that tick writes here.
    private static readonly List<string> _steps = [];
    private static readonly long[] _tookStep = new long[64];
    private static string _worstOf = "";
    private static int _step = -1;
    private static long _stepSince;
    private static readonly Action<string> _hears = Hear;

    private static void Hear(string step)
    {
        EndStep();
        _step = _steps.IndexOf(step);
        if (_step < 0 && _steps.Count < _tookStep.Length) lock (_steps) { _step = _steps.Count; _steps.Add(step); }
    }

    private static void EndStep()
    {
        long now = Stopwatch.GetTimestamp();
        if (_step >= 0) _tookStep[_step] += now - _stepSince;
        _stepSince = now;
    }

    private static string StepsOf() => string.Join(", ", Enumerable.Range(0, _steps.Count).OrderByDescending(n => _tookStep[n]).Take(4) // no text
        .Select(n => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{_steps[n]} {_tookStep[n] * 1000.0 / Stopwatch.Frequency:0.#}"))); // no text

    /// <summary>What comes now belongs to this part.</summary>
    public static void To(Part part) { if (On) Go((int)part); }

    /// <summary>The same until the end of the block. Then the part around it goes on.</summary>
    public static Block Of(Part part)
    {
        var block = new Block(On ? _now : null);
        To(part);
        return block;
    }

    // Which panel took longest in this picture: "panels" alone tells nobody where to look. Only the thread that draws writes here.
    private static string _panel = "";
    private static long _panelTook;

    /// <summary>One panel, or another drawing over the battle, works or paints until the end of the block.</summary>
    public static Panel OfPanel(object panel) => new(On ? panel : null);

    /// <summary>Development only: of every panel all its ms, and the most at one time.</summary>
    internal static Dictionary<string, (double All, double Most)>? EachPanel { get; set; }

    /// <summary>The panel that took longest since the last time, and its ms.</summary>
    public static (string Name, double Took) TakePanel()
    {
        var longest = (_panel, _panelTook * 1000.0 / Stopwatch.Frequency);
        (_panel, _panelTook) = ("", 0);
        return longest;
    }

    /// <summary>With Weighs: how many bytes each panel has asked for.</summary>
    internal static Dictionary<string, long> AskedOfPanel { get; } = [];

    public readonly ref struct Panel(object? panel)
    {
        private readonly long _from = panel == null ? 0 : Stopwatch.GetTimestamp(), _had = panel == null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        public void Dispose()
        {
            if (panel == null) return;
            long took = Stopwatch.GetTimestamp() - _from;
            if (took > _panelTook) (_panel, _panelTook) = (panel.GetType().Name, took);
            if (EachPanel is not { } each) return;
            if (Weighs) AskedOfPanel[panel.GetType().Name] = AskedOfPanel.GetValueOrDefault(panel.GetType().Name) + GC.GetAllocatedBytesForCurrentThread() - _had;
            (double all, double most) = each.GetValueOrDefault(panel.GetType().Name);
            double ms = took * 1000.0 / Stopwatch.Frequency;
            each[panel.GetType().Name] = (all + ms, Math.Max(most, ms));
        }
    }

    /// <summary>Development only: is told of each tick how many ms it took and worked, how many of these went into translating the program and into cleaning up the memory, and what its parts were. In the thread of the tick.</summary>
    internal static Action<double, double, double, double, string>? EachTick { get; set; }
    private static double _translated, _cleaned;
    private static WorkClock _clock;

    /// <summary>One tick of the rules, which runs beside the drawing.</summary>
    public static Tick OfRules()
    {
        if (!On) return new(0);
        if (EachTick != null) (_clock, _translated, _cleaned) = (WorkClock.Start(), System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds, GC.GetTotalPauseDuration().TotalMilliseconds);
        Array.Clear(_tookStep);
        _step = -1;
        Rules.Steps.Listen(_hears);
        return new(Stopwatch.GetTimestamp());
    }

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
            Rules.Steps.Listen(null);
            EndStep();
            EachTick?.Invoke(took * 1000.0 / Stopwatch.Frequency, _clock.Work, System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds - _translated, GC.GetTotalPauseDuration().TotalMilliseconds - _cleaned, StepsOf());
            Interlocked.Add(ref _ticking, took);
            Interlocked.Increment(ref _ticks);
            if (took > Interlocked.Read(ref _worst)) lock (_steps) (_worst, _worstOf) = (took, took > Stopwatch.Frequency / 100 ? StepsOf() : ""); // under 10 ms nobody asks
            if (took > Interlocked.Read(ref _longest)) Interlocked.Exchange(ref _longest, took); // only one tick runs at a time
        }
    }
}
