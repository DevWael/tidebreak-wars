using System.Diagnostics;
using System.Globalization;
using System.Text;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Notes every moment in which a match stops: a picture that takes longer than LongPicture, and a world that stands still for longer than LongStand
/// although it should go on. Each goes with what is known about its reason into one file, the newest 200, and the report of the speed test
/// shows them. So an evening on the computer of a player tells what no test finds. It is always there and costs some looks at a clock for each
/// picture: memory is only asked for when something was too long. See docs/smooth.md.
/// </summary>
public partial class Stalls : Node
{
    public const double LongPicture = 100, LongStand = 150; // ms
    private const int Most = 200;
    private const string Own = "user://stalls.txt"; // no text
    private const int Behind = 3;                   // pictures: only then Godot tells how long the drawing and the graphics card worked at one

    private readonly Main _main;
    private readonly double _picture, _stand;
    /// <param name="part">Tests want to hear of shorter ones too: a part of the usual lengths.</param>
    public Stalls(Main main, double part = 1)
    {
        (_main, _picture, _stand) = (main, LongPicture * part, LongStand * part);
        ProcessMode = ProcessModeEnum.Always;
    }

    // ---- What others tell, from whatever thread ----

    private static long _saved, _changed;
    /// <summary>A save has held up the rules, for as many ticks of the clock.</summary>
    public static void Saved(long took) { Interlocked.Add(ref _saved, took); LastSave = took * 1000.0 / Stopwatch.Frequency; }
    /// <summary>How long the last one took, in ms.</summary>
    public static double LastSave { get; private set; }
    private static void Changed() => _changed = Stopwatch.GetTimestamp();

    // ---- Each picture ----

    private long _began, _scripts, _drawn;          // when this picture began, when its scripts were ready, and when the engine had drawn it
    private double _paused, _translated, _translatedBeside;
    private double _matchTranslated = double.NaN;    // ms of all threads, when the first minute of this match was over
    private int _matchPieces;
    private int _small, _middle, _large;
    private ulong _shaders;
    private readonly double[] _spent = new double[Spent.Names.Length], _before = new double[Spent.Names.Length];
    private (string Name, double Took) _panel;       // which one took longest in the last picture
    private Battle? _battle;
    private int _tick;
    private long _shown;                            // when the world went on last
    private bool _long;                             // a long picture since then: it is the reason, and is noted by itself
    private readonly List<Stall> _open = [];
    private double _minutes;
    private CleanUps _cleaned = new();              // of this match
    private double _played;                         // minutes of this match
    private int _ticks, _slowTicks, _saves;          // of this match, and how many ticks took over 50 ms, the time that each of them has
    private (double Took, string Of) _slowest;
    private double _longestSave;
    private const int Near = 5;
    private readonly List<Stall> _near = [];         // the longest pictures of this match that were too short to be noted at once
    private int _pictures, _over, _overBy, _far, _farBy; // pictures of this match, those over 16 and over 33 ms, and for how many of them a clean-up was the reason
    private bool _rests = true;

    private sealed class Stall
    {
        public required string Kind, Match, Why;
        public required DateTime At;
        public required double Took;
        public string More = "";
        public int Left = Behind;
    }

    public override void _EnterTree()
    {
        Spent.Keep();
        Video.Changed += Changed;
        GetTree().ProcessFrame += Begin;
        RenderingServer.FramePreDraw += Ready;
        RenderingServer.FramePostDraw += Drawn;
    }

    public override void _ExitTree()
    {
        Video.Changed -= Changed;
        GetTree().ProcessFrame -= Begin;
        RenderingServer.FramePreDraw -= Ready;
        RenderingServer.FramePostDraw -= Drawn;
        foreach (Stall stall in _open) if (stall.Kind == "world" || stall.Took > _picture) Add(stall); // no text
        if (_battle != null) MatchIsOver();
        Write();
    }

    private new void Ready()
    {
        _scripts = Stopwatch.GetTimestamp();
        Spent.Rest(); // or the last part would get all the time in which the engine draws
    }
    private void Drawn() => _drawn = Stopwatch.GetTimestamp();

    private static double Ms(long from, long to) => (to - from) * 1000.0 / Stopwatch.Frequency;

