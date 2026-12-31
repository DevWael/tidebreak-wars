using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Which of the possible causes holds up a battle? The same battle with the settings of the player, each time with one thing else.
/// How many points the window has and how many pictures are on their way is decided when the program begins, so the test ends and
/// begins the game again for them, up to three parts. What was measured and which part is next waits in a file. docs/speed.md tells how to read it.
/// </summary>
public partial class SpeedTest
{
    private const string Between = "user://speed-parts.cfg";
    private const double Late = 34; // ms: two turns of a screen with 60 Hz. What is longer one sees as a stop
    private const double Try = 5;   // seconds of a battle for each
    private static int Here = 1; // the part that this start does

    /// <summary>Whether the test has begun the game again for its next part. It answers only once, so a part that breaks off is not tried again.</summary>
    internal static bool GoesOn()
    {
        using var file = new ConfigFile();
        if (!file.LoadWhole(Between)) return false;
        int next = file.GetValue("parts", "Next", 0).AsInt32();
        if (next is < 2 or > 3 || Time.GetUnixTimeFromSystem() - file.GetValue("parts", "At", 0.0).AsDouble() is < 0 or > 120) return false;
        Here = next;
        file.SetValue("parts", "Next", 0);
        file.SaveWhole(Between);
        return true;
    }

    /// <summary>One battle. Held: ms in each second that pictures took longer than two turns of the screen.</summary>
    /// <param name="Id">What was else: points, V-Sync and pictures on their way.</param>
    internal readonly record struct Way(string Id, double Usual, double Held, int Stops, double Longest, double Waiting, double Card)
    {
        public string Tell => $"  {Id,-52} usual {Usual,5:F1} ms · {Stops,3} pictures over {Late:F0} ms · held up {Held,5:F1} ms in each second · longest {Longest,5:F1}, of that waiting {Waiting:F1} · graphics card {Card:F1}"; // no text
    }

    private const int Host = 1200; // units of both sides, as in a match of four against four

    /// <summary>The size at which the owner saw the game stop: both armies grow, and the camera goes far away.</summary>
    private async Task Gather()
    {
        _battle!.Paused = true;
        int before = _army.Length;
        Array.Resize(ref _army, Host);
        Array.Fill(_army, -1, before, Host - before);
        _zoom = 330; // as far as a player can go
        Muster();
        World world = _battle.Match.World;
        Report($"Now {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Kind[i] != Mover.Fixed)} units, seen from far away."); // no text
        await Quiet(3);
    }

    private readonly List<Way> _ways = [];
    private static string Drawn => WindowPoints.All ? "all points" : "half of the points"; // no text

    private async Task<Way> OneMore(string id, Action change)
    {
        Video.Load();
        Video.Set(Setting.FrameLimit, 0, save: false);
        change();
        Muster();
        _battle!.Paused = false;
        await Quiet(1.5);
        await Fight(0.8);
        Record();
        double began = Now;
        while (_count < (_quick ? Behind + 4 : 40) || !_quick && Now - began < Try) await Frames(1);
        StopRecording();
        Spent.Switch(false);
        _battle.Paused = true;
        int count = _count - Behind;
        for (int n = 0; n < count; n++) (_pictures[n].Drawing, _pictures[n].Card) = (_pictures[n + Behind].Drawing, _pictures[n + Behind].Card);
        Picture[] all = _pictures[..count];
        Picture worst = all.MaxBy(p => p.Frame);
        var way = new Way(id, Middle(all.Select(p => p.Frame)), all.Sum(p => Math.Max(0, p.Frame - Late)) / Math.Max(0.001, all.Sum(p => p.Frame) / 1000), all.Count(p => p.Frame > Late),
            worst.Frame, Math.Max(0, worst.Frame - worst.Scripts - worst.Setup - worst.Drawing), Middle(all.Select(p => p.Card)));
        _ways.Add(way);
        Report(way.Tell);
        return way;
    }

    private static void Sync(bool on) => Video.Set(Setting.VSync, on ? 1 : 0, save: false);

    /// <summary>The part of the test that this start of the program does. True: it is over, and the next one begins by itself.</summary>
    private async Task<bool> Causes()
    {
        Say(T("Looking for what stops the pictures ..."));
        Report("");
        if (Here == 1) Report($"The same battle with the settings of the player ({Named(OwnPreset())}), each time with one thing else:"); // no text
        await Gather();
        string where = $"{Drawn}, {(Behind == 3 ? "three" : "two")} on their way"; // no text
        if (Here < 3)
        {
            await OneMore($"{where}, V-Sync on", () => Sync(true)); // no text
            await OneMore($"{where}, V-Sync off", () => Sync(false)); // no text
        }
        else await OneMore($"{where}, V-Sync on", () => Sync(true)); // no text
        if (Here == 1)
        {
            await OneMore($"{where}, V-Sync on, plain enlarging", () => { Sync(true); Video.Set(Setting.Upscaling, 0, save: false); }); // no text
            await Steps();
        }
        // The other parts need a new start. Only a Mac with a very large screen has another number of points.
        if (!WindowPoints.OnMac) return false;
        int next = Here == 1 && !WindowPoints.Matters ? 3 : Here + 1;
        if (next > 3) return false;
        bool all = next == 2 ? !WindowPoints.All : Here == 1 ? WindowPoints.All : BestPoints();
        KeepParts(next);
        if (!WindowPoints.Begin(all, next == 3 ? 3 : 2)) return false;
        Say(T("The game begins again by itself for the next part."));
        await Frames(20);
        WindowPoints.Again(GetTree(), clean: true);
        return true;
    }

