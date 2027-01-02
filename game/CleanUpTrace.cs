using System.Diagnostics.Tracing;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: what .NET itself says about each time that it cleans up its memory: how deep, why, and for how long the program stood still. Beside it,
/// which kinds of things were asked for, above all the large ones (over 85 KB), because only those and what lives long bring the large clean-ups.
/// --traces starts it from the first second, --traces=3 tells each stop from that length, in ms. It tells the sum when the program asks with Tell. docs/steady.md
/// </summary>
internal sealed class CleanUpTrace : EventListener
{
    public static CleanUpTrace? Running { get; private set; }
    public static void Begin(double from) => Running ??= new CleanUpTrace { _from = from };

    private static readonly string[] _reasons = ["small things", "asked for by the program", "memory is low", "empty", "large things", "no room for small", "no room for large", "asked, without waiting", "asked, at the end of a part", "asked, tidy", "before the program ends", "memory of others", "low, and the host says so"]; // no text
    private static readonly string[] _marks = ["what runs", "what waits for its last words", "handles", "older things", "sizes", "too many at once"]; // no text
    private sealed class One { public int Number, Depth, Reason, Kind; public DateTime At; public string Marked = ""; public readonly List<double> Stops = []; }
    private readonly object _lock = new();
    private readonly List<One> _all = [];
    private readonly Dictionary<string, (long Bytes, int Times, long Most)> _large = [], _small = [];
    private double _from = 3;
    private DateTime _stands;
    private bool _forCleaning;

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(source, EventLevel.Verbose, (EventKeywords)0x1); // no text
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (_lock == null || e.Payload == null) return;
        lock (_lock)
            switch (e.EventId)
            {
                case 1: _all.Add(new One { Number = Number(e, 0), Depth = Number(e, 1), Reason = Number(e, 2), Kind = Number(e, 3), At = e.TimeStamp }); break;
                case 202 when _all.Count > 0: _all[^1].Marked += $"; {(Number(e, 2) is var of && of < _marks.Length ? _marks[of] : of)} {Convert.ToInt64(e.Payload[3]) >> 10} KB by {(e.TimeStamp - _all[^1].At).TotalMilliseconds:F1}"; break; // no text
                case 2 when _all.Count > 0: GCMemoryInfo info = GC.GetGCMemoryInfo(GCKind.Any); _all[^1].Marked += $"; ends by {(e.TimeStamp - _all[^1].At).TotalMilliseconds:F1}, kept {info.PromotedBytes >> 10} KB, {info.PinnedObjectsCount} nailed down, {info.FinalizationPendingCount} wait, tidy {info.Compacted}"; break; // no text
                case 9: _stands = e.TimeStamp; _forCleaning = Number(e, 0) is 1 or 6; break; // 1 to clean up, 6 to begin or end a large one beside the game
                case 3 when _forCleaning && _stands != default:
                    double took = (e.TimeStamp - _stands).TotalMilliseconds;
                    DateTime began = _stands;
                    _stands = default;
                    if (_all.Count == 0) break;
                    // A large one beside the game begins with a small one in the same stop, and its second stop comes while small ones go on: so the newest large one is named too.
                    One one = _all[^1];
                    one.Stops.Add(took);
                    if (took >= _from) GD.Print($"STOP {took:F1} ms at {e.TimeStamp:HH:mm:ss.fff}, number {one.Number}, depth {one.Depth}, {Why(one.Reason)}, {(one.Kind == 1 ? "beside the game" : one.Kind == 2 ? "small one during a large one" : "all stand still")}; newest large one {_all.FindLast(a => a.Depth == 2)?.Number ?? 0}; began after {(one.At - began).TotalMilliseconds:F1}{one.Marked}"); // no text
                    break;
                case 10:
                    string name = e.Payload[5] as string ?? "?"; // no text
                    long bytes = Convert.ToInt64(e.Payload[3]), size = e.Payload.Count > 8 ? Convert.ToInt64(e.Payload[8]) : 0;
                    var into = Number(e, 1) == 1 ? _large : _small;
                    var had = into.GetValueOrDefault(name);
                    into[name] = (had.Bytes + bytes, had.Times + 1, Math.Max(had.Most, size));
                    break;
            }
    }

    private static int Number(EventWrittenEventArgs e, int n) => Convert.ToInt32(e.Payload![n]);
    private static string Why(int reason) => reason < _reasons.Length ? _reasons[reason] : $"reason {reason}"; // no text

    /// <summary>All since the last time.</summary>
    public void Tell(string when)
    {
        lock (_lock)
        {
            GCMemoryInfo info = GC.GetGCMemoryInfo();
            GD.Print($"TRACE {when}: the computer uses {info.MemoryLoadBytes * 100 / Math.Max(1, info.TotalAvailableMemoryBytes)} percent of its memory, it counts as full from {info.HighMemoryLoadThresholdBytes * 100 / Math.Max(1, info.TotalAvailableMemoryBytes)} on"); // no text
            foreach (var group in _all.GroupBy(a => (a.Depth, a.Reason, a.Kind)).OrderBy(g => g.Key))
            {
                double[] stops = [.. group.SelectMany(a => a.Stops).Order()];
                GD.Print($"TRACE {when}: depth {group.Key.Depth}, {Why(group.Key.Reason)}{(group.Key.Kind == 1 ? ", beside the game" : "")}: {group.Count()} times, {stops.Length} stops, middle {stops.ElementAtOrDefault(stops.Length / 2):F1} ms, most {stops.DefaultIfEmpty().Max():F1}"); // no text
            }
            foreach (var (what, list) in new[] { ("large", _large), ("small", _small) }) // no text
                foreach (var (name, (bytes, times, most)) in list.OrderByDescending(l => l.Value.Bytes).Take(12)) GD.Print($"TRACE {when}: {what} things {bytes / 1048576.0:F1} MB, {name}, {times} times, the largest {most >> 10} KB"); // no text
            _all.Clear(); _large.Clear(); _small.Clear();
        }
    }
}
