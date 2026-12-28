using Godot;

namespace TidebreakWars.Game;

/// <summary>What grows and lies on the floor of the sea.</summary>
public enum SeaKind : byte
{
    // Weed: it sways, and lies flat when the water has gone.
    Kelp, Wrack, Grass, Lettuce,
    // Reef.
    Brain, Table, Staghorn, Fan, Tubes, Crust,
    // Stones and what sits on them.
    Stones, Mussels, Basalt, Smoker,
    // Small things.
    Stars, Shells, Urchins,
    // What people have lost, long ago.
    Anchor, Jars, Ribs, Roots,
}

/// <summary>
/// The shapes of <see cref="SeaKind"/>, made in code like those of the living world: no picture and no file. A point carries its paint (COLOR), how
/// far it can bend (UV.x, 0 at the foot, in m along the stalk) and what it is made of (UV.y: 0 stone and wood, 1 weed that light shines through, 2 coral).
/// </summary>
public static class SeaShapes
{
    private static readonly Dictionary<(SeaKind, bool), (Mesh Mesh, int Triangles)> _made = [];
    private static readonly System.Threading.Lock _door = new();

    public static Mesh Of(SeaKind kind, bool near) => Made(kind, near).Mesh;
    public static int TrianglesOf(SeaKind kind, bool near) => Made(kind, near).Triangles;

    private static (Mesh Mesh, int Triangles) Made(SeaKind kind, bool near)
    {
        lock (_door)
        {
            if (_made.TryGetValue((kind, near), out var known)) return known;
            var form = new Form(new Random(77 + (int)kind), near);
            Shape(form, kind);
            return _made[(kind, near)] = (form.Mesh(), form.Triangles);
        }
    }

    /// <summary>How high one is at size 1, in m: tall ones only stand where even the lowest water covers them.</summary>
    public static float HeightOf(SeaKind kind) => kind switch
    {
        SeaKind.Kelp => 3.4f, SeaKind.Grass => 0.75f, SeaKind.Wrack => 0.55f, SeaKind.Lettuce => 0.4f, SeaKind.Brain => 1.0f, SeaKind.Table => 1.25f, SeaKind.Staghorn => 1.3f, SeaKind.Fan => 1.5f, SeaKind.Tubes => 1.35f,
        SeaKind.Crust => 0.30f, SeaKind.Stones => 0.75f, SeaKind.Mussels => 0.26f, SeaKind.Basalt => 1.7f, SeaKind.Smoker => 2.4f, SeaKind.Anchor => 1.3f, SeaKind.Jars => 0.7f, SeaKind.Ribs => 2.6f, SeaKind.Roots => 1.0f, _ => 0.15f,
    };

    /// <summary>Weed bends under the surface and lies down without water, so it may be higher than the water is deep.</summary>
    public static bool Bends(SeaKind kind) => kind <= SeaKind.Lettuce;

    private static Color C(string code) => new Color(code).SrgbToLinear();