    private static int OwnPreset() { Video.Load(); return Video.Preset; }

    // What was measured with all points and with half of them, V-Sync on, two on their way.
    private Way? Of(string start) => _ways.Where(w => w.Id.StartsWith(start)).Select(w => (Way?)w).FirstOrDefault();

    /// <summary>Whether a way is clearly better: it stops less, or as much and is quicker.</summary>
    internal static bool Better(Way one, Way other, double by = 3) => one.Held < other.Held - by || one.Held < other.Held + by && one.Usual < other.Usual * 0.95;

    // All points only when they cost nothing. With V-Sync both can show as many pictures while the graphics card works much more for one of them.
    private bool BestPoints() => Of("all points, two on their way, V-Sync on") is { } all && Of("half of the points, two on their way, V-Sync on") is { } half ? AllAreFree(all, half) : WindowPoints.All; // no text
    internal static bool AllAreFree(Way all, Way half) => !Better(half, all) && all.Card < half.Card * 1.1;

    /// <summary>What a change in the middle of a battle costs: the longest picture after it, beside a usual one.</summary>
    private async Task Steps()
    {
        Video.Load();
        await Quiet(1.5);
        double usual = (await Look(_quick ? 1 : 14, 0.2)).Frame;
        Viewport view = GetViewport();
        float scale = view.Scaling3DScale;
        int shadows = Video.Get(Setting.Shadows), edges = Video.Get(Setting.Smoothing);
        Vector2 here = _place, away = here + new Vector2(here.X > _battle!.Map.Wide ? -420 : 420, 0); // the map is twice as wide in m as in cells
        (string Name, Action Do, Action Back)[] steps =
        [
            ("nothing", () => { }, () => { }),
            ("the same shadows once more (as every step before 0.20)", Graphics.ShadowsOnceMore, () => { }),
            ("5% fewer lines", () => view.Scaling3DScale = scale * 0.95f, () => view.Scaling3DScale = scale),
            ("less smoke and fewer plants", () => { Video.Set(Setting.Effects, 1, save: false); Video.Set(Setting.Scenery, 1, save: false); }, () => Video.Load()),
            ("another step of shadows", () => Video.Set(Setting.Shadows, shadows > 1 ? shadows - 1 : 2, save: false), () => Video.Load()),
            ("a jump of the camera: new ground is painted", () => _place = away, () => _place = here),
            ("another anti-aliasing", () => Video.Set(Setting.Smoothing, edges == 1 ? 2 : 1, save: false), () => Video.Load()),
        ]; // no text
        var told = new List<string>();
        foreach ((string name, Action act, Action back) in steps)
        {
            double longest = 0, over = 0;
            ulong from = _strain.Began;
            ulong programs = Graphics.Compiled();
            act();
            for (int n = 0; n < (_quick ? 3 : 24); n++)
            {
                await Frames(1);
                double took = (_strain.Began - from) / 1000.0;
                (from, longest, over) = (_strain.Began, Math.Max(longest, took), over + Math.Max(0, took - 1.5 * usual));
            }
            told.Add($"{name}: longest {longest:F0} ms, {over:F0} ms lost in all, {Graphics.Compiled() - programs} programs made"); // no text
            back();
            await Quiet(1);
        }
        Report($"What a change in the middle of a battle costs (a usual picture takes {usual:F1} ms):"); // no text
        foreach (string line in told) Report($"  {line}");
    }

    private void KeepParts(int next)
    {
        using var file = new ConfigFile();
        file.SetValue("parts", "Report", _report.ToString());
        file.SetValue("parts", "Summary", _summary.ToArray());
        file.SetValue("parts", "Took", Took);
        file.SetValue("parts", "Next", next);
        file.SetValue("parts", "At", Time.GetUnixTimeFromSystem());
        file.SetValue("parts", "Quick", _quick);
        for (int n = 0; n < _ways.Count; n++)
        {
            Way w = _ways[n];
            file.SetValue("ways", $"w{n:D2}", new Godot.Collections.Array { w.Id, w.Usual, w.Held, w.Stops, w.Longest, w.Waiting, w.Card });
        }
        file.SaveWhole(Between);
        using var whole = Godot.FileAccess.Open("user://speed-test.txt", Godot.FileAccess.ModeFlags.Write); // if the next part never comes
        whole?.StoreString(_report.ToString());
    }

