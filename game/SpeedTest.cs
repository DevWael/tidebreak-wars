using System.Diagnostics;
using System.Text;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Measures the frame rate with the real world, units, trails and shots: first 300 units, then 600. If 300 units are
/// too slow it goes on with the lower graphics levels, so that one run tells which level suits the computer.
/// The match runs eight times faster than normal, so each round shows a whole tide cycle in 38 seconds.
/// </summary>
public partial class SpeedTest : Node3D
{
    /// <summary>The player asked for the best preset: try them and keep it.</summary>
    public static bool Chooses { get; set; }

    private const int SpeedUp = 8, Most = 600;
    private const double TickLength = 1.0 / (Tide.TicksPerSecond * SpeedUp), WarmUp = 3, Goal = 60;
    // The match state after one tide cycle with 300 units. Every computer must reach exactly this.
    private const ulong Expected = 0x0AB1D9CD8367F3BDUL;

    private readonly List<(int Units, Quality? Level)> _rounds = [];
    private readonly StringBuilder _report = new();
    private readonly double[] _frames = new double[120_000]; // ms; made once, so that measuring makes no garbage
    private readonly Vector3[] _place = new Vector3[Most];
    private readonly float[] _heading = new float[Most];
    private readonly bool[] _moving = new bool[Most];
    private Crowd _crowd = null!;
    private World _world = null!;
    private Task _step = Task.CompletedTask;
    private Action _run = null!;
    private double _stepTime, _stepTotal, _sinceTick, _roundTime, _sinceTrail, _frameTotal, _triangles, _calls;
    private int _round = -1, _stepCount, _ticks, _tick, _frameCount, _looks, _shooter, _ticksPerRound = Tide.Cycle;
    private bool _ready, _finished;
    private Quality? _best;
    private bool _found;
    private Camera3D _camera = null!;
    private Label _label = null!;
    private Terrain _terrain = null!;
    private UnitModels _units = null!;
    private Effects _effects = null!;
    private ulong _lastFrame;
    private string? _pictures; // folder for development screenshots, one for each phase
    private TidePhase? _pictured;

    public override void _Ready()
    {
        var layer = new CanvasLayer();
        AddChild(layer);
        layer.AddChild(_label = new Label { Position = new Vector2(28, 22), Text = "Speed test: loading..." });
        _label.AddThemeFontSizeOverride("font_size", 26);
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeConstantOverride("outline_size", 8);
        foreach (string argument in OS.GetCmdlineUserArgs())
            if (argument.StartsWith("--ticks=")) _ticksPerRound = int.Parse(argument[8..]);
            else if (argument.StartsWith("--pictures=")) _pictures = argument[11..];
        _run = RunTicks;
        Start();
    }

