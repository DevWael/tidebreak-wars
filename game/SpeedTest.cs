using System.Diagnostics;
using System.Text;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Measures how fast this computer draws a real battle with 300 units, and what the time goes into. It has one minute, so each
/// part has a share of the seconds, and what is least important is left out on a slow computer. First it looks for the best
/// picture that is fast enough. Then the battle runs. Then it stands still while one thing after another is switched off.
/// Everything ends in one report. docs/speed.md tells how to read it.
/// </summary>
public partial class SpeedTest : Node3D
{
    /// <summary>The player asked for the best preset: find it and keep it, and nothing more.</summary>
    public static bool Chooses { get; set; }

    private const int Army = 150;                           // units on each side
    private const double Goal = 40, Slowest = 30;           // frames a second. The owner calls High at 35 playable, so beauty counts too
    private const double Spare = 21;                        // ms for a picture that stands still, so that a battle stays under 25
    private const string Heavy = "Storm Coast"; // villages, forts and life

    // The seconds after which a part has to be over, or may not begin any more.
    private const double Whole = 58, Tries = 20, Parts = 45, Again = 34, WholeChoice = 40, All = 125, Second = 52, Third = 26;

    private readonly StringBuilder _report = new();
    private readonly List<string> _summary = [], _left = [];
    private readonly Stopwatch _all = Stopwatch.StartNew();
    private CanvasLayer? _panels;
    private Label _label = null!, _leave = null!, _time = null!;
    private VBoxContainer _sheet = null!;
    private Spinner _turns = null!;
    private Battle? _battle;
    private Terrain _terrain = null!;
    private Strain _strain = null!;
    private Vector2 _place;
    private float _zoom = 205;
    private bool _finished, _chosen, _gone;
    private readonly Dictionary<int, double> _still = []; // frames a second of a battle that stands still, for each picture that was tried
    private bool _quick = OS.GetCmdlineUserArgs().Contains("--quick"); // development only: a few pictures of everything, to see that it works
    private Task<(ulong Result, double Time)> _proof = null!;
    private (int VSync, int Limit) _own;

    public override void _Ready()
    {
        Chooses |= OS.GetCmdlineUserArgs().Contains("--choose"); // development only
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        _sheet = new VBoxContainer { Theme = Menu.Theme, Position = new Vector2(28, 330) };
        layer.AddChild(_sheet);
        VBoxContainer panel = Menu.Panel(_sheet, 10, sides: 26, above: 18);
        HBoxContainer head = Menu.Row(panel, 16);
        head.AddChild(_turns = new Spinner { CustomMinimumSize = new Vector2(44, 44) });
        Menu.Heading(head, Chooses ? T("Find the best for me") : T("Speed test"), 30);
        _label = Menu.Words(panel, T("Loading the battle ..."), 20, wrap: 460);
        _time = Menu.Words(panel, "", 20, Menu.Gold);
        HBoxContainer foot = Menu.Row(panel, 10);
        Menu.Cap(foot, "Esc", 15);
        _leave = Menu.Words(foot, T("Stop and go back"), 17, Menu.Quiet);
        AudioServer.SetBusMute(0, true);
        Start();
    }

    private async void Start()
    {
        try { if (Here > 1) await RunPart(); else await Run(); }
        catch (OperationCanceledException) { } // Esc was faster
        catch (Exception problem) { GD.PrintErr(problem); if (!_gone) { Report($"The test stopped: {problem.Message}"); _summary.Add(T($"The test stopped: {problem.Message}")); Finish(); } }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) return;
        GetViewport().SetInputAsHandled();
        // Back to the menu, unless the program was started only for this test.
        if (OS.GetCmdlineUserArgs().Contains("--speedtest")) Beside.Quit(GetTree()); else GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    public override void _ExitTree()
    {
        _gone = true;
        StopRecording();
        Spent.Switch(false);
        WindowPoints.Rests = false;
        Here = 1;
        _strain?.Stop();
        AudioServer.SetBusMute(0, Settings.Volume(0) < 0.01f);
        // Without a choice the player's own settings come back.
        if (!(_chosen) && !OS.GetCmdlineUserArgs().Contains("--speedtest")) Video.Load();
        Chooses = false;
    }

    // The mouse and the edge of the screen must not move the view.
    public override void _Process(double delta)
    {
        if (_battle != null && IsInstanceValid(_battle)) _battle.LookFrom(_place, _zoom, 0);
        int left = (int)Math.Ceiling(Math.Max(1, (Chooses ? WholeChoice : Here == 1 ? All : Here == 2 ? Second : Third) - Now));
        if (!_finished) _time.Text = T($"{left} s left");
    }

