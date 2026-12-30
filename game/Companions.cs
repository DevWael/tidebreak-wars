using Godot;
using static TidebreakWars.Game.LifePart;

namespace TidebreakWars.Game;

/// <summary>What goes with the units that everybody has, so that one sees at once whose army it is. docs/ten-countries.md</summary>
public enum Company
{
    None,
    /// <summary>A robot dog trots beside each squad.</summary>
    Dogs,
    /// <summary>Balloons on a line above vehicles and ships.</summary>
    Balloons,
    /// <summary>Snow lies on vehicles and ships and flies up behind them.</summary>
    Snow,
    /// <summary>Paper dragons above squads and ships.</summary>
    Dragons,
    /// <summary>A falcon of bronze circles above each vehicle and ship.</summary>
    Falcons,
}

/// <summary>Draws them: only a look. They can not be hit, see nothing and stand in nobody's way. The shapes are made in code, like the animals of the land.</summary>
public sealed partial class Companions : Node3D
{
    private enum Shape { Dog, Balloon, Line, Snow, DragonHead, DragonRing, Falcon }

    private static readonly Color Rope = new("e9e2cf");
    /// <summary>The way of the smoke: see Effects.</summary>
    private static readonly Vector3 Wind = new Vector3(1.9f, 0, 0.7f).Normalized();
    private readonly Throng[] _groups;

    public static Company Of(string? country) => country switch
    {
        "usa" => Company.Dogs, "france" => Company.Balloons, "russia" => Company.Snow, "china" => Company.Dragons, "iran" => Company.Falcons, _ => Company.None,
    };

