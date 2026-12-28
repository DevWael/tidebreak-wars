using System.Diagnostics;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the small models of life in the world on plain sand. --lifegallery=FOLDER saves a sheet of each group from
/// near and one as from the game's camera, and one with poses. --kinds=Man,Woman takes only these, --far their far models, --night at night.
/// </summary>
public partial class LifeGallery(string folder) : Node3D
{
    private readonly record struct Pose(LifeKind Kind, float Phase = 0, float Stride = 0, float Lift = 0, float Work = 0, float Bend = 0, float Turn = 0.62f);

    // Calm colours, as they are worn.
    private static readonly Color[] Dyes = [new("a9825c"), new("8a9273"), new("c2a878"), new("8d8577"), new("a8765e"), new("7f8d8c"), new("d2c19c"), new("6f7a5c")];

    private readonly List<Node3D> _shown = [];
    private Camera3D _camera = null!;

    public override async void _Ready()
    {
        string[] arguments = OS.GetCmdlineUserArgs();
        string? Option(string name) => arguments.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        bool night = arguments.Contains("--night"), far = arguments.Contains("--far");
        LifeKind[]? wanted = Option("--kinds")?.Split(',').Select(Enum.Parse<LifeKind>).ToArray();
        var clock = Stopwatch.StartNew();
        LifeKind[] all = Enum.GetValues<LifeKind>();
        foreach (LifeKind kind in all) LifeModels.Prepare(kind);
        double worked = clock.Elapsed.TotalMilliseconds;
        foreach (LifeKind kind in all) { LifeModels.Near(kind); LifeModels.Far(kind); }
        GD.Print($"LIFE {all.Length} kinds: {worked:0} ms worked out, {clock.Elapsed.TotalMilliseconds - worked:0} ms made into meshes");
        GD.Print($"LIFE again: {LifeModels.Measure():0} ms");
        foreach (LifeKind kind in all) GD.Print($"LIFE {kind} {LifeModels.TrianglesOf(kind, true)} {LifeModels.TrianglesOf(kind, false)} {LifeModels.SizeOf(kind):0.00} m");

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-46, -38, 0), LightColor = new Color(night ? "8fa6c8" : "fff0d8"), LightEnergy = night ? 0.25f : 1.5f, ShadowEnabled = true, DirectionalShadowMaxDistance = 160 });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("9db7c4"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("b8d0de"), AmbientLightEnergy = night ? 0.12f : 0.7f, TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapWhite = 6 } });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(900, 900), Material = new StandardMaterial3D { AlbedoColor = new Color("8f8a63"), Roughness = 0.95f } } });
        if (night) RenderingServer.GlobalShaderParameterSet("night", new Vector4(1, 0, 0, 1));
        AddChild(_camera = new Camera3D { Current = true });
        GetViewport().Msaa3D = Viewport.Msaa.Msaa4X;

        float lamp = night ? 1 : 0;
        if (wanted != null) await Both("some", [.. wanted.Select(k => Standing(k, lamp))], far);
        else
        {
            (string Name, LifeKind First, LifeKind Last)[] groups = [("people", LifeKind.Man, LifeKind.Pilot), ("animals", LifeKind.Sheep, LifeKind.WaderFlying), ("vehicles", LifeKind.Car, LifeKind.FuelCart), ("boats", LifeKind.Dinghy, LifeKind.SmackEmpty), ("rails", LifeKind.Engine, LifeKind.Halt), ("things", LifeKind.Washing, LifeKind.Kite)];
            string? only = Option("--group");
            foreach ((string name, LifeKind first, LifeKind last) in groups) if (only == null || only == name) await Both(name, [.. all.Where(k => k >= first && k <= last).Select(k => Standing(k, lamp))], far);
            if (only is null or "poses")
            {
                const float quarter = Mathf.Pi / 2;
                await Sheet("poses-people", [.. Enumerable.Range(0, 4).Select(n => new Pose(LifeKind.Man, n * quarter, 0.55f, Turn: 1.2f)), new(LifeKind.Woman, quarter, 0.55f, Turn: 1.2f), new(LifeKind.Child, quarter, 0.9f, Turn: 1.2f), new(LifeKind.Man, quarter, 0.9f, Bend: 0.15f, Turn: 1.2f),
                    new(LifeKind.Farmer, -quarter, 0, 0.9f, 0.9f, 0.35f, 1.2f), new(LifeKind.Farmer, quarter, 0, 0.9f, 0.9f, 0.35f, 1.2f), new(LifeKind.Worker, -quarter, 0, 0.9f, 0.7f, 0.1f, 1.2f), new(LifeKind.Cook, -quarter, 0, 0.9f, 0.15f, 0, 1.2f), new(LifeKind.Man, -quarter, 0, 0.7f, 0.3f, 0, 1.2f), new(LifeKind.Winter, -quarter, 0, 0.7f, 0.3f, 0, 1.2f),
                    .. new[] { LifeKind.Worker, LifeKind.Fisher, LifeKind.Farmer, LifeKind.Woman, LifeKind.Winter, LifeKind.Man, LifeKind.Cook }.Select(k => new Pose(k, quarter, 0.45f, 1.2f, Turn: 0.8f))], false, far);
                LifeKind[] beasts = [LifeKind.Sheep, LifeKind.Lamb, LifeKind.Goat, LifeKind.Cow, LifeKind.Buffalo, LifeKind.Donkey, LifeKind.Dog, LifeKind.Hen, LifeKind.Goose, LifeKind.Heron, LifeKind.Wader];
                await Sheet("poses-animals", [.. beasts.Select(k => new Pose(k, quarter, 0.4f, LifeModels.GrazeOf(k), Turn: 1.3f)), .. beasts.Select(k => new Pose(k, quarter, 0.5f, Turn: 1.3f)), new(LifeKind.Gull, quarter, 0, 0.1f, 0.5f), new(LifeKind.Gull, -quarter, 0, 0.1f, 0.5f), new(LifeKind.HeronFlying, quarter, 0, 0.1f, 0.5f), new(LifeKind.WaderFlying, -quarter, 0, 0.1f, 0.5f)], false, far);
            }
        }
        GetTree().Quit();
    }

    /// <summary>One as it stands there: birds in the air spread their wings.</summary>
    private static Pose Standing(LifeKind kind, float lamp) => new(kind, 0.4f, kind > LifeKind.WaderFlying ? lamp : 0, Turn: kind == LifeKind.Halt ? -0.6f : 0.62f);

    private async Task Both(string name, Pose[] poses, bool far)
    {
        await Sheet(name, poses, false, far);
        await Sheet(name + "-game", poses, true, far);
    }

    private static float RoomOf(Pose pose) => LifeModels.SizeOf(pose.Kind) * (pose.Kind <= LifeKind.WaderFlying ? pose.Kind <= LifeKind.Pilot ? 0.75f : 1.15f : pose.Kind is LifeKind.Pylon ? 0.45f : 0.95f) + (pose.Kind == LifeKind.Cart ? 1.6f : 0.35f);

    /// <summary>Stands them in rows and takes the picture.</summary>
    /// <param name="game">As from the game's camera at its nearest: 70 m away and 54 degrees down, a part of a picture of 1080 lines, three times larger.</param>
    private async Task Sheet(string name, Pose[] poses, bool game, bool far)
    {
        foreach (Node3D old in _shown) old.QueueFree();
        _shown.Clear();
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://life.gdshader") };
        material.SetShaderParameter("stays", 0f);
        // Rows of about the same width.
        float most = poses.Max(RoomOf), width = Math.Max(most, MathF.Sqrt(poses.Sum(p => RoomOf(p) * RoomOf(p)) * (game ? 1.7f : 0.95f))), x = 0, z = 0, deep = 0, widest = 0;
        var places = new List<Vector3>();
        foreach (Pose pose in poses)
        {
            float room = RoomOf(pose);
            if (x > 0 && x + room > width * 1.02f) { z += deep; x = 0; deep = 0; }
            places.Add(new Vector3(x + room / 2, 0, z + room / 2));
            x += room;
            deep = Math.Max(deep, room * 0.92f + 0.3f);
            widest = Math.Max(widest, x);
        }
        Vector3 middle = new(widest / 2, 0, (z + deep) / 2);
        for (int n = 0; n < poses.Length; n++)
        {
            Pose pose = poses[n];
            var crowd = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = far ? LifeModels.Far(pose.Kind) : LifeModels.Near(pose.Kind), InstanceCount = 1 };
            float up = pose.Kind switch { LifeKind.Gull or LifeKind.HeronFlying or LifeKind.WaderFlying => 0.8f, LifeKind.Kite => 2.2f, LifeKind.CableCar => 4.2f, _ => LifeModels.KeelOf(pose.Kind) };
            crowd.SetInstanceTransform(0, new Transform3D(new Basis(Vector3.Up, pose.Turn), places[n] - middle + Vector3.Up * up));
            bool plain = pose.Kind is >= LifeKind.Sheep and <= LifeKind.WaderFlying or LifeKind.Hay;
            Color dye = plain ? Colors.White : pose.Kind is LifeKind.Trailer or LifeKind.Cart ? new Color("d0b06c") : pose.Kind == LifeKind.Sailboat ? new Color("a5633f") : pose.Kind == LifeKind.Fisher ? new Color("c9ac5a") : Dyes[n % Dyes.Length];
            crowd.SetInstanceColor(0, dye with { A = pose.Bend });
            crowd.SetInstanceCustomData(0, new Color(pose.Phase, pose.Stride, pose.Lift, pose.Work));
            var shown = new MultiMeshInstance3D { Multimesh = crowd, MaterialOverride = material };
            AddChild(shown);
            _shown.Add(shown);
            if (pose.Kind != LifeKind.Cart) continue;
            // The donkey between its shafts.
            var puller = new MultiMeshInstance3D { Multimesh = (MultiMesh)crowd.Duplicate(), MaterialOverride = material };
            puller.Multimesh.Mesh = far ? LifeModels.Far(LifeKind.Donkey) : LifeModels.Near(LifeKind.Donkey);
            puller.Multimesh.SetInstanceTransform(0, crowd.GetInstanceTransform(0).TranslatedLocal(Vector3.Back * LifeModels.PullOf(LifeKind.Cart)));
            puller.Multimesh.SetInstanceColor(0, new Color(1, 1, 1, 0));
            AddChild(puller);
            _shown.Add(puller);
        }
        Vector2 window = GetViewport().GetVisibleRect().Size;
        float steep = Mathf.DegToRad(game ? 54 : 30), tall = game ? 0 : poses.Max(p => p.Kind == LifeKind.Pylon ? 6 : p.Kind is LifeKind.Sailboat or LifeKind.Smack ? 2.6f : 0.7f);
        float away = 70;
        if (game) _camera.Fov = Mathf.RadToDeg(2 * MathF.Atan(MathF.Tan(Mathf.DegToRad(20)) * window.Y / 1080 / 3));
        else
        {
            _camera.Fov = 24;
            float half = MathF.Tan(Mathf.DegToRad(12));
            away = Math.Max((widest / 2 + 0.3f) / (half * window.X / window.Y), ((z + deep) / 2 * MathF.Sin(steep) + tall) / half) + (z + deep) * 0.30f;
        }
        Vector3 aim = Vector3.Up * tall * 0.8f;
        _camera.LookAtFromPosition(aim + new Vector3(0, MathF.Sin(steep), MathF.Cos(steep)) * away, aim);
        for (int frame = 0; frame < 4; frame++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        GD.Print($"LIFE saved {name}");
    }
}
