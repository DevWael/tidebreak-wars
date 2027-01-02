using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: says what a picture of the game consists of. --weigh=PART,PART,... on --map=NAME puts up the same scenes in every
/// version of the game: base, town (40 buildings), fight (300 units), war (800), late (eight players, --minutes=20), night, storm, stormnight, giant, village.
/// It counts drawings, triangles and memory, and times the work of the processor. --pieces hides one thing after the other and says what
/// each is worth, --textures lists the largest pictures. --headless times only, without the noise of a renderer that works on the same processors; --many=6000 goes on for longer than 20 s. --shot=FOLDER keeps a picture of each. See docs/smooth.md.
/// </summary>
public partial class Weigh(Main main, string parts, Action<double>? told = null) : Node
{
    /// <summary>The models are chosen as if the picture had so many lines, however small the window is.</summary>
    public static float Lines { get; } = OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--weigh") || a == "--strip=weight") ? 1440 : 0;

    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal; // no text
    private static readonly string[] Kinds = Option("kinds", "halberd,riflemen,skiff-lancer,halberd,lamplighter,panther,missile-team,skiff-lancer,steppe-raider,riflemen").Split(','); // no text; for example vehicles only
    private readonly string _map = Main.WantedMap ?? Map.WaddenSea;
    private Battle _battle = null!;
    private double _began, _scripts;

    public override async void _Ready()
    {
        RenderingServer.FramePreDraw += () => _scripts = (Time.GetTicksUsec() - _began) / 1000;
        AudioServer.SetBusMute(0, true);
        // Without a screen the engine rests 6.9 ms after each picture, and that would be all that one measures. Give --fixed-fps 60 too, so that each picture has the same work.
        if (DisplayServer.GetName() == "headless") OS.LowProcessorUsageModeSleepUsec = 1; // no text
        // As for somebody who has been in the menu for some seconds.
        if (told == null && !OS.GetCmdlineUserArgs().Contains("--unrehearsed")) { Rehearsal.Begin(); while (Rehearsal.Done.Methods == 0) await Frames(1); GD.Print($"{CleanUps.Started}, rehearsal: {Rehearsal.Done.Methods} methods in {Rehearsal.Done.Seconds:F1} s"); }
        try { foreach (string part in parts.Split(',')) await Scene(part); }
        catch (Exception problem) { GD.PrintErr(problem); }
        if (told != null) told(_asked); else Beside.Quit(GetTree());
    }
    private double _asked = 9999; // KB for a picture, and what a scene that broke says

