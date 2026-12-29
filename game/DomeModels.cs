using Godot;

namespace TidebreakWars.Game;

/// <summary>What stands around buildings and units and is no part of them: domes, ice around frozen units, and the cables of harpoons.</summary>
public partial class DomeModels : Node3D
{
    /// <summary>How high a dome is, as a part of how wide it reaches.</summary>
    public const float Flat = 0.62f;
    private readonly MultiMesh _domes, _ice, _cables, _crates;
    private int _nextDome, _nextIce, _nextCable, _nextCrate;
    private readonly float[] _risen = new float[Snapshot.Capacity];
    private readonly double[] _hit = [.. Enumerable.Repeat(-10.0, Snapshot.Capacity)];
    private double _clock;
    private float _delta;

    /// <summary>Whether something hit it in the last seconds.</summary>
    public bool WasHit(int unit, double seconds) => _clock - _hit[unit] < seconds;

    public DomeModels(Landscape land)
    {
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600));
        _domes = Group(Round(), new ShaderMaterial { Shader = GD.Load<Shader>("res://dome.gdshader"), RenderPriority = 2 }, true);
        _ice = Group(Crystals(), new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.86f, 1f, 0.62f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f, Metallic = 0.1f, EmissionEnabled = true, Emission = new Color(0.10f, 0.22f, 0.32f), RenderPriority = 1 }, false);
        _cables = Group(new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 6, Rings = 1 }, new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.10f, 0.11f), Roughness = 0.6f }, false);
        _crates = Group(new BoxMesh { Size = new Vector3(3, 1.9f, 2.2f) }, new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.40f, 0.13f), Roughness = 0.8f, EmissionEnabled = true, Emission = new Color(0.10f, 0.06f, 0.01f) }, false);

        MultiMesh Group(Mesh mesh, Material paint, bool pose)
        {
            var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = pose, Mesh = mesh, InstanceCount = 8 };
            AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = field });
            return group;
        }
    }

    /// <summary>Half a ball, 1 m in each direction.</summary>
    private static ArrayMesh Round()
    {
        const int around = 48, up = 12;
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 At(int n, int h) => new(Mathf.Sin(n * Mathf.Tau / around) * Mathf.Cos(h * Mathf.Pi / 2 / up), Mathf.Sin(h * Mathf.Pi / 2 / up), Mathf.Cos(n * Mathf.Tau / around) * Mathf.Cos(h * Mathf.Pi / 2 / up));
        for (int h = 0; h < up; h++)
            for (int n = 0; n < around; n++)
                foreach (Vector3 point in (Vector3[])[At(n, h), At(n, h + 1), At(n + 1, h + 1), At(n, h), At(n + 1, h + 1), At(n + 1, h)]) { shape.SetNormal(point); shape.AddVertex(point); }
        return shape.Commit();
    }

    /// <summary>Spikes of ice that lean outwards around a unit of 1 m.</summary>
    private static ArrayMesh Crystals()
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        var random = new Random(5);
        for (int n = 0; n < 15; n++)
        {
            float angle = n * 2.4f, far = 0.45f + 0.5f * random.NextSingle(), high = 0.45f + 0.65f * random.NextSingle(), wide = 0.10f + 0.10f * random.NextSingle();
            Vector3 foot = new(Mathf.Sin(angle) * far, -0.1f, Mathf.Cos(angle) * far), tip = foot * new Vector3(1.35f, 0, 1.35f) + Vector3.Up * high;
            for (int side = 0; side < 5; side++)
            {
                Vector3 Around(int s, float size) => new Vector3(Mathf.Sin(s * Mathf.Tau / 5 + n), 0, Mathf.Cos(s * Mathf.Tau / 5 + n)) * wide * size;
                Vector3 waist = foot.Lerp(tip, 0.65f);
                Vector3[] points = [foot + Around(side, 0.8f), waist + Around(side, 1), waist + Around(side + 1, 1), foot + Around(side, 0.8f), waist + Around(side + 1, 1), foot + Around(side + 1, 0.8f), waist + Around(side, 1), tip, waist + Around(side + 1, 1)];
                for (int p = 0; p < points.Length; p += 3)
                {
                    Vector3 normal = (points[p + 2] - points[p]).Cross(points[p + 1] - points[p]).Normalized();
                    for (int k = 0; k < 3; k++) { shape.SetNormal(normal); shape.AddVertex(points[p + k]); }
                }
            }
        }
        return shape.Commit();
    }

    public void Begin(float delta)
    {
        (_delta, _clock) = (delta, _clock + delta);
        (_nextDome, _nextIce, _nextCable, _nextCrate) = (0, 0, 0, 0);
    }

    /// <summary>The skin lights up for a moment.</summary>
    public void Hit(int slot) => _hit[slot] = _clock;

    public void Dome(int slot, Vector3 place, float radius, float store, bool stands, Color colour, float flat = Flat)
    {
        _risen[slot] = stands ? Math.Min(1, _risen[slot] + _delta * 0.9f) : 0;
        if (!stands) return;
        Crowds.Put(_domes, _nextDome++, new Transform3D(Basis.FromScale(new Vector3(radius, radius * flat, radius)), place), colour, new Color(store, (float)Math.Max(0, 1 - (_clock - _hit[slot]) * 2.5), _risen[slot], 0));
    }

    public void Ice(Vector3 place, float heading, float size)
    {
        Crowds.MakeRoom(_ice, _nextIce);
        _ice.SetInstanceTransform(_nextIce, new Transform3D(new Basis(Vector3.Up, heading) * Basis.FromScale(new Vector3(size, size, size)), place));
        _ice.SetInstanceColor(_nextIce++, Colors.White);
    }

    /// <summary>A tight steel rope.</summary>
    public void Cable(Vector3 from, Vector3 to, float wide = 0.11f)
    {
        Vector3 way = to - from;
        float length = way.Length();
        if (length < 0.5f) return;
        Vector3 up = way / length, side = up.Cross(Math.Abs(up.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        Crowds.MakeRoom(_cables, _nextCable);
        _cables.SetInstanceTransform(_nextCable, new Transform3D(new Basis(side * wide, way, side.Cross(up) * wide), (from + to) / 2));
        _cables.SetInstanceColor(_nextCable++, Colors.White);
    }

    /// <summary>A crate of ammunition.</summary>
    public void Crate(Vector3 place, float turn)
    {
        Crowds.MakeRoom(_crates, _nextCrate);
        _crates.SetInstanceTransform(_nextCrate, new Transform3D(new Basis(Vector3.Up, turn), place + Vector3.Up));
        _crates.SetInstanceColor(_nextCrate++, Colors.White);
    }

    public void End()
    {
        // Always one of each, or the first would hold up a frame. With nothing to show it is too small to see.
        var nothing = new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Down * 50);
        if (_nextDome == 0) Crowds.Put(_domes, _nextDome++, nothing, Colors.Black, default);
        if (_nextIce == 0) _ice.SetInstanceTransform(_nextIce++, nothing);
        if (_nextCable == 0) _cables.SetInstanceTransform(_nextCable++, nothing);
        if (_nextCrate == 0) _crates.SetInstanceTransform(_nextCrate++, nothing);
        _crates.VisibleInstanceCount = _nextCrate;
        (_domes.VisibleInstanceCount, _ice.VisibleInstanceCount, _cables.VisibleInstanceCount) = (_nextDome, _nextIce, _nextCable);
    }
}
