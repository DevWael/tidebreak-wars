using System.Diagnostics;
using Godot;
using TidebreakWars.NewCoast;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: what an evening leaves behind. Everything that could grow is told again and again: the memory of C#, of the engine and of the
/// pictures, nodes, objects, things that hang nowhere. docs/steady.md
///   --long=eight     one match of eight sides, --hours=3 of its time. Nobody loses his base, so it does not end before
///   --long=waves     survival until --waves=40 are over
///   --long=kinds     --matches=20 of ten kinds in one program, --minutes=6 of each, begun as by START and left as from the pause
///   --trim           on Linux: what is free already goes back to the system after each match, and it says how much that was
/// All at --pace=16 and drawn as always: a picture waits for the rules no longer than in the game. With a window the pictures have their memory too, and one in 60 is drawn.
/// The last line is LONG PASS or LONG FAIL: FAIL says what has grown in the second half by more than --grows=10 percent.
/// </summary>
internal sealed partial class LongRun(Main main, string kind) : Node
{
    private static string Option(string name, string usual) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? usual; // no text
    private static double Number(string name, double usual) => Option(name, "") is not "" and var said ? double.Parse(said, System.Globalization.CultureInfo.InvariantCulture) : usual;
    private readonly record struct Left(string When, double Net, double Engine, double Pictures, double Shapes, double All, double Objects, double Resources, double Nodes, double Orphans);
    private readonly List<Left> _left = [];
    private readonly bool _window = DisplayServer.GetName() != "headless"; // no text
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private int _pictures;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AudioServer.SetBusMute(0, true);
        Main.InsteadOfQuit = () => { };
        if (!_window) OS.LowProcessorUsageModeSleepUsec = 1;
        bool well = true;
        try
        {
            await Frames(20);
            switch (kind)
            {
                case "eight": await Eight(); break; // no text
                case "waves": await Waves(); break; // no text
                case "kinds": await Kinds(); break; // no text
                default: GD.Print($"there is no '{kind}'"); break; // no text
            }
            well = Judge();
        }
        catch (Exception problem) { GD.PrintErr(problem); well = false; }
        GD.Print(well ? "LONG PASS" : "LONG FAIL"); // no text
        Main.InsteadOfQuit = null;
        Beside.Quit(GetTree(), well ? 0 : 1);
    }

    private async Task Eight()
    {
        string map = Main.WantedMap ?? "Great Delta"; // no text
        MatchSetup setup = MatchSetup.Teams((ulong)Number("seed", 5), map, "1v1v1v1v1v1v1v1", BotLevel.Hard, true) with { PointsToWin = 1_000_000_000, Landmarks = true, Boons = true, Giants = true, Wild = true, Weather = WeatherChoice.Often, Hour = DayChoice.Changing };
        Battle battle = await Begin(setup.With([.. Nation.All.Take(8).Select(n => n.Id)]));
        await Until(battle, Number("hours", 3) * 60, 10);
    }

    private async Task Waves()
    {
        Battle battle = await Begin(MatchSetup.Survive((ulong)Number("seed", 5), Main.WantedMap ?? "Storm Coast", BotLevel.Hard, null, BotLevel.Hard).With("france", "usa", "russia") with { Landmarks = true, Boons = true, Giants = true, UnlimitedMoney = true }); // no text
        int last = -1;
        double most = Number("waves", 40);
        while (battle.Match.Survival!.Survived < most && battle.Match.Winner < 0)
        {
            await Goes(battle, 1);
            if (battle.Match.Survival.Survived is var now && now / 4 != last / 4) Tell($"wave {last = now}, minute {battle.Now.Tick / 1200}, {_given} bases given"); // no text
        }
        Tell($"wave {battle.Match.Survival!.Survived}, minute {battle.Now.Tick / 1200}, winner {battle.Match.Winner}"); // no text
        if (battle.Match.Survival.Survived < most) throw new InvalidOperationException($"it ended at wave {battle.Match.Survival.Survived}"); // no text
    }

    // Twice the same ten, so the second round shows what the first has left.
    private async Task Kinds()
    {
        int matches = (int)Number("matches", 20);
        double minutes = Number("minutes", 6);
        const BotLevel hard = BotLevel.Hard;
        Func<ulong, MatchSetup>[] kinds =
        [
            seed => MatchSetup.Bases(seed, null, hard).With("egypt", "russia") with { Map = "Storm Coast", Landmarks = true, Boons = true, Giants = true }, // no text
            seed => MatchSetup.Teams(seed, "Great Delta", "4v4", hard, true).With([.. Nation.All.Take(8).Select(n => n.Id)]) with { Landmarks = true, Boons = true, Giants = true, Wild = true, Weather = WeatherChoice.Often }, // no text
            seed => MatchSetup.Survive(seed, "Storm Coast", hard, null, hard).With("france", "usa", "russia") with { UnlimitedMoney = true }, // no text
            seed => MatchSetup.Duel(seed, null, hard), // the race for the vents
            seed => MissionPlan.All[(int)(seed % (ulong)MissionPlan.All.Count())].Setup(BotLevel.Medium),
            seed => MatchSetup.Teams(seed, "Coral Isles", "2v2", hard, true).With("japan", "france", "china", "iran") with { Harbour = true, Hour = DayChoice.Night, Boons = true }, // no text
            seed => MatchSetup.AgainstIsle(seed, SkerryBay.Title, hard, null, hard).With("egypt", "france", "russia"), // no text
            seed => MatchSetup.Teams(seed, $"New Coast 1.{10000 + seed * 7919 % 80000}", "2v2", hard, true).With([.. Nation.All.Take(4).Select(n => n.Id)]) with { Landmarks = true, Boons = true, Wild = true }, // no text
            seed => MatchSetup.Teams(seed, "Ember Island", "1v1v1v1", hard, true).With("turkey", "russia", "usa", "china") with { Hour = DayChoice.Changing, Giants = true, StartMoney = 50_000 }, // no text
            seed => MatchSetup.Teams(seed, "Salt Coast", "1v7", hard, true).With([.. Nation.All.Take(8).Select(n => n.Id)]) with { Weather = WeatherChoice.Often, Boons = true }, // no text
        ];
        Tell("before the first"); // no text
        for (int n = 0; n < matches; n++)
        {
            MatchSetup setup = kinds[n % kinds.Length]((ulong)(n + 1));
            Battle battle = await Begin(setup);
            double to = battle.Now.Tick / 1200.0 + minutes;
            while (battle.Now.Tick / 1200.0 < to && battle.Match.Winner < 0) await Goes(battle, 1);
            await Frames(30);
            main.ShowHome();
            await Frames(60);
            Tell($"match {n + 1}, {(setup.Map.Length > 30 ? "a drawn coast" : setup.Map)}{(setup.Mission is { } mission ? $" {mission}" : "")}"); // no text
        }
    }

    private async Task<Battle> Begin(MatchSetup setup)
    {
        main.LoadMatch(setup);
        for (int n = 0; main.Loads || main.Running == null; n++) { OS.DelayMsec(3); await Frames(1); if (n > 60_000) throw new InvalidOperationException("it never ends to load"); } // no text
        Battle battle = main.Running;
        if (setup.Mission == null && setup.Mode == MatchMode.Bases) battle.Match.StandIn(Battle.Player, BotLevel.Hard); // or nothing would be built where one looks
        return battle;
    }

    private async Task Until(Battle battle, double minutes, double each)
    {
        for (double to = each; battle.Now.Tick < minutes * 1200 && battle.Match.Winner < 0; to += each)
        {
            while (battle.Now.Tick < to * 1200 && battle.Match.Winner < 0) await Goes(battle, 1);
            Tell($"minute {battle.Now.Tick / 1200}, {Enumerable.Range(0, battle.Now.Alive.Length).Count(i => battle.Now.Alive[i])} alive, {_given} bases given, {battle.Now.Out.Count(o => o)} sides out"); // no text
        }
        if (battle.Match.Winner >= 0) throw new InvalidOperationException($"it ended at minute {battle.Now.Tick / 1200}, side {battle.Match.Winner} has won, out: {string.Join(' ', battle.Now.Out)}"); // no text
    }

    // So many minutes of the match, at the speed that was asked for. What holds up a match (a page, a pause) is a fault after two minutes of our time.
    private async Task Goes(Battle battle, double minutes)
    {
        int step = Array.IndexOf(Battle.Speeds, Number("pace", 16)) - battle.SpeedStep;
        if (step != 0) battle.ChangeSpeed(step);
        int to = battle.Now.Tick + (int)(minutes * 1200), seen = battle.Now.Tick;
        for (long moved = Stopwatch.GetTimestamp(); battle.Now.Tick < to && battle.Match.Winner < 0;)
        {
            await Frames(1);
            if (!IsInstanceValid(battle)) throw new InvalidOperationException("the battle is gone"); // no text
            if (battle.Now.Tick != seen) (moved, seen) = (Stopwatch.GetTimestamp(), battle.Now.Tick);
            Hold(battle);
            if (main.ScreenName == nameof(OutScreen)) main.FindChildren("*", "", true, false).OfType<OutScreen>().FirstOrDefault()?.GoOn(); // he looks on
            if (main.ScreenName == nameof(GoalScreen)) main.FindChildren("GoOn", "Button", true, false).OfType<Button>().FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed); // no text; past the goal
            if (battle.Paused && !main.HasScreen) battle.Paused = false;
            if (Stopwatch.GetElapsedTime(moved).TotalSeconds > 120) throw new InvalidOperationException($"it stands still at tick {seen}, page '{main.ScreenName}', paused {battle.Paused}"); // no text
            // All over the coast, near and far, as a player looks around. So every kind of thing is drawn once.
            if (_pictures % 240 == 0)
            {
                int[] all = [.. Enumerable.Range(0, battle.Now.Alive.Length).Where(i => battle.Now.Alive[i])];
                if (all.Length > 0) battle.LookFrom(new Vector2(battle.Now.Place[all[_pictures * 31 % all.Length]].X, battle.Now.Place[all[_pictures * 31 % all.Length]].Z), 60 + _pictures / 240 % 5 * 80, _pictures * 0.01f);
            }
        }
    }

    private int _given; // bases

    // Who makes buildings cannot fall, in matches that have to be long.
    private void Hold(Battle battle)
    {
        if (kind == "kinds") return; // no text
        battle.BetweenTicks(() =>
        {
            World world = battle.Match.World;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.TypeOf(i) is { KeepsAlive: true, IsBuilding: true } type) world.Health[i] = Math.Max(world.Health[i], type.Health * (kind == "waves" ? 50 : 1)); // no text; late waves would take the last base with one blow
            // A single great blow takes a base all the same. Who has few left gets another one: a match with sides that are out is no match of eight.
            if (world.Tick % 60 > 20) return; // no text
            for (int player = 0; player < battle.Match.Setup.Players.Length; player++)
            {
                if (battle.Match.Players[player].Out || kind == "waves" && battle.Match.Setup.Players[player].Side != battle.Match.Setup.Players[0].Side) continue; // no text
                int own = player, has = Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == own && world.TypeOf(i) is { KeepsAlive: true, IsBuilding: true });
                if (has >= (kind == "waves" ? 6 : 3)) continue; // no text
                int home = world.Map.Home(own, Mover.Land), type = battle.Match.Own(own, Role.Command);
                int free = Enumerable.Range(0, world.Map.Cells).Where(c => c % 7 == 0).OrderBy(c => world.Map.Between(c, home)).FirstOrDefault(c => battle.Match.CheckPlace(own, type, c, false) == Site.Fine, -1); // it would drown on the flats
                if (free >= 0) { world.Add(type, (byte)own, free); _given++; }
            }
        });
    }

    private async Task Frames(int count)
    {
        for (; count > 0; count--)
        {
            _pictures++;
            if (_window) RenderingServer.RenderLoopEnabled = _pictures % 60 == 0; // without a graphics card a picture takes a second
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void Tell(string when)
    {
        for (int n = 0; n < 2; n++) { GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); }
        if (OS.GetCmdlineUserArgs().Contains("--trim") && OS.GetName() == "Linux") // no text
        {
            long had = System.Environment.WorkingSet;
            long from = Stopwatch.GetTimestamp();
            GiveBack.Holes();
            double took = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            GD.Print($"LONG gave back {(had - System.Environment.WorkingSet) >> 20} MB that was free already, in {took:F0} ms"); // no text
        }
        double Of(Performance.Monitor what) => Performance.GetMonitor(what);
        const double mb = 1 << 20;
        var one = new Left(when, GC.GetTotalMemory(true) / mb, Of(Performance.Monitor.MemoryStatic) / mb, Of(Performance.Monitor.RenderTextureMemUsed) / mb, Of(Performance.Monitor.RenderBufferMemUsed) / mb, System.Environment.WorkingSet / mb,
            Of(Performance.Monitor.ObjectCount), Of(Performance.Monitor.ObjectResourceCount), Of(Performance.Monitor.ObjectNodeCount), Of(Performance.Monitor.ObjectOrphanNodeCount));
        _left.Add(one);
        GD.Print($"LONG {_clock.Elapsed.TotalMinutes:F1} min, {when}: C# {one.Net:F0} MB, engine {one.Engine:F0}, pictures {one.Pictures:F0}, shapes {one.Shapes:F0}, program {one.All:F0}; {one.Objects} objects, {one.Resources} resources, {one.Nodes} nodes, {one.Orphans} without a place"); // no text
        if (OS.GetCmdlineUserArgs().Contains("--heap")) Heaps.Tell(GetTree(), when); // no text
    }

    /// <summary>What was at its most in the second quarter of the run, against the last quarter. In a run of many kinds the same kind is looked at, a round before.</summary>
    private bool Judge()
    {
        if (_left.Count < 4) return true;
        int quarter = _left.Count / 4;
        bool well = true;
        foreach (var (name, of, least) in new (string, Func<Left, double>, double)[] { ("C#", l => l.Net, 20), ("engine", l => l.Engine, 20), ("pictures", l => l.Pictures, 20), ("shapes", l => l.Shapes, 10), ("objects", l => l.Objects, 300), ("resources", l => l.Resources, 200), ("nodes", l => l.Nodes, 100), ("without a place", l => l.Orphans, 5) }) // no text
        {
            double before = _left.Skip(quarter).Take(_left.Count / 2 - quarter + 1).Max(of), after = _left.TakeLast(quarter).Max(of);
            if (after <= before * (1 + Number("grows", 10) / 100) || after - before < least) continue;
            GD.Print($"LONG GROWS {name}: {before:F0} and then {after:F0}"); // no text
            well = false;
        }
        return well;
    }
}