    /// <summary>The screen and the frame limit would hide every frame rate above their own.</summary>
    private static void FreeRate()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
    }

    // Building the world takes a moment. Show the first label before that.
    private async void Start()
    {
        for (int n = 0; n < 2; n++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(this) || !IsInsideTree()) return; // Esc was faster
        Graphics.Adapts = false;
        var map = new Map(Map.WaddenSea);
        AddChild(_terrain = new Terrain(map));
        AddChild(_camera = new Camera3D { Fov = 42, Far = 1500 });
        AddChild(_units = new UnitModels(Most));
        AddChild(_effects = new Effects());
        AddChild(new Graphics());
        FreeRate();
        foreach (Vent place in map.Vents)
        {
            var vent = new VentModel(Snapshot.OnGround(map, place.Cell), _terrain.Land);
            AddChild(vent);
            vent.Show(0, -1, false, 0, 0);
        }
        if (Chooses) _rounds.Add((300, Quality.High));
        else foreach (int units in (ReadOnlySpan<int>)[300, 600]) _rounds.Add((units, Graphics.Level));
        Vector2I window = GetWindow().Size;
        float rate = DisplayServer.ScreenGetRefreshRate();
        _report.AppendLine($"Tidebreak Wars speed test · {RenderingServer.GetVideoAdapterName()} · {OS.GetProcessorName()} · {OS.GetName()} · {RenderingServer.GetCurrentRenderingMethod()} with {RenderingServer.GetCurrentRenderingDriverName()}");
        _report.AppendLine($"Window {window.X} x {window.Y} real pixels · screen {(rate > 0 ? $"{rate:F0}" : "?")} Hz, scale {DisplayServer.ScreenGetScale():0.##}");
        if (DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled) _report.AppendLine("This computer cannot switch off waiting for the screen, so no result can be above its rate.");
        StartRound();
        _ready = true;
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }) return;
        GetViewport().SetInputAsHandled();
        // Back to the menu, unless the program was started only for this test.
        if (OS.GetCmdlineUserArgs().Contains("--speedtest")) GetTree().Quit(); else GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    public override void _ExitTree()
    {
        _step.Wait(); // the rules still read the match
        // Without a choice the player's own settings come back.
        if (!(Chooses && _finished) && !OS.GetCmdlineUserArgs().Contains("--speedtest")) Video.Load();
        Chooses = false;
    }

    public override void _Process(double delta)
    {
        if (!_ready || _finished) return;
        ulong now = Time.GetTicksUsec();
        double frame = (now - _lastFrame) / 1000.0;
        _lastFrame = now;
        _roundTime += delta;
        // The first seconds are loading, not playing: the graphics card gets new models, textures and programs.
        if (_roundTime > WarmUp && _frameCount < _frames.Length)
        {
            _frames[_frameCount++] = frame;
            _frameTotal += frame;
        }
        AdvanceMatch(delta);
        Draw((float)delta);
        float angle = (float)_roundTime * 0.05f + 0.6f;
        _camera.Position = new Vector3(320 + Mathf.Sin(angle) * 250, 190, 288 + Mathf.Cos(angle) * 250);
        _camera.LookAt(new Vector3(320, 0, 288));
        if (Engine.GetProcessFrames() % 30 == 0) ShowStatus();
        if (_pictures != null && Tide.Phase(_tick) != _pictured && _tick % Tide.Cycle % 1200 > 500)
        {
            _pictured = Tide.Phase(_tick);
            GetViewport().GetTexture().GetImage().SavePng($"{_pictures}/{_world.Count}-{Graphics.Level}-{_pictured}.png");
        }
        if (_tick >= _ticksPerRound && _step.IsCompleted) EndRound();
    }

    private void StartRound()
    {
        (int units, Quality? level) = _rounds[++_round];
        if (level is { } preset && level != Graphics.Level) Graphics.Set(preset);
        FreeRate();
        _crowd = new Crowd(units, 1961);
        _world = _crowd.World;
        _roundTime = _sinceTick = _sinceTrail = _stepTotal = _stepTime = _frameTotal = _triangles = _calls = 0;
        _stepCount = _frameCount = _looks = 0;
        ReadUnits();
        _label.Text = $"Speed test: {units} units, graphics {NameOf(level)}";
        _lastFrame = Time.GetTicksUsec();
    }

    // The rules run beside the drawing, so a slow tick never holds up a frame.
    private void AdvanceMatch(double delta)
    {
        _sinceTick += delta;
        if (_sinceTick < TickLength || !_step.IsCompleted) return;
        if (_step.IsFaulted) throw _step.Exception!;
        ReadUnits();
        _stepTotal += _stepTime;
        _stepTime = 0;
        if (_tick >= _ticksPerRound) return;
        // A computer that draws very slowly skips more of the match, so the test still ends in time.
        _ticks = Math.Min(Math.Clamp((int)(_sinceTick / TickLength), 1, 40), _ticksPerRound - _tick);
        _sinceTick = Math.Min(_sinceTick - _ticks * TickLength, TickLength);
        _stepCount += _ticks;
        _step = Task.Run(_run);
    }

    private void RunTicks()
    {
        long start = Stopwatch.GetTimestamp();
        for (int t = 0; t < _ticks; t++) _crowd.Step();
        _stepTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    private float Level => Tide.Level(_tick) / 1000f;

    private void ReadUnits()
    {
        _tick = _world.Tick;
        for (int i = 0; i < _world.Count; i++)
        {
            float x = _world.X[i] / 1000f, z = _world.Y[i] / 1000f, ground = _terrain.Land.HeightAt(x, z);
            float height = _world.Kind[i] switch { Mover.Tank => ground, Mover.Hover => Math.Max(ground, Level), _ => Math.Max(ground, Level - 1.1f) };
            _place[i] = new Vector3(x, height, z);
            _heading[i] = Mathf.Atan2(_world.FaceX[i], _world.FaceY[i]);
            _moving[i] = _world.IsMoving(i);
        }
    }

    private void Draw(float delta)
    {
        _terrain.Show(Level, _tick, 0, 0, 200);
        _units.Begin(_camera, delta);
        for (int i = 0; i < _world.Count; i++)
        {
            Mover kind = _world.Kind[i];
            Vector3 place = _place[i], target = _place[Target(i)];
            var turn = new Basis(Vector3.Up, _heading[i]);
            if (kind == Mover.Tank)
            {
                Vector3 up = _terrain.Land.NormalAt(place.X, place.Z, 2.6f), side = up.Cross(turn.Z).Normalized();
                turn = new Basis(side, up, side.Cross(up));
            }
            _units.Draw(i, _world.TypeOf(i), _world.Team[i], _world.Player[i], place, turn, _heading[i], Mathf.Atan2(target.X - place.X, target.Z - place.Z), _moving[i] ? 1 : 0, 0);
        }
        _units.End();
        // Trails and shots come 20 times a second, as often as in a real match.
        _sinceTrail += delta;
        if (_sinceTrail > 1.0 / Tide.TicksPerSecond)
        {
            _sinceTrail = 0;
            for (int i = 0; i < _world.Count; i++) _terrain.Trails.Follow(i, _world.Kind[i], _world.TypeOf(i).Speed, _place[i], _heading[i], Level);
            _terrain.Trails.Fade(Level);
            Shoot();
        }
        _effects.Draw(delta);
    }

    private static string NameOf(Quality? level) => level?.ToString() ?? "your own mix";

    /// <summary>The same soldier of the next squad, which belongs to the other team.</summary>
    private int Target(int i) => (i / 10 % 2 == 0 ? i + 10 : i - 10) % _world.Count;

    // These crowds have no weapons in the rules. The shots are only here because smoke and light cost time too.
    private void Shoot()
    {
        _shooter = (_shooter + 7) % _world.Count;
        Mover kind = _world.Kind[_shooter];
        Vector3 from = _place[_shooter], way = _place[Target(_shooter)] - from;
        Vector3 to = from + (way.Length() > 45 ? way.Normalized() * 45 : way) + Vector3.Up * 1.8f;
        _effects.Shot(_world.TypeOf(_shooter).Guns[0], _units.Fire(_shooter, _world.TypeOf(_shooter), from, _heading[_shooter], to, false), to, _world.Team[_shooter] == 0 ? new Color("8fd8ff") : new Color("ffb27a"));
        _effects.Hit(to, true, false);
        if (_shooter % 20 == 0) _effects.Explode(from, 1);
    }

    private void ShowStatus()
    {
        if (_frameCount < 10) return;
        _looks++;
        _triangles += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        _calls += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        _label.Text = $"Speed test, round {_round + 1} of {_rounds.Count}: {_world.Count} units, graphics {NameOf(Graphics.Level)}\n{1000 * _frameCount / _frameTotal:F0} frames a second\n{Tide.Phase(_tick)}, water {Level:F1} m\nEsc to stop";
    }

    private void EndRound()
    {
        (int units, Quality? level) = _rounds[_round];
        Array.Sort(_frames, 0, _frameCount);
        double average = 1000 * _frameCount / Math.Max(_frameTotal, 0.001), low = _frameCount == 0 ? 0 : 1000 / _frames[(int)(_frameCount * 0.99)];
        double share = 100 * _stepTotal / Math.Max(1, _stepCount) / (1000.0 / Tide.TicksPerSecond);
        string verdict = low >= Goal ? "PASS" : average >= Goal ? "CLOSE" : "FAIL";
        float scale = GetViewport().Scaling3DScale;
        Vector2 drawn = (Vector2)GetWindow().Size * scale;
        _report.AppendLine($"{verdict} · {NameOf(level)} · {units} units · average {average:F0} fps · slowest 1% {low:F0} fps · 3D at {100 * scale:F0}% ({drawn.X:F0} x {drawn.Y:F0}) · " +
            $"{_triangles / Math.Max(1, _looks) / 1e6:F2} million triangles in {_calls / Math.Max(1, _looks):F0} calls · rules use {share:F1}% of their time limit");
        if (_round == 0 && _ticksPerRound == Tide.Cycle)
            _report.AppendLine(_world.Fingerprint() == Expected ? "PASS · same match result as the development computer" : $"FAIL · different match result: {_world.Fingerprint():X16}");
        GD.Print(_report.ToString()); // so far, in case the run is stopped
        // Smooth means: also the slow moments. Ultra is only worth a try when High has frames to spare.
        bool smooth = units == 300 && average >= Goal && low >= 0.7 * Goal;
        if (smooth && (_best == null || level > _best)) { _best = level; _found = true; }
        if (Chooses && smooth && level == Quality.High && average >= 1.4 * Goal) _rounds.Add((300, Quality.Ultra));
        if (_round + 1 == _rounds.Count && !_found && level != Quality.Low) _rounds.Add((300, (level ?? Quality.High) - 1));
        if (_round + 1 < _rounds.Count) { StartRound(); return; }
        _finished = true;
        _report.AppendLine(_found ? $"{(Chooses ? "The game now uses" : "Use")} graphics {NameOf(_best)} on this computer." : $"{(Chooses ? "The game now uses" : "Use")} graphics Low on this computer. Even that is not always smooth.");
        if (Chooses) Video.SetPreset((int)(_best ?? Quality.Low));
        string text = _report.ToString();
        GD.Print(text);
        using (var file = Godot.FileAccess.Open("user://speed-test.txt", Godot.FileAccess.ModeFlags.Write)) file?.StoreString(text);
        DisplayServer.ClipboardSet(text);
        _label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _label.Size = new Vector2(1500, 0);
        _label.Text = text + "\nThe result is copied. Paste it to Claude, then press Esc.";
        if (OS.GetCmdlineUserArgs().Contains("--quit")) GetTree().Quit();
    }
}
