using System.Diagnostics;
using System.Text;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Measures how fast this computer draws a real battle with 300 units, and what the time goes into. First it looks for the
/// best picture that is fast enough. Then a battle runs on every map. On two maps the battle also stands still while one
/// thing after another is switched off: what the graphics card saves then is what that thing costs. Everything ends in one
/// report. docs/speed.md tells how to read it.
/// </summary>
public partial class SpeedTest : Node3D
{
    /// <summary>The player asked for the best preset: find it and keep it, and nothing more.</summary>
    public static bool Chooses { get; set; }

    private const int Army = 150, Mild = (int)Quality.High; // units on each side; the preset at which single things are switched off
    private const double Goal = 60, Slowest = 45;           // frames a second
    private const double Spare = 14;                        // ms for a picture that stands still, so that a battle stays under 16.7
    private const string Second = "Bay of the Mount";       // the newest map, with the most kinds of ground in one view
    // The match state after one tide cycle with 300 units. Every computer must reach exactly this.
    private const ulong Expected = 0x8DAA17A3BF8EFACCUL;

    /// <summary>What was measured of one picture, in ms. Steps: how long each part of the work took.</summary>
    private sealed record Reading(double Frame, double Slow, double Card, double Processor, double[] Steps, double Triangles, double Calls)
    {
        public double Rate => 1000 / Math.Max(Frame, 0.001);
    }

    private readonly StringBuilder _report = new();
    private readonly List<string> _summary = [];
    private readonly Stopwatch _all = Stopwatch.StartNew();
    private CanvasLayer? _panels;
    private Label _label = null!, _leave = null!;
    private VBoxContainer _sheet = null!;
    private Spinner _turns = null!;
    private Battle? _battle;
    private Terrain _terrain = null!;
    private Vector2 _place;
    private float _zoom = 205;
    private bool _finished, _gone, _quick, _short;
    private Task<(ulong Result, double Time)> _proof = null!;
    private int _part;
    private Shader _ground = null!, _sea = null!;

    public override void _Ready()
    {
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        _sheet = new VBoxContainer { Theme = Menu.Theme, Position = new Vector2(28, 330) };
        layer.AddChild(_sheet);
        VBoxContainer panel = Menu.Panel(_sheet, 10, sides: 26, above: 18);
        HBoxContainer head = Menu.Row(panel, 16);
        head.AddChild(_turns = new Spinner { CustomMinimumSize = new Vector2(44, 44) });
        Menu.Heading(head, Chooses ? "Finding your best settings" : "Speed test", 30);
        _label = Menu.Words(panel, "Building the shore ...", 20, wrap: 460);
        HBoxContainer foot = Menu.Row(panel, 10);
        Menu.Cap(foot, "Esc", 15);
        _leave = Menu.Words(foot, "Stop and go back", 17, Menu.Quiet);
        // How long the game works before the drawing begins. The rest of the work of the processor is measured by Godot.
        RenderingServer.FramePreDraw += Began;
        _quick = OS.GetCmdlineUserArgs().Contains("--quick"); // development only: two pictures of everything, to see that it works
        _short = OS.GetCmdlineUserArgs().Contains("--short"); // and only the end of each table, on two maps
        AudioServer.SetBusMute(0, true);
        Start();
    }

    private async void Start()
    {
        try { await Run(); }
        catch (OperationCanceledException) { } // Esc was faster
        catch (Exception problem) { GD.PrintErr(problem); if (!_gone) { Note($"The test stopped: {problem.Message}"); Finish(); } }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) return;
        GetViewport().SetInputAsHandled();
        // Back to the menu, unless the program was started only for this test.
        if (OS.GetCmdlineUserArgs().Contains("--speedtest")) Beside.Quit(GetTree()); else GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    private double _scripts, _frameBegan;
    private void Began() => _scripts = (Time.GetTicksUsec() - _frameBegan) / 1000;

