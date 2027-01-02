using System.Diagnostics;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the single long pictures of a match, and what was new in each. --firsts=PART,PART,... on --map=NAME with --teams=1v1v1...
/// match: the first --minutes=2 from START on. kinds: each kind of unit and building of the countries that play is seen for the first time, fires and
/// falls. powers: each big weapon of them. wild: what the land does. crowd: fifty units come at once and get an order. The longest ticks of the rules are told too. In real time and with 60 pictures a second, or a tick of the rules would hold up more pictures
/// than for a player. --over=8 is the length from which a picture is told, in ms. --shaders tells first where most shaders were made. With --headless the times are those of the program alone, with a renderer
/// the shaders that were made are counted too. See docs/smooth.md.
/// </summary>
public partial class Firsts(Main main, string parts) : Node
{
    private static string Option(string name, string normal) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? normal; // no text
    private readonly double _over = Option("over", "8").ToFloat(); // no text

    private readonly record struct Slow(string Part, string What, double At, double Took, double Worked, double Translated, double Collected, int Pieces, ulong Shaders, long Asked, string Spent);
    private readonly List<Slow> _slow = [];
    private readonly List<double> _all = [], _works = [];
    private readonly List<double> _apart = []; // ms from the beginning of each picture to the next: this is what the eye sees, also when something comes after the drawing
    private Battle _battle = null!;
    private string _part = "", _what = "";
    private bool _counts, _sets;
    private long _from;
    private double _translated, _collected;
    private WorkClock _clock;
    private (long Own, long Forced) _waits;
    private int _pieces;
    private ulong _shaders;
    private long _asked;