    // One picture is over and the next one begins.
    private void Begin()
    {
        long now = Stopwatch.GetTimestamp(), from = _began;
        (_began, double took) = (now, Ms(from, now));
        double paused = GC.GetTotalPauseDuration().TotalMilliseconds, translated = System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds;
        (int small, int middle, int large) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
        (long fetched, long pushed) = Usage();
        _panel = Spent.TakePanel();
        Battle? battle = _main.Running;
        bool goes = battle is { Paused: false, Frozen: false, IsOver: false, InScene: false } && !_main.Loads && GetWindow().HasFocus();
        if (goes) _minutes += took / 60_000;
        for (int n = _open.Count; n-- > 0;) if (--_open[n].Left <= 0) { Finish(_open[n]); _open.RemoveAt(n); }

        // The first picture after a pause, or in a new match, still belongs to what was before.
        bool fair = goes && !_rests && battle == _battle;
        if (battle != _battle && _battle != null) MatchIsOver();
        double stop = _cleaned.Look(fair);
        if (fair)
        {
            _pictures++;
            _played += took / 60_000;
            if (took > 16.7) { _over++; if (took - stop < 16.7) _overBy++; }
            if (took > 33.4) { _far++; if (took - stop < 33.4) _farBy++; }
        }
        // The first ten seconds are another matter: much happens for the first time then, and it would push out what comes later.
        if (fair && _played > 1 / 6.0 && took > _picture / 2 && took <= _picture && (_near.Count < Near || took > _near.Min(s => s.Took)))
            _open.Add(Picture(took, from, now, paused, translated, small, middle, large, fetched - _fetched, pushed - _pushed));
        if (fair && took > _picture) { _open.Add(Picture(took, from, now, paused, translated, small, middle, large, fetched - _fetched, pushed - _pushed)); _long = true; }
        if (!fair || battle!.Now.Tick != _tick)
        {
            double usual = goes ? 1000.0 / Tide.TicksPerSecond / Math.Max(0.01, battle!.Speed) : 0, stood = Ms(_shown, now);
            var tick = Spent.TakeLongest();
            if (fair) { _ticks++; if (tick.Took > 50) _slowTicks++; if (tick.Took > _slowest.Took) _slowest = tick; }
            double saving = Interlocked.Exchange(ref _saved, 0) * 1000.0 / Stopwatch.Frequency;
            if (saving > 0) { _saves++; _longestSave = Math.Max(_longestSave, saving); }
            if (fair && !_long && stood > Math.Max(_stand, 3 * usual)) _open.Add(Stand(stood, tick, saving, paused - _paused));
            (_shown, _long, _tick) = (now, false, battle?.Now.Tick ?? 0);
        }
        // Asking the engine costs a little more, so not for each picture.
        if (took > _picture / 2 || Engine.GetProcessFrames() % 30 == 0) _shaders = Shaders;
        (_battle, _rests, _paused, _translated, _small, _middle, _large) = (battle, !goes, paused, translated, small, middle, large);
        (_fetched, _pushed) = (fetched, pushed);
        _translatedBeside = TranslatedBeside(translated);
        if (_played >= 1 && double.IsNaN(_matchTranslated)) (_matchTranslated, _matchPieces) = (_translatedBeside + translated, (int)System.Runtime.JitInfo.GetCompiledMethodCount());
        Spent.Sum(_before);
        if (_fresh && Ms(_wrote, now) > 5000) Write();
    }

    private static ulong Shaders => DisplayServer.GetName() == "headless" ? 0 : Ahead.Shaders;

    private static string N1(double number) => number.ToString("0.#", CultureInfo.InvariantCulture); // no text

    // ---- What the system tells of this program ----

    // Two times, then fourteen numbers: the same on Linux and on a Mac.
    [System.Runtime.InteropServices.DllImport("libc")] private static extern int getrusage(int who, long[] into); // no text
    private static readonly long[] _usage = new long[32];
    private static bool _asks = !OperatingSystem.IsWindows();
    private long _fetched, _pushed;

    /// <summary>How many pages of memory had to come back from the disk or from a swap file so far, and how often another program took the processor away.</summary>
    private static (long Fetched, long Pushed) Usage()
    {
        if (!_asks) return default;
        try { if (getrusage(0, _usage) == 0) return (_usage[9], _usage[17]); }
        catch (Exception problem) when (problem is DllNotFoundException or EntryPointNotFoundException) { _asks = false; }
        return default;
    }

    // ---- Why ----

