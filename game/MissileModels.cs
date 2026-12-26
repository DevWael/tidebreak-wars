using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Draws what flies slowly enough to be seen: missiles, rockets, bombs and torpedoes. The shapes are made here, they are only some pixels large.</summary>
public partial class MissileModels : Node3D
{
    private readonly MultiMesh _bodies;
    private int _next;

    public MissileModels(Landscape land)
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        // A round body with a pointed nose, 1 m long along Z, and four fins.
        const int sides = 8;
        (float Z, float Wide)[] rings = [(-0.5f, 0.09f), (0.28f, 0.10f), (0.42f, 0.06f), (0.5f, 0)];
        for (int r = 0; r < rings.Length - 1; r++)
            for (int n = 0; n < sides; n++)
            {
                Vector3 At(int ring, int side) => new(Mathf.Cos(side * Mathf.Tau / sides) * rings[ring].Wide, Mathf.Sin(side * Mathf.Tau / sides) * rings[ring].Wide, rings[ring].Z);
                foreach (Vector3 point in (Vector3[])[At(r, n), At(r + 1, n), At(r + 1, n + 1), At(r, n), At(r + 1, n + 1), At(r, n + 1)]) { shape.SetNormal(new Vector3(point.X, point.Y, 0.02f).Normalized()); shape.AddVertex(point); }
            }
        for (int n = 0; n < 4; n++)
        {
            Vector3 way = new(Mathf.Cos(n * Mathf.Pi / 2), Mathf.Sin(n * Mathf.Pi / 2), 0), flat = new(-way.Y, way.X, 0);
            Vector3 a = way * 0.08f + Vector3.Back * -0.5f, b = way * 0.24f + Vector3.Back * -0.5f, c = way * 0.08f + Vector3.Back * -0.22f;
            foreach (Vector3 point in (Vector3[])[a, b, c, a, c, b]) { shape.SetNormal(flat); shape.AddVertex(point); }
        }
        var paint = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.5f, Metallic = 0.2f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        _bodies = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = shape.Commit(), InstanceCount = 400, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _bodies, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600)) });
    }

    /// <summary>Whether shots of this kind have a body here.</summary>
    public static bool Shows(Flight flight) => flight is Flight.Missile or Flight.Rocket or Flight.Bomb or Flight.Torpedo or Flight.Drone or Flight.Lob;

    /// <summary>The place of a shot on its way, from 0 to 1. Missiles climb a little and dive, rockets fly a high arc.</summary>
    public static Vector3 On(Weapon gun, Vector3 from, Vector3 to, float part)
    {
        float far = new Vector2(to.X - from.X, to.Z - from.Z).Length();
        Vector3 at = from.Lerp(to, part);
        float start = 2.6f * (1 - part) + 1.4f * part;
        float arc = gun.Flight switch { Flight.Rocket => far * 0.34f, Flight.Missile => 2 + far * 0.13f, Flight.Lob => far * 0.75f, _ => 0 };
        return at + Vector3.Up * (start + arc * 4 * part * (1 - part));
    }

    public void Begin() => _next = 0;

    public void Draw(Weapon gun, Vector3 place, Vector3 way, bool own)
    {
        if (way.LengthSquared() < 0.0001f) return;
        float size = Math.Clamp(gun.Damage / 70f, 1.1f, 3.2f);
        Basis turn = Basis.LookingAt(way.Normalized(), Math.Abs(way.Normalized().Y) > 0.98f ? Vector3.Back : Vector3.Up, true);
        Crowds.MakeRoom(_bodies, _next);
        _bodies.SetInstanceTransform(_next, new Transform3D(turn * Basis.FromScale(new Vector3(size, size, size)), place));
        _bodies.SetInstanceColor(_next++, (own ? new Color("e8eef2") : new Color("5a2a20")).SrgbToLinear());
    }

    public void End() => _bodies.VisibleInstanceCount = _next;
}
