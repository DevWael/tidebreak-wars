using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws all units in a few calls: one MultiMesh for each kind and level of detail. The unit shader turns turrets,
/// moves barrels and spins fans, and paints the team colour. Units off the screen are left out.
/// </summary>
public partial class UnitModels : Node3D
{
    public static readonly Color[] TeamColour = [new("1f74e0"), new("d8321f")];
    public static readonly float[] Height = [3.8f, 3.4f, 10f];
    private static readonly string[] File = ["halberd", "skiff-lancer", "lamplighter"];
    // The joints of the models, in m. A turret turns around its ring; the third part spins around its axle.
    private static readonly Vector3[] Ring = [new(0, 1.7f, -0.3f), Vector3.Zero, new(0, 3.3f, 7)];
    private static readonly Vector3[] Axle = [Vector3.Zero, new(0, 2.1f, -2.4f), new(0, 10.6f, -0.9f)];
    private static readonly Vector3[] Muzzle = [new(0, 0.4f, 6.1f), new(0.9f, 1.5f, 3), new(0.3f, 0.65f, 3.9f)];
    private static readonly float[] Recoil = [0.55f, 0, 0.4f], Long = [10.2f, 7.1f, 25.1f];
    /// <summary>A finer model is used while a unit is longer than this on the screen, in points.</summary>
    private static readonly float[] FinerAbove = [420, 190, 60];
    private static readonly float[] Detail = [0.45f, 0.7f, 1, 1.7f]; // the Unit detail setting: pretend a unit is smaller or larger
    private const int Levels = 4;

    private readonly MultiMesh[] _groups = new MultiMesh[3 * Levels], _shadows = new MultiMesh[3];
    private readonly int[] _next = new int[3 * Levels], _nextShadow = new int[3];
    private readonly float[] _turret = new float[1000], _spin = new float[1000];
    private readonly double[] _fired = [.. Enumerable.Repeat(-10.0, 1000)];
    private readonly Godot.Collections.Array<Plane> _noPlanes = [];
    private Godot.Collections.Array<Plane> _edges = [];
    private Vector3 _eye;
    private float _points, _delta;
    private double _clock;

    public UnitModels(int capacity)
    {
        for (int kind = 0; kind < 3; kind++)
        {
            Mesh[] meshes = LoadLevels($"res://assets/units/{File[kind]}.glb");
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://unit.gdshader") };
            paint.SetShaderParameter("colour_map", GD.Load<Texture2D>($"res://assets/units/{File[kind]}_colour.webp"));
            paint.SetShaderParameter("detail_map", GD.Load<Texture2D>($"res://assets/units/{File[kind]}_detail.webp"));
            paint.SetShaderParameter("ring", Ring[kind]);
            paint.SetShaderParameter("axle", Axle[kind]);
            paint.SetShaderParameter("recoil", Recoil[kind]);
            paint.SetShaderParameter("spin_forward", kind == (int)Mover.Hover ? 1f : 0f);
            for (int level = 0; level < Levels; level++) _groups[kind * Levels + level] = Add(meshes[level], paint, capacity, GeometryInstance3D.ShadowCastingSetting.Off);
            _shadows[kind] = Add(meshes[2], paint, capacity, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
        }
    }

    /// <summary>The levels of detail in a model file, finest first. A missing fine level is filled with the next one.</summary>
    public static Mesh[] LoadLevels(string file)
    {
        var levels = new Mesh?[5];
        Node scene = GD.Load<PackedScene>(file).Instantiate();
        foreach (Node part in scene.GetChildren())
            if (part is MeshInstance3D shape) levels[part.Name.ToString()[^1] - '0'] = shape.Mesh;
        scene.Free();
        levels[4] ??= levels[3]; // only plants have a fifth level
        for (int level = 3; level >= 0; level--) levels[level] ??= levels[level + 1];
        return levels!;
    }

    private MultiMesh Add(Mesh mesh, Material paint, int capacity, GeometryInstance3D.ShadowCastingSetting shadow)
    {
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh, InstanceCount = capacity, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CastShadow = shadow, CustomAabb = new Aabb(new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
        return group;
    }

    /// <summary>Starts a new picture.</summary>
    public void Begin(Camera3D camera, float delta)
    {
        Array.Clear(_next);
        Array.Clear(_nextShadow);
        _edges = camera.IsInsideTree() ? camera.GetFrustum() : _noPlanes;
        _eye = camera.GlobalPosition;
        _points = camera.GetViewport().GetVisibleRect().Size.Y / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2));
        _delta = delta;
        _clock += delta;
    }