    private static void Shape(Form f, SeaKind kind)
    {
        bool near = f.Near;
        switch (kind)
        {
            case SeaKind.Kelp:
                // Long blades that rise from one foot, each with a wavy edge.
                for (int n = 0, all = near ? 9 : 5; n < all; n++)
                {
                    float round = n * 2.4f, out_ = f.Any(0.1f, 0.45f), high = f.Any(2.2f, 3.4f);
                    f.Blade(new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * out_, round + f.Any(-0.5f, 0.5f), high, near ? 0.26f : 0.42f, f.Any(0.1f, 0.35f), near ? 8 : 4, C("3a3410"), C("9a7f24"), 0.09f);
                }
                if (near) for (int n = 0; n < 5; n++) f.Lump(new Vector3(f.Any(-0.2f, 0.2f), 0.03f, f.Any(-0.2f, 0.2f)), new Vector3(0.16f, 0.09f, 0.16f), 5, 3, C("4a3d1a"), C("2c2510"), 0.2f, 0);
                break;
            // From far away single leaves would be a flicker of dark points. There they are mats that lie on the ground.
            case SeaKind.Wrack or SeaKind.Grass or SeaKind.Lettuce or SeaKind.Mussels when !near:
                Color heart = kind switch { SeaKind.Wrack => C("41370f"), SeaKind.Grass => C("3c5a22"), SeaKind.Lettuce => C("5f8f2a"), _ => C("23252d") };
                f.Mat(kind == SeaKind.Lettuce ? 0.75f : 1.25f, 9, heart, heart.Lerp(kind == SeaKind.Mussels ? C("4a4b52") : C("6b6237"), 0.5f), kind == SeaKind.Mussels ? 0 : 1);
                break;
            case SeaKind.Wrack:
                // A bush of short forked ribbons: at Ebb it is the brown mat over the stones.
                for (int n = 0, all = near ? 26 : 10; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 0.95f * Mathf.Sqrt((n + 0.5f) / all);
                    Vector3 foot = new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * out_;
                    f.Blade(foot, round + f.Any(-1.2f, 1.2f), f.Any(0.5f, 0.95f), near ? 0.17f : 0.36f, f.Any(0.5f, 1.0f), near ? 3 : 2, C("2b2609"), n % 4 == 0 ? C("7d6a1d") : C("574a14"), 0.05f);
                }
                break;
            case SeaKind.Grass:
                for (int n = 0, all = near ? 46 : 16; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 1.15f * Mathf.Sqrt((n + 0.5f) / all);
                    f.Blade(new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * out_, f.Any(0, Mathf.Tau), f.Any(0.45f, 0.85f), near ? 0.045f : 0.13f, f.Any(0.15f, 0.5f), near ? 3 : 2, C("1f3a16"), n % 5 == 0 ? C("8a9a3c") : C("5a8a34"), 0);
                }
                break;
            case SeaKind.Lettuce:
                for (int n = 0, all = near ? 14 : 6; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 0.6f * Mathf.Sqrt((n + 0.5f) / all);
                    f.Blade(new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * out_, round, f.Any(0.3f, 0.5f), near ? 0.3f : 0.4f, f.Any(0.6f, 1.2f), near ? 3 : 2, C("2c5a17"), C("8cc23e"), 0.10f);
                }
                break;
            case SeaKind.Brain:
                f.Lump(new Vector3(0, 0.30f, 0), new Vector3(0.95f, 0.70f, 0.90f), near ? 18 : 8, near ? 10 : 5, C("c79a5c"), C("5d4630"), 0.10f, 2);
                f.Lump(new Vector3(0.95f, 0.12f, 0.35f), new Vector3(0.45f, 0.36f, 0.42f), near ? 11 : 6, near ? 6 : 3, C("b8a878"), C("54483a"), 0.12f, 2);
                if (near) f.Lump(new Vector3(-0.55f, 0.08f, 0.85f), new Vector3(0.36f, 0.26f, 0.34f), 9, 5, C("cf8a72"), C("5a3a30"), 0.12f, 2);
                break;
            case SeaKind.Table:
                // Plates on a stalk, one over the other.
                f.Tube([new(0, -0.1f, 0), new(0.03f, 0.35f, 0), new(0.0f, 0.95f, 0.02f)], [0.30f, 0.17f, 0.34f], near ? 8 : 5, C("6a5340"), C("a98a63"), 2);
                f.Plate(new Vector3(0, 1.02f, 0), 1.35f, 0.16f, near ? 22 : 9, near ? 4 : 2, C("d8bd8a"), C("7b5f45"), 0.12f);
                f.Plate(new Vector3(0.55f, 0.66f, 0.30f), 0.80f, 0.12f, near ? 15 : 7, near ? 3 : 1, C("c9a874"), C("6d543e"), 0.14f);
                f.Plate(new Vector3(-0.45f, 0.42f, -0.40f), 0.66f, 0.10f, near ? 13 : 7, near ? 3 : 1, C("bfa07a"), C("66503c"), 0.14f);
                break;
            case SeaKind.Staghorn:
                for (int n = 0, all = near ? 13 : 7; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 0.52f * Mathf.Sqrt((n + 0.5f) / all), high = f.Any(0.6f, 1.05f) * (1.15f - 0.5f * out_);
                    var way = new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round));
                    Vector3 foot = way * out_ * 0.6f, bend = foot + way * (0.2f + out_ * 0.5f) * 0.6f + Vector3.Up * high * 0.5f, tip = foot + way * (0.25f + out_) + Vector3.Up * high * 1.15f;
                    f.Tube([foot + Vector3.Down * 0.1f, bend, tip], [0.085f, 0.07f, near ? 0.028f : 0.03f], near ? 5 : 3, C("7a6248"), C("f0dcae"), 2);
                    for (int b = 0; b < (near ? 3 : 1); b++)
                    {
                        Vector3 from = bend.Lerp(tip, 0.1f + b * 0.3f), aside = (way.Rotated(Vector3.Up, (b % 2 == 0 ? 1 : -1) * f.Any(0.7f, 1.6f)) + Vector3.Up * f.Any(0.7f, 1.5f)).Normalized();
                        f.Tube([from, from + aside * f.Any(0.24f, 0.44f)], [0.055f, 0.022f], near ? 4 : 3, C("b89868"), C("fbeecb"), 2);
                    }
                }
                break;
            case SeaKind.Fan:
                // A lattice that stands across the current.
                f.Fan(new Vector3(0, 0, 0), 0, 1.5f, near ? 11 : 6, near, C("5c1f3a"), C("c2567e"));
                f.Fan(new Vector3(0.35f, 0, 0.3f), 0.5f, 1.0f, near ? 9 : 5, near, C("5c2a1f"), C("d9823f"));
                break;
            case SeaKind.Tubes:
                for (int n = 0, all = near ? 9 : 5; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 0.45f * Mathf.Sqrt((n + 0.3f) / all), high = f.Any(0.55f, 1.35f) * (1.1f - out_), wide = f.Any(0.09f, 0.15f);
                    var way = new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round));
                    Vector3 foot = way * out_ * 0.7f, tip = foot + way * out_ * 0.6f + Vector3.Up * high;
                    f.Tube([foot, foot.Lerp(tip, 0.5f), tip, tip + Vector3.Down * 0.16f], [wide * 0.7f, wide, wide * 1.15f, wide * 0.6f], near ? 8 : 5, C("7a3f1c"), n % 3 == 0 ? C("e8b43c") : C("dd8a35"), 2);
                }
                break;
            case SeaKind.Crust:
                // Flat coral and rubble: what may lie where tanks drive at Ebb.
                for (int n = 0, all = near ? 7 : 4; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 1.25f * Mathf.Sqrt((n + 0.2f) / all), size = f.Any(0.35f, 0.75f);
                    Color top = (n % 4) switch { 0 => C("b8895a"), 1 => C("a9a06a"), 2 => C("c08a78"), _ => C("cdb88c") };
                    if (n % 3 == 2) f.Lump(new Vector3(Mathf.Sin(round) * out_, -0.05f, Mathf.Cos(round) * out_), new Vector3(size * 0.7f, 0.22f, size * 0.6f), near ? 9 : 6, near ? 4 : 2, top, C("3b3022"), 0.35f, 2);
                    else f.Plate(new Vector3(Mathf.Sin(round) * out_, 0.13f + 0.03f * n, Mathf.Cos(round) * out_), size * 1.05f, 0.09f, near ? 13 : 7, near ? 2 : 1, top, C("4a3b2b"), 0.20f);
                }
                break;
            case SeaKind.Stones:
                for (int n = 0, all = near ? 5 : 3; n < all; n++)
                {
                    float round = n * 2.4f, out_ = n == 0 ? 0 : f.Any(0.7f, 1.3f), size = n == 0 ? 0.85f : f.Any(0.25f, 0.5f);
                    f.Stone(new Vector3(Mathf.Sin(round) * out_, size * 0.22f, Mathf.Cos(round) * out_), new Vector3(size, size * 0.62f, size * 0.8f), near ? 9 : 6, near ? 5 : 3, C("6f6d66"), C("35342f"));
                }
                if (near) for (int n = 0; n < 7; n++) f.Blade(new Vector3(f.Any(-0.5f, 0.5f), 0.55f, f.Any(-0.4f, 0.4f)), f.Any(0, 6.28f), f.Any(0.3f, 0.6f), 0.15f, 0.8f, 3, C("2b2609"), C("6b5a1a"), 0.05f, 0.5f);
                break;
            case SeaKind.Mussels:
                for (int n = 0, all = near ? 44 : 12; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 1.2f * Mathf.Sqrt((n + 0.5f) / all), size = near ? f.Any(0.10f, 0.17f) : 0.28f;
                    f.Lump(new Vector3(Mathf.Sin(round) * out_, 0.05f, Mathf.Cos(round) * out_), new Vector3(size * 0.6f, size, size * 0.8f), near ? 4 : 4, 2, n % 6 == 0 ? C("8d93a0") : C("2f3340"), C("15161b"), 0.25f, 0);
                }
                break;
            case SeaKind.Basalt:
                // Columns with six sides, broken off at different heights.
                for (int n = 0, all = near ? 14 : 7; n < all; n++)
                {
                    float round = n * 2.4f, out_ = 0.46f * Mathf.Sqrt(n) * (near ? 1 : 1.4f), high = Math.Max(0.2f, f.Any(1.0f, 1.7f) - out_ * 0.75f), wide = near ? 0.30f : 0.42f;
                    f.Column(new Vector3(Mathf.Sin(round) * out_, 0, Mathf.Cos(round) * out_), wide, high, C("4a4a4d"), C("1b1b1e"));
                }
                break;
            case SeaKind.Smoker:
                // A chimney of a warm spring, with red worms at its foot.
                f.Tube([new(0, -0.2f, 0), new(0.08f, 0.6f, 0.03f), new(-0.04f, 1.4f, 0.06f), new(0.05f, 2.3f, 0), new(0.05f, 2.1f, 0)], [0.62f, 0.42f, 0.30f, 0.19f, 0.10f], near ? 9 : 6, C("2a2220"), C("8a6a3a"), 0);
                f.Tube([new(0.45f, -0.2f, 0.2f), new(0.55f, 0.5f, 0.26f), new(0.5f, 1.15f, 0.25f), new(0.5f, 1.0f, 0.25f)], [0.36f, 0.24f, 0.13f, 0.06f], near ? 8 : 5, C("2a2220"), C("a07a3c"), 0);
                for (int n = 0; n < (near ? 16 : 6); n++)
                {
                    float round = f.Any(0, 6.28f), out_ = f.Any(0.6f, 1.1f);
                    Vector3 foot = new(Mathf.Sin(round) * out_, 0, Mathf.Cos(round) * out_), tip = foot + new Vector3(f.Any(-0.15f, 0.15f), f.Any(0.25f, 0.6f), f.Any(-0.15f, 0.15f));
                    f.Tube([foot, tip], [0.035f, 0.03f], near ? 4 : 3, C("d8d0bc"), C("efe6d0"), 0);
                    f.Tube([tip, tip + Vector3.Up * 0.12f], [0.05f, 0.02f], near ? 4 : 3, C("b8281c"), C("e04a30"), 2);
                }
                break;
            case SeaKind.Stars:
                for (int n = 0; n < (near ? 3 : 2); n++) f.Star(new Vector3(f.Any(-0.9f, 0.9f), 0.03f, f.Any(-0.9f, 0.9f)), f.Any(0.16f, 0.30f), f.Any(0, 6), n % 2 == 0 ? C("c9662e") : C("a8475a"));
                break;
            case SeaKind.Shells:
                for (int n = 0; n < (near ? 16 : 6); n++)
                {
                    float size = near ? f.Any(0.05f, 0.11f) : 0.14f;
                    f.Lump(new Vector3(f.Any(-1.1f, 1.1f), 0.01f, f.Any(-1.1f, 1.1f)), new Vector3(size, size * 0.45f, size * 0.8f), 5, 2, n % 3 == 0 ? C("e8dcc6") : n % 3 == 1 ? C("c7b49a") : C("b39a86"), C("7a6a58"), 0.1f, 0);
                }
                break;
            case SeaKind.Urchins:
                for (int n = 0; n < (near ? 4 : 3); n++)
                {
                    Vector3 middle = new(f.Any(-0.7f, 0.7f), 0.07f, f.Any(-0.7f, 0.7f));
                    f.Lump(middle, Vector3.One * 0.07f, 6, 3, C("2a1c33"), C("120c18"), 0, 0);
                    for (int s = 0; s < (near ? 16 : 5); s++)
                    {
                        Vector3 way = new Vector3(f.Any(-1, 1), f.Any(0.0f, 1), f.Any(-1, 1)).Normalized();
                        f.Tube([middle + way * 0.05f, middle + way * 0.20f], [0.012f, 0.002f], 3, C("1d1226"), C("4c2f5e"), 0);
                    }
                }
                break;
            case SeaKind.Anchor:
                // An old one with a stock of wood: leaning, half in the ground.
                Color iron = C("4d3526"), rust = C("8a5230");
                Vector3 crown = new(-0.55f, 0.0f, 0), eye = new(0.75f, 1.15f, 0.1f), across = new(0.1f, 0.05f, 1);
                f.Tube([crown, eye], [0.085f, 0.06f], near ? 7 : 4, iron, rust, 0);
                f.Tube([eye.Lerp(crown, 0.12f) - across * 0.7f, eye.Lerp(crown, 0.12f) + across * 0.7f], [0.05f, 0.05f], near ? 6 : 4, C("4a3a28"), C("6b563c"), 0);
                f.Ring(eye + new Vector3(0.08f, 0.10f, 0), 0.13f, 0.025f, near ? 10 : 6, iron);
                f.Tube([crown + new Vector3(0.35f, 0.42f, -0.85f), crown + new Vector3(0.10f, 0.14f, -0.5f), crown, crown + new Vector3(-0.05f, 0.05f, 0.5f), crown + new Vector3(0.15f, 0.30f, 0.85f)], [0.03f, 0.075f, 0.10f, 0.075f, 0.03f], near ? 6 : 4, iron, rust, 0);
                for (int n = 0; n < (near ? 9 : 0); n++) f.Ring(new Vector3(0.95f + n * 0.17f, 0.05f, 0.1f + 0.25f * Mathf.Sin(n * 0.7f)), 0.085f, 0.022f, 7, n % 2 == 0 ? iron : rust, n % 2 == 0);
                break;
            case SeaKind.Jars:
                for (int n = 0; n < (near ? 6 : 4); n++)
                {
                    float round = n * 2.4f, out_ = 0.35f + 0.22f * n, lie = f.Any(0, Mathf.Tau);
                    Vector3 middle = new(Mathf.Sin(round) * out_, 0.10f, Mathf.Cos(round) * out_), way = new Vector3(Mathf.Sin(lie), n == 1 ? 1.6f : 0.25f, Mathf.Cos(lie)).Normalized();
                    f.Tube([middle - way * 0.40f, middle - way * 0.15f, middle + way * 0.12f, middle + way * 0.28f, middle + way * 0.42f, middle + way * 0.46f, middle + way * 0.34f], [0.03f, 0.15f, 0.19f, 0.09f, 0.06f, 0.085f, 0.05f], near ? 9 : 5, C("8a5236"), C("b87850"), 0);
                }
                break;
            case SeaKind.Ribs:
                // The keel and the ribs of a wooden ship that nobody remembers. Long along Z.
                Color wood = C("3f3325"), pale = C("6e5c42");
                f.Tube([new(0, -0.05f, -5.2f), new(0, 0.05f, 0), new(0, 0.1f, 4.4f), new(0, 1.0f, 5.6f), new(0, 2.3f, 6.1f)], [0.20f, 0.24f, 0.22f, 0.17f, 0.12f], near ? 6 : 4, wood, pale, 0);
                for (int n = 0; n < 10; n++)
                {
                    float at = -4.4f + n * 0.95f, wide = 1.75f * Mathf.Sqrt(Math.Max(0.12f, 1 - Mathf.Pow(at / 6.2f, 2)));
                    foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                    {
                        float left = f.Any(0.35f, 1); // how much of it is there still
                        if (left < 0.45f && !near) continue;
                        List<Vector3> way = [new(0, 0.12f, at)];
                        List<float> thick = [0.13f];
                        for (float part = 0.34f; part <= left + 0.01f; part += 0.22f) { way.Add(new Vector3(side * wide * Mathf.Sin(part * 1.75f), 0.12f + 2.35f * part * part, at + 0.05f * n % 0.1f)); thick.Add(0.125f - 0.05f * part); }
                        if (way.Count > 1) f.Tube([.. way], [.. thick], near ? 5 : 3, wood, pale, 0);
                    }
                }
                if (near) for (int n = 0; n < 7; n++) f.Box(new Vector3(f.Any(-1.2f, 1.2f), 0.10f, f.Any(-4, 4)), new Vector3(0.11f, 0.03f, f.Any(0.6f, 1.3f)), f.Any(-0.6f, 0.6f), wood, pale);
                break;
            case SeaKind.Roots:
                // A tree that the river has brought: a trunk with the stumps of its roots.
                f.Tube([new(-1.7f, 0.10f, 0.1f), new(-0.4f, 0.22f, 0), new(0.9f, 0.30f, -0.1f), new(1.4f, 0.38f, -0.1f)], [0.10f, 0.17f, 0.22f, 0.30f], near ? 8 : 5, C("33291c"), C("6d5b43"), 0);
                for (int n = 0; n < (near ? 9 : 5); n++)
                {
                    float round = n * Mathf.Tau / (near ? 9 : 5);
                    var way = new Vector3(0.35f, 0.8f * Mathf.Cos(round) + 0.15f, 0.8f * Mathf.Sin(round));
                    f.Tube([new(1.35f, 0.38f, -0.1f), new Vector3(1.35f, 0.38f, -0.1f) + way * 0.5f, new Vector3(1.4f, 0.36f, -0.1f) + way * f.Any(0.75f, 1.1f)], [0.13f, 0.07f, 0.02f], near ? 5 : 3, C("33291c"), C("5f4e38"), 0);
                }
                for (int n = 0; n < (near ? 3 : 1); n++) f.Tube([new(-0.9f + n * 0.6f, 0.2f, 0), new(-1.2f + n * 0.7f, 0.75f, (n % 2 * 2 - 1) * 0.5f)], [0.07f, 0.02f], near ? 5 : 3, C("33291c"), C("6d5b43"), 0);
                break;
        }
    }

    /// <summary>Puts triangles together.</summary>
    private sealed class Form(Random dice, bool near)
    {
        public readonly bool Near = near;
        private readonly List<Vector3> _points = [], _leans = [];
        private readonly List<Color> _paint = [];
        private readonly List<Vector2> _about = [];
        private readonly List<int> _sides = [];
        public int Triangles => _sides.Count / 3;
        public float Any(float from, float to) => from + (to - from) * dice.NextSingle();

        private int Point(Vector3 at, Vector3 lean, Color paint, float bends, float stuff)
        {
            _points.Add(at);
            _leans.Add(lean.LengthSquared() > 1e-8f ? lean.Normalized() : Vector3.Up);
            _paint.Add(paint with { A = 1 });
            _about.Add(new Vector2(bends, stuff));
            return _points.Count - 1;
        }

        private void Side(int a, int b, int c) => _sides.AddRange([a, b, c]);
        private void Four(int a, int b, int c, int d) { Side(a, b, c); Side(a, c, d); }

        /// <summary>A leaf that grows up from a foot and leans over: darker below, as in the shade of the others.</summary>
        public void Blade(Vector3 foot, float turn, float high, float wide, float leans, int parts, Color low, Color top, float waves, float from = 0)
        {
            Vector3 way = new(Mathf.Sin(turn), 0, Mathf.Cos(turn)), side = new(way.Z, 0, -way.X);
            int before = -1;
            float shift = Any(0, 6);
            for (int n = 0; n <= parts; n++)
            {
                float part = (float)n / parts, thin = Mathf.Sin(Mathf.Clamp(part * 0.86f + 0.12f, 0, 1) * Mathf.Pi);
                Vector3 at = foot + Vector3.Up * high * part * (1 - 0.25f * leans * part) + way * high * leans * part * part + side * waves * Mathf.Sin(part * 9 + shift);
                Vector3 lean = (way * -0.7f + Vector3.Up * 0.8f + side * 0.35f * Mathf.Sin(part * 7 + shift)).Normalized();
                Color paint = low.Lerp(top, Mathf.Sqrt(part));
                int left = Point(at - side * wide / 2 * thin, lean, paint * 0.86f, from + high * part, 1), right = Point(at + side * wide / 2 * thin, lean, paint, from + high * part, 1);
                if (before >= 0) Four(before, before + 1, right, left);
                before = left;
            }
        }

        /// <summary>Something round, pressed and uneven. It is dark towards the ground.</summary>
        public void Lump(Vector3 middle, Vector3 half, int around, int rows, Color top, Color low, float uneven, float stuff)
        {
            float a = Any(0, 9), b = Any(0, 9);
            float Bump(Vector3 way) => 1 + uneven * (Mathf.Sin(way.X * 4 + a) * Mathf.Sin(way.Z * 4.6f + b) + 0.5f * Mathf.Sin(way.Y * 7 + a + way.X * 5));
            int first = _points.Count;
            for (int row = 0; row <= rows; row++)
                for (int n = 0; n < around; n++)
                {
                    float up = Mathf.Pi * 0.62f * row / rows, round = (n + 0.5f * (row % 2)) * Mathf.Tau / around; // not the lower side: nobody sees it
                    Vector3 way = new(Mathf.Sin(up) * Mathf.Cos(round), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round)), at = middle + way * half * Bump(way);
                    Point(at, way / half, low.Lerp(top, Mathf.SmoothStep(-0.35f, 0.75f, way.Y)), 0, stuff);
                }
            Grid(first, around, rows);
        }

        /// <summary>A stone: flat sides and edges that the sea has rounded.</summary>
        public void Stone(Vector3 middle, Vector3 half, int around, int rows, Color top, Color low)
        {
            Vector3[] cuts = [.. Enumerable.Range(0, 7).Select(_ => new Vector3(Any(-1, 1), Any(-0.2f, 1), Any(-1, 1)).Normalized())];
            float[] deep = [.. cuts.Select(_ => Any(0.68f, 0.9f))];
            int first = _points.Count;
            for (int row = 0; row <= rows; row++)
                for (int n = 0; n < around; n++)
                {
                    float up = Mathf.Pi * 0.64f * row / rows, round = (n + 0.5f * (row % 2)) * Mathf.Tau / around;
                    Vector3 way = new(Mathf.Sin(up) * Mathf.Cos(round), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(round)), lean = way;
                    float reach = 1;
                    for (int c = 0; c < cuts.Length; c++) if (way.Dot(cuts[c]) is > 0.05f and var toward && deep[c] / toward < reach) (reach, lean) = (deep[c] / toward, way.Lerp(cuts[c], 0.75f));
                    Point(middle + way * half * reach, lean / half, low.Lerp(top, Mathf.SmoothStep(-0.3f, 0.7f, way.Y)), 0, 0);
                }
            Grid(first, around, rows);
        }

        private void Grid(int first, int around, int rows)
        {
            for (int row = 0; row < rows; row++)
                for (int n = 0; n < around; n++)
                {
                    int next = (n + 1) % around, a = first + row * around + n, b = first + row * around + next, c = a + around, d = b + around;
                    if (row % 2 == 0) { Side(a, b, c); Side(b, d, c); } else { Side(a, b, d); Side(a, d, c); }
                }
        }

        public void Tube(Vector3[] way, float[] wide, int sides, Color low, Color top, float stuff)
        {
            int first = _points.Count;
            for (int n = 0; n < way.Length; n++)
            {
                Vector3 along = (way[Math.Min(n + 1, way.Length - 1)] - way[Math.Max(n - 1, 0)]).Normalized(), across = along.Cross(Mathf.Abs(along.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(), other = along.Cross(across);
                for (int s = 0; s < sides; s++)
                {
                    float round = s * Mathf.Tau / sides;
                    Vector3 lean = across * Mathf.Cos(round) + other * Mathf.Sin(round);
                    Point(way[n] + lean * wide[n], lean, low.Lerp(top, (float)n / (way.Length - 1)) * (0.8f + 0.2f * lean.Y), 0, stuff);
                }
            }
            for (int n = 0; n < way.Length - 1; n++)
                for (int s = 0; s < sides; s++) { int next = (s + 1) % sides, a = first + n * sides; Four(a + s, a + sides + s, a + sides + next, a + next); }
            int tip = Point(way[^1], way[^1] - way[^2], top * 0.9f, 0, stuff), last = first + (way.Length - 1) * sides;
            for (int s = 0; s < sides; s++) Side(last + s, tip, last + (s + 1) % sides);
        }

        /// <summary>A plate of coral: a little hollow, with a ragged pale edge, dark below.</summary>
        public void Plate(Vector3 middle, float wide, float hollow, int around, int rings, Color top, Color low, float ragged)
        {
            float shift = Any(0, 6);
            float Reach(int n) => wide * (1 + ragged * (Mathf.Sin(n * 2.1f + shift) + 0.6f * Mathf.Sin(n * 4.7f + shift)));
            foreach (bool above in (ReadOnlySpan<bool>)[true, false])
            {
                int heart = Point(middle + Vector3.Down * (above ? hollow * 0.6f : hollow * 0.6f + 0.16f), above ? Vector3.Up : Vector3.Down, above ? low.Lerp(top, 0.65f) : low * 0.6f, 0, 2), first = _points.Count;
                for (int ring = 1; ring <= rings; ring++)
                    for (int n = 0; n < around; n++)
                    {
                        float round = n * Mathf.Tau / around, part = (float)ring / rings, reach = Reach(n) * part;
                        float y = hollow * (part * part - 0.6f) + 0.03f * Mathf.Sin(n * 3.3f + ring) - (above ? 0 : 0.13f * (1 - part) + 0.035f);
                        Vector3 out_ = new(Mathf.Cos(round), 0, Mathf.Sin(round));
                        Point(middle + out_ * reach + Vector3.Up * y, above ? Vector3.Up - out_ * 0.35f * part + new Vector3(0.25f * Mathf.Sin(n * 2.7f + ring), 0, 0.25f * Mathf.Cos(n * 3.1f)) : Vector3.Down + out_ * 0.3f, above ? low.Lerp(top, 0.65f + 0.35f * part) * (ring == rings ? 1.22f : 1) : low * (0.5f + 0.4f * part), 0, 2);
                    }
                for (int n = 0; n < around; n++) Side(heart, first + n, first + (n + 1) % around);
                for (int ring = 0; ring < rings - 1; ring++) for (int n = 0; n < around; n++) { int next = (n + 1) % around, a = first + ring * around; Four(a + n, a + around + n, a + around + next, a + next); }
            }
        }

        /// <summary>A fan of thin twigs in one plane.</summary>
        public void Fan(Vector3 foot, float turn, float high, int twigs, bool fine, Color low, Color top)
        {
            Vector3 side = new(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            Tube([foot + Vector3.Down * 0.1f, foot + Vector3.Up * high * 0.22f], [0.055f, 0.04f], fine ? 5 : 3, low, low.Lerp(top, 0.3f), 2);
            Vector3 root = foot + Vector3.Up * high * 0.18f;
            for (int n = 0; n < twigs; n++)
            {
                float lean = Mathf.Lerp(-1.25f, 1.25f, (n + 0.5f) / twigs), reach = high * 0.82f * (0.72f + 0.28f * Mathf.Cos(lean)) * Any(0.9f, 1.05f);
                Vector3 Way(float part) => root + (side * Mathf.Sin(lean * (0.75f + 0.35f * part)) + Vector3.Up * Mathf.Cos(lean * (0.75f + 0.35f * part))) * reach * part;
                Flat([Way(0.05f), Way(0.35f), Way(0.7f), Way(1)], fine ? 0.045f : 0.11f, side, low, top);
                if (!fine) continue;
                for (int t = 0; t < 5; t++)
                {
                    Vector3 from = Way(0.3f + t * 0.14f), way = (Way(0.36f + t * 0.14f) - from).Normalized().Rotated(side.Cross(Vector3.Up).Normalized(), t % 2 == 0 ? 0.75f : -0.75f);
                    Flat([from, from + way * high * 0.17f], 0.028f, side, low.Lerp(top, 0.5f), top);
                }
            }
        }

        /// <summary>A band that is seen from the front, and bends a little in the current.</summary>
        private void Flat(Vector3[] way, float wide, Vector3 plane, Color low, Color top)
        {
            int before = -1;
            Vector3 front = plane.Cross(Vector3.Up).Normalized();
            for (int n = 0; n < way.Length; n++)
            {
                Vector3 along = (way[Math.Min(n + 1, way.Length - 1)] - way[Math.Max(n - 1, 0)]).Normalized(), across = along.Cross(front).Normalized();
                float part = (float)n / (way.Length - 1), half = wide / 2 * (1 - 0.6f * part);
                int left = Point(way[n] - across * half, front, low.Lerp(top, part), way[n].Y * 0.16f, 2), right = Point(way[n] + across * half, front, low.Lerp(top, part), way[n].Y * 0.16f, 2);
                if (before >= 0) Four(before, before + 1, right, left);
                before = left;
            }
        }

        public void Column(Vector3 foot, float wide, float high, Color top, Color low)
        {
            float turn = 0.26f;
            Vector3 At(int n, float y) => foot + new Vector3(Mathf.Cos(n * Mathf.Tau / 6 + turn) * wide, y, Mathf.Sin(n * Mathf.Tau / 6 + turn) * wide);
            float tilt = Any(-0.05f, 0.05f);
            for (int n = 0; n < 6; n++)
            {
                Vector3 lean = At(n, 0) + At(n + 1, 0) - 2 * foot;
                int a = Point(At(n, -0.3f), lean, low, 0, 0), b = Point(At(n + 1, -0.3f), lean, low, 0, 0), c = Point(At(n + 1, high + tilt * (n + 1)), lean, low.Lerp(top, 0.7f), 0, 0), d = Point(At(n, high + tilt * n), lean, low.Lerp(top, 0.7f), 0, 0);
                Four(a, b, c, d);
            }
            int heart = Point(foot + Vector3.Up * (high + tilt * 2.5f), Vector3.Up, top * 1.15f, 0, 0), first = _points.Count;
            for (int n = 0; n < 6; n++) Point(At(n, high + tilt * n), Vector3.Up, top, 0, 0);
            for (int n = 0; n < 6; n++) Side(heart, first + n, first + (n + 1) % 6);
        }

        public void Star(Vector3 middle, float reach, float turn, Color paint)
        {
            int heart = Point(middle + Vector3.Up * reach * 0.22f, Vector3.Up, paint * 1.2f, 0, 2), first = _points.Count;
            for (int n = 0; n < 10; n++)
            {
                float round = turn + n * Mathf.Tau / 10, far = n % 2 == 0 ? reach : reach * 0.36f;
                Point(middle + new Vector3(Mathf.Cos(round) * far, n % 2 == 0 ? -0.02f : 0, Mathf.Sin(round) * far), Vector3.Up + new Vector3(Mathf.Cos(round), 0, Mathf.Sin(round)) * 0.6f, paint * (n % 2 == 0 ? 0.95f : 0.7f), 0, 2);
            }
            for (int n = 0; n < 10; n++) Side(heart, first + n, first + (n + 1) % 10);
        }

        /// <summary>Something flat with a ragged edge that sinks into the ground.</summary>
        public void Mat(float reach, int around, Color heart, Color edge, float stuff)
        {
            int middle = Point(new Vector3(0, 0.16f, 0), Vector3.Up, heart, 0, stuff), first = _points.Count;
            for (int ring = 0; ring < 2; ring++)
                for (int n = 0; n < around; n++)
                {
                    float round = (n + 0.5f * ring) * Mathf.Tau / around, far = reach * (ring == 0 ? Any(0.5f, 0.68f) : Any(0.72f, 1.25f));
                    Vector3 way = new(Mathf.Cos(round), 0, Mathf.Sin(round));
                    Point(way * far + Vector3.Up * (ring == 0 ? Any(0.08f, 0.17f) : -0.05f), Vector3.Up + way * 0.4f + new Vector3(Any(-0.3f, 0.3f), 0, Any(-0.3f, 0.3f)), ring == 0 ? heart.Lerp(edge, Any(0, 0.7f)) : edge, 0, stuff);
                }
            for (int n = 0; n < around; n++)
            {
                int next = (n + 1) % around;
                Side(middle, first + n, first + next);
                Side(first + n, first + around + n, first + next);
                Side(first + next, first + around + n, first + around + next);
            }
        }

        public void Ring(Vector3 middle, float reach, float thick, int parts, Color paint, bool lies = false)
        {
            Vector3[] way = [.. Enumerable.Range(0, parts + 1).Select(n => n * Mathf.Tau / parts).Select(a => middle + (lies ? new Vector3(Mathf.Cos(a) * reach, 0, Mathf.Sin(a) * reach) : new Vector3(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach, 0)))];
            Tube(way, [.. way.Select(_ => thick)], 4, paint, paint, 0);
        }

        public void Box(Vector3 middle, Vector3 half, float turn, Color low, Color top)
        {
            var basis = new Basis(Vector3.Up, turn);
            foreach (Vector3 way in (ReadOnlySpan<Vector3>)[Vector3.Up, Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Forward])
            {
                Vector3 a = way.Y != 0 ? Vector3.Right : Vector3.Up, b = way.Cross(a);
                int Corner(int x, int y) => Point(middle + basis * ((way + a * x + b * y) * half), basis * way, low.Lerp(top, way.Y > 0 ? 1 : 0.35f), 0, 0);
                Four(Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1));
            }
        }

        public Mesh Mesh()
        {
            var lists = new Godot.Collections.Array();
            lists.Resize((int)Godot.Mesh.ArrayType.Max);
            lists[(int)Godot.Mesh.ArrayType.Vertex] = _points.ToArray();
            lists[(int)Godot.Mesh.ArrayType.Normal] = _leans.ToArray();
            lists[(int)Godot.Mesh.ArrayType.Color] = _paint.Select(p => new Color(Math.Clamp(p.R, 0, 1), Math.Clamp(p.G, 0, 1), Math.Clamp(p.B, 0, 1))).ToArray();
            lists[(int)Godot.Mesh.ArrayType.TexUV] = _about.ToArray();
            lists[(int)Godot.Mesh.ArrayType.Index] = _sides.ToArray();
            var mesh = new ArrayMesh();
            Handed.Surface(mesh, lists);
            return mesh;
        }
    }
}