    private async Task Frames(int count) { for (int n = 0; n < count; n++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); _began = Time.GetTicksUsec(); } }

    private async Task Scene(string part)
    {
        if (part == "saving") { await Saving(); return; } // no text
        (WeatherView.Forced, bool drawn) = (null, DisplayServer.GetName() != "headless");
        bool late = part is "late" or "latenight" or "latestorm", dark = part.EndsWith("night"), storm = part.EndsWith("storm") || part == "stormnight"; // no text
        MatchSetup setup = late ? MatchSetup.Teams(3, _map, "1v1v1v1v1v1v1v1") : MatchSetup.Bases(3, null, BotLevel.Medium).With("france", "russia") with { Map = _map, PointsToWin = 1_000_000 };
        _battle = main.StartMatch(setup, open: true);
        World world = _battle.Match.World;
        const int tick = Tide.RisingAt + 22 * Tide.TicksPerSecond;
        _battle.SkipTo(late ? (int)(Option("minutes", "20").ToFloat() * 60 * Tide.TicksPerSecond) : tick);
        Vector2 at = new(_battle.StartView.X, _battle.StartView.Z);
        if (part == "town") at = Build(40);
        else if (late) at = Busiest();
        else if (part == "village") at = Village();
        else if (part.StartsWith("fleet")) at = Fleet(); // no text
        else if (!part.StartsWith("base")) at = Armies(part is "war" ? 400 : 150, part == "giant");
        float zoom = Option("zoom", "205").ToFloat();
        _battle.LookFrom(at, zoom, 0);
        if (dark) _battle.ForceNight(true);
        if (storm) WeatherView.Forced = (WeatherKind.Rain, 60, false);
        // The battle goes on for some seconds, so that there is smoke, and the time of the script is that of a real picture.
        Viewport view = GetViewport();
        view.Disable3D = true;
        if (OS.GetCmdlineUserArgs().Contains("--no-hud")) _battle.HideHud();
        List<double> scripts = [];
        (int first, int second) = (GC.CollectionCount(0), GC.CollectionCount(2));
        long asked = GC.GetTotalAllocatedBytes();
        TimeSpan paused = GC.GetTotalPauseDuration();
        (TimeSpan translated, long pieces) = (System.Runtime.JitInfo.GetCompilationTime(true), System.Runtime.JitInfo.GetCompiledMethodCount(true));
        GD.Print("WEIGHING"); // a profiler can begin
        await Frames(drawn ? 20 : 60);
        int pictures = drawn ? Option("warm", "60").ToInt() : Option("many", "1200").ToInt(); // no text
        var parts_ = new List<double>[Spent.Names.Length];
        for (int k = 0; k < parts_.Length; k++) parts_[k] = [];
        double[] took = new double[Spent.Names.Length];
        bool counts = !drawn && OS.GetCmdlineUserArgs().Contains("--parts"); // no text
        bool air = OS.GetCmdlineUserArgs().Contains("--blink-air"), blink = air || OS.GetCmdlineUserArgs().Contains("--blink"); // no text: the life of the bases goes on and off every half second, so that both are measured in one run. --blink-air: the same with what docs/sky-alive.md added. --swap: the other one begins, WITH and WITHOUT change places
        bool swaps = OS.GetCmdlineUserArgs().Contains("--swap"); // no text
        if (counts) { Spent.Switch(true); Spent.EachPanel = []; }
        Wants? wants = OS.GetCmdlineUserArgs().Contains("--wants") ? new() : null; // no text: who asks for memory
        if (wants != null) (Spent.Weighs, asked) = (true, GC.GetTotalAllocatedBytes());
        Array.Clear(Spent.Asked); Spent.AskedOfPanel.Clear();
        long here = GC.GetAllocatedBytesForCurrentThread();
        for (int n = 0; n < pictures; n++)
        {
            if (air) Soaring.Flies = (n / 37 % 2 == 0) != swaps; else if (blink) BuildingLife.Shows = n / 37 % 2 == 0;
            _battle.LookFrom(at, zoom, 0);
            double from = _began;
            await Frames(1);
            scripts.Add(drawn ? _scripts : (_began - from) / 1000);
            if (counts) { Spent.Rest(); Spent.Take(took); for (int k = 0; k < took.Length; k++) parts_[k].Add(took[k]); }
        }
        if (counts && blink)
            for (int on = 0; on < 2; on++)
                GD.Print($"  {(on == 0 ? "WITH" : "WITHOUT")} " + string.Join(", ", Spent.Names.Select((name_, k) => $"{name_} {parts_[k].Where((_, n) => n / 37 % 2 == on && n % 37 > 2).Order().Skip(20).SkipLast(60).Average():F4}"))); // no text
        // Which pictures were the longest, and what they did.
        if (wants != null) { GD.Print($"  this thread asks for {(GC.GetAllocatedBytesForCurrentThread() - here) / 1024.0 / pictures:F1} KB for a picture, all of them {(GC.GetTotalAllocatedBytes() - asked) / 1024.0 / pictures:F1}: " + string.Join(", ", Spent.Names.Select((name_, n) => $"{name_} {Spent.Asked[n] / 1024.0 / pictures:F1}"))); GD.Print("  bytes of the panels: " + string.Join(", ", Spent.AskedOfPanel.OrderByDescending(a => a.Value).Take(24).Select(a => $"{a.Key} {a.Value / pictures}"))); wants.Tell(); } // no text
        if (counts) foreach ((double took_, int n) in scripts.Select((s, n) => (s, n)).OrderByDescending(s => s.s).Take(5)) GD.Print($"  picture {n}: {took_:F1} ms, " + string.Join(", ", Spent.Names.Select((name_, k) => (name_, Took: parts_[k][n])).Where(p => p.Took > 0.4).OrderByDescending(p => p.Took).Select(p => $"{p.name_} {p.Took:F1}"))); // no text
        if (counts) GD.Print("  PARTS "+ string.Join(", ", Spent.Names.Select((name_, k) => $"{name_} {parts_[k].Order().ElementAt(parts_[k].Count / 2):F3}")) + " ms in the middle");
        if (counts) GD.Print("  PANELS " + string.Join(", ", Spent.EachPanel!.OrderByDescending(e => e.Value.All).Take(14).Select(e => $"{e.Key} {e.Value.All / pictures:F3} (most {e.Value.Most:F1})")) + " ms for each picture"); // no text
        _asked = (GC.GetTotalAllocatedBytes() - asked) / 1024.0 / (pictures + 60);
        double[] order = [.. scripts.Order()];
        string name = $"{_map}, {part}"; // no text
        GD.Print($"WEIGH {name}: {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Kind[i] != Mover.Fixed)} units, {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Kind[i] == Mover.Fixed)} buildings");
        if (!drawn) GD.Print("  in turn, 10 s each, middle and most: " + string.Join(", ", scripts.Chunk(600).Select(c => $"{c.Order().ElementAt(c.Length / 2):F2} {c.Max():F1}"))); // no text
        if (!drawn) GD.Print($"  scripts of a picture: middle {order[order.Length / 2]:F2} ms, average {order.Average():F2}, 99% {order[(int)(order.Length * 0.99)]:F1}, most {order[^1]:F1}, over 10 ms {order.Count(s => s > 10)} and over 16 ms {order.Count(s => s > 16)} of {order.Length}, all of the first second {scripts.Take(60).Sum():F0} ms; asks for {(GC.GetTotalAllocatedBytes() - asked) / 1024.0 / (pictures + 60):F0} KB, {GC.CollectionCount(0) - first} clean-ups ({GC.CollectionCount(2) - second} large), {(GC.GetTotalPauseDuration() - paused).TotalMilliseconds:F0} ms; {System.Runtime.JitInfo.GetCompiledMethodCount(true) - pieces} pieces of the program translated in the way of a picture, {(System.Runtime.JitInfo.GetCompilationTime(true) - translated).TotalMilliseconds:F0} ms");
        _battle.Paused = true;
        _battle.SkipTo(0); // waits for the tick that still runs beside the picture
        view.Disable3D = false;
        if (drawn)
        {
            await Frames(4);
            (long[] all, double time) = await Count();
            GD.Print($"  picture: {all[0]:N0} calls and {all[1]:N0} triangles, shadows {all[2]:N0} calls and {all[3]:N0}, panels {all[4]:N0} calls; {time:F0} ms");
            if (Option("shot", "") is { Length: > 0 } folder) view.GetTexture().GetImage().SavePng($"{folder}/{_map.Replace(' ', '-')}-{part}.png"); // no text
            if (OS.GetCmdlineUserArgs().Contains("--pieces")) await Pieces(all, time);
            if (OS.GetEnvironment("LOOKS_FOLDER") is { Length: > 0 } looks) await Ask(looks, part, at, zoom); // no text
            if (OS.GetCmdlineUserArgs().Contains("--textures")) Textures();
        }
        GD.Print($"  memory: program {Resident()} MB, C# {GC.GetTotalMemory(false) >> 20} MB, engine {OS.GetStaticMemoryUsage() >> 20} MB, pictures {Used(RenderingServer.RenderingInfo.TextureMemUsed)} MB, buffers {Used(RenderingServer.RenderingInfo.BufferMemUsed)} MB");
        if (drawn) return;
        double[] ticks = [.. Enumerable.Range(0, 600).Select(_ => { long from = Stopwatch.GetTimestamp(); _battle.Match.World.Events.Clear(); _battle.Match.Step(); return Stopwatch.GetElapsedTime(from).TotalMilliseconds; }).Order()];
        GD.Print($"  tick: average {ticks.Average():F2} ms, 99% {ticks[594]:F1}, most {ticks[^1]:F1}");
    }

    /// <summary>
    /// For tools/costs.py: a layer below the renderer counts one picture for each preset. It counts the picture after the one that finds the question.
    /// The numbers of the game itself stand in the same line.
    /// </summary>
    private async Task Ask(string folder, string part, Vector2 at, float zoom)
    {
        foreach (Quality level in Option("levels", "High").Split(',').Select(Enum.Parse<Quality>)) // no text
        {
            Graphics.Set(level, Option("scale", "1").ToFloat()); // no text
            Graphics.Also(Option("set", "")); // no text
            // Plants and people come or go, and each shader gets its own program: before that the engine takes a slower one that can do everything.
            ulong made = 0;
            for (int n = 0, calm = 0; n < 120 && (n < 12 || calm < 8); n++)
            {
                _battle.LookFrom(at, zoom, 0);
                await Frames(1);
                calm = Graphics.Compiled() == made ? calm + 1 : 0;
                made = Graphics.Compiled();
            }
            (long[] all, double time) = await Count(1);
            string name = $"{part}-{level}", answer = $"{folder}/{name}.txt"; // no text
            System.IO.File.Delete(answer);
            System.IO.File.WriteAllText($"{folder}/ask.new", name); // no text
            System.IO.File.Move($"{folder}/ask.new", $"{folder}/ask", true); // no text
            for (int n = 0; n < 20 && !System.IO.File.Exists(answer); n++) await Frames(1);
            Vector2I size = GetWindow().Size;
            GD.Print($"COSTS {name} {size.X} {size.Y} {string.Join(' ', all)} {Used(RenderingServer.RenderingInfo.TextureMemUsed)} {Used(RenderingServer.RenderingInfo.BufferMemUsed)} {time:F0}"); // no text
            if (Option("shot", "") is { Length: > 0 } shots) GetViewport().GetTexture().GetImage().SavePng($"{shots}/{name}.png"); // no text
        }
    }

    /// <summary>The village at --village=X,Y, with some of one's own men in it, so that it is in sight.</summary>
    private Vector2 Village()
    {
        World world = _battle.Match.World;
        float[] place = [.. Option("village", "0,0").Split(',').Select(v => v.ToFloat())]; // no text
        Vector2 at = new(place[0], place[1]);
        int man = world.Types.Find("riflemen"); // no text
        foreach (int cell in Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.CanPark(world.Types[man].Mover, c)).OrderBy(c => new Vector2(world.Map.CentreX(c) / 1000f, world.Map.CentreY(c) / 1000f).DistanceSquaredTo(at)).Where((_, n) => n % 40 == 0).Take(8).ToArray())
            world.Add(man, 0, cell, quietly: true);
        _battle.SkipTo(world.Tick + 3);
        return at;
    }

    /// <summary>The largest pictures in the memory of the graphics card, and all of a folder together.</summary>
    private static void Textures()
    {
        var all = RenderingServer.Singleton.Call("texture_debug_usage").AsGodotArray<Godot.Collections.Dictionary>().Select(t => (Path: t["path"].AsString(), Size: $"{t["width"]} x {t["height"]} x {t["depth"]}, format {t["format"]}", Bytes: t["bytes"].AsInt64())).ToArray(); // no text
        foreach (var group in all.GroupBy(t => t.Path == "" ? "made by the program" : t.Path[..(t.Path.LastIndexOf('/') + 1)]).OrderByDescending(g => g.Sum(t => t.Bytes)).Take(12)) GD.Print($"    {group.Sum(t => t.Bytes) / 1048576.0,7:F1} MB in {group.Count(),4} pictures: {group.Key}"); // no text
        foreach (var one in all.OrderByDescending(t => t.Bytes).Take(24)) GD.Print($"    {one.Bytes / 1048576.0,7:F1} MB {one.Size} {one.Path}"); // no text
    }

    private static ulong Used(RenderingServer.RenderingInfo what) => RenderingServer.GetRenderingInfo(what) >> 20;
    private static long Resident() => System.IO.File.Exists("/proc/self/status") ? long.Parse(System.IO.File.ReadLines("/proc/self/status").First(l => l.StartsWith("VmRSS")).Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]) >> 10 : 0; // no text

    /// <summary>Calls and triangles of the picture, of the shadows, and calls of the panels.</summary>
    private async Task<(long[], double)> Count(int pictures = 3)
    {
        List<double> times = [];
        for (int n = 0; n < pictures; n++) { long from = Stopwatch.GetTimestamp(); await Frames(1); times.Add(Stopwatch.GetElapsedTime(from).TotalMilliseconds); }
        Rid view = GetViewport().GetViewportRid();
        long Of(RenderingServer.ViewportRenderInfoType type, RenderingServer.ViewportRenderInfo info) => RenderingServer.ViewportGetRenderInfo(view, type, info);
        return ([Of(RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame), Of(RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.PrimitivesInFrame),
            Of(RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame), Of(RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.PrimitivesInFrame),
            Of(RenderingServer.ViewportRenderInfoType.Canvas, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)], times.Min());
    }

    /// <summary>Without each of the things that are drawn: what is less then is what it costs.</summary>
    private async Task Pieces(long[] all, double time)
    {
        var groups = _battle.GetChildren().OfType<Node3D>().SelectMany(c => c is Terrain ? c.GetChildren().OfType<Node3D>().Select(g => (g, "Terrain/")) : [(c, "")]).Where(g => g.Item1 is not (Camera3D or Light3D)).GroupBy(g => g.Item2 + g.Item1.GetType().Name); // no text
        var found = new List<(long, string)>();
        foreach (var group in groups)
        {
            Node3D[] shown = [.. group.Select(g => g.Item1).Where(g => g.Visible)];
            if (shown.Length == 0) continue;
            foreach (Node3D one in shown) foreach (VisualInstance3D part in Within(one)) RenderingServer.InstanceSetVisible(part.GetInstance(), false);
            await Frames(1);
            (long[] without, double less) = await Count(1);
            foreach (Node3D one in shown) foreach (VisualInstance3D part in Within(one)) RenderingServer.InstanceSetVisible(part.GetInstance(), part.IsVisibleInTree());
            if (all[0] != without[0] || all[2] != without[2]) found.Add((all[1] + all[3] - without[1] - without[3], $"    {group.Key,-34} {all[0] - without[0],6} calls {all[1] - without[1],10:N0} triangles, shadows {all[2] - without[2],6} {all[3] - without[3],10:N0}, {time - less,6:F0} ms")); // no text
        }
        foreach ((_, string line) in found.OrderByDescending(f => f.Item1)) GD.Print(line);
    }

    private static IEnumerable<VisualInstance3D> Within(Node node) => (node is VisualInstance3D self ? [self] : Array.Empty<VisualInstance3D>()).Concat(node.GetChildren().SelectMany(Within));

    private Vector2 Build(int count)
    {
        World world = _battle.Match.World;
        int home = world.Map.Home(world.StartOf(0), Mover.Land);
        int[] kinds = [.. world.Types.All.Where(t => t.IsBuilding && t.Army == "nato" && !t.OnWater && t.Wide <= 8 && t.Deep <= 8 && !t.Id.Contains("wall") && !t.Id.Contains("gate")).Select(t => t.Index)]; // no text
        int put = 0;
        foreach (int cell in Enumerable.Range(0, world.Map.Cells).OrderBy(c => Far(c, home)).Take(12000))
        {
            if (put == count) break;
            // The next kind in turn that may stand here: some never may, such as one that needs a vent.
            int kind = Enumerable.Range(put, kinds.Length).Select(n => kinds[n % kinds.Length]).FirstOrDefault(k => world.CanPlace(k, cell), -1);
            if (kind < 0) continue;
            UnitType type = world.Types[kind];
            world.Add(type.Index, 0, cell, quietly: true);
            put++;
        }
        return new Vector2(world.Map.CentreX(home), world.Map.CentreY(home)) / 1000;
        double Far(int a, int b) => new Vector2(world.Map.CentreX(a) - world.Map.CentreX(b), world.Map.CentreY(a) - world.Map.CentreY(b)).LengthSquared();
    }

    /// <summary>As in the speed test: two armies around the vent in the middle of the map.</summary>
    private Vector2 Armies(int each, bool giants)
    {
        World world = _battle.Match.World;
        Map map = world.Map;
        int tick = world.Tick;
        Vector2 middle = new Vector2(map.Wide, map.High) / 2, vent = map.Vents.Select(v => new Vector2(map.CentreX(v.Cell), map.CentreY(v.Cell)) / 1000).MinBy(v => v.DistanceTo(middle));
        var places = new Dictionary<(Mover, byte), int>();
        for (int n = 0; n < 2 * each; n++)
        {
            byte player = (byte)(n % 2);
            int type = world.Types.Find(Kinds[n / 2 % Kinds.Length]);
            Mover mover = world.Types[type].Mover;
            if (!places.TryGetValue((mover, player), out int cell))
            {
                Vector2 wanted = vent + new Vector2(player == 0 ? -38 : 38, player == 0 ? 26 : -26);
                places[(mover, player)] = cell = Enumerable.Range(0, map.Cells).Where(c => map.CanPark(mover, c) && !map.IsClosed(mover, c, tick)).MinBy(c => new Vector2(map.CentreX(c) / 1000f, map.CentreY(c) / 1000f).DistanceSquaredTo(wanted));
            }
            world.Add(type, player, cell, quietly: true);
        }
        if (giants)
            for (byte player = 0; player < 2; player++)
                if (world.Types.All.FirstOrDefault(t => t.Id == (player == 0 ? "longlight" : "domna")) is { } giant) // no text
                    world.Add(giant.Index, player, map.CellAt((int)((vent.X + (player == 0 ? -34 : 34)) * 1000), (int)((vent.Y + (player == 0 ? -14 : 14)) * 1000)));
        for (byte player = 0; player < 2; player++)
            _battle.Match.Give(new Command(player, OrderKind.AttackMove, map.CellAt((int)(vent.X * 1000), (int)(vent.Y * 1000)), -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && world.Kind[i] != Mover.Fixed).Select(world.IdOf)]));
        _battle.SkipTo(tick + 1);
        return vent;
    }

    private Vector2 Busiest()
    {
        World world = _battle.Match.World;
        Vector2[] all = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i]).Select(i => new Vector2(world.X[i], world.Y[i]) / 1000)];
        return all.MaxBy(a => all.Count(b => a.DistanceSquaredTo(b) < 80 * 80));
    }
}