    private double _before; // seconds of the parts before
    private double Took => _before + Now;

    private bool ReadParts()
    {
        using var file = new ConfigFile();
        if (!file.LoadWhole(Between)) return false;
        _report.Append(file.GetValue("parts", "Report", "").AsString());
        _summary.AddRange(file.GetValue("parts", "Summary", System.Array.Empty<string>()).AsStringArray());
        _quick = file.GetValue("parts", "Quick", false).AsBool();
        _before = file.GetValue("parts", "Took", 0.0).AsDouble();
        if (file.HasSection("ways"))
            foreach (string key in file.GetSectionKeys("ways").Order())
            {
                Godot.Collections.Array w = file.GetValue("ways", key).AsGodotArray();
                _ways.Add(new Way(w[0].AsString(), w[1].AsDouble(), w[2].AsDouble(), w[3].AsInt32(), w[4].AsDouble(), w[5].AsDouble(), w[6].AsDouble()));
            }
        return true;
    }

    /// <summary>A test that broke off in the middle must not leave its trials behind.</summary>
    internal static void TidyParts()
    {
        if (!Godot.FileAccess.FileExists(Between)) return;
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(Between));
        WindowPoints.Queue(2);
    }

    /// <summary>The parts after the first: only the battle, and then the next part or the end.</summary>
    private async Task RunPart()
    {
        await Frames(2);
        if (ReadParts() is false) throw new InvalidOperationException("The parts before are gone."); // no text
        Graphics.Adapts = false;
        AddChild(new Graphics());
        _strain = new Strain(GetTree(), GetViewport());
        Vector2I window = GetWindow().Size;
        await Frames(_quick ? 2 : 60); // a Mac shows an animation while a window fills the screen
        Report("");
        Report($"Part {Here}: window {GetWindow().Size.X} x {GetWindow().Size.Y}, {Drawn}, {Behind} pictures on their way"); // no text
        await Load(Heavy);
        if (!await Causes()) { Decide(); Finish(); }
    }

    /// <summary>Says in plain words what was best, and sets it.</summary>
    private void Decide()
    {
        Video.Load();
        var last = new List<string>();
        Way? all = Of("all points, two on their way, V-Sync on"), half = Of("half of the points, two on their way, V-Sync on"); // no text
        bool points = BestPoints();
        if (all is { } a && half is { } h)
        {
            Video.Set(Setting.SharpText, points ? 1 : 0);
            last.Add($"POINTS OF THE WINDOW: {(points ? "all of them cost nothing here" : "half of them are better")}. Half: {h.Usual:F1} ms usual, {h.Held:F1} ms held up in each second. All: {a.Usual:F1} and {a.Held:F1}. It is set."); // no text
            _summary.Add(points ? T("All points of the screen cost nothing here. Now they are used.") : T("Fewer points are faster here. Now they are used."));
        }
        string start = $"{(points ? "all points" : "half of the points")}, "; // no text
        Way? two = Of(start + "two on their way, V-Sync on"), three = Of(start + "three on their way, V-Sync on"), off = Of(start + "two on their way, V-Sync off"), plain = Of(start + "two on their way, V-Sync on, plain"); // no text
        int queue = 2;
        if (two is { } b && three is { } c)
        {
            if (c.Held < 0.7 * b.Held && b.Held - c.Held > 5) queue = 3; // each more shows an order one picture later
            last.Add($"PICTURES ON THEIR WAY: {queue}. Two: {b.Held:F1} ms held up in each second, three: {c.Held:F1}. It is set."); // no text
        }
        if (two is { } on && off is { } free)
        {
            bool waits = Better(free, on, 5);
            last.Add($"V-SYNC: {(waits ? "off stops less" : "on is as good")}. On: {on.Held:F1} ms held up in each second, off: {free.Held:F1}. It stays as the player set it."); // no text
            if (waits && Video.Has(Setting.VSync)) _summary.Add(T("Without V-Sync the pictures stop less often."));
        }
        if (two is { } sharp && plain is { } soft) last.Add($"ENLARGING: {(Better(soft, sharp, 5) ? "plain is better" : "sharp is as good")}. Sharp: {sharp.Usual:F1} ms usual and {sharp.Held:F1} held up, plain: {soft.Usual:F1} and {soft.Held:F1}. It stays."); // no text
        Way best = _ways.OrderBy(w => w.Held).ThenBy(w => w.Usual).FirstOrDefault();
        if (_ways.Count > 0) last.Add(_ways.Min(w => w.Held) > 10 ? "NONE OF THESE takes the stops away: look for the cause elsewhere." : $"Best of all: {best.Id}."); // no text
        Report("");
        foreach (string line in last) Report(line);
        Report($"The whole test took {Took:F0} s."); // no text
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(Between));
        WindowPoints.Rests = false;
        WindowPoints.Queue(queue);
        WindowPoints.Keep();
    }
}
