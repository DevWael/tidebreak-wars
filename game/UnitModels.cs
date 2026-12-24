using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws all units in a few calls: one MultiMesh for each kind and level of detail. The unit shader turns turrets,
/// moves barrels and spins fans, and paints the team colour. Units off the screen are left out.
/// </summary>
public partial class UnitModels : Node3D
{
    public static readonly Color[] TeamColour = [new("1c56b4"), new("b02a1a")];
    /// <summary>The team colours as light: for beams and rings, which must also show on dark water.</summary>
    public static readonly Color[] SideLight = [new("2480ff"), new("ff3a1e")];
    public static readonly float[] Height = [3.8f, 3.4f, 10f];
    // The models. A type of unit names its model in the catalogue, and several types may share one.
    public static float HeightOf(Mover mover) => (int)mover < Height.Length ? Height[(int)mover] : 9;
    private static readonly string[] File = ["halberd", "skiff-lancer", "lamplighter"];
    private readonly Dictionary<string, int> _models = File.Select((name, n) => (name, n)).ToDictionary(m => m.name, m => m.n);
    // The joints of the models, in m. A turret turns around its ring; the third part spins around its axle.
    private static readonly Vector3[] Ring = [new(0, 1.7f, -0.3f), Vector3.Zero, new(0, 3.3f, 7)];
    private static readonly Vector3[] Axle = [Vector3.Zero, new(0, 2.1f, -2.4f), new(0, 10.6f, -0.9f)];
    private static readonly Vector3[] Muzzle = [new(0, 0.4f, 6.1f), new(0.9f, 1.5f, 3), new(0.3f, 0.65f, 3.9f)];
    private static readonly float[] Recoil = [0.55f, 0, 0.4f], Long = [10.2f, 7.1f, 25.1f];
    private static readonly float[] Detail = [0.45f, 0.7f, 1, 1.7f]; // the Unit detail setting: pretend a unit is smaller or larger
    private const int Levels = 4;
    // The finer models are used while a unit is longer than this on the screen, in real points of the screen. The
    // coarsest ship and hovercraft are little more than boxes, so they are only for very small ones.
    private static readonly float[][] FinerAbove = [[500, 220, 90], [450, 200, 24], [700, 330, 60]];
    private static readonly float[] CoarseShadow = [260, 40, 60];

