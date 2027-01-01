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
        // The colour of its side is at the nose and on the fins, the body is darker, with a ring of yellow paint.
        (float Z, float Wide, string Paint)[] rings = [(-0.5f, 0.075f, "2c2e2e"), (-0.42f, 0.09f, "7d8480"), (0.12f, 0.10f, "7d8480"), (0.12f, 0.103f, "d9a63a"), (0.19f, 0.103f, "d9a63a"), (0.19f, 0.10f, "7d8480"), (0.30f, 0.098f, "ffffff"), (0.42f, 0.06f, "ffffff"), (0.5f, 0, "ffffff")];
        for (int r = 0; r < rings.Length - 1; r++)
            for (int n = 0; n < sides; n++)
            {
                shape.SetColor(new Color(rings[r].Paint).SrgbToLinear());
                Vector3 At(int ring, int side) => new(Mathf.Cos(side * Mathf.Tau / sides) * rings[ring].Wide, Mathf.Sin(side * Mathf.Tau / sides) * rings[ring].Wide, rings[ring].Z);
                foreach (Vector3 point in (Vector3[])[At(r, n), At(r + 1, n), At(r + 1, n + 1), At(r, n), At(r + 1, n + 1), At(r, n + 1)]) { shape.SetNormal(new Vector3(point.X, point.Y, 0.02f).Normalized()); shape.AddVertex(point); }
            }
        shape.SetColor(Colors.White);
        for (int n = 0; n < 4; n++)
        {
            Vector3 way = new(Mathf.Cos(n * Mathf.Pi / 2), Mathf.Sin(n * Mathf.Pi / 2), 0), flat = new(-way.Y, way.X, 0);
            Vector3 a = way * 0.08f + Vector3.Back * -0.5f, b = way * 0.24f + Vector3.Back * -0.5f, c = way * 0.08f + Vector3.Back * -0.22f;
            foreach (Vector3 point in (Vector3[])[a, b, c, a, c, b]) { shape.SetNormal(flat); shape.AddVertex(point); }
        }
        var paint = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.5f, Metallic = 0.2f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        _bodies = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = shape.Commit(), InstanceCount = 400, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _bodies, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600)) });
        Sew(land, paint);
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

    /// <summary>The same from the barrel itself, which can stand high or fly, to the height of what it is aimed at.</summary>
    /// <param name="seed">A number of its own, 0 to 1.</param>
    /// <param name="steep">How much of its arc it flies.</param>
    public static Vector3 Between(Weapon gun, Vector3 muzzle, Vector3 to, float part, float seed, float steep = 1)
    {
        float far = new Vector2(to.X - muzzle.X, to.Z - muzzle.Z).Length();
        if (gun.Flight == Flight.Bomb) return muzzle.Lerp(to, part) with { Y = Mathf.Lerp(muzzle.Y, to.Y, part * part) }; // it falls faster and faster
        float dive = gun.Flight == Flight.Torpedo ? 1 - Mathf.Min(1, part * 7) : 1;
        if (gun.Flight == Flight.Torpedo) return muzzle.Lerp(to, part) with { Y = Mathf.Lerp(to.Y - 0.2f, muzzle.Y, dive * dive) }; // out of the tube, and then just under the surface
        float arc = gun.Flight switch { Flight.Rocket => far * 0.34f, Flight.Missile => 2 + far * 0.13f, Flight.Lob => far * 0.75f, Flight.Drone => 1.5f + far * 0.05f, _ => 0 } * steep;
        // The shots of a salvo fan out and come together again at the target.
        float wide = gun.Volley < 2 ? 0 : (seed - 0.5f) * far * (gun.Volley > 5 ? 0.30f : 0.16f), high = 1 + (gun.Volley < 2 ? 0 : (seed * 7.3f % 1 - 0.5f) * 0.36f), bend = 4 * part * (1 - part);
        Vector3 side = new Vector3(to.Z - muzzle.Z, 0, muzzle.X - to.X) / Math.Max(1, far);
        return muzzle.Lerp(to + Vector3.Up * 1.4f, part) + (Vector3.Up * arc * high + side * wide) * bend;
    }

    /// <summary>How a shot of an aircraft leaves its line: at first it keeps the way of the aircraft, so a bomb falls away under it and is not left behind above the wing.</summary>
    /// <param name="far">How far the aircraft flies while the shot is in the air.</param>
    public static Vector3 Carry(Weapon gun, Vector3 muzzle, Vector3 to, Vector3 far)
    {
        if (far == Vector3.Zero) return far;
        if (gun.Flight == Flight.Bomb) far -= to - muzzle; // it has no engine
        return (far with { Y = 0 }).LimitLength(1.6f * muzzle.DistanceTo(to));
    }

    private MultiMesh? _silks;
    private int _silk;

    /// <summary>The parachute of a bomb that makes no sound: eight gores of silk, open after a moment. Its colour is pale, so that one sees it from above.</summary>
    public void Silk(Vector3 bomb, Vector3 way, float part)
    {
        if (_silks == null) return;
        float open = Mathf.SmoothStep(0.06f, 0.24f, part);
        if (open <= 0.02f || _silk == _silks.InstanceCount) return;
        Vector3 up = (Vector3.Up * 1.4f - way).Normalized();
        Basis turn = Basis.LookingAt(up, Math.Abs(up.Y) > 0.98f ? Vector3.Back : Vector3.Up, true);
        _silks.SetInstanceTransform(_silk, new Transform3D(turn * Basis.FromScale(new Vector3(2.0f * open, 2.0f * open, 1.5f)), bomb + up * 0.2f));
        _silks.SetInstanceColor(_silk++, Colors.White);
    }

    private void Sew(Landscape land, Material paint)
    {
        var shape = new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        const int gores = 8;
        for (int n = 0; n < gores; n++)
        {
            shape.SetColor(new Color(n % 2 == 0 ? "c9cdd2" : "4b5260").SrgbToLinear());
            // From its rim over its shoulder to its top, and a line down to the bomb.
            Vector3 At(float side, float wide, float z) => new(Mathf.Cos(side * Mathf.Tau / gores) * wide, Mathf.Sin(side * Mathf.Tau / gores) * wide, z);
            foreach (Vector3 point in (Vector3[])[At(n, 1, 1), At(n, 0.72f, 1.5f), At(n + 1, 0.72f, 1.5f), At(n, 1, 1), At(n + 1, 0.72f, 1.5f), At(n + 1, 1, 1), At(n, 0.72f, 1.5f), At(0, 0, 1.7f), At(n + 1, 0.72f, 1.5f), At(n, 1, 1), At(n + 0.06f, 1, 1), At(0, 0, 0)])
            { shape.SetNormal(new Vector3(point.X, point.Y, 0.6f).Normalized()); shape.AddVertex(point); }
        }
        _silks = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = shape.Commit(), InstanceCount = 24, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = _silks, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 200, 600)) });
    }

    public void Begin() => _next = _silk = 0;

    /// <param name="part">How much of its way it has gone. What leaves a wing is as large there as it hung, and then grows, or nobody would see it from above.</param>
    public void Draw(Weapon gun, Vector3 place, Vector3 way, bool own, Wing wing = Wing.None, float part = 1)
    {
        if (way.LengthSquared() < 0.0001f) return;
        float size = Math.Clamp(gun.Damage / 60f, gun.Flight == Flight.Drone ? 3.4f : 1.4f, 3.8f);
        bool thrown = Effects.Thrown(gun);
        if (thrown) size = 1.9f; // larger than it is, or nobody would see it from above
        Basis turn = Basis.LookingAt(way.Normalized(), Math.Abs(way.Normalized().Y) > 0.98f ? Vector3.Back : Vector3.Up, true);
        if (thrown) turn *= new Basis(Vector3.Right, (place.X + place.Z) * 1.3f); // it turns over and over
        Crowds.MakeRoom(_bodies, _next);
        _bodies.SetInstanceTransform(_next, new Transform3D(turn * Basis.FromScale(wing != Wing.None ? Effects.BodyOf(wing) * (0.6f + 0.4f * Mathf.SmoothStep(0, 0.16f, part)) : new Vector3(size, size, size)), place));
        Color paint = (wing != Wing.None && Effects.CoatOf(wing) is { } coat ? coat : thrown ? new Color("4a4038") : own ? new Color("e8eef2") : new Color("8c3a28")).SrgbToLinear();
        _bodies.SetInstanceColor(_next++, paint);
        if (gun.Flight != Flight.Drone) return;
        // A drone has wings.
        Crowds.MakeRoom(_bodies, _next);
        _bodies.SetInstanceTransform(_next, new Transform3D(turn * new Basis(Vector3.Up, Mathf.Pi / 2) * Basis.FromScale(new Vector3(size * 1.3f, size * 0.25f, size * 1.1f)), place));
        _bodies.SetInstanceColor(_next++, paint);
    }

    public void End()
    {
        _bodies.VisibleInstanceCount = _next;
        _silks!.VisibleInstanceCount = _silk;
    }
}