    public override async void _Ready()
    {
        AudioServer.SetBusMute(0, true);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a == "--traces" || a.StartsWith("--traces=")) is { } traces) CleanUpTrace.Begin(traces.Length > 9 ? traces[9..].ToFloat() : 3); // no text
        if (Option("preset", "") is not "" and var level) Video.SetPreset(level.ToInt(), save: false); // 0 is Low // no text
        Engine.MaxFps = 60;
        if (DisplayServer.GetName() == "headless") OS.LowProcessorUsageModeSleepUsec = 1; // no text
        // As for somebody who has been in the menu for some seconds. The menu begins with it when all else is ready.
        bool menu = parts == "menu"; // no text
        // --hasty=2: like somebody who has pressed START so many seconds after the menu began with it.
        double hasty = Option("hasty", "0").ToFloat(); // no text
        for (long from = Stopwatch.GetTimestamp(); Rehearsal.Done.Methods == 0 && !menu && (hasty == 0 || Stopwatch.GetElapsedTime(from).TotalSeconds < hasty);) await Frames(1);
        Spent.Switch(true);
        AddChild(new Broom());
        GetTree().ProcessFrame += Begin;
        // Without a renderer nobody says that a picture is drawn. Then it is over when the last one in the tree has done its work and
        // everything is painted: that waits until then, so the end has to wait behind it.
        if (parts.Contains("whole")) Spent.Weighs = true; // no text
        bool drawn = DisplayServer.GetName() != "headless"; // no text
        if (drawn) RenderingServer.FramePostDraw += End; else GetTree().Root.CallDeferred(Node.MethodName.AddChild, new Last { Over = () => Callable.From(End).CallDeferred(), ProcessPriority = int.MaxValue, ProcessMode = ProcessModeEnum.Always });
        if (menu) await InTheMenu();
        else try { foreach (string part in parts.Split(',')) await Play(_part = part); }
        catch (Exception problem) { GD.PrintErr(problem); }
        GetTree().ProcessFrame -= Begin;
        if (drawn) RenderingServer.FramePostDraw -= End;
        Beside.Quit(GetTree());
    }

    private partial class Last : Node
    {
        public Action Over { get; init; } = () => { };
        public override void _Process(double delta) => Over();
    }

    // One picture is from here to the moment in which the engine has drawn it. What it rests after that does not count.
    private void Begin()
    {
        if (_counts && _from != 0) _apart.Add(Stopwatch.GetElapsedTime(_from).TotalMilliseconds);
        (_from, _translated, _collected) = (Stopwatch.GetTimestamp(), System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds, GC.GetTotalPauseDuration().TotalMilliseconds);
        (_pieces, _shaders, _asked) = ((int)System.Runtime.JitInfo.GetCompiledMethodCount(true), Ahead.Shaders, GC.GetAllocatedBytesForCurrentThread());
        Spent.Take(_spent);
        _waits = WorkClock.Waits();
        _clock = WorkClock.Start(); // what takes longer than it works was waiting: only so can one tell a slow piece of the game from a busy machine
    }

    private readonly double[] _spent = new double[Spent.Names.Length];

    private void End()
    {
        double took = Stopwatch.GetElapsedTime(_from).TotalMilliseconds, worked = _clock.Work;
        Spent.Rest();
        if (_sets) { _sets = false; if (!_drawn) return; } // the work of this test itself
        if (!_counts || _from == 0) return;
        _all.Add(took);
        _works.Add(worked);
        (long own, long forced) = WorkClock.Waits();
        ulong shaders = Ahead.Shaders - _shaders;
        string news = Names ? New() : "";
        if (news.Length > 0) GD.Print($"SHADERS {_part} {(_battle == null ? 0 : _battle.Now.Tick / (double)Tide.TicksPerSecond):F1} s, {What()}: {news}"); // no text
        if (took < _over && shaders == 0) return;
        Spent.To(Spent.Part.Rest);
        Spent.Take(_spent);
        double? menuTime = _battle == null ? Time.GetTicksMsec() / 1000.0 : null;
        _slow.Add(new Slow(_part, What(), menuTime ?? _battle.Now.Tick / (double)Tide.TicksPerSecond, took, worked, System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds - _translated, GC.GetTotalPauseDuration().TotalMilliseconds - _collected,
            (int)System.Runtime.JitInfo.GetCompiledMethodCount(true) - _pieces, shaders, GC.GetAllocatedBytesForCurrentThread() - _asked,
            string.Join(", ", _spent.Select((ms, n) => (ms, n)).Where(s => s.ms >= 1.5).OrderByDescending(s => s.ms).Select(s => $"{Spent.Names[s.n]} {s.ms:F1}")) + $"; waited by itself {own - _waits.Own} times, lost the processor {forced - _waits.Forced} times")); // no text
    }

    private string What() => _battle == null ? Ahead.Doing : $"{_what} [{string.Join(' ', _battle.Now.Events.Select(e => e.Kind).Distinct().Take(6))}]".Trim();

    private async Task Frames(int count) { while (count-- > 0) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    // --drawn, together with --fixed-fps: a picture is as long as it says, however long it takes to draw. For a computer without a graphics card, where only the number of shaders counts.
    private static readonly bool _drawn = OS.GetCmdlineUserArgs().Contains("--drawn"); // no text
    private async Task Wait(double seconds)
    {
        double passed = 0;
        for (long from = Stopwatch.GetTimestamp(); passed < seconds && _battle.Match.Winner < 0; passed = _drawn ? passed + GetProcessDeltaTime() : Stopwatch.GetElapsedTime(from).TotalSeconds) await Frames(1);
    }

    // The match of the owner, near and far over the place with the most units.
    private async Task Pipelines()
    {
        double minutes = Option("minutes", "10").ToFloat(); // no text
        int[] changes = [.. Option("change", "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(c => c.ToInt())]; // --change=2,0: after a third of the time to High, after two thirds to Low // no text
        int done = 0;
        for (int n = 0; _battle.Now.Tick < minutes * 1200 && _battle.Match.Winner < 0; n++)
        {
            if (done < changes.Length && _battle.Now.Tick >= minutes * 1200 * (done + 1) / (changes.Length + 1)) { GD.Print($"CHANGE to {changes[done]}"); Video.SetPreset(changes[done++], save: false); } // no text
            _battle.LookFrom(Thickest(), n % 3 == 0 ? 330 : n % 3 == 1 ? 200 : 90, 0);
            _what = $"minute {_battle.Now.Tick / 1200.0:F1}"; // no text
            await Wait(6);
        }
    }

    private async Task Play(string part)
    {
        _slow.Clear();
        _all.Clear();
        _works.Clear();
        _apart.Clear();
        _ticks.Clear();
        int tick = 0;
        Spent.EachTick = (took, worked, translated, cleaned, of) => { if (_battle != null) lock (_ticks) _ticks.Add((took, worked, $"{took,6:F1} ms, worked {worked,5:F1}, at tick {_battle.Match.World.Tick - 1}, number {++tick}: {_what}, translated {translated:F1}, tidied up {cleaned:F1}; {of}")); }; // no text
        string map = Main.WantedMap ?? MatchChoice.FirstMap;
        MatchSetup setup = (Main.WantedTeams(ulong.Parse(Option("seed", "3")), false) ?? MatchSetup.Bases(3, null, BotLevel.Medium).With("france", "russia")) with { Map = map, PointsToWin = 1_000_000, Landmarks = true, Boons = true, Giants = true }; // no text
        if (part == "powers") setup = setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] }; // a computer would strike as soon as it can // no text
        if (Option("money", "") == "rich") setup = setup with { UnlimitedMoney = true }; // no text
        if (part is "owner" or "memory" or "pipelines" or "hand") setup = Owned(setup); // no text
        if (part == "hand") setup.Players[0] = setup.Players[0] with { Computer = null }; // no text
        if (part is "wild" or "air") setup = setup with { Wild = true }; // no text
        if (OS.GetCmdlineUserArgs().Contains("--night")) setup = setup with { Hour = DayChoice.Night }; // no text
        int ends = 0;
        if (part == "end") // no text
        {
            // The same match played beside tells when it is over.
            Main.Curtains = !OS.GetCmdlineUserArgs().Contains("--plain"); // the last scene, or the table at once // no text
            setup = setup with { UnlimitedMoney = true, Players = [.. setup.Players.Select((p, n) => p with { Computer = (setup.Players.Length > 2 || OS.GetCmdlineUserArgs().Contains("--person")) && n == 0 ? null : n < setup.Players.Length - 1 ? BotLevel.Admiral : BotLevel.Easy })] };
            ends = await Beside.Run(() => { var played = new Match(setup); while (played.Winner < 0 && played.World.Tick < 80 * 1200) { played.World.Events.Clear(); played.Step(); } return played.World.Tick; });
            GD.Print($"END at minute {ends / 1200.0:F1}"); // no text
        }
        if (part == "steps") Graphics.Adapts = true; // no text
        if (part == "start") Main.Curtains = true; // no text
        if (OS.GetCmdlineUserArgs().Contains("--setup")) GD.Print($"SETUP {setup} PLAYERS {string.Join("; ", setup.Players)}"); // to play the same match in the speed test of the rules // no text
        await main.TimeLoading(map, setup);
        _battle = main.Running!;
        Pieces? pieces = OS.GetCmdlineUserArgs().Contains("--pieces") ? new() { When = () => $"{_battle.Now.Tick / (double)Tide.TicksPerSecond:F1} s" } : null; // no text
        pieces?.Begin();
        CleanUpTrace.Running?.Tell("before"); // no text
        _counts = true;
        switch (part)
        {
            case "match": await Wait(Option("minutes", "2").ToFloat() * 60); break; // no text
            case "start": // the way over the coast, until the player has the match
                for (long from = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(from).TotalSeconds < 30;) { _what = $"{Stopwatch.GetElapsedTime(from).TotalSeconds:F1} s, {(_battle.Opening ? "the way in" : "the match")}, beside it: {Beside.Names}"; await Frames(1); } // no text
                break;
            case "kinds": await Kinds(); break;
            case "powers": await Powers(); break;
            case "wild": await Wild(); break;
            case "gifts": await Gifts(); break;
            case "crowd": await Crowd(); break; // no text
            case "air": await Air(); break;
            case "heap": Heaps.Tell(GetTree(), $"{_battle.Now.Tick / 1200} minutes"); break; // no text
            case "late": _counts = false; _battle.SkipTo((int)(Option("from", "8").ToFloat() * 60 * Tide.TicksPerSecond)); await Wait(3); _counts = true; await Wait(Option("minutes", "12").ToFloat() * 60); break; // no text
            case "lower": await Lower(); break;
            case "settings": await Settings(); break;
            case "hdr": await Switch(); break;
            case "steps": await Steps(); break;
            case "owner": await Owner(); break;
            case "memory" or "whole": await Memory(); break; // no text
            case "pipelines": await Pipelines(); break; // no text
            case "hand": await Hand(); break; // no text
            case "end":
                _counts = false;
                _battle.SkipTo(ends - 60);
                await Wait(1);
                _counts = true;
                for (long from = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(from).TotalSeconds < 60;) { _what = $"{(IsInstanceValid(_battle) ? _battle.Ending : null)} {main.ScreenName}, beside it: {Beside.Names}"; await Frames(1); } // no text
                break;
            default: GD.Print($"no part {part}"); break;
        }
        pieces?.Tell();
        CleanUpTrace.Running?.Tell(part);
        _counts = false;
        double[] order = [.. _all.Order()];
        if (order.Length == 0) { TellTicks(part); GD.Print($"FIRSTS {part}: no pictures"); return; }
        GD.Print($"FIRSTS {map}, {part}: {order.Length} pictures, {_slow.Sum(s => (long)s.Shaders)} shaders made, middle {order[order.Length / 2]:F1} ms, 99% {order[order.Length * 99 / 100]:F1}, over 16 ms {order.Count(t => t > 16)}, over 33 ms {order.Count(t => t > 33)}, most {order[^1]:F0}");
        if (_works.Max() > 0) GD.Print($"FIRSTS {part}, only what they worked: middle {_works.Order().ElementAt(_works.Count / 2):F1} ms, over 16 ms {_works.Count(t => t > 16)}, over 33 ms {_works.Count(t => t > 33)}, over 100 ms {_works.Count(t => t > 100)}, most {_works.Max():F0}"); // no text
        GD.Print($"LATE {part}: of {_apart.Count} pictures at 60 a second the next one came after more than 18 ms {_apart.Count(a => a > 18)} times, 20 ms {_apart.Count(a => a > 20)}, 25 ms {_apart.Count(a => a > 25)}, 33 ms {_apart.Count(a => a > 33)}; swept {Broom.Swept.Times} times, {Broom.Swept.Sum / Math.Max(1, Broom.Swept.Times):F1} ms each, most {Broom.Swept.Most:F1}"); // no text
        foreach (Slow s in _slow.OrderByDescending(s => OS.GetCmdlineUserArgs().Contains("--shaders") ? s.Shaders : 0).ThenByDescending(s => s.Worked).ThenByDescending(s => s.Took).Take(Option("lines", "40").ToInt())) // no text
            GD.Print($"  {s.Took,6:F1} ms, worked {s.Worked,5:F1}, at {s.At,6:F1} s: {s.What}{(s.Translated > 0.5 ? $", translated {s.Pieces} in {s.Translated:F1}" : "")}{(s.Collected > 0.5 ? $", tidied up {s.Collected:F1}" : "")}{(s.Shaders > 0 ? $", {s.Shaders} shaders" : "")}, {s.Asked >> 10} KB; {s.Spent}");
        TellTicks(part);
        if (Option("most", "") is not "" and var most) Judge(part, most.ToInt()); // no text
        main.ShowHome();
        await Frames(5);
    }

    // Close enough that everything is drawn as for a player who looks at it.
    private void Look(Vector2 at) => _battle.LookFrom(at, 120, 0);

    private readonly List<(double Took, double Worked, string Tell)> _ticks = [];

    // The rules run beside the pictures. In a tick of more than 50 ms all units stand still for a moment.
    private void TellTicks(string part)
    {
        Spent.EachTick = null;
        lock (_ticks)
        {
            if (_ticks.Count == 0) return;
            GD.Print($"TICKS {part}: {_ticks.Count}, middle {_ticks.Select(t => t.Took).Order().ElementAt(_ticks.Count / 2):F1} ms, over 16 ms {_ticks.Count(t => t.Took > 16)}, over 33 ms {_ticks.Count(t => t.Took > 33)}, over 50 ms {_ticks.Count(t => t.Took > 50)}"); // no text
            if (_ticks[0].Worked > 0) GD.Print($"TICKS {part}, only what they worked: over 16 ms {_ticks.Count(t => t.Worked > 16)}, over 33 ms {_ticks.Count(t => t.Worked > 33)}, over 50 ms {_ticks.Count(t => t.Worked > 50)}"); // no text
            foreach ((_, _, string tell) in _ticks.OrderByDescending(t => t.Worked).ThenByDescending(t => t.Took).Take(Option("lines", "12").ToInt())) GD.Print($"  {tell}"); // no text
        }
    }

    // Fifty units of ten kinds come in one tick and are sent over the whole map in the next, three times.
    private async Task Crowd()
    {
        World world = _battle.Match.World;
        Map map = world.Map;
        await Wait(5);
        HashSet<string> cast = Cast.Of(_battle.Match.Setup, world.Types);
        UnitType[] kinds = [.. world.Types.All.Where(t => cast.Contains(t.Model) && !t.IsBuilding && t.Upgrade == null && t.Mover is Mover.Land or Mover.Foot && t.Guns.Length > 0 && !t.IsGiant).Take(10)]; // no text
        int home = map.Home(world.StartOf(0), Mover.Land), far = map.Home(world.StartOf((byte)(_battle.Match.Setup.Players.Length - 1)), Mover.Land);
        for (int round = 0; round < 3; round++)
        {
            _what = $"fifty come, {round + 1}"; // no text
            _battle.SkipTo(world.Tick);
            var places = new Queue<int>(Enumerable.Range(0, map.Cells).Where(c => c % 3 == 0 && map.CanPark(Mover.Land, c) && !map.IsClosed(Mover.Land, c, world.Tick)).OrderBy(c => map.Between(c, home)).Skip(round * 60).Take(50));
            int[] ids = [.. Enumerable.Range(0, 50).Select(n => world.IdOf(world.Add(kinds[n % kinds.Length].Index, 0, places.Dequeue())))];
            await Wait(1);
            _what = $"fifty go, {round + 1}"; // no text
            _battle.SkipTo(world.Tick);
            _battle.Match.Give(new Command(0, OrderKind.AttackMove, far, -1, ids));
            await Wait(12);
        }
    }

    private async Task Kinds()
    {
        World world = _battle.Match.World;
        Map map = world.Map;
        HashSet<string> cast = Cast.Of(_battle.Match.Setup, world.Types);
        Vector2 home = new(_battle.StartView.X, _battle.StartView.Z);
        int target = -1;
        string[] only = Option("only", "").Split(',', StringSplitOptions.RemoveEmptyEntries); // no text
        foreach (UnitType type in world.Types.All.Where(t => cast.Contains(t.Model) && t.Army != "none" && t.Upgrade == null && (only.Length == 0 || only.Contains(t.Id)))) // no text
        {
            _counts = false;
            _battle.SkipTo(world.Tick); // a tick may still run beside
            int cell = type.IsBuilding
                ? Enumerable.Range(0, map.Cells).Where(c => world.CanPlace(type.Index, c)).DefaultIfEmpty(-1).MinBy(c => c < 0 ? 0 : Middle(map, c).DistanceSquaredTo(home))
                : Enumerable.Range(0, map.Cells).Where(c => map.CanPark(type.Mover, c) && !map.IsClosed(type.Mover, c, world.Tick)).MinBy(c => Middle(map, c).DistanceSquaredTo(home));
            if (cell < 0) continue;
            Vector2 at = Middle(map, cell);
            Look(at);
            _what = $"looks at the place of {type.Id}"; // no text
            await Wait(0.3);
            _counts = _sets = true;
            _what = $"{type.Id} comes"; // no text
            _battle.SkipTo(world.Tick);
            int one = world.IdOf(world.Add(type.Index, 0, cell));
            await Wait(0.35);
            if (type.Guns.Length > 0)
            {
                _sets = true;
                _battle.SkipTo(world.Tick);
                int prey = world.Types.Find(type.Guns[0].Prefers[(int)Armour.Heavy] == 0 && type.Guns[0].Prefers[(int)Armour.Air] > 0 ? "boar" : "panther"); // no text
                int near = Enumerable.Range(0, map.Cells).Where(c => map.CanPark(world.Types[prey].Mover, c)).MinBy(c => Math.Abs(Middle(map, c).DistanceTo(at) - Math.Min(30, type.Guns[0].Range / 1500f)));
                target = world.IdOf(world.Add(prey, 1, near));
                _what = $"{type.Id} fires"; // no text
                await Wait(1.2);
            }
            _sets = true;
            _what = $"{type.Id} falls"; // no text
            _battle.SkipTo(world.Tick);
            foreach (int i in Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && (world.IdOf(i) == one || world.IdOf(i) == target)).ToArray()) world.Health[i] = 0;
            await Wait(0.8);
        }
    }

    private async Task Powers()
    {
        Match match = _battle.Match;
        World world = match.World;
        Map map = world.Map;
        var ready = new List<(int Player, Power Power)>();
        _counts = false;
        _battle.SkipTo(20);
        for (int player = 0; player < match.Setup.Players.Length; player++)
        {
            Power power = Power.All.FirstOrDefault(p => p.Country == match.Setup.Players[player].Country && ready.All(r => r.Power != p)) ?? Power.All.First(p => p.Nuclear);
            int home = map.Home(world.StartOf((byte)player), Mover.Land);
            foreach (string id in new[] { "fusion-plant", "fusion-plant", power.Id }) // no text
            {
                int kind = world.Types.Find(id), cell = Enumerable.Range(0, map.Cells).Where(c => world.CanPlace(kind, c)).MinBy(c => map.Between(c, home));
                world.Add(kind, (byte)player, cell);
            }
            ready.Add((player, power));
        }
        _battle.SkipTo(world.Tick + Power.FirstCharge + 60);
        foreach ((int player, Power power) in ready)
        {
            int there = map.CellAt((int)((_battle.StartView.X + 45) * 1000), (int)((_battle.StartView.Z + 45) * 1000)), type = world.Types.Find(power.Id); // where the first player sees it
            if (match.Countdown(player) != 0) { GD.Print($"  {power.Id} is not ready: {match.Countdown(player)} ticks"); continue; }
            Look(Middle(map, there));
            await Wait(1);
            _counts = true;
            _what = power.Id;
            _battle.SkipTo(world.Tick);
            match.Give(new Command((byte)player, OrderKind.Strike, there, -1, [there, there + 6, there - 6, there + 12, there - 12, there + 6 * map.Width], Type: type, CellEnd: there + 8));
            await Wait((power.Warning + power.Lasts) / (double)Tide.TicksPerSecond + 6);
            _counts = false;
        }
    }

    // What a step down of the graphics makes anew: the picture settings one after the other, then the same with fewer lines.
    private async Task Lower()
    {
        await Wait(20);
        for (int level = 3; level >= 0; level--)
        {
            _what = $"preset {Video.Presets[level]}"; // no text
            ulong before = Shaders, all = Graphics.Compiled();
            long from = Stopwatch.GetTimestamp();
            Video.SetPreset(level, save: false);
            await Frames(1);
            double first = 0;
            for (int n = 0; n < 6; n++) { long one = Stopwatch.GetTimestamp(); await Frames(1); first = Math.Max(first, Stopwatch.GetElapsedTime(one).TotalMilliseconds); }
            GD.Print($"LOWER {_what}: {Shaders - before} shaders, {Graphics.Compiled() - all} with the faster ones, longest picture {first:F0} ms, {Stopwatch.GetElapsedTime(from).TotalSeconds:F1} s");
            await Wait(8);
        }
    }

    // The game goes down by itself, as on a computer that is too slow, and this one is without a graphics card: how many shaders each step makes anew.
    private async Task Steps()
    {
        Video.SetPreset(0, save: false);
        await Wait(15);
        float lines = Video.DrawnLines;
        ulong shaders = Shaders;
        Video.Changed += Tell;
        await Wait(Option("minutes", "3").ToFloat() * 60);
        Video.Changed -= Tell;
        GD.Print($"STEP end: {Shaders - shaders} shaders since the last one"); // no text

        void Tell()
        {
            GD.Print($"STEP {_battle.Now.Tick / (double)Tide.TicksPerSecond:F0} s, {lines:F0} to {Video.DrawnLines:F0} lines, before it {Shaders - shaders} shaders since the last one"); // no text
            (lines, shaders) = (Video.DrawnLines, Shaders);
        }
    }

    // The match in which the game stopped again and again on the Mac of the owner: low water, everything seen, money without end, no big weapons. With --teams=4v4 "--map=New Coast 1.81025".
    private static MatchSetup Owned(MatchSetup setup)
    {
        BotLevel[] levels = [BotLevel.Hard, BotLevel.Admiral, BotLevel.Admiral, BotLevel.Hard, BotLevel.Hard, BotLevel.Hard, BotLevel.Hard, BotLevel.Hard];
        return setup with { Sea = SeaSpeed.LowWater, MapKnown = true, UnlimitedMoney = true, Weapons = MassWeapons.None, Players = [.. setup.Players.Select((p, n) => p with { Computer = levels[n % levels.Length] })] };
    }

    // The camera stays over the place with the most units: normal and furthest height, at the usual and at twice the speed. What each part of the program takes for a picture, on average and at most.
    private async Task Owner()
    {
        double minutes = Option("minutes", "1").ToFloat(); // no text
        foreach (string from in Option("from", "10,18").Split(',')) // no text
        {
            _counts = false;
            _battle.SkipTo((int)(from.ToFloat() * 60 * Tide.TicksPerSecond));
            // --paces=1,16: at these speeds, with 60 pictures a second as on a screen.
            string paces = Option("paces", ""); // no text
            if (paces != "") Engine.MaxFps = 60; // no text
            foreach ((float zoom, double speed) in paces == "" ? [(Battle.NormalZoom, 1.0), (330f, 1.0), (330f, 2.0)] : paces.Split(',').Select(p => (330f, (double)p.ToFloat())))
            {
                _battle.ChangeSpeed(Array.IndexOf(Battle.Speeds, speed) - _battle.SpeedStep);
                _battle.LookFrom(Thickest(), zoom, 0);
                await Wait(4);
                double[] sums = new double[Spent.Names.Length], most = new double[sums.Length], before = new double[sums.Length], now = new double[sums.Length];
                int pictures = 0, first = _all.Count, ticks = _battle.Now.Tick;
                long asked = GC.GetAllocatedBytesForCurrentThread(), began = Stopwatch.GetTimestamp();
                (int small, int middle, int large, double paused) = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), GC.GetTotalPauseDuration().TotalMilliseconds);
                Spent.TakeLongest();
                Spent.Weighs = true;
                Array.Clear(Spent.Asked);
                _counts = true;
                while (Stopwatch.GetElapsedTime(began).TotalMinutes < minutes && _battle.Match.Winner < 0)
                {
                    Spent.Sum(before);
                    await Frames(1);
                    Spent.Sum(now);
                    for (int n = 0; n < sums.Length; n++) { sums[n] += now[n] - before[n]; most[n] = Math.Max(most[n], now[n] - before[n]); }
                    if (++pictures % 120 == 0) _battle.LookFrom(Thickest(), zoom, 0);
                }
                _counts = false;
                double[] order = [.. _all.Skip(first).Order()];
                if (order.Length == 0) { GD.Print($"OWNER the match has ended at minute {_battle.Now.Tick / 1200}"); return; }
                double seconds = Stopwatch.GetElapsedTime(began).TotalSeconds;
                int units = Enumerable.Range(0, _battle.Now.Alive.Length).Count(i => _battle.Now.Alive[i] && _battle.Now.Kind[i] != Mover.Fixed);
                GD.Print($"OWNER minute {_battle.Now.Tick / 1200}, height {zoom:F0}, {speed:F0}x, {units} units: {pictures} pictures, {(_battle.Now.Tick - ticks) / seconds / Tide.TicksPerSecond:F2}x reached, middle {order[order.Length / 2]:F1} ms, 99% {order[order.Length * 99 / 100]:F1}, over 16 ms {order.Count(t => t > 16)}, over 33 ms {order.Count(t => t > 33)}, most {order[^1]:F0}; longest tick {Spent.TakeLongest():F0} ms");
                GD.Print($"      {string.Join(", ", Enumerable.Range(0, sums.Length).OrderByDescending(n => sums[n]).Select(n => $"{Spent.Names[n]} {sums[n] / pictures:F2} ({most[n]:F0}) {Spent.Asked[n] / 1024 / pictures} KB"))}; {(GC.GetAllocatedBytesForCurrentThread() - asked) / 1024 / pictures} KB a picture, clean-ups {GC.CollectionCount(0) - small}/{GC.CollectionCount(1) - middle}/{GC.CollectionCount(2) - large} in {GC.GetTotalPauseDuration().TotalMilliseconds - paused:F0} ms, C# {GC.GetTotalMemory(false) >> 20} MB");
            }
        }
    }

    // The match of the owner late, with 60 pictures a second: every time that C# cleans up its memory, and what it does to the pictures. Without a renderer a picture is what the scripts do.
    private async Task Memory()
    {
        _counts = false;
        _battle.State.MakeReady(); // as while a match loads
        if (OS.GetCmdlineUserArgs().Contains("--setup")) foreach (int tick in (int[])[0, 1, 20, 60]) { _battle.SkipTo(tick); GD.Print($"PRINT {_battle.Match.World.Tick} {_battle.Match.Fingerprint():X16}"); } // no text
        _battle.SkipTo((int)(Option("from", "10").ToFloat() * 60 * Tide.TicksPerSecond)); // no text
        if (Option("latency", "") is not "" and var latency) System.Runtime.GCSettings.LatencyMode = Enum.Parse<System.Runtime.GCLatencyMode>(latency); // no text
        Engine.MaxFps = 60;
        _battle.LookFrom(Thickest(), 330, 0);
        await Wait(4);
        var clean = new CleanUps();
        int pictures = 0, over16 = 0, over33 = 0, over50 = 0, by16 = 0, by33 = 0;
        var ticks = new List<double>();
        var longest = (Took: 0.0, Of: "", At: 0);
        (long pieces, double translating) = (0, 0);
        Spent.TakeLongest();
        Spent.EachPanel = [];
        long asked = GC.GetTotalAllocatedBytes(), began = Stopwatch.GetTimestamp();
        double minutes = Option("minutes", "20").ToFloat(), told = 1, grown = 0; // no text
        bool grows = _part == "whole", heap = OS.GetCmdlineUserArgs().Contains("--heap"); // no text
        _counts = true;
        while (Stopwatch.GetElapsedTime(began).TotalMinutes < minutes && _battle.Match.Winner < 0)
        {
            int before = _all.Count;
            double paused = GC.GetTotalPauseDuration().TotalMilliseconds;
            await Frames(1);
            clean.Look();
            paused = GC.GetTotalPauseDuration().TotalMilliseconds - paused;
            if (_all.Count == before) continue;
            double took = _all[^1];
            pictures++;
            if (took > 50) over50++;
            var ran = Spent.TakeLongest();
            if (ran.Took > longest.Took) longest = (ran.Took, ran.Of, _battle.Now.Tick);
            if (ran.Took is > 0 and var tick) ticks.Add(tick); // a tick comes at most with every third picture
            if (pieces == 0 && Stopwatch.GetElapsedTime(began).TotalMinutes >= 1) (pieces, translating) = (System.Runtime.JitInfo.GetCompiledMethodCount(), System.Runtime.JitInfo.GetCompilationTime().TotalMilliseconds);
            if (took > 16.7) { over16++; if (took - paused <= 16.7) by16++; }
            if (took > 33.4) { over33++; if (took - paused <= 33.4) by33++; }
            if (pictures % 10_800 == 5400) _ = Save(); // every three minutes, as a match is saved by itself
            if (pictures % 600 == 0) _battle.LookFrom(Thickest(), 330, 0);
            if (grows && Stopwatch.GetElapsedTime(began).TotalMinutes >= grown) { Grow(); grown += 5; }
            if (Stopwatch.GetElapsedTime(began).TotalMinutes >= told) { Tell($"after {told} min"); told += told < 4 ? 1 : 4; } // no text
        }
        _counts = false;
        if (grows) Grow();
        Tell("END"); // no text

        // What only ever gets more. The first line is the measure for the others.
        void Grow()
        {
            _sets = true; // this picture is ours
            GC.Collect(2, GCCollectionMode.Forced, true);
            GD.Print($"GROWS minute {_battle.Now.Tick / 1200.0:F1}: C# {GC.GetTotalMemory(false) >> 20} MB alive, engine {OS.GetStaticMemoryUsage() >> 20} MB, program {System.Environment.WorkingSet >> 20} MB, {Performance.GetMonitor(Performance.Monitor.ObjectCount)} objects, "
                + $"{Performance.GetMonitor(Performance.Monitor.ObjectResourceCount)} resources, {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)} nodes, {Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount)} without a place; {_battle.Match.World.Count} slots, {Enumerable.Range(0, _battle.Now.Alive.Length).Count(i => _battle.Now.Alive[i])} alive"); // no text
            GD.Print("   parts of the pictures ask for MB a minute: " + string.Join(", ", Spent.Names.Select((name, n) => (name, MB: Spent.Asked[n] / 1048576.0 / Math.Max(0.1, Stopwatch.GetElapsedTime(began).TotalMinutes))).OrderByDescending(p => p.MB).Select(p => $"{p.name} {p.MB:F1}"))); // no text
            if (heap) Heaps.Tell(GetTree(), $"minute {_battle.Now.Tick / 1200}"); // no text
        }

        async Task Save()
        {
            if (await _battle.Capture() is { } saved) GD.Print($"MEMORY saved at minute {_battle.Now.Tick / 1200}: the world stood {Stalls.LastSave:F0} ms, the picture {_battle.SaveCost.Took:F1} ms, {saved.Match.Length >> 20} MB"); // no text
        }

        void Tell(string when)
        {
            double seconds = Stopwatch.GetElapsedTime(began).TotalSeconds;
            GCMemoryInfo info = GC.GetGCMemoryInfo();
            GD.Print($"MEMORY {when}, minute {_battle.Now.Tick / 1200}, {Enumerable.Range(0, _battle.Now.Alive.Length).Count(i => _battle.Now.Alive[i] && _battle.Now.Kind[i] != Mover.Fixed)} units, {(GC.GetTotalAllocatedBytes() - asked) / 1048576 / seconds:F1} MB a second, C# {GC.GetTotalMemory(false) >> 20} MB of {info.TotalCommittedBytes >> 20}, program {System.Environment.WorkingSet >> 20} MB: {pictures} pictures, over 16 ms {over16} ({by16} by cleaning up), over 33 ms {over33} ({by33})");
            GD.Print($"   pictures over 50 ms {over50}; {ticks.Count} ticks, over 16.7 ms {ticks.Count(t => t > 16.7)}, over 33 {ticks.Count(t => t > 33.4)}, over 50 {ticks.Count(t => t > 50)}, most {ticks.DefaultIfEmpty().Max():F0}, middle {ticks.Order().ElementAtOrDefault(ticks.Count / 2):F1}; translated after minute 1: {(pieces == 0 ? 0 : System.Runtime.JitInfo.GetCompiledMethodCount() - pieces)} pieces in {(pieces == 0 ? 0 : System.Runtime.JitInfo.GetCompilationTime().TotalMilliseconds - translating):F0} ms; before the menu was left {Rehearsal.Done.Methods} in {Rehearsal.Done.Seconds:F0} s"); // no text
            GD.Print("   panels, average for each picture and most ms: " + string.Join(", ", Spent.EachPanel!.OrderByDescending(e => e.Value.All).Take(10).Select(e => $"{e.Key} {e.Value.All / Math.Max(1, pictures):F2} {e.Value.Most:F1}"))); // no text
            GD.Print($"   {clean.Told}");
            GD.Print($"   {clean.Kept}");
            GD.Print($"   longest tick {longest.Took:F0} ms at tick {longest.At}: {longest.Of}"); // no text
        }
    }

    // The middle of the square of 60 m with the most units.
    private Vector2 Thickest()
    {
        var squares = new Dictionary<(int, int), int>();
        for (int i = 0; i < _battle.Now.Alive.Length; i++)
            if (_battle.Now.Alive[i] && _battle.Now.Kind[i] != Mover.Fixed && _battle.Now.Place[i] is var at && ((int)at.X / 60, (int)at.Z / 60) is var square) squares[square] = squares.GetValueOrDefault(square) + 1;
        ((int x, int y), _) = squares.OrderByDescending(s => s.Value).ThenBy(s => s.Key).First();
        return new Vector2(x * 60 + 30, y * 60 + 30);
    }

    // The first screen from the start of the program: its film goes on while the game gets ready beside it and between its pictures.
    private async Task InTheMenu()
    {
        (_part, _what, _counts) = ("menu", "", true); // no text
        for (long from = Stopwatch.GetTimestamp(); Stopwatch.GetElapsedTime(from).TotalMinutes < Option("minutes", "1").ToFloat();) // no text
        {
            await Frames(1);
            // --hand=20: for so many seconds the mouse goes to and fro over the buttons.
            if (Stopwatch.GetElapsedTime(from).TotalSeconds < Option("hand", "0").ToFloat()) // no text
                GetViewport().WarpMouse(GetViewport().GetVisibleRect().Size * new Vector2(0.2f, 0.5f + 0.4f * Mathf.Sin(Time.GetTicksMsec() * 0.002f)));
        }
        _counts = false;
        double[] order = [.. _all.Order()];
        GD.Print($"MENU {order.Length} pictures, middle {order[order.Length / 2]:F1} ms, over 15 ms {order.Count(t => t > 15)}, over 33 ms {order.Count(t => t > 33)}, most {order[^1]:F0}, {_slow.Sum(s => (long)s.Shaders)} shaders; translated after {Rehearsal.Done.Seconds:F0} s of work");
        foreach (Slow s in _slow.OrderByDescending(s => s.Took).Take(Option("lines", "40").ToInt())) GD.Print($"  {s.Took,6:F1} ms at {s.At,5:F1} s: {s.What}, translated {s.Translated:F1}, tidied up {s.Collected:F1}, {s.Shaders} shaders, {s.Asked / 1024} KB"); // no text
    }

    // Which of the picture settings makes new shaders when it goes from High to Low, and which only new buffers.
    private async Task Settings()
    {
        Video.SetPreset(2, save: false);
        await Wait(20);
        int[] low = Video.ValuesOf(0), high = Video.ValuesOf(2);
        foreach ((string name, Action call) in new (string, Action)[]
        {
            ("nothing", () => { }), // no text
            ("size of the shadows", () => RenderingServer.DirectionalShadowAtlasSetSize(4096, true)), // no text
            ("softness of the shadows", () => RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftLow)), // no text
            ("shade", () => RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Medium, true, 0.5f, 2, 50, 300)), // no text
            ("lines", () => GetViewport().Scaling3DScale *= 0.85f), // no text
        })
        {
            ulong before = Shaders, all = Graphics.Compiled();
            call();
            await Frames(5);
            GD.Print($"CALL {name}: {Shaders - before} shaders, {Graphics.Compiled() - all} with the faster ones");
        }
        foreach (Setting setting in Enum.GetValues<Setting>())
        {
            if (low[(int)setting] == high[(int)setting] || setting is Setting.Mode or Setting.WindowSize or Setting.Resolution) continue;
            ulong before = Shaders, all = Graphics.Compiled();
            long from = Stopwatch.GetTimestamp();
            Video.Set(setting, low[(int)setting], save: false);
            await Frames(5);
            GD.Print($"SETTING {setting} {high[(int)setting]} to {low[(int)setting]}: {Shaders - before} shaders, {Graphics.Compiled() - all} with the faster ones, {Stopwatch.GetElapsedTime(from).TotalSeconds:F1} s for five pictures");
        }
    }

    // HDR in the middle of a match, there and back, twice: --firsts=hdr --hdr=can, with --ahead as after the menu, which makes the flat shaders ready.
    private async Task Switch()
    {
        Video.SetPreset(2, save: false);
        await Wait(20);
        if (OS.GetCmdlineUserArgs().Contains("--ahead")) { Node flat = Hdr.Flat(); AddChild(flat); await Wait(4); flat.QueueFree(); } // no text
        for (int n = 0; n < 9; n++)
        {
            ulong before = Shaders, all = Graphics.Compiled(), flat = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsCanvas);
            double first = 0, apply = Stopwatch.GetTimestamp();
            if (n < 5) Video.Set(Setting.Hdr, 1 - n % 2, save: false); else Hdr.Pretend(n % 2 == 1 ? 1 : 4); // to the plain screen and back
            apply = Stopwatch.GetElapsedTime((long)apply).TotalMilliseconds;
            for (int m = 0; m < 5; m++) { long one = Stopwatch.GetTimestamp(); await Frames(1); first = Math.Max(first, Stopwatch.GetElapsedTime(one).TotalMilliseconds); }
            long usual = Stopwatch.GetTimestamp();
            await Frames(3);
            GD.Print($"HDR {(n >= 5 ? n % 2 == 1 ? "to a plain screen" : "back to the bright one" : Hdr.On ? "on" : "off")}: {Shaders - before} shaders, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsCanvas) - flat} of them flat, {Graphics.Compiled() - all} with the faster ones, {apply:F1} ms to set it, longest of five pictures {first:F0} ms, usual {Stopwatch.GetElapsedTime(usual).TotalMilliseconds / 3:F0} ms"); // no text
            await Wait(3);
        }
    }

    private static ulong Shaders => Ahead.Shaders;

    private async Task Wild()
    {
        const int second = Tide.TicksPerSecond;
        _counts = false;
        _battle.SkipTo(30 * second);
        _battle.WakeLand(0, 110 * second);
        Upheaval one = _battle.Match.Wild.All[0];
        _what = $"{one.Kind}"; // no text
        Look(new Vector2(one.X, one.Y) / 1000);
        await Wait(2);
        _counts = true;
        await Wait((one.Until - _battle.Now.Tick) / (double)second + 5);
    }

    private static Vector2 Middle(Map map, int cell) => new Vector2(map.CentreX(cell), map.CentreY(cell)) / 1000;
}