    private Stall Picture(double took, long from, long now, double paused, double translated, int small, int middle, int large, long fetched, long pushed)
    {
        double scripts = _scripts >= from ? Ms(from, _scripts) : took, drawing = _drawn >= _scripts && _scripts >= from ? Ms(_scripts, _drawn) : 0, after = Math.Max(0, took - scripts - drawing), clean = paused - _paused;
        ulong shaders = Shaders - _shaders;
        Spent.Sum(_spent);
        for (int n = 0; n < _spent.Length; n++) _spent[n] -= _before[n];
        int most = Array.IndexOf(_spent, _spent.Max());
        double changed = Ms(_changed, now), saving = _saved * 1000.0 / Stopwatch.Frequency;
        string why = clean > took * 0.4 ? "clean-up of the memory" : fetched > 100 ? "memory came back from the disk" : scripts > took * 0.5 ? $"the game itself, {(_spent[most] > 1 ? Named(most) : "nothing known")}" // no text
            : _changed > 0 && changed < 1500 ? "the graphics were changed" : shaders > 0 && drawing > took * 0.5 ? "new shaders" : drawing > took * 0.5 ? "the engine waits while it draws" : after > took * 0.5 ? "the engine waits after the drawing" : "several"; // no text
        var more = new StringBuilder($"scripts {N1(scripts)}"); // no text
        string parts = string.Join(", ", Enumerable.Range(0, _spent.Length).Where(n => _spent[n] > 2).OrderByDescending(n => _spent[n]).Take(3).Select(n => $"{Spent.Names[n]} {N1(_spent[n])}{(n == (int)Spent.Part.Panels && _panel.Took > 1 ? $": {_panel.Name} {N1(_panel.Took)}" : "")}"));
        if (parts != "") more.Append($" ({parts})");
        more.Append($" + drawing {N1(drawing)} + after it {N1(after)}"); // no text
        more.Append($" · longest tick beside it {Tick(Spent.Longest())} · save {N1(saving)} · {shaders} new shaders · clean-up {N1(clean)}"); // no text
        if (clean > 1 || large > _large) more.Append($" of {small - _small - (middle - _middle)} small, {middle - _middle - (large - _large)} middle, {large - _large} large"); // no text
        more.Append($" · translated {N1(translated - _translated)}, by other threads beside it {N1(TranslatedBeside(translated) - _translatedBeside)}"); // no text
        if (fetched > 0) more.Append($" · {fetched} pages came back from the disk"); // no text
        if (pushed > 20) more.Append($" · {pushed} times another program came first"); // no text
        if (_changed > 0 && changed < 5000) more.Append($" · graphics changed {N1(changed / 1000)} s before"); // no text
        return new Stall { Kind = "picture", Match = Where(), At = DateTime.Now, Took = took, Why = why, More = more.ToString() }; // no text
    }

    private string Named(int part) => part == (int)Spent.Part.Panels && _panel.Took > _spent[part] / 2 ? $"{Spent.Names[part]}: {_panel.Name}" : Spent.Names[part];

    private Stall Stand(double stood, (double Took, string Of) tick, double saving, double clean)
    {
        string why = _battle!.Together != null ? "waits for the others" : saving > stood * 0.4 ? "saving" : tick.Took > stood * 0.4 ? "a long tick of the rules" : clean > stood * 0.4 ? "clean-up of the memory" : "nothing known"; // no text
        var more = new StringBuilder($"longest tick {Tick(tick)} · save {N1(saving)} · clean-up {N1(clean)}"); // no text
        return new Stall { Kind = "world", Match = Where(), At = DateTime.Now, Took = stood, Why = why, More = more.ToString() }; // no text
    }

    private static string Tick((double Took, string Of) tick) => N1(tick.Took) + (tick.Of == "" ? "" : $" ({tick.Of})");

    // All threads together, without the one that draws.
    private static double TranslatedBeside(double own) => System.Runtime.JitInfo.GetCompilationTime().TotalMilliseconds - own;

    private string Where()
    {
        Snapshot now = _battle!.Now;
        int units = 0, all = 0;
        for (int i = 0; i < now.Alive.Length; i++) if (now.Alive[i]) { all++; if (now.Kind[i] != Mover.Fixed) units++; }
        int seconds = now.Tick / Tide.TicksPerSecond;
        return $"{_battle.Match.Setup.Map}, {seconds / 60}:{seconds % 60:00}, {N1(_battle.Speed)}x, {units} units, {all - units} buildings"; // no text
    }

    // What the engine only tells some pictures later.
    private void Finish(Stall stall)
    {
        Rid view = GetViewport().GetViewportRid();
        if (stall.Kind == "picture") stall.More += $" · lately setup {N1(Strain.Setup)}, lists {N1(RenderingServer.ViewportGetMeasuredRenderTimeCpu(view))}, graphics card {N1(RenderingServer.ViewportGetMeasuredRenderTimeGpu(view))}"; // no text
        stall.More += $" · {Video.DrawnLines:F0} lines · memory {System.Environment.WorkingSet >> 20} MB, C# {GC.GetTotalMemory(false) >> 20}, pictures {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) >> 20}"; // no text
        if (stall.Kind == "world" || stall.Took > _picture) { Add(stall); return; } // no text
        _near.Add(stall);
        if (_near.Count > Near) _near.Remove(_near.MinBy(s => s.Took)!);
    }

    private const string Cleaned = "clean-ups"; // no text

