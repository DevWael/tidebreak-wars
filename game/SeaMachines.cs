using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What of the ships one only sees from below: screws with their rudders, and torpedoes in full size. Two calls, and none while no camera is in the water.
/// The shapes are made here. See docs/under-sea.md.
/// </summary>
public sealed partial class SeaMachines : Node3D
{
    private readonly MultiMesh _screws, _torpedoes, _rudders;
    private int _screw, _torpedo, _rudder;

    public SeaMachines()
    {
        _screws = Many(Screw(), 80, 0.35f, 0.7f);
        _rudders = Many(Rudder(), 60, 0.8f, 0.1f);
        _torpedoes = Many(Torpedo(), 48, 0.45f, 0.35f);
    }

    private MultiMesh Many(Mesh shape, int most, float rough, float metal)
    {
        var all = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = shape, InstanceCount = most, VisibleInstanceCount = 0 };
        var paint = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = rough, Metallic = metal, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        AddChild(new MultiMeshInstance3D { Multimesh = all, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16384 });
        return all;
    }

    private static readonly Color Bronze = new Color("b0843c").SrgbToLinear(), Steel = new Color("49565c").SrgbToLinear(), Keel = new Color("5e2a22").SrgbToLinear();

    public void Begin() => (_screw, _torpedo, _rudder) = (0, 0, 0);
    public void End() => (_screws.VisibleInstanceCount, _torpedoes.VisibleInstanceCount, _rudders.VisibleInstanceCount) = (_screw, _torpedo, _rudder);

    /// <param name="ahead">Where the ship sails.</param>
    /// <param name="wide">From the axis to the end of a blade, in m.</param>
    /// <param name="turned">How far it has turned.</param>
    public void Turn(Vector3 place, Vector3 ahead, float wide, float turned, bool rudder)
    {
        if (_screw >= _screws.InstanceCount) return;
        Basis look = Basis.LookingAt(ahead, Vector3.Up, true);
        _screws.SetInstanceTransform(_screw, new Transform3D(look * new Basis(Vector3.Back, turned) * Basis.FromScale(Vector3.One * wide), place));
        _screws.SetInstanceColor(_screw++, Bronze);
        if (!rudder || _rudder >= _rudders.InstanceCount) return;
        _rudders.SetInstanceTransform(_rudder, new Transform3D(look * Basis.FromScale(Vector3.One * wide), place - ahead * wide * 0.75f));
        _rudders.SetInstanceColor(_rudder++, Keel);
    }

    public void Run(Vector3 place, Vector3 way, float turned, bool own)
    {
        if (_torpedo >= _torpedoes.InstanceCount || way.LengthSquared() < 0.0001f) return;
        way = way.Normalized();
        _torpedoes.SetInstanceTransform(_torpedo, new Transform3D(Basis.LookingAt(way, Math.Abs(way.Y) > 0.98f ? Vector3.Back : Vector3.Up, true), place));
        _torpedoes.SetInstanceColor(_torpedo++, own ? Colors.White : new Color(1.15f, 0.72f, 0.62f));
        Turn(place - way * 2.62f, way, 0.30f, turned, false);
    }

    // ---- Shapes: ahead is +Z ----

    private static void Body(SurfaceTool shape, int sides, params (float Z, float Wide, Color Paint)[] rings)
    {
        for (int r = 0; r < rings.Length - 1; r++)
            for (int n = 0; n < sides; n++)
            {
                (Vector3, Vector3, Color) At(int ring, int side)
                {
                    float angle = side * Mathf.Tau / sides, slant = (rings[r].Wide - rings[r + 1].Wide) / Math.Max(0.01f, Math.Abs(rings[r + 1].Z - rings[r].Z));
                    var out_ = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                    return (out_ * rings[ring].Wide + Vector3.Back * rings[ring].Z, (out_ + Vector3.Back * slant).Normalized(), rings[r].Paint);
                }
                foreach ((Vector3 at, Vector3 lean, Color paint) in (ReadOnlySpan<(Vector3, Vector3, Color)>)[At(r, n), At(r + 1, n), At(r + 1, n + 1), At(r, n), At(r + 1, n + 1), At(r, n + 1)]) { shape.SetNormal(lean); shape.SetColor(paint); shape.AddVertex(at); }
            }
    }

    private static void Flat(SurfaceTool shape, Color paint, params Vector3[] points)
    {
        Vector3 lean = (points[1] - points[0]).Cross(points[2] - points[0]).Normalized();
        for (int n = 1; n < points.Length - 1; n++) foreach (Vector3 at in (ReadOnlySpan<Vector3>)[points[0], points[n], points[n + 1]]) { shape.SetNormal(lean); shape.SetColor(paint); shape.AddVertex(at); }
    }

    /// <summary>Five bent blades about a hub, 1 m from the axis to the end.</summary>
    private static Mesh Screw()
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        Body(shape, 18, (-0.42f, 0.02f, Colors.White), (-0.22f, 0.17f, Colors.White), (0.16f, 0.21f, Colors.White), (0.30f, 0.12f, Colors.White), (1.5f, 0.10f, new Color(0.5f, 0.55f, 0.65f)));
        const int blades = 5, steps = 10, wide_ = 4;
        for (int b = 0; b < blades; b++)
        {
            Vector3 At(int step, float side)
            {
                float out_ = Mathf.Lerp(0.16f, 1, step / (float)steps), wide = 0.62f * Mathf.Sin(Mathf.Pi * (0.16f + 0.80f * step / steps)) * (side - 0.5f), angle = b * Mathf.Tau / blades + 0.55f * out_ * out_ + wide / Math.Max(out_, 0.35f) * 0.72f;
                return new Vector3(Mathf.Cos(angle) * out_, Mathf.Sin(angle) * out_, wide * (0.95f - 0.45f * out_));
            }
            for (int s = 0; s < steps; s++) for (int w = 0; w < wide_; w++) { float a = w / (float)wide_, z = (w + 1f) / wide_; Flat(shape, Colors.White * (0.8f + 0.025f * s), At(s, a), At(s, z), At(s + 1, z), At(s + 1, a)); }
        }
        shape.GenerateNormals(); // round, and not in flat pieces
        return shape.Commit();
    }

    private static Mesh Rudder()
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        foreach (float side in (ReadOnlySpan<float>)[-1, 1])
        {
            Vector3 P(float y, float z, float x) => new(x * side, y, z);
            Flat(shape, Colors.White, P(1.5f, 0, 0), P(1.5f, -0.3f, 0.09f), P(-0.95f, -0.3f, 0.07f), P(-0.95f, -0.05f, 0));
            Flat(shape, Colors.White * 0.9f, P(1.5f, -0.3f, 0.09f), P(1.5f, -1.15f, 0), P(-0.8f, -0.95f, 0), P(-0.95f, -0.3f, 0.07f));
        }
        return shape.Commit();
    }

    /// <summary>5.4 m long, with a copper head, a painted band and four fins.</summary>
    private static Mesh Torpedo()
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        Color body = new Color("5a666b").SrgbToLinear(), head = new Color("b3472c").SrgbToLinear(), band = new Color("e6c23c").SrgbToLinear(), tail = new Color("2c3438").SrgbToLinear();
        Body(shape, 28, (-2.55f, 0.08f, tail), (-1.75f, 0.25f, tail), (-1.5f, 0.27f, body), (1.1f, 0.27f, band), (1.3f, 0.27f, head), (2.25f, 0.25f, head), (2.55f, 0.18f, head), (2.72f, 0.08f, head), (2.76f, 0, head));
        for (int n = 0; n < 4; n++)
        {
            Vector3 way = Vector3.Right.Rotated(Vector3.Back, n * Mathf.Pi / 2 + Mathf.Pi / 4);
            Flat(shape, tail, way * 0.12f + Vector3.Back * -1.7f, way * 0.46f + Vector3.Back * -2.15f, way * 0.46f + Vector3.Back * -2.5f, way * 0.06f + Vector3.Back * -2.5f);
        }
        return shape.Commit();
    }
}