    public override void _ExitTree()
    {
        _gone = true;
        RenderingServer.FramePreDraw -= Began;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), false);
        GetViewport().Disable3D = false;
        AudioServer.SetBusMute(0, Settings.Volume(0) < 0.01f);
        // Without a choice the player's own settings come back.
        if (!(Chooses && _finished) && !OS.GetCmdlineUserArgs().Contains("--speedtest")) Video.Load();
        Chooses = false;
    }

    // The mouse and the edge of the screen must not move the view.
    public override void _Process(double delta) { if (_battle != null && IsInstanceValid(_battle)) _battle.LookFrom(_place, _zoom, 0); }

    private async Task Run()
    {
        await Frames(2); // building the world takes a moment: show the first label before that
        Graphics.Adapts = false;
        AddChild(new Graphics());
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        int level = Video.Preset, resolution = Video.Get(Setting.Resolution);
        string own = $"{Named(level)} at {Video.DrawnLines:F0}p";
        Vector2I window = GetWindow().Size;
        float rate = DisplayServer.ScreenGetRefreshRate();
        Report($"Tidebreak Wars {Main.Version}, speed test 2 · {RenderingServer.GetVideoAdapterName()} · {OS.GetProcessorName()} · {OS.GetName()} · {RenderingServer.GetCurrentRenderingMethod()} with {RenderingServer.GetCurrentRenderingDriverName()}");
        Report($"Window {window.X} x {window.Y} real pixels · screen {(rate > 0 ? $"{rate:F0}" : "?")} Hz, scale {DisplayServer.ScreenGetScale():0.##} · set to {own}");
        FreeRate();
        if (DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled) Report("This computer cannot switch off waiting for the screen, so no frame rate can be above its rate.");
        _proof = Beside.Run(Prove);

        await Load(Map.WaddenSea);
        await Fight(_quick ? 0.1 : 2.5);
        _battle!.Paused = true;
        // Fast enough while it stands still, then proved in a battle that goes on.
        if (OS.GetCmdlineUserArgs().Contains("--heavy")) { await Heavy(); Beside.Quit(GetTree()); return; }
        int choice = await Choose(Usual, true);
        while (true)
        {
            Use(choice);
            Reading r = await Live(Map.WaddenSea);
            if (choice == Choices.Length - 1 || r.Rate >= 0.97 * Goal && 1000 / r.Slow >= Slowest) break;
            choice = await Choose(Next(choice), false);
        }
        (level, resolution) = (Choices[choice].Level, Array.IndexOf(Video.Lines, Choices[choice].Lines));
        if (!Chooses)
        {
            await Dissect(Map.WaddenSea, true);
            foreach (string map in MapFile.All.Where(m => !m.Practice && m.Title != Map.WaddenSea && (!_short || m.Title == Second)).Select(m => m.Title).OrderBy(m => m == Second))
            {
                Use(level, resolution);
                await Load(map);
                await Live(map);
                if (map == Second) await Dissect(map, false);
            }
            Tell("one last check of the rules");
            while (!_proof.IsCompleted) await Frames(1);
            (ulong result, double time) = await _proof;
            Report($"{(result == Expected ? "PASS · same match result as the development computer" : $"FAIL · different match result: {result:X16}")} · rules use {100 * time / Tide.Cycle / (1000.0 / Tide.TicksPerSecond):F1}% of their time limit with 300 units");
            Report($"Video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1e6:F0} MB · the test took {_all.Elapsed.TotalSeconds:F0} s");
        }
        else Video.SetPreset(level);
        if (Chooses) Video.Set(Setting.Resolution, resolution);
        string found = $"{Named(level)} at {Video.Lines[resolution]}p";
        Note(Chooses ? $"The game now uses {found} on this computer." : $"Best for this computer: {found}. It is set to {own}.");
        Finish();
    }

    private void Finish()
    {
        _finished = true;
        string text = _report.ToString();
        using (var file = Godot.FileAccess.Open("user://speed-test.txt", Godot.FileAccess.ModeFlags.Write)) file?.StoreString(text);
        DisplayServer.ClipboardSet(text);
        if (_battle != null) _battle.Paused = true;
        FreeRate(false);
        if (_panels != null && IsInstanceValid(_panels)) _panels.Visible = false;
        _turns.Visible = false;
        _sheet.Position = new Vector2(60, 60);
        _label.CustomMinimumSize = new Vector2(1400, 0);
        _label.Text = string.Join("\n", _summary) + (Chooses ? "" : "\n\nThe whole report is copied.");
        _leave.Text = "Back to the menu";
        if (OS.GetCmdlineUserArgs().Contains("--quit")) Beside.Quit(GetTree());
    }

    private static string Named(int level) => level < 0 ? "your own mix" : Video.Presets[level];

    /// <summary>For the report and for the end of the test on the screen.</summary>
    private void Note(string line) { Report(line); _summary.Add(line); }

    // Printed at once, in case the run is stopped.
    private void Report(string line) { _report.AppendLine(line); GD.Print(line); }

    private void Tell(string what) => _label.Text = $"{what[..1].ToUpper()}{what[1..]} ...";

    /// <summary>The screen and the frame limit would hide every frame rate above their own.</summary>
    private static void FreeRate(bool free = true)
    {
        DisplayServer.VSyncMode wanted = free || !Video.Has(Setting.VSync) ? DisplayServer.VSyncMode.Disabled : DisplayServer.VSyncMode.Enabled;
        if (DisplayServer.WindowGetVsyncMode() != wanted) DisplayServer.WindowSetVsyncMode(wanted); // it stops the graphics card for a moment
        Engine.MaxFps = free ? 0 : 60;
    }

    // The rules must give the same on every computer. That takes a while, so it runs beside the drawing.
    private (ulong, double) Prove()
    {
        var crowd = new Crowd(2 * Army, 1961);
        var watch = Stopwatch.StartNew();
        for (int tick = 0; tick < Tide.Cycle && !_gone; tick++) crowd.Step();
        return (crowd.World.Fingerprint(), watch.Elapsed.TotalMilliseconds);
    }

    // ---- The battle ----

    // More tanks and soldiers than ships, all in view, around the vent in the middle of the map.
    private static readonly string[] Kinds = ["halberd", "riflemen", "skiff-lancer", "halberd", "lamplighter", "panther", "missile-team", "skiff-lancer", "steppe-raider", "riflemen"];

    private readonly int[] _giants = [-1, -1];

    private async Task Load(string map)
    {
        Tell($"loading {map}");
        if (_battle != null)
        {
            _panels!.QueueFree();
            _battle.QueueFree();
            _battle = null;
        }
        await Frames(2);
        // The water is half high, so both the ground and the sea are in the picture.
        const int tick = Tide.RisingAt + 22 * Tide.TicksPerSecond;
        var battle = new Battle(MatchSetup.Duel(3, null, BotLevel.Medium).With("france", "russia") with { Map = map, PointsToWin = 1_000_000 });
        AddChild(battle);
        AddChild(_panels = new CanvasLayer { Layer = 1 });
        _panels.AddChild(new Hud(battle));
        battle.SkipTo(tick);
        World world = battle.Match.World;
        Vector2 middle = new Vector2(world.Map.Wide, world.Map.High) / 2, vent = world.Map.Vents.Select(v => battle.VentPlace(Array.IndexOf(world.Map.Vents, v))).Select(v => new Vector2(v.X, v.Z)).MinBy(v => v.DistanceTo(middle));
        var places = new Dictionary<(Mover, byte), int>();
        for (int n = 0; n < 2 * Army; n++)
        {
            byte player = (byte)(n % 2);
            int type = world.Types.Find(Kinds[n / 2 % Kinds.Length]);
            Mover mover = world.Types[type].Mover;
            if (!places.TryGetValue((mover, player), out int cell))
            {
                // Where this one can stand now: ships in deep water, tanks on dry ground. The next ones find a place around it.
                Vector2 wanted = vent + new Vector2(player == 0 ? -38 : 38, player == 0 ? 26 : -26);
                places[(mover, player)] = cell = Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.CanPark(mover, c) && !world.Map.IsClosed(mover, c, tick)).MinBy(c => new Vector2(world.Map.CentreX(c) / 1000f, world.Map.CentreY(c) / 1000f).DistanceSquaredTo(wanted));
            }
            world.Add(type, player, cell, quietly: true);
        }
        // --giants, with --heavy: one for each side. The second is nearly dead after 12 seconds, so that its fall is measured too.
        if (OS.GetCmdlineUserArgs().Contains("--giants"))
            for (byte player = 0; player < 2; player++) _giants[player] = world.Add(world.Types.Find(player == 0 ? "longlight" : "domna"), player, world.Map.CellAt((int)((vent.X + (player == 0 ? -34 : 34)) * 1000), (int)((vent.Y + (player == 0 ? -14 : 14)) * 1000)));
        int there = world.Map.CellAt((int)(vent.X * 1000), (int)(vent.Y * 1000));
        for (byte player = 0; player < 2; player++)
            battle.Match.Give(new Command(player, OrderKind.AttackMove, there, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player).Select(world.IdOf)]));
        battle.SkipTo(tick + 1);
        _battle = battle;
        _terrain = battle.GetChildren().OfType<Terrain>().Single();
        (_ground, _sea) = (_terrain.GroundPaint.Shader, _terrain.SeaPaint.Shader);
        _place = vent;
        _zoom = 205;
        if (RenderingServer.GetRenderingDevice() != null)
            battle.Camera.Compositor = new Compositor { CompositorEffects = [.. StopWatch.Places.Select((_, n) => new StopWatch(n))] };
    }

    private async Task Fight(double seconds)
    {
        _battle!.Paused = false;
        var watch = Stopwatch.StartNew();
        do await Frames(1); while (watch.Elapsed.TotalSeconds < seconds);
    }

    /// <summary>A battle that goes on, as in a match. One line as in the first speed test.</summary>
    private async Task<Reading> Live(string map)
    {
        Tell($"a battle on {map}, {Named(Video.Preset)} at {Video.DrawnLines:F0}p");
        await Fight(_quick ? 0.1 : 1.5);
        Reading r = await Measure(_quick ? 0.1 : 4.5);
        _battle!.Paused = true;
        double slowest = 1000 / r.Slow;
        Note($"{(r.Rate >= Goal && slowest >= Slowest ? "PASS" : r.Rate >= 0.9 * Goal ? "CLOSE" : "FAIL")} · {map} · {Named(Video.Preset)} · {_battle.Match.World.Alive.Count(a => a)} units · average {r.Rate:F0} fps · slowest 1% {slowest:F0} fps · 3D at {Size()} · " +
            $"{r.Triangles / 1e6:F2} million triangles in {r.Calls:F0} calls · graphics card {r.Card:F1} ms, processor {r.Processor:F1} ms");
        return r;
    }

    private string Size()
    {
        float scale = GetViewport().Scaling3DScale;
        Vector2 drawn = (Vector2)GetWindow().Size * scale;
        return $"{100 * scale:F0}% ({drawn.X:F0} x {drawn.Y:F0})";
    }

    // ---- The best picture ----

    private static void Use(int level, int resolution)
    {
        Video.SetPreset(Math.Max(level, 0), save: false);
        Video.Set(Setting.Resolution, resolution, save: false);
        FreeRate();
    }

    private static readonly (int Level, int Lines)[] Choices = [(3, 2160), (3, 1800), (2, 1440), (2, 1260), (1, 1260), (1, 1080), (0, 1080), (0, 900), (0, 720), (0, 540)];
    private const int Usual = 2;

    private static void Use(int choice) => Use(Choices[choice].Level, Array.IndexOf(Video.Lines, Choices[choice].Lines));

    /// <summary>The next lower choice. In a small window two of them can be the same picture.</summary>
    private static int Next(int choice)
    {
        int next = choice + 1;
        while (next < Choices.Length - 1 && Choices[next].Level == Choices[choice].Level && Math.Min(Choices[next].Lines, Video.Room) == Math.Min(Choices[choice].Lines, Video.Room)) next++;
        return Math.Min(next, Choices.Length - 1);
    }

    /// <summary>From one of the choices down to the first one that is fast enough. Ultra is only worth a try when High has time to spare.</summary>
    private async Task<int> Choose(int from, bool tryUltra)
    {
        for (int at = from; ; at = Next(at))
        {
            double time = await Try(at);
            if (tryUltra && time <= 0.5 * Spare)
                for (int finer = 0; finer < from; finer = Next(finer)) if (await Try(finer) <= Spare) return finer;
            tryUltra = false;
            if (time <= Spare || at == Choices.Length - 1) return at;
        }
    }

    private async Task<double> Try(int choice)
    {
        Use(choice);
        string name = $"{Named(Choices[choice].Level)} at {Video.DrawnLines:F0}p";
        Tell($"looking for the best picture: {name}");
        Reading r = await Settled();
        Report($"Tried {name}: {r.Frame:F1} ms, graphics card {r.Card:F1}");
        return Math.Max(r.Frame, r.Card);
    }

    // ---- What the time goes into ----

    private readonly Dictionary<string, Shader> _changed = []; // kept, so that the graphics card needs each of them only once
    private readonly record struct Switch(string Name, Action Off, Action? On = null);

    /// <summary>The battle stands still, and one thing after another is switched off.</summary>
    /// <param name="full">Everything, or only what differs from map to map.</param>
    private async Task Dissect(string map, bool full)
    {
        Battle battle = _battle!;
        battle.Paused = true;
        GeometryInstance3D sea = _terrain.Sea;
        Scenery[] plants = [.. _terrain.GetChildren().OfType<Scenery>()];
        Node3D[] units = [.. battle.GetChildren().OfType<UnitModels>(), .. battle.GetChildren().OfType<BuildingModels>()];
        Effects effects = battle.GetChildren().OfType<Effects>().Single();
        Shader plain = _changed.TryGetValue("plain", out Shader? made) ? made : _changed["plain"] = new Shader { Code = "shader_type spatial;\nvoid fragment() { ALBEDO = vec3(0.24, 0.20, 0.13); ROUGHNESS = 1.0; }" };
        var plainSea = new Shader { Code = "shader_type spatial;\nrender_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled;\nvoid fragment() { ALBEDO = vec3(0.01, 0.10, 0.12); ALPHA = 0.8; }" };
        Shader Changed(string add) => _changed.TryGetValue(add, out Shader? ready) ? ready : _changed[add] = new() { Code = _ground.Code.Replace("shader_type spatial;", "shader_type spatial;\n" + add) };
        Action Set(Setting setting, int value) => () => Video.Set(setting, value, save: false);
        void Clear() => WeatherView.Forced = (WeatherKind.Clear, 0, false);
        void Preset() { Video.SetPreset(Mild, save: false); FreeRate(); }
        void Fog(bool on) => RenderingServer.GlobalShaderParameterSet("fog_on", on ? 1f : 0f);
        void Units(bool on) { foreach (Node3D part in units) part.Visible = on; }
        void Plants(bool on) { foreach (Scenery part in plants) part.Visible = on; }
        void Ground(Shader shader) => _terrain.GroundPaint.Shader = shader;
        void Lines(int lines) => Video.Set(Setting.Resolution, Array.IndexOf(Video.Lines, lines), save: false);

        Switch
            soil = new("ground without its materials", () => Ground(Changed("#define WITHOUT_MATERIALS")), () => Ground(_ground)),
            bare = new("ground in one colour", () => Ground(plain), () => Ground(_ground)),
            water = new("no water", () => sea.Visible = false, () => sea.Visible = true),
            shade = new("with contact shading, as in 0.13", Set(Setting.Shade, 1), Preset),
            smooth = new("no edge smoothing", Set(Setting.Smoothing, 0), Preset);
        List<Switch> list = full ?
        [
            new("at 2160p", () => Lines(2160), Preset), new("at 1080p", () => Lines(1080), Preset),
            soil, new("materials without blended patches", () => Ground(Changed("#define WITHOUT_BLENDING")), () => Ground(_ground)),
            new("ground without light", () => Ground(Changed("render_mode unshaded;")), () => Ground(_ground)), bare,
            water, new("water in one colour", () => _terrain.SeaPaint.Shader = plainSea, () => _terrain.SeaPaint.Shader = _sea), new("simple water", Set(Setting.Water, 0), Preset),
            new("no shadows", Set(Setting.Shadows, 0), Preset), new("shadows as in version 0.13", () => { _terrain.Sun.LightAngularDistance = 0.4f; RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftMedium); }, () => { _terrain.Sun.LightAngularDistance = 0; RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftLow); }), new("small shadows", Set(Setting.Shadows, 1), Preset),
            smooth, new("edge smoothing 2x", Set(Setting.Smoothing, 2), Preset), new("edge smoothing fast", Set(Setting.Smoothing, 1), Preset),
            shade, new("contact shading, no smoothing", () => { Video.Set(Setting.Shade, 1, false); Video.Set(Setting.Smoothing, 0, false); }, Preset),
            new("no glow", Set(Setting.Glow, 0), Preset), new("texture sharpness 2x", Set(Setting.Filtering, 0), Preset), new("enlarged softly", Set(Setting.Upscaling, 0), Preset),
            new("no units", () => Units(false), () => Units(true)), new("no plants and rocks", () => Plants(false), () => Plants(true)), new("no smoke and fire", () => effects.Visible = false, () => effects.Visible = true),
            new("in fog", () => WeatherView.Forced = (WeatherKind.Fog, 60, false), Clear), new("in rain", () => WeatherView.Forced = (WeatherKind.Rain, 60, false), Clear), new("in a snowstorm", () => WeatherView.Forced = (WeatherKind.Snow, 70, false), Clear),
            new("at night", () => battle.ForceNight(true), () => battle.ForceNight(false)),
            new("no fog of war", () => Fog(false), () => Fog(true)), new("no panels", () => _panels!.Visible = false, () => _panels!.Visible = true),
            new("without this stopwatch", () => Watch(false), () => Watch(true)),
            new("sea at its lowest", () => _terrain.HeldLevel = 0, () => _terrain.HeldLevel = null), new("sea at its highest", () => _terrain.HeldLevel = Tide.FloodLevel / 1000f, () => _terrain.HeldLevel = null),
            new("seen from near", () => _zoom = 80, () => _zoom = 205), new("seen from far", () => _zoom = 330, () => _zoom = 205),
            new("all of it off", AllOff, AllOn), new("no 3D at all", () => GetViewport().Disable3D = true, () => GetViewport().Disable3D = false),
            new("everything again", () => { }),
        ] :
        [
            new("at 1080p", () => Lines(1080), Preset), soil, bare, water, shade, smooth, new("no plants and rocks", () => Plants(false), () => Plants(true)),
            new("sea at its lowest", () => _terrain.HeldLevel = 0, () => _terrain.HeldLevel = null), new("seen from far", () => _zoom = 330, () => _zoom = 205),
        ];
        void AllOff()
        {
            foreach (Setting setting in (ReadOnlySpan<Setting>)[Setting.Shade, Setting.Smoothing, Setting.Shadows, Setting.Glow]) Video.Set(setting, 0, save: false);
            (sea.Visible, effects.Visible, _panels!.Visible) = (false, false, false);
            Ground(plain); Units(false); Plants(false); Fog(false);
        }
        void AllOn()
        {
            (sea.Visible, effects.Visible, _panels!.Visible) = (true, true, true);
            Ground(_ground); Units(true); Plants(true); Fog(true);
            Preset();
        }
        void Watch(bool on) { foreach (CompositorEffect part in battle.Camera.Compositor?.CompositorEffects ?? []) part.Enabled = on; }

        Preset();
        await Table($"{map}, {Named(Mild)}", list);
        if (!full) return;
        // The picture for slow computers has other weak spots.
        Video.SetPreset((int)Quality.Low, save: false);
        FreeRate();
        await Table($"{map}, Low", [soil, bare, water, new("no shadows", Set(Setting.Shadows, 0), Set(Setting.Shadows, 1)), new("no edge smoothing", Set(Setting.Smoothing, 0), Set(Setting.Smoothing, 1)), new("at 720p", () => Lines(720), () => Lines(1080))]);
    }

    private async Task Table(string title, List<Switch> list)
    {
        if (_short) list = [.. list.TakeLast(2)];
        Report($"--- {title} at {Size()}, standing still. In ms: each frame, graphics card, what it saves | {string.Join(", ", StopWatch.Parts)}");
        Tell($"{title}: everything on");
        Reading all = await Settled();
        Line("everything on", all);
        for (int n = 0; n < list.Count; n++)
        {
            Tell($"{title}, {n + 1} of {list.Count}: {list[n].Name}");
            list[n].Off();
            Line(list[n].Name, await Settled());
            list[n].On?.Invoke();
        }
        void Line(string name, Reading r)
        {
            double was = all.Card > 0 && r.Card > 0 ? all.Card - r.Card : all.Frame - r.Frame;
            Report($"{name,-34}{r.Frame,6:F1}{r.Card,6:F1}{(r == all ? "" : was.ToString("F1")),6} | {string.Join(' ', r.Steps.Select(s => $"{s,5:F1}"))}");
        }
    }

    // ---- The stopwatch ----

    /// <summary>
    /// Writes down when the graphics card reaches a place in its work, so that the time falls into parts. The parts before the
    /// first and after the last place are measured by Godot: see ViewportSetMeasureRenderTime.
    /// </summary>
    private sealed partial class StopWatch : CompositorEffect
    {
        public static readonly EffectCallbackTypeEnum[] Places = [EffectCallbackTypeEnum.PreOpaque, EffectCallbackTypeEnum.PostOpaque, EffectCallbackTypeEnum.PreTransparent, EffectCallbackTypeEnum.PostTransparent];
        public static readonly string[] Parts = ["depth and normals", "shadows, contact shading, ground and units", "sky", "water and effects", "glow, enlarging and panels"];
        private readonly string _name;

        public StopWatch() : this(0) { }
        public StopWatch(int place)
        {
            EffectCallbackType = Places[place];
            _name = $"place_{place}";
        }

        public override void _RenderCallback(int type, RenderData data) => RenderingServer.GetRenderingDevice().CaptureTimestamp(_name);

        /// <summary>The parts of the last picture that is finished, in ms, or nothing.</summary>
        public static double[]? Read(double[] into)
        {
            if (RenderingServer.GetRenderingDevice() is not { } card) return null;
            Array.Clear(into);
            int part = -1;
            ulong before = 0;
            uint count = card.GetCapturedTimestampsCount();
            for (uint n = 0; n < count; n++)
            {
                string name = card.GetCapturedTimestampName(n);
                bool begins = name.StartsWith("vp_begin_"), ends = name.StartsWith("vp_end_"), place = name.StartsWith("place_");
                if (!begins && !ends && !place) continue;
                ulong now = card.GetCapturedTimestampGpuTime(n);
                if (begins) part = 0;
                else if (part >= 0 && now >= before) into[ends ? into.Length - 1 : name[^1] - '0'] += (now - before) / 1e6;
                before = now;
                if (ends) return into;
            }
            return null;
        }
    }

    /// <summary>Measures as soon as a change has settled: the graphics card may get new programs first, and it is some pictures behind.</summary>
    private async Task<Reading> Settled()
    {
        FreeRate();
        if (_quick) { await Frames(3); return await Measure(0, true); }
        var watch = Stopwatch.StartNew();
        double since = 0, quiet = 0.5;
        ulong compiled = Graphics.Compiled();
        for (int n = 0; watch.Elapsed.TotalSeconds < 8 && (n < 6 || watch.Elapsed.TotalSeconds - since < quiet); n++)
        {
            await Frames(1);
            // It counts when a program is ordered, not when it is ready.
            if (Graphics.Compiled() != compiled) (compiled, since, quiet) = (Graphics.Compiled(), watch.Elapsed.TotalSeconds, 1.5);
        }
        // Two measurements that agree.
        Reading before = await Measure(0.4, true);
        for (int n = 0; ; n++)
        {
            Reading now = await Measure(0.5, true);
            if (n == 4 || Math.Abs(now.Frame - before.Frame) < 0.06 * now.Frame + 0.2) return now;
            before = now;
        }
    }

    private readonly List<double> _frames = [], _card = [], _processor = [];
    private readonly List<double[]> _steps = [];

    /// <param name="still">Every picture is the same: a slow one among them comes from something else.</param>
    private async Task<Reading> Measure(double seconds, bool still = false)
    {
        FreeRate(); // every changed setting brings the limits of the player back
        _frames.Clear(); _card.Clear(); _processor.Clear(); _steps.Clear();
        Rid view = GetViewport().GetViewportRid();
        double triangles = 0, calls = 0, last = Time.GetTicksUsec(), start = last;
        int least = _quick ? 1 : 8;
        while (_frames.Count < least || last - start < seconds * 1e6)
        {
            await Frames(1);
            double now = Time.GetTicksUsec();
            _frames.Add((now - last) / 1000);
            last = now;
            _card.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(view));
            _processor.Add(_scripts + RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu());
            if (StopWatch.Read(new double[StopWatch.Parts.Length]) is { } steps) _steps.Add(steps);
            triangles += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
            calls += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        }
        int count = _frames.Count;
        double average = still ? Middle(_frames) : _frames.Average(), slow = _frames.Order().ElementAt((int)(count * 0.99));
        double[] parts = [.. Enumerable.Range(0, StopWatch.Parts.Length).Select(p => _steps.Count == 0 ? 0 : Middle(_steps.Select(s => s[p])))];
        return new Reading(average, slow, Middle(_card), Middle(_processor), parts, triangles / count, calls / count);
    }

    /// <summary>Development only, --heavy: the battle goes on for 24 seconds of the game, two by two, with --giants with two of them. Use it with --fixed-fps 30.</summary>
    private async Task Heavy()
    {
        Video.SetPreset(Mild, save: false);
        FreeRate();
        Rid view = GetViewport().GetViewportRid();
        _battle!.Paused = false;
        for (int part = 0; part < 12; part++)
        {
            if (part == 6 && _giants[1] is >= 0 and var fallen && _battle.Match.World.Alive[fallen]) _battle.Match.World.Health[fallen] = 1;
            List<double> whole = [], scripts = [], drawing = [], calls = [], triangles = [];
            for (int n = 0; n < 60; n++)
            {
                ulong began = Time.GetTicksUsec();
                await Frames(1);
                whole.Add((Time.GetTicksUsec() - began) / 1000.0);
                scripts.Add(_scripts);
                drawing.Add(RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu());
                calls.Add(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
                triangles.Add(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame));
            }
            GD.Print($"HEAVY {part * 2,2} s: {_battle.Match.World.Alive.Count(a => a)} units, {_battle.Now.Giants.Count} giants, frame {Middle(whole):F2} ms, scripts {Middle(scripts):F2} ms (most {scripts.Max():F1}), drawing {Middle(drawing):F2} ms, {calls.Average():F0} calls (most {calls.Max():F0}), {triangles.Average() / 1e6:F2} million triangles (most {triangles.Max() / 1e6:F2}), {_battle.WorkOfShots}");
        }
    }

    private static double Middle(IEnumerable<double> values) { double[] all = [.. values.Order()]; return all[all.Length / 2]; }

    private async Task Frames(int count)
    {
        for (int n = 0; n < count; n++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _frameBegan = Time.GetTicksUsec();
            if (_gone || !IsInstanceValid(this) || !IsInsideTree()) throw new OperationCanceledException();
        }
    }
}