    private double Now => _all.Elapsed.TotalSeconds;

    private async Task Run()
    {
        await Frames(2); // building the world takes a moment: show the first label before that
        Graphics.Adapts = false;
        AddChild(new Graphics());
        _strain = new Strain(GetTree(), GetViewport());
        int before = Video.Preset;
        float beforeLines = Video.DrawnLines;
        string own = $"{Named(before)} at {beforeLines:F0}p", details = Details(); // no text
        // The screen and the frame limit would hide every frame rate above their own.
        _own = (Video.Get(Setting.VSync), Video.Get(Setting.FrameLimit));
        Video.Set(Setting.VSync, 0, save: false);
        Video.Set(Setting.FrameLimit, 0, save: false);
        Heading(own, details);
        _proof = Beside.Run(Prove);

        await Load(OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--map="))?[6..] ?? Heavy);
        if (OS.GetCmdlineUserArgs().Contains("--heavy")) { await HeavyBattle(); Beside.Quit(GetTree()); return; }
        int choice = await Choose();
        Say(T("A battle with 300 units ..."));
        Battle first = _battle!;
        Reading live = await Live(choice, Chooses ? 4 : 9, longest: 5);
        // Not fast enough while it goes on: fewer points, as long as there is time.
        while (TooSlow(live) && choice < Choices.Length - 1 && (Chooses ? Now < WholeChoice - 6 : Now < Again))
        {
            int next = Lower(choice, live.Card, live.Processor, Math.Min(0.97, live.Rate / Goal) * live.Card * 0.95);
            if (next == choice) break;
            choice = next;
            Muster();
            live = await Live(choice, 4, longest: 0);
        }
        (int level, int lines) = Choices[choice];
        if (Chooses)
        {
            Free(false);
            Video.SetPreset(level);
            Video.Set(Setting.Resolution, Array.IndexOf(Video.Lines, lines));
            _chosen = true;
            _summary.Add(T($"The game now uses {Video.NameOf(Video.Presets[level])} with {lines}p on this computer."));
            Report($"The game now uses {Video.Presets[level]} at {lines}p."); // no text
            Finish();
            return;
        }
        Use(choice);
        Say(T("Measuring what costs most ..."));
        // The battle was too slow for the picture that was chosen first: this one was not seen standing still yet.
        if (!_still.ContainsKey(choice))
        {
            _battle!.Paused = true;
            await Quiet(2);
            _still[choice] = (await Look(_quick ? 1 : 14, 0.35)).Rate;
            _battle.Paused = false;
        }
        // What each part costs is measured with the same picture in every version, whatever is best here.
        if (SamePicture(choice) is var same && same != choice)
        {
            Use(same);
            await Quiet(1.5);
        }
        Muster();
        await Fight(1);
        await Shoot("battle");
        await Dissect(live);
        await TellProof();
        Report($"Best for this computer: {Named(level)} at {lines}p. It is set to {own}."); // no text
        if (_left.Count > 0) Report($"Left out for lack of time: {string.Join(", ", _left)}."); // no text
        Report($"The test took {Now:F0} s."); // no text
        Report(_dearest);
        Report("");
        foreach (string line in Stalls.Told()) Report(line);
        _summary.Insert(0, Good(live) ? T("The game runs smoothly on this computer.") : live.Rate >= 0.9 * Goal ? T("The game is nearly smooth on this computer.") : T("The game stutters on this computer."));
        _summary.Add(T($"Frames a second: {_still[choice]:F0} when nothing moves, {live.Rate:F0} in battle, {1000 / live.Slow:F0} in the slowest moments."));
        _summary.Add(T($"Best picture for this computer: {Video.NameOf(Video.Presets[level])} with {lines}p. Now it is {(before < 0 ? T("Own mix") : Video.NameOf(Video.Presets[before]))} with {beforeLines:F0}p."));
        _summary.Add(T($"What costs most here: {T(_dearestThing)}"));
        WindowPoints.Rests = true;
        if (await Causes()) return; // it goes on after a new start
        Decide();
        Finish();
    }

    private void Finish()
    {
        _finished = true;
        if (!Chooses) _summary.Add("\n" + T("The whole report is copied. Paste it into a message."));
        string text = _report.ToString();
        using (var file = Godot.FileAccess.Open("user://speed-test.txt", Godot.FileAccess.ModeFlags.Write)) file?.StoreString(text);
        DisplayServer.ClipboardSet(text);
        if (_battle != null) _battle.Paused = true;
        Free(false);
        if (_panels != null && IsInstanceValid(_panels)) _panels.Visible = false;
        _turns.Visible = _time.Visible = false;
        // In Arabic it grows to the left and would leave the screen, so it is put there again when it has its size.
        void Put() => _sheet.Position = new Vector2(60, 60);
        _sheet.Resized += Put;
        Put();
        _label.CustomMinimumSize = new Vector2(1000, 0);
        _label.Text = string.Join("\n", _summary);
        _leave.Text = T("Back to the menu");
        if (OS.GetCmdlineUserArgs().Contains("--quit")) Leave();
    }

    private async void Leave()
    {
        await Shoot("end");
        Beside.Quit(GetTree());
    }

    /// <summary>Development only: --shot=FOLDER keeps a picture of the battle and one of the end.</summary>
    private async Task Shoot(string name)
    {
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shot="))?[7..] is not { } folder) return;
        await Frames(3);
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/speed-test-{name}.png"); // no text
    }

    /// <summary>The screen and the frame limit of the player count again, or not.</summary>
    private void Free(bool free)
    {
        Video.Set(Setting.VSync, free ? 0 : _own.VSync, save: false);
        Video.Set(Setting.FrameLimit, free ? 0 : _own.Limit, save: false);
    }

    private static string Named(int level) => level < 0 ? "an own mix" : Video.Presets[level]; // no text

    // Printed at once, in case the run is stopped.
    private void Report(string line) { _report.AppendLine(line); GD.Print(line); }

    private void Say(string what) => _label.Text = what;

    // The rules must give the same on every computer: see Crowd.Expected. That takes a while, so it runs beside the drawing.
    private (ulong, double) Prove()
    {
        var crowd = new Crowd(Crowd.ProofUnits, Crowd.ProofSeed);
        var watch = Stopwatch.StartNew();
        for (int tick = 0; tick < Tide.Cycle && !_gone; tick++) crowd.Step();
        return (crowd.World.Fingerprint(), watch.Elapsed.TotalMilliseconds);
    }

    private async Task TellProof()
    {
        while (!_proof.IsCompleted && (_quick || Now < Whole + 4)) await Frames(1);
        if (!_proof.IsCompleted) { Report("The check of the rules was not finished in time."); return; } // no text
        (ulong result, double time) = await _proof;
        Report($"{(result == Crowd.Expected ? "The match ends as on every computer" : $"The match ends with {result:X16}, and {Crowd.Expected:X16} was expected")} · a tick of the rules with 300 units takes {time / Tide.Cycle:F2} ms alone"); // no text
    }

    // ---- The battle ----

    // More tanks and soldiers than ships, all in view, around the vent in the middle of the map.
    // --army=ID,ID,...: development only, an army of these.
    private static readonly string[] Kinds = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--army="))?[7..].Split(',') ?? ["halberd", "riflemen", "skiff-lancer", "halberd", "lamplighter", "panther", "missile-team", "skiff-lancer", "steppe-raider", "riflemen"];
    private const int Houses = 12; // buildings on each side

    private readonly int[] _giants = [-1, -1];
    private int _houses;
    private double _loading; // seconds of the last map
    private string _map = "";

    private async Task Load(string map)
    {
        if (_battle != null)
        {
            _panels!.QueueFree();
            _battle.QueueFree();
            _battle = null;
        }
        await Frames(2);
        double began = Now;
        // The water is half high, so both the ground and the sea are in the picture.
        const int tick = Tide.RisingAt + 22 * Tide.TicksPerSecond;
        var battle = new Battle(MatchSetup.Bases(3, null, BotLevel.Medium).With("france", "russia") with { Map = map, PointsToWin = 1_000_000 });
        AddChild(battle);
        AddChild(_panels = new CanvasLayer { Layer = 1 });
        _panels.AddChild(new Hud(battle));
        double stands = Now - began;
        battle.SkipTo(tick);
        World world = battle.Match.World;
        Vector2 middle = new Vector2(world.Map.Wide, world.Map.High) / 2, vent = world.Map.Vents.Select(v => battle.VentPlace(Array.IndexOf(world.Map.Vents, v))).Select(v => new Vector2(v.X, v.Z)).MinBy(v => v.DistanceTo(middle));
        _houses = 0;
        Build(world, vent);
        (_battle, _map, _place) = (battle, map, vent);
        Array.Fill(_army, -1);
        // --giants, with --heavy: one for each side. The second is nearly dead after 12 seconds, so that its fall is measured too.
        if (OS.GetCmdlineUserArgs().Contains("--giants"))
            for (byte player = 0; player < 2; player++) _giants[player] = world.Add(world.Types.Find(player == 0 ? "longlight" : "domna"), player, world.Map.CellAt((int)((vent.X + (player == 0 ? -34 : 34)) * 1000), (int)((vent.Y + (player == 0 ? -14 : 14)) * 1000)));
        Muster();
        _terrain = battle.GetChildren().OfType<Terrain>().Single();
        double plays = Now - began;
        await Frames(2);
        _loading = Now - began;
        Report($"Loading {map}: {_loading:F1} s, of that {stands:F1} until the world stands, {plays - stands:F1} to play to the battle, {_loading - plays:F1} for the first pictures"); // no text
    }

    private int[] _army = new int[2 * Army]; // who they are now

    /// <summary>Both armies are whole again and attack: whoever was lost is replaced. So every battle of the test has as many units.</summary>
    private void Muster()
    {
        Battle battle = _battle!;
        World world = battle.Match.World;
        battle.SkipTo(world.Tick); // a tick may still run beside
        int tick = world.Tick;
        var places = new Dictionary<(Mover, byte), int>();
        for (int n = 0; n < _army.Length; n++)
        {
            if (Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.IdOf(i) == _army[n])) continue;
            byte player = (byte)(n % 2);
            int type = world.Types.Find(Kinds[n / 2 % Kinds.Length]);
            Mover mover = world.Types[type].Mover;
            if (!places.TryGetValue((mover, player), out int cell))
            {
                // Where this one can stand now: ships in deep water, tanks on dry ground. The next ones find a place around it.
                Vector2 wanted = _place + new Vector2(player == 0 ? -38 : 38, player == 0 ? 26 : -26);
                places[(mover, player)] = cell = Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.CanPark(mover, c) && !world.Map.IsClosed(mover, c, tick)).MinBy(c => Middle(world.Map, c).DistanceSquaredTo(wanted));
            }
            _army[n] = world.IdOf(world.Add(type, player, cell, quietly: true));
        }
        int there = world.Map.CellAt((int)(_place.X * 1000), (int)(_place.Y * 1000));
        for (byte player = 0; player < 2; player++)
            battle.Match.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && world.Kind[i] != Mover.Fixed).Select(world.IdOf)]));
        battle.SkipTo(tick + 1);
    }

    private static Vector2 Middle(Map map, int cell) => new Vector2(map.CentreX(cell), map.CentreY(cell)) / 1000;

    /// <summary>Some buildings behind each army, so that they are in the picture and cost what they cost in a match.</summary>
    private void Build(World world, Vector2 vent)
    {
        int[] kinds = [.. world.Types.All.Where(t => t.IsBuilding && t.Army == "nato" && !t.OnWater && t.Wide <= 8 && t.Deep <= 8 && !t.Id.Contains("wall") && !t.Id.Contains("gate")).Select(t => t.Index)]; // no text
        for (byte player = 0; player < 2; player++)
        {
            Vector2 wanted = vent + new Vector2(player == 0 ? -58 : 58, player == 0 ? 20 : -30);
            int put = 0;
            foreach (int cell in Enumerable.Range(0, world.Map.Cells).Where(c => Middle(world.Map, c) is var at && Math.Abs(at.X - vent.X) < 90 && Math.Abs(at.Y - vent.Y) < 55).OrderBy(c => Middle(world.Map, c).DistanceSquaredTo(wanted)))
            {
                if (put == Houses) break;
                // On legs where the sea comes, as in a match.
                bool Legs(int k) => world.Map.FootingOf(world.Types[k], cell) is Footing.Floods or Footing.Deep;
                int kind = Enumerable.Range(put, kinds.Length).Select(n => kinds[n % kinds.Length]).FirstOrDefault(k => world.CanPlace(k, cell, Legs(k)), -1);
                if (kind < 0) continue;
                world.Add(kind, player, cell, Legs(kind), quietly: true);
                put++;
            }
            _houses += put;
        }
    }

    // ---- The best picture ----

    private static readonly (int Level, int Lines)[] Choices = [(3, 2160), (3, 1800), (2, 1440), (2, 1260), (1, 1260), (1, 1080), (0, 1080), (0, 900), (0, 720), (0, 540)];
    private const int Usual = 2;

    private static void Use(int choice)
    {
        Video.SetPreset(Choices[choice].Level, save: false);
        Video.Set(Setting.Resolution, Array.IndexOf(Video.Lines, Choices[choice].Lines), save: false);
    }

    private static double Work(int choice) => Easing.OfCard(new Easing.Look(Video.ValuesOf(Choices[choice].Level), Math.Min(Choices[choice].Lines, Video.Room)));

    /// <summary>The next one down that should be fast enough, by what this one took. The same one: nothing below it would help.</summary>
    /// <param name="card">ms of the graphics card with this choice. A processor that is the slower one gets a lower preset, not fewer points.</param>
    internal static int Lower(int at, double card, double processor, double spare)
    {
        if (processor > card) return Array.FindIndex(Choices, c => c.Level < Choices[at].Level) is >= 0 and var plainer ? plainer : at;
        for (int next = at + 1; next < Choices.Length; next++) if (card * Work(next) / Work(at) <= spare) return next;
        return Choices.Length - 1;
    }

    /// <summary>The best choice that is fast enough while the battle stands still. What one took says what the others will take, so a few tries are enough.</summary>
    private async Task<int> Choose()
    {
        Say(T("Looking for the best picture ..."));
        _battle!.Paused = false;
        await Fight(1); // so that there is smoke
        _battle.Paused = true;
        var fits = new Dictionary<int, bool>();
        var told = new List<string>();
        int at = Usual;
        while (true)
        {
            Use(at);
            await Quiet(at == Usual ? 4 : 2);
            Reading r = await Look(_quick ? 1 : 14, 0.35);
            double time = Math.Max(r.Frame, r.Card);
            told.Add($"{Named(Choices[at].Level)} {Video.DrawnLines:F0}p {time:F1} ms (graphics card {r.Card:F1}, processor {r.Processor:F1})"); // no text
            fits[at] = time <= Spare;
            _still[at] = r.Rate;
            int next = at;
            if (!fits[at]) next = Lower(at, r.Card > 0 ? r.Card : r.Frame, r.Processor, Spare);
            else if (at > 0 && !fits.ContainsKey(at - 1) && time * Work(at - 1) / Work(at) <= Spare) next = at - 1; // it may do better
            if (next == at) break;
            if (fits.TryGetValue(next, out bool known)) { if (known) at = next; break; }
            if (Now > Tries && !_quick) { at = Math.Max(at, next); break; } // no time to try it: by the numbers it fits
            at = next;
        }
        // The last one was a try at something better that did not come true.
        if (fits.TryGetValue(at, out bool good) && !good && fits.Where(f => f.Value).Select(f => f.Key).DefaultIfEmpty(-1).Min() is >= 0 and var best) at = best;
        Report($"Standing still: {string.Join("; ", told)}"); // no text
        return at;
    }

    private static bool Good(Reading r) => r.Rate >= 0.97 * Goal && 1000 / r.Slow >= Slowest;

    /// <summary>Another picture would help. When only single moments are too long and the graphics card has time to spare, it would not.</summary>
    private static bool TooSlow(Reading r) => r.Rate < 0.97 * Goal || !Good(r) && r.Card > 800 / Goal;

    private async Task Frames(int count)
    {
        for (int n = 0; n < count; n++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (_gone || !IsInstanceValid(this) || !IsInsideTree()) throw new OperationCanceledException();
        }
    }

    private async Task Fight(double seconds)
    {
        _battle!.Paused = false;
        double until = Now + (_quick ? 0.1 : seconds);
        do await Frames(1); while (Now < until);
    }

    /// <summary>Waits until the graphics card has all its programs: the first pictures with a change are not like the others.</summary>
    private async Task Quiet(double most)
    {
        if (_quick) { await Frames(1); return; }
        double until = Now + most, since = Now;
        ulong compiled = Graphics.Compiled();
        // It counts when a program is ordered, not when it is ready.
        for (int n = 0; Now < until && (n < Behind + 3 || Now - since < 0.4); n++)
        {
            await Frames(1);
            if (Graphics.Compiled() != compiled) (compiled, since) = (Graphics.Compiled(), Now + 0.4);
        }
    }

    private static double Middle(IEnumerable<double> values) { double[] all = [.. values.Order()]; return all.Length == 0 ? 0 : all[all.Length / 2]; }
}
