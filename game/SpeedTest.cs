using System.Diagnostics;
using System.Text;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws a match of grey-box units and measures the frame rate: one minute with 300 units, then one with 600.
/// The match runs five times faster than normal, so each minute shows a whole tide cycle.
/// </summary>
public partial class SpeedTest : Node3D
{
    private const int SpeedUp = 5;
    private const double TickLength = 1.0 / (Tide.TicksPerSecond * SpeedUp);
    // The match state after one tide cycle with 300 units. Every computer must reach exactly this.
    private const ulong Expected = 0xB6496FE57536C458UL;

    private static readonly Vector3[] Size = [new(5.4f, 3.2f, 10.2f), new(3.9f, 2.6f, 7.1f), new(7.1f, 6f, 25f)];
    private static readonly Color[] TeamColour = [new("2468a8"), new("a83226")];

    private readonly int[] _sizes = [300, 600];
    private readonly StringBuilder _report = new();
    private readonly List<double> _frames = [];
    private readonly MultiMeshInstance3D[] _groups = new MultiMeshInstance3D[6];
    private Crowd _crowd = null!;
    private World _world = null!;
    private Task _step = Task.CompletedTask;
    private double _stepTime, _stepTotal, _sinceTick;
    private Vector3[] _from = [], _to = [];
    private float[] _heading = [];
    private int _round = -1, _stepCount, _ticksPerRound = Tide.Cycle;
    private double _roundTime;
    private bool _finished;
    private Camera3D _camera = null!;
    private Label _label = null!;
    private Terrain _terrain = null!;
    private ulong _lastFrame;
    private string? _pictures; // folder for development screenshots, one for each phase
    private TidePhase? _pictured;

    public override void _Ready()
    {
        foreach (string argument in OS.GetCmdlineUserArgs())
            if (argument.StartsWith("--ticks=")) _ticksPerRound = int.Parse(argument[8..]);
            else if (argument.StartsWith("--pictures=")) _pictures = argument[11..];
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        AddChild(_terrain = new Terrain(new Map()));
        AddChild(_camera = new Camera3D { Fov = 42, Far = 1500 });
        var layer = new CanvasLayer();
        AddChild(layer);
        layer.AddChild(_label = new Label { Position = new Vector2(28, 22) });
        _label.AddThemeFontSizeOverride("font_size", 26);
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeConstantOverride("outline_size", 8);
        _report.AppendLine($"Tidebreak Wars speed test · {RenderingServer.GetVideoAdapterName()} · {OS.GetProcessorName()} · {OS.GetName()} · {GetWindow().Size.X}x{GetWindow().Size.Y}");
        StartRound();
    }

    public override void _Process(double delta)
    {
        if (Input.IsKeyPressed(Key.Escape)) { GetTree().Quit(); return; }
        ulong now = Time.GetTicksUsec();
        double frame = (now - _lastFrame) / 1000.0;
        _lastFrame = now;
        if (_finished) return;
        _roundTime += delta;
        if (_roundTime > 2) _frames.Add(frame); // the first two seconds are loading, not playing
        AdvanceMatch(delta);
        Draw();
        float angle = (float)_roundTime * 0.05f + 0.6f;
        _camera.Position = new Vector3(224 + Mathf.Sin(angle) * 250, 190, 200 + Mathf.Cos(angle) * 250);
        _camera.LookAt(new Vector3(224, 0, 200));
        if (Engine.GetProcessFrames() % 15 == 0) ShowStatus();
        if (_pictures != null && Tide.Phase(_world.Tick) != _pictured && _world.Tick % Tide.Cycle % 1200 > 500)
        {
            _pictured = Tide.Phase(_world.Tick);
            GetViewport().GetTexture().GetImage().SavePng($"{_pictures}/{_world.Count}-{_pictured}.png");
        }
        if (_world.Tick >= _ticksPerRound && _step.IsCompleted) EndRound();
    }