    public Companions(Landscape? land)
    {
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://life.gdshader") };
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(740, 140, 680));
        _groups = [.. Shapes.Select((mesh, n) => Throng.Under(this, mesh, paint, field, (Shape)n == Shape.Line ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On))];
    }

    /// <summary>In the menu: see Ahead.</summary>
    public static void Prepare() => _ = Shapes;

    private static Mesh[] Shapes => field ??= [.. Enum.GetValues<Shape>().Select(shape => (Mesh)Make(shape).Done())];

    /// <summary>For pictures that compare: --plain leaves them all out.</summary>
    public static readonly bool Away = OS.GetCmdlineUserArgs().Contains("--plain");

    private readonly Edges _edges = new();

    public void Begin(Camera3D camera) { _edges.Look(camera); foreach (Throng group in _groups) group.Begin(); }
    public bool Sees(Vector3 place) => _edges.See(place, 22);
    public void End() { foreach (Throng group in _groups) group.End(); }

    private void Put(Shape shape, in Transform3D where, Color dye, Color more = default) => _groups[(int)shape].Put(where, dye with { A = 0 }, more);

    /// <param name="phase">Where it is in its step.</param>
    /// <param name="stride">0 stands, 1 runs.</param>
    public void Dog(Vector3 place, float heading, Color side, float phase, float stride, float clock, float size) =>
        Put(Shape.Dog, new Transform3D(new Basis(Vector3.Up, heading).Scaled(Vector3.One * 2.5f * size), place), side, new Color(phase, 0.65f * stride, stride > 0.1f ? 0 : 0.25f * Mathf.Sin(clock * 0.7f), 0));

    /// <summary>The basket hangs at the place.</summary>
    public void Balloon(Vector3 from, Vector3 place, float clock, float size)
    {
        Put(Shape.Balloon, new Transform3D(new Basis(Vector3.Up, 0.25f * Mathf.Sin(clock * 0.3f)).Scaled(Vector3.One * size), place), Colors.White, new Color(0, 0.7f + 0.3f * Mathf.Sin(clock * 5), 0, 0));
        Line(from, place);
    }

    private void Line(Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        if (way.LengthSquared() < 0.1f) return;
        Vector3 across = way.Cross(Vector3.Right).Normalized();
        Put(Shape.Line, new Transform3D(new Basis(across, way.Cross(across).Normalized(), way), from), Rope);
    }

    /// <param name="spot">Where a heap lies on the unit.</param>
    public void Snow(in Transform3D unit, Vector3 spot, float wide, float turn) =>
        Put(Shape.Snow, new Transform3D(unit.Basis.Orthonormalized() * new Basis(Vector3.Up, turn).Scaled(new Vector3(wide, wide * 0.8f, wide)), unit * spot), Colors.White);

    public void Dragon(Vector3 from, Vector3 head, float clock, float size)
    {
        Vector3 last = Curve(-1);
        Line(from, Curve(0) - Wind * 1.3f * size);
        for (int n = 0; n < 11; n++)
        {
            Vector3 here = Curve(n), back = (here - last).Normalized();
            last = here;
            // +Z is ahead, against the wind.
            Basis turn = Basis.LookingAt(back, Vector3.Up).Scaled(Vector3.One * size * (n == 0 ? 1.8f : 1.65f - 0.07f * n));
            Put(n == 0 ? Shape.DragonHead : Shape.DragonRing, new Transform3D(turn, here), n % 2 == 0 ? new Color("d8261c") : new Color("f0b428"));
        }

        Vector3 Curve(int n) => head + (Wind * (n * 1.15f) + Vector3.Up * (0.16f * n * Mathf.Sin(clock * 2.6f - n * 0.75f)) + Wind.Cross(Vector3.Up) * (0.13f * n * Mathf.Sin(clock * 1.7f - n * 0.6f))) * size;
    }

    /// <summary>It glides, and beats its wings now and then.</summary>
    public void Falcon(Vector3 middle, float clock, float size)
    {
        float round = clock * 0.85f, beats = Mathf.SmoothStep(0.1f, 0.5f, Mathf.Sin(clock * 0.9f));
        Vector3 place = middle + new Vector3(Mathf.Sin(round) * 4.6f, 0.8f * Mathf.Sin(clock * 0.6f), Mathf.Cos(round) * 4.6f);
        Basis turn = new Basis(Vector3.Up, round + Mathf.Pi / 2) * new Basis(Vector3.Back, -0.45f);
        Put(Shape.Falcon, new Transform3D(turn.Scaled(Vector3.One * 1.35f * size), place), Colors.White, new Color(clock * 9, 0, 0.12f, 0.55f * beats));
    }

    private static LifeShape Make(Shape shape)
    {
        var s = new LifeShape(shape is Shape.Balloon ? 12 : 8);
        switch (shape)
        {
            case Shape.Dog: Dog(s); break;
            case Shape.Balloon: Balloon(s); break;
            case Shape.Line: s.Paint("e9e2cf", 1).Bar(Vector3.Zero, Vector3.Back, 0.045f, 0.045f, 1, 3, 0); break;
            case Shape.Snow:
                // Flat, with a slope of its own on each side: a heap that is as high as wide looks like cotton.
                s.Paint("f4f8fc").Ball(new(0, -0.03f, 0), new(1.05f, 0.20f, 0.85f), 5).Ball(new(0.75f, -0.05f, 0.45f), new(0.75f, 0.15f, 0.6f), 4).Ball(new(-0.6f, -0.05f, -0.6f), new(0.85f, 0.17f, 0.55f), 4).Ball(new(-0.75f, -0.06f, 0.4f), new(0.6f, 0.12f, 0.5f), 4);
                break;
            case Shape.DragonHead: DragonHead(s); break;
            case Shape.DragonRing:
                s.Paint("ffffff", 1).Ball(Vector3.Zero, new(0.62f, 0.62f, 0.42f), 5);
                s.Paint("ffe9a0").Triangle(new(0, 0.58f, 0.25f), new(0, 1.02f, -0.12f), new(0, 0.55f, -0.25f));
                for (int side = -1; side <= 1; side += 2) s.Paint("ffe9a0").Triangle(new(side * 0.5f, 0, 0.2f), new(side * 1.0f, -0.1f, -0.2f), new(side * 0.5f, 0, -0.2f));
                break;
            case Shape.Falcon: Falcon(s); break;
        }
        return s;
    }

    /// <summary>1 m long, orange like a machine at work, with a head like a lamp and the colour of its side on its back.</summary>
    private static void Dog(LifeShape s)
    {
        s.Paint("ff7d26").Box(new(0, 0.62f, 0), new(0.30f, 0.20f, 0.86f), 0.85f, 0.94f).Paint("30363b").Box(new(0, 0.735f, 0.08f), new(0.22f, 0.05f, 0.44f)).Paint("ffffff", 1).Box(new(0, 0.74f, -0.28f), new(0.24f, 0.06f, 0.20f));
        s.Paint("30363b").Box(new(0, 0.50f, 0), new(0.22f, 0.07f, 0.70f)).Bar(new(0, 0.70f, -0.40f), new(0, 1.02f, -0.60f), 0.022f, 0.012f, 1, 4);
        s.Part(Neck, new(0, 0.70f, 0.40f)).Paint("30363b").Bar(new(0, 0.66f, 0.38f), new(0, 0.90f, 0.56f), 0.07f, 0.06f, 1, 6).Paint("ff7d26").Box(new(0, 0.97f, 0.64f), new(0.26f, 0.20f, 0.34f), 0.85f, 0.85f);
        s.Paint("4fd2ff", 0, 2).Box(new(0, 0.98f, 0.82f), new(0.20f, 0.07f, 0.03f)).Paint("30363b").Box(new(0.09f, 1.12f, 0.56f), new(0.05f, 0.12f, 0.08f), 0.4f, 0.4f).Box(new(-0.09f, 1.12f, 0.56f), new(0.05f, 0.12f, 0.08f), 0.4f, 0.4f);
        for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                float x = side * 0.19f, z = end * 0.33f;
                s.Part(side * end > 0 ? LeftLeg : RightLeg, new(0, 0.62f, z)).Paint("30363b").Ball(new(x, 0.60f, z), new(0.07f, 0.09f, 0.09f), 4, 6);
                s.Paint("ff7d26").Bar(new(x, 0.58f, z), new(x, 0.31f, z - 0.08f), 0.055f, 0.042f, 1, 5).Paint("30363b").Bar(new(x, 0.31f, z - 0.08f), new(x, 0.02f, z), 0.036f, 0.030f, 1, 5);
            }
        s.Part(Still);
    }

    /// <summary>5 m wide, blue and gold like the first ones that flew. y = 0 is the bottom of its basket.</summary>
    private static void Balloon(LifeShape s)
    {
        const int gores = 12;
        (float Y, float R)[] rings = [(1.75f, 0.55f), (2.5f, 1.25f), (3.4f, 2.05f), (4.4f, 2.5f), (5.4f, 2.4f), (6.2f, 1.75f), (6.75f, 0.85f), (6.95f, 0)];
        Vector3 At(int n, int r) { (float x, float z) = MathF.SinCos(n * Mathf.Tau / gores); return new(x * rings[r].R, rings[r].Y, z * rings[r].R); }
        for (int n = 0; n < gores; n++)
            for (int r = 0; r < rings.Length - 1; r++)
            {
                s.Paint(r is 3 ? "f2c23c" : r is 0 or 6 ? "f2c23c" : n % 2 == 0 ? "2f63c8" : "f4ecd6");
                // Painted on both sides by the shader; its light needs the outside.
                s.Quad(At(n, r + 1), At(n + 1, r + 1), At(n + 1, r), At(n, r));
            }
        s.Paint("8a5a30").Box(new(0, 0.35f, 0), new(0.85f, 0.7f, 0.85f), 1.12f, 1.12f).Paint("ffc060", 0, 2).Ball(new(0, 1.35f, 0), new(0.16f, 0.28f, 0.16f), 4, 6);
        s.Paint("cdbb92");
        for (int n = 0; n < 4; n++) { float x = (n % 2 * 2 - 1) * 0.42f, z = (n / 2 * 2 - 1) * 0.42f; s.Bar(new(x, 0.7f, z), new(x, 1.8f, z), 0.03f, 0.03f, 1, 3, 0); }
    }

    private static void DragonHead(LifeShape s)
    {
        s.Paint("d8261c").Ball(Vector3.Zero, new(0.72f, 0.62f, 0.66f), 6).Box(new(0, 0.02f, 0.72f), new(0.70f, 0.30f, 0.62f), 0.85f, 0.9f).Paint("f0b428").Box(new(0, -0.34f, 0.60f), new(0.60f, 0.14f, 0.60f));
        s.Paint("fff6e0").Box(new(0, -0.19f, 0.98f), new(0.56f, 0.12f, 0.06f));
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint("fff6e0").Ball(new(side * 0.36f, 0.44f, 0.34f), new(0.21f, 0.21f, 0.21f), 4, 6).Paint("101418").Ball(new(side * 0.38f, 0.48f, 0.50f), new(0.10f, 0.11f, 0.08f), 3, 6);
            s.Paint("f0b428").Bar(new(side * 0.26f, 0.52f, -0.05f), new(side * 0.58f, 1.15f, -0.55f), 0.10f, 0.02f, 1, 5).Bar(new(side * 0.30f, 0.05f, 1.0f), new(side * 1.05f, 0.35f, 0.55f), 0.045f, 0.012f, 1, 4);
            s.Paint("ffe9a0").Triangle(new(side * 0.6f, 0.3f, 0), new(side * 1.25f, 0.45f, -0.6f), new(side * 0.6f, -0.3f, -0.2f));
        }
    }

    /// <summary>3.6 m from tip to tip, of bronze plates. y = 0 is the middle of its body.</summary>
    private static void Falcon(LifeShape s)
    {
        s.Paint("c98a3a").Tube([(new(0, 0, -0.55f), 0.08f, 0.07f), (new(0, 0, -0.1f), 0.21f, 0.19f), (new(0, 0.03f, 0.3f), 0.19f, 0.18f), (new(0, 0.09f, 0.52f), 0.12f, 0.12f)], 8, 3);
        s.Paint("e8b45c").Ball(new(0, 0.13f, 0.60f), new(0.14f, 0.13f, 0.17f), 4, 8).Paint("30363b").Bar(new(0, 0.12f, 0.74f), new(0, 0.02f, 0.88f), 0.05f, 0.008f, 1, 4);
        s.Paint("c98a3a").Quad(new(-0.08f, 0, -0.45f), new(0.08f, 0, -0.45f), new(0.32f, 0, -1.10f), new(-0.32f, 0, -1.10f)).Paint("2bb3b0").Quad(new(-0.32f, 0, -1.10f), new(0.32f, 0, -1.10f), new(0.36f, 0, -1.24f), new(-0.36f, 0, -1.24f));
        for (int side = -1; side <= 1; side += 2)
        {
            s.Part(side > 0 ? LeftWing : RightWing, new(side * 0.15f, 0.06f, 0));
            Vector3 At(float x, float z) => new(side * x, 0.06f, z);
            s.Paint("e8b45c").Quad(At(0.12f, 0.34f), At(0.85f, 0.52f), At(0.85f, 0.22f), At(0.12f, 0.02f)).Quad(At(0.85f, 0.52f), At(1.8f, 0.02f), At(1.6f, -0.02f), At(0.85f, 0.22f));
            s.Paint("a86a28").Quad(At(0.12f, 0.02f), At(0.85f, 0.22f), At(0.85f, -0.22f), At(0.12f, -0.34f)).Quad(At(0.85f, 0.22f), At(1.6f, -0.02f), At(1.5f, -0.24f), At(0.85f, -0.22f));
            s.Paint("2bb3b0").Quad(At(0.12f, -0.34f), At(0.85f, -0.22f), At(0.85f, -0.38f), At(0.12f, -0.50f)).Quad(At(0.85f, -0.22f), At(1.5f, -0.24f), At(1.42f, -0.36f), At(0.85f, -0.38f));
        }
        s.Part(Still);
    }
}