    /// <param name="aim">Direction the turret should point, in the world. Without a target it points ahead.</param>
    /// <param name="speed">0 at rest, 1 at full speed.</param>
    /// <param name="burnt">0 for a healthy unit, 1 for a wreck.</param>
    public void Draw(int unit, Mover mover, int team, Vector3 place, Basis turn, float heading, float? aim, float speed, float burnt)
    {
        int kind = (int)mover;
        float wanted = aim is { } world ? Mathf.Wrap(world - heading, -Mathf.Pi, Mathf.Pi) : 0;
        _turret[unit] = Mathf.RotateToward(_turret[unit], wanted, (aim == null ? 1.2f : 3.5f) * _delta);
        _turret[unit] = Mathf.Wrap(_turret[unit], -Mathf.Pi, Mathf.Pi);
        _spin[unit] = (_spin[unit] + _delta * (mover == Mover.Hover ? 9 + 16 * speed : 1.6f) * (1 - burnt)) % Mathf.Tau;
        foreach (Plane edge in _edges) if (edge.DistanceTo(place) > Long[kind] + 6) return;

        float size = Long[kind] * _points / (place - _eye).Length() * Detail[Video.Get(Setting.UnitDetail)];
        int level = 0;
        while (level < Levels - 1 && size < FinerAbove[level]) level++;
        if (level == 0 && Video.Get(Setting.UnitDetail) < 2) level = 1;
        float since = (float)(_clock - _fired[unit]), kick = since < 0.5f ? Mathf.Sin(Mathf.Pi * Mathf.Pow(since / 0.5f, 0.35f)) : 0;
        var where = new Transform3D(turn, place);
        var pose = new Color(_turret[unit], kick, _spin[unit], burnt);
        Color colour = TeamColour[team] with { A = team };
        Put(_groups[kind * Levels + level], _next[kind * Levels + level]++, where, colour, pose);
        Put(_shadows[kind], _nextShadow[kind]++, where, colour, pose);
    }

    public void End()
    {
        for (int n = 0; n < _groups.Length; n++) _groups[n].VisibleInstanceCount = _next[n];
        for (int kind = 0; kind < 3; kind++) _shadows[kind].VisibleInstanceCount = _nextShadow[kind];
    }

    private static void Put(MultiMesh group, int index, Transform3D where, Color colour, Color pose)
    {
        group.SetInstanceTransform(index, where);
        group.SetInstanceColor(index, colour);
        group.SetInstanceCustomData(index, pose);
    }

    /// <summary>The gun kicks back.</summary>
    public void Fire(int unit) => _fired[unit] = _clock;

    /// <summary>Where a shot leaves the gun when the turret points at the target.</summary>
    public static Vector3 MuzzleOf(Mover mover, Vector3 place, float heading, Vector3 target, bool other)
    {
        int kind = (int)mover;
        Vector3 end = Muzzle[kind];
        if (other) end.X = -end.X;
        var hull = new Basis(Vector3.Up, heading);
        Vector3 ring = place + hull * Ring[kind];
        if (mover == Mover.Hover) return ring + hull * end;
        return ring + new Basis(Vector3.Up, Mathf.Atan2(target.X - ring.X, target.Z - ring.Z)) * end;
    }
}
