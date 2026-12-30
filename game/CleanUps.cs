using System.Diagnostics;
using System.Globalization;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Counts how often C# cleans up its memory and how long the program stands still for it. Ask it once in each picture: it costs three looks at a
/// number while nothing was cleaned up, and asks for no memory then. See docs/smooth.md.
/// </summary>
internal sealed class CleanUps
{
    private static readonly GCKind[] _kinds = [GCKind.Ephemeral, GCKind.FullBlocking, GCKind.Background];
    public static readonly string[] Names = ["small", "middle", "large", "large, beside the game"]; // no text
    private static readonly double[] _steps = [2, 4, 8, 16, 33, 100]; // ms

    private sealed class Kind { public int Count; public double Sum, Most; public long Kept, Last; public readonly int[] Over = new int[_steps.Length]; }
    private readonly Kind[] _all = [new(), new(), new(), new()];
    private readonly long[] _seen = new long[_kinds.Length];
    private int _small, _middle, _large;
    private double _paused;

    /// <summary>All that was cleaned up before does not count.</summary>
    public CleanUps()
    {
        for (int n = 0; n < _kinds.Length; n++) _seen[n] = GC.GetGCMemoryInfo(_kinds[n]).Index;
        (_small, _middle, _large, _paused) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetTotalPauseDuration().TotalMilliseconds);
    }

    /// <summary>The longest stop since the last question, in ms.</summary>
    /// <param name="counts">False where nobody would mind: in a menu, or at a pause.</param>
    public double Look(bool counts = true)
    {
        (int small, int middle, int large) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
        double paused = GC.GetTotalPauseDuration().TotalMilliseconds;
        if (small == _small && middle == _middle && large == _large && paused == _paused) return 0;
        (_small, _middle, _large, _paused) = (small, middle, large, paused);
        double most = 0;
        for (int n = 0; n < _kinds.Length; n++)
        {
            GCMemoryInfo info = GC.GetGCMemoryInfo(_kinds[n]);
            if (info.Index == _seen[n]) continue;
            _seen[n] = info.Index;
            if (!counts) continue;
            Kind kind = _all[info.Concurrent ? 3 : info.Generation];
            kind.Count++;
            kind.Kept += info.PromotedBytes;
            kind.Last += info.FinalizationPendingCount;
            foreach (TimeSpan pause in info.PauseDurations) // one that goes on beside the game stops it twice
            {
                double took = pause.TotalMilliseconds;
                if (took == 0) continue;
                kind.Sum += took;
                kind.Most = Math.Max(kind.Most, took);
                most = Math.Max(most, took);
                for (int step = 0; step < _steps.Length; step++) if (took > _steps[step]) kind.Over[step]++;
            }
        }
        return most;
    }

    /// <summary>After how many MB C# cleans up, or 0 when it decides that by itself: see the project of the game.</summary>
    public static double Piece => (long.TryParse(System.Environment.GetEnvironmentVariable("DOTNET_GCGen0MaxBudget"), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long bytes) // no text
        || long.TryParse(AppContext.GetData("System.GC.Gen0MaxBudget") as string, out bytes)) ? bytes / 1048576.0 : 0; // no text

    /// <summary>Whether .NET translates what has loops well at once, as a downloaded game says it. Else it does it a second time in the middle of the battle.</summary>
    public static bool AtOnce => System.Environment.GetEnvironmentVariable("DOTNET_TC_QuickJitForLoops") is { } said ? said.Trim() == "0" // no text
        : AppContext.TryGetSwitch("System.Runtime.TieredCompilation.QuickJitForLoops", out bool quick) && !quick; // no text

    /// <summary>How this program was started. From the repository it has neither: Godot reads its own file then, and tools/play.sh says both.</summary>
    public static string Started => $"loops are translated {(AtOnce ? "once" : "twice, NOT as in a downloaded game: start with tools/play.sh")}, C# cleans up after {(Piece > 0 ? $"{Piece:F0} MB" : "as much as it likes, NOT as in a downloaded game")}"; // no text

    /// <summary>For development: how much each kind kept on average, and how many things waited for their last words.</summary>
    public string Kept => string.Join(" · ", _all.Zip(Names).Where(k => k.First.Count > 0).Select(k => $"{k.Second}: {k.First.Kept / 1024 / k.First.Count} KB kept, {k.First.Last / k.First.Count} wait")); // no text

    /// <summary>One line: each kind with how often, how long at most, and how many stops were longer than 2, 4, 8, 16, 33 and 100 ms.</summary>
    public string Told => _all.All(k => k.Count == 0) ? "none" : string.Join(" · ", Enumerable.Range(0, _all.Length).Where(n => _all[n].Count > 0).Select(n => // no text
        string.Create(CultureInfo.InvariantCulture, $"{_all[n].Count} {Names[n]}: {_all[n].Sum / _all[n].Count:F1} ms each, most {_all[n].Most:F1}, over {string.Join("/", _steps)} ms {string.Join("/", _all[n].Over)}"))); // no text
}