    // One line for each match of more than a minute: the clean-ups of C# in it, also where none of them was long enough to be noted.
    private void MatchIsOver()
    {
        if (_played > 1) Add(string.Create(CultureInfo.InvariantCulture, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} · {Main.Version} · {Cleaned} in {_played:F1} min · {_pictures} pictures, over 16.7 ms {_over} ({_overBy} by a clean-up), over 33.4 ms {_far} ({_farBy}) · {_ticks} ticks, over 50 ms {_slowTicks}, longest {Tick(_slowest)} · {_saves} saves, longest {N1(_longestSave)} ms · translated after the first minute {(int)System.Runtime.JitInfo.GetCompiledMethodCount() - _matchPieces} pieces in {N1(System.Runtime.JitInfo.GetCompilationTime().TotalMilliseconds - _matchTranslated)} ms · {CleanUps.Started} · {_cleaned.Told}")); // no text
        foreach (Stall stall in _near.OrderByDescending(s => s.Took)) if (_played > 1) Add(stall);
        _near.Clear();
        _matchTranslated = double.NaN;
        (_ticks, _slowTicks, _saves, _slowest, _longestSave) = (0, 0, 0, default, 0);
        (_cleaned, _played, _pictures, _over, _overBy, _far, _farBy) = (new(), 0, 0, 0, 0, 0, 0);
    }

    // ---- The file ----

    private List<string>? _lines;
    private double _early; // minutes that the file already knew
    private bool _fresh;
    private long _wrote;

    private void Add(Stall stall) => Add($"{stall.At:yyyy-MM-dd HH:mm:ss} · {Main.Version} · {stall.Kind} {stall.Took:F0} ms · {stall.Why} · {stall.Match} · {stall.More}"); // no text

    private void Add(string line)
    {
        if (_lines == null) (_early, _lines) = Read();
        _lines.Add(line);
        if (_lines.Count > Most) _lines.RemoveRange(0, _lines.Count - Most);
        _fresh = true;
    }

    private const string Head = "minutes played: "; // no text

    private static (double Minutes, List<string> Lines) Read()
    {
        try
        {
            string path = ProjectSettings.GlobalizePath(Own);
            if (!File.Exists(path)) return (0, []);
            string[] lines = File.ReadAllLines(path);
            bool head = lines.Length > 0 && lines[0].StartsWith(Head);
            return (head && double.TryParse(lines[0][Head.Length..], CultureInfo.InvariantCulture, out double minutes) ? minutes : 0, [.. lines.Skip(head ? 1 : 0).Where(l => l != "")]);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { return (0, []); }
    }

    // Beside the drawing. A disk that does not want it is no trouble for a player.
    private void Write()
    {
        (_fresh, _wrote) = (false, Stopwatch.GetTimestamp());
        if (_lines == null && _minutes < 1) return;
        if (_lines == null) (_early, _lines) = Read();
        string text = $"{Head}{(_early + _minutes).ToString("F1", CultureInfo.InvariantCulture)}\n{string.Join('\n', _lines)}\n", path = ProjectSettings.GlobalizePath(Own); // no text
        Task before = _writing;
        _writing = Beside.Run(async () =>
        {
            await before;
            try { File.WriteAllText(path, text); }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException) { }
        });
    }
    private static Task _writing = Task.CompletedTask;

    /// <summary>For the report of the speed test: how often, why, and the newest ones.</summary>
    public static IEnumerable<string> Told(int newest = 60)
    {
        (double minutes, List<string> lines) = Read();
        string[] cleaned = [.. lines.Where(l => l.Contains($" · {Cleaned} in "))];
        lines.RemoveAll(cleaned.Contains);
        if (cleaned.Length > 0) yield return $"Clean-ups of C# in the newest {Math.Min(20, cleaned.Length)} matches:"; // no text
        foreach (string line in cleaned.TakeLast(20)) yield return "  " + line;
        if (lines.Count == 0) { yield return minutes < 1 ? "Stops in matches: nothing was played yet with a version that notes them." : $"Stops in matches: none in {minutes:F0} minutes."; yield break; } // no text
        yield return $"Stops in matches, the newest {lines.Count} in at most {minutes:F0} minutes (pictures over {LongPicture:F0} ms, a world that stands over {LongStand:F0} ms):"; // no text
        foreach (var why in lines.Select(l => l.Split(" · ")).Where(p => p.Length > 3).GroupBy(p => $"{p[2].Split(' ')[0]}: {p[3]}").OrderByDescending(g => g.Count()))
            yield return $"  {why.Count(),4} x {why.Key}, longest {why.Max(p => int.TryParse(p[2].Split(' ').ElementAtOrDefault(1), out int ms) ? ms : 0)} ms"; // no text
        foreach (string line in lines.TakeLast(newest)) yield return "  " + line;
    }
}