    private void StartRound()
    {
        _round++;
        _crowd = new Crowd(_sizes[_round], 1961);
        _world = _crowd.World;
        _from = new Vector3[_world.Count];
        _to = new Vector3[_world.Count];
        _heading = new float[_world.Count];
        ReadPositions();
        _to.CopyTo(_from, 0);
        for (int g = 0; g < 6; g++)
        {
            _groups[g]?.QueueFree();
            int kind = g / 2, team = g % 2;
            int count = Enumerable.Range(0, _world.Count).Count(i => (int)_world.Kind[i] == kind && _world.Team[i] == team);
            var box = new BoxMesh { Size = Size[kind], Material = new StandardMaterial3D { AlbedoColor = TeamColour[team], Roughness = 0.7f } };
            _groups[g] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = box, InstanceCount = count } };
            AddChild(_groups[g]);
        }
        _frames.Clear();
        _roundTime = _sinceTick = _stepTotal = 0;
        _stepCount = 0;
        _lastFrame = Time.GetTicksUsec();
    }

    // The rules run beside the drawing, so a slow tick never holds up a frame.
    private void AdvanceMatch(double delta)
    {
        _sinceTick += delta;
        if (_sinceTick < TickLength || !_step.IsCompleted) return;
        if (_step.IsFaulted) throw _step.Exception!;
        _to.CopyTo(_from, 0);
        ReadPositions();
        _stepTotal += _stepTime;
        if (_world.Tick >= _ticksPerRound) return;
        int ticks = Math.Clamp((int)(_sinceTick / TickLength), 1, 10);
        ticks = Math.Min(ticks, _ticksPerRound - _world.Tick);
        _sinceTick = Math.Min(_sinceTick - ticks * TickLength, TickLength);
        _stepCount += ticks;
        Crowd crowd = _crowd;
        _step = Task.Run(() =>
        {
            long start = Stopwatch.GetTimestamp();
            for (int t = 0; t < ticks; t++) crowd.Step();
            _stepTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        });
    }

    private void ReadPositions()
    {
        for (int i = 0; i < _world.Count; i++)
        {
            float ground = _world.Map.Ground[Map.CellAt(_world.X[i], _world.Y[i])] / 1000f, water = Tide.Level(_world.Tick) / 1000f;
            Mover kind = _world.Kind[i];
            float height = kind == Mover.Tank ? ground : Math.Max(ground, water - (kind == Mover.Ship ? 1.1f : 0f));
            _to[i] = new Vector3(_world.X[i] / 1000f, height + Size[(int)kind].Y / 2, _world.Y[i] / 1000f);
        }
    }

    private void Draw()
    {
        float blend = (float)Math.Clamp(_sinceTick / TickLength, 0, 1);
        Span<int> next = stackalloc int[6];
        for (int i = 0; i < _world.Count; i++)
        {
            Vector3 way = _to[i] - _from[i];
            if (way.X * way.X + way.Z * way.Z > 0.01f) _heading[i] = Mathf.LerpAngle(_heading[i], Mathf.Atan2(way.X, way.Z), 0.12f);
            int group = (int)_world.Kind[i] * 2 + _world.Team[i];
            _groups[group].Multimesh.SetInstanceTransform(next[group]++, new Transform3D(new Basis(Vector3.Up, _heading[i]), _from[i].Lerp(_to[i], blend)));
        }
        _terrain.Show(Tide.Level(_world.Tick) / 1000f, _world.Tick, 0, 0, 200);
    }

    private void ShowStatus()
    {
        if (_frames.Count < 10) return;
        double average = 1000 / _frames.Average();
        _label.Text = $"{_world.Count} units · round {_round + 1} of {_sizes.Length}\n{average:F0} frames a second\n{Tide.Phase(_world.Tick)} · water {Tide.Level(_world.Tick) / 1000f:F1} m\nEsc to quit";
    }

    private void EndRound()
    {
        double[] sorted = [.. _frames.Order()];
        double average = 1000 / sorted.Average(), low = 1000 / sorted[(int)(sorted.Length * 0.99)];
        double share = 100 * _stepTotal / Math.Max(1, _stepCount) / (1000.0 / Tide.TicksPerSecond);
        string verdict = low >= 60 ? "PASS" : average >= 60 ? "CLOSE" : "FAIL";
        _report.AppendLine($"{verdict} · {_world.Count} units · average {average:F0} fps · slowest 1% {low:F0} fps · rules use {share:F1}% of their time limit");
        if (_round == 0 && _ticksPerRound == Tide.Cycle)
            _report.AppendLine(_world.Fingerprint() == Expected ? "PASS · same match result as the development computer" : $"FAIL · different match result: {_world.Fingerprint():X16}");
        if (_round + 1 < _sizes.Length) { StartRound(); return; }
        _finished = true;
        string text = _report.ToString();
        GD.Print(text);
        using (var file = Godot.FileAccess.Open("user://speed-test.txt", Godot.FileAccess.ModeFlags.Write)) file?.StoreString(text);
        DisplayServer.ClipboardSet(text);
        _label.Text = text + "\nThe result is copied. Paste it to Claude, then press Esc to quit.";
        if (OS.GetCmdlineUserArgs().Contains("--quit")) GetTree().Quit();
    }
}