    private readonly MultiMesh[] _groups = new MultiMesh[3 * Levels], _shadows = new MultiMesh[6];
    private readonly int[] _next = new int[3 * Levels], _nextShadow = new int[6];
    private readonly float[] _turret = new float[1000], _spin = new float[1000], _shotWay = new float[1000];
    private readonly Transform3D[] _pose = new Transform3D[1000];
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
            paint.SetShaderParameter("kind", kind);
            paint.SetShaderParameter("ring", Ring[kind]);
            paint.SetShaderParameter("axle", Axle[kind]);
            paint.SetShaderParameter("recoil", Recoil[kind]);
            paint.SetShaderParameter("spin_forward", kind == (int)Mover.Hover ? 1f : 0f);
            for (int level = 0; level < Levels; level++) _groups[kind * Levels + level] = Add(meshes[level], paint, capacity, GeometryInstance3D.ShadowCastingSetting.Off);
            for (int far = 0; far < 2; far++) _shadows[kind * 2 + far] = Add(meshes[2 + far], paint, capacity, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly);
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
        _points = camera.GetWindow().Size.Y * camera.GetViewport().Scaling3DScale / (2 * Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2));
        _delta = delta;
        _clock += delta;
    }

    /// <param name="player">Whose paint it wears.</param>
    /// <param name="aim">Direction the turret should point, in the world. Without a target it points ahead.</param>
    /// <param name="speed">0 at rest, 1 at full speed.</param>
    /// <param name="burnt">0 for a healthy unit, 1 for a wreck.</param>
    public void Draw(int unit, UnitType type, int team, int player, Vector3 place, Basis turn, float heading, float? aim, float speed, float burnt)
    {
        int kind = _models[type.Model];
        _pose[unit] = new Transform3D(turn, place);
        float since = (float)(_clock - _fired[unit]);
        if (since < 1) aim = _shotWay[unit]; // stay on the target for a moment, even if it is gone
        float wanted = aim is { } world ? Mathf.Wrap(world - heading, -Mathf.Pi, Mathf.Pi) : 0;
        _turret[unit] = Mathf.RotateToward(_turret[unit], wanted, (aim == null ? 1.2f : 3.5f) * _delta);
        _turret[unit] = Mathf.Wrap(_turret[unit], -Mathf.Pi, Mathf.Pi);
        _spin[unit] = (_spin[unit] + _delta * (type.Mover == Mover.Hover ? 9 + 16 * speed : 1.6f) * (1 - burnt)) % Mathf.Tau;
        foreach (Plane edge in _edges) if (edge.DistanceTo(place) > Long[kind] + 6) return;

        float size = Long[kind] * _points / (place - _eye).Length() * Detail[Video.Get(Setting.UnitDetail)];
        int level = 0;
        while (level < Levels - 1 && size < FinerAbove[kind][level]) level++;
        if (level == 0 && Video.Get(Setting.UnitDetail) < 2) level = 1;
        float kick = since < 0.5f ? Mathf.Sin(Mathf.Pi * Mathf.Pow(since / 0.5f, 0.35f)) : 0;
        var where = new Transform3D(turn, place);
        var pose = new Color(_turret[unit], kick, _spin[unit], burnt);
        Color colour = Paint.Of(team, player);
        Put(_groups[kind * Levels + level], _next[kind * Levels + level]++, where, colour, pose);
        // A coarse shape is enough for a shadow, except that the coarsest ship has no mast and no turret.
        int shade = kind * 2 + (size < CoarseShadow[kind] ? 1 : 0);
        Put(_shadows[shade], _nextShadow[shade]++, where, colour, pose);
    }

    public void End()
    {
        for (int n = 0; n < _groups.Length; n++) _groups[n].VisibleInstanceCount = _next[n];
        for (int n = 0; n < _shadows.Length; n++) _shadows[n].VisibleInstanceCount = _nextShadow[n];
    }

    private static void Put(MultiMesh group, int index, Transform3D where, Color colour, Color pose)
    {
        group.SetInstanceTransform(index, where);
        group.SetInstanceColor(index, colour);
        group.SetInstanceCustomData(index, pose);
    }

    /// <summary>The gun kicks back. Returns the muzzle, where the shot starts.</summary>
    /// <param name="other">Ships and hovercraft have two barrels: this picks the other one.</param>
    public Vector3 Fire(int unit, UnitType type, Vector3 place, float heading, Vector3 target, bool other)
    {
        int kind = _models[type.Model];
        if (_pose[unit].Origin.DistanceTo(place) > 5) _pose[unit] = new Transform3D(new Basis(Vector3.Up, heading), place); // never drawn yet
        Transform3D pose = _pose[unit];
        Vector3 ring = pose * Ring[kind], end = Muzzle[kind];
        if (other) end.X = -end.X;
        _fired[unit] = _clock;
        _shotWay[unit] = Mathf.Atan2(target.X - ring.X, target.Z - ring.Z);
        if (type.Mover == Mover.Hover) return pose * (Ring[kind] + end);
        // A new target can be far to the side. Hurry the turret, so that the shot does not leave past the barrel.
        _turret[unit] = Mathf.RotateToward(_turret[unit], _turret[unit] + Mathf.AngleDifference(_turret[unit], _shotWay[unit] - heading), 0.9f);
        return pose * (Ring[kind] + new Basis(Vector3.Up, _turret[unit]) * end);
    }

    /// <summary>A place on a unit as it was last drawn.</summary>
    public Vector3 PlaceOn(int unit, Vector3 spot) => _pose[unit] * spot;
}
