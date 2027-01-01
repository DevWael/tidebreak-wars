using Godot;

namespace TidebreakWars.Game;

// The dragon of paper that flies over a Chinese squad: discs of painted paper on hoops of bamboo, one behind the other, with cloth between them.
public sealed partial class Companions
{
    private const float Cloth = 7;
    private const string Bamboo = "9c7c45", Ink = "2a1512", Cream = "cfc0a0";

    /// <summary>A round band around Z, seen from ahead. Paper on a hoop bends a little, so each band can lie deeper than the last.</summary>
    private static void Band(LifeShape s, float inner, float outer, float zIn, float zOut, int sides = 12)
    {
        Vector3 At(int n, float r, float z) { (float x, float y) = MathF.SinCos((n + 0.5f) * Mathf.Tau / sides); return new(x * r, y * r, z); }
        for (int n = 0; n < sides; n++)
            if (inner <= 0) s.Triangle(new(0, 0, zIn), At(n, outer, zOut), At(n + 1, outer, zOut));
            else s.Quad(At(n, inner, zIn), At(n, outer, zOut), At(n + 1, outer, zOut), At(n + 1, inner, zIn));
    }

    /// <summary>A feather at the end of a rod: it holds the disc upright in the wind.</summary>
    private static void Tuft(LifeShape s, Vector3 at, int side)
    {
        s.Paint(Cream, 0, Cloth).Triangle(at + new Vector3(-side * 0.10f, 0.06f, 0), at + new Vector3(side * 0.26f, 0.10f, -0.10f), at + new Vector3(0, -0.02f, 0));
        s.Paint(Ink, 0, Cloth).Triangle(at, at + new Vector3(side * 0.24f, -0.06f, -0.12f), at + new Vector3(-side * 0.08f, -0.09f, 0));
    }

    private static void DragonRing(LifeShape s)
    {
        s.Paint(Bamboo); Band(s, 0.575f, 0.625f, 0.05f, 0.03f); Band(s, 0.625f, 0.62f, 0.03f, -0.03f);
        s.Paint("ffffff", 1, Cloth); Band(s, 0.47f, 0.575f, 0.06f, 0.04f);
        s.Paint(Ink, 0, Cloth); Band(s, 0.43f, 0.47f, 0.07f, 0.06f);
        s.Paint("d8d8d8", 1, Cloth); Band(s, 0.24f, 0.43f, 0.10f, 0.07f);
        s.Paint(Cream, 0, Cloth); Band(s, 0.19f, 0.24f, 0.11f, 0.10f);
        s.Paint("8a8a8a", 1, Cloth); Band(s, 0, 0.19f, 0.12f, 0.11f);
        // Its back: the same paper in the shade, with the cross of bamboo that holds the hoop.
        s.Paint("a0a0a0", 1, Cloth); for (int n = 0; n < 12; n++) { (float x, float y) = MathF.SinCos((n + 0.5f) * Mathf.Tau / 12); (float u, float v) = MathF.SinCos((n + 1.5f) * Mathf.Tau / 12); s.Triangle(new(0, 0, 0), new(u * 0.61f, v * 0.61f, -0.02f), new(x * 0.61f, y * 0.61f, -0.02f)); }
        s.Paint(Bamboo).Bar(new(-1.02f, 0, -0.03f), new(1.02f, 0, -0.03f), 0.016f, 0.016f, 1, 4).Bar(new(0, -0.60f, -0.03f), new(0, 0.66f, -0.03f), 0.014f, 0.014f, 1, 4);
        // Strips of cloth go back to the next one, so that it is one long body, with a fin above.
        s.Paint("787878", 1, Cloth);
        for (int n = 0; n < 5; n++)
        {
            (float x, float y) = MathF.SinCos(n * Mathf.Tau / 5); (float u, float v) = MathF.SinCos(n * Mathf.Tau / 5 + 0.34f);
            s.Quad(new(x * 0.56f, y * 0.56f, -0.04f), new(u * 0.56f, v * 0.56f, -0.04f), new(u * 0.50f, v * 0.50f, -0.66f), new(x * 0.50f, y * 0.50f, -0.66f));
        }
        s.Paint("4f6b3a", 0, Cloth).Triangle(new(0, 0.60f, 0.06f), new(0, 0.94f, -0.26f), new(0, 0.58f, -0.16f)).Triangle(new(0, 0.58f, -0.16f), new(0, 0.80f, -0.52f), new(0, 0.52f, -0.50f));
        for (int side = -1; side <= 1; side += 2) Tuft(s, new(side * 1.0f, 0, -0.03f), side);
    }

    private static void DragonHead(LifeShape s)
    {
        const string red = "a82a20", gold = "b98832", green = "4f6b3a";
        s.Paint(red, 0, Cloth).Tube([(new(0, 0.02f, -0.50f), 0.56f, 0.52f), (new(0, 0.06f, -0.10f), 0.70f, 0.60f), (new(0, 0.08f, 0.30f), 0.62f, 0.50f), (new(0, 0.04f, 0.62f), 0.42f, 0.30f), (new(0, 0.05f, 1.02f), 0.38f, 0.20f), (new(0, 0.05f, 1.14f), 0.28f, 0.12f)], 10, 2);
        s.Paint(Ink, 0, Cloth).Box(new(0, -0.20f, 0.72f), new(0.52f, 0.14f, 0.66f)); // the dark of its mouth
        s.Paint("8f2018", 0, Cloth).Box(new(0, -0.20f, 1.02f), new(0.22f, 0.04f, 0.46f), 1, 0.9f); // its tongue
        s.Paint(gold, 0, Cloth).Bar(new(0, -0.30f, 0.05f), new(0, -0.38f, 1.04f), 0.34f, 0.24f, 0.30f, 8);
        s.Paint(Bamboo); // the hoops under the paper
        foreach ((float z, float y, float r) in (ReadOnlySpan<(float, float, float)>)[(-0.50f, 0.02f, 0.57f), (-0.10f, 0.06f, 0.70f), (0.30f, 0.08f, 0.62f)])
            for (int n = 0; n < 10; n++) { (float x, float h) = MathF.SinCos(n * Mathf.Tau / 10); (float u, float v) = MathF.SinCos((n + 1) * Mathf.Tau / 10); s.Bar(new(x * r, y + h * r * 0.87f, z), new(u * r, y + v * r * 0.87f, z), 0.022f, 0.022f, 1, 4, 0); }
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint(Cream, 0, Cloth);
            for (int n = 0; n < 4; n++) { float z = 1.04f - 0.15f * n; s.Triangle(new(side * 0.34f, -0.08f, z + 0.05f), new(side * 0.34f, -0.08f, z - 0.06f), new(side * 0.33f, n == 0 ? -0.30f : -0.19f, z)).Triangle(new(side * 0.27f, -0.31f, z - 0.02f), new(side * 0.27f, -0.31f, z - 0.12f), new(side * 0.28f, -0.20f, z - 0.07f)); }
            s.Ball(new(side * 0.33f, 0.44f, 0.38f), new(0.17f, 0.17f, 0.15f), 5, 8).Paint(Ink, 0, Metal).Ball(new(side * 0.36f, 0.46f, 0.49f), new(0.085f, 0.095f, 0.06f), 4, 7);
            s.Paint(green, 0, Cloth).Bar(new(side * 0.14f, 0.52f, 0.50f), new(side * 0.56f, 0.68f, 0.18f), 0.085f, 0.03f, 0.6f, 5); // a brow over the eye
            s.Paint(gold, 0, Cloth).Ball(new(side * 0.20f, 0.20f, 1.04f), new(0.12f, 0.10f, 0.13f), 4, 7).Paint(Ink, 0, Cloth).Ball(new(side * 0.20f, 0.20f, 1.14f), new(0.05f, 0.045f, 0.05f), 3, 5);
            // Horns with a fork, whiskers, and a mane of cloth.
            s.Paint(Cream, 0, 0).Bar(new(side * 0.24f, 0.56f, -0.06f), new(side * 0.42f, 0.98f, -0.46f), 0.065f, 0.042f, 1, 6).Bar(new(side * 0.42f, 0.98f, -0.46f), new(side * 0.46f, 1.12f, -0.92f), 0.042f, 0.010f, 1, 6).Bar(new(side * 0.38f, 0.88f, -0.36f), new(side * 0.62f, 1.16f, -0.38f), 0.034f, 0.010f, 1, 5);
            s.Paint(gold, 0, Cloth).Bar(new(side * 0.30f, 0.10f, 1.06f), new(side * 0.74f, 0.02f, 0.86f), 0.030f, 0.020f, 1, 4).Bar(new(side * 0.74f, 0.02f, 0.86f), new(side * 1.12f, 0.20f, 0.30f), 0.020f, 0.006f, 1, 4);
            for (int n = 0; n < 5; n++)
            {
                (float x, float y) = MathF.SinCos(0.35f + 0.50f * n);
                s.Paint(n % 2 == 0 ? green : gold, 0, Cloth).Triangle(new(side * x * 0.66f, 0.05f + y * 0.58f, -0.02f), new(side * x * 1.12f, 0.05f + y * 0.98f, -0.62f), new(side * Mathf.Sin(0.72f + 0.50f * n) * 0.64f, 0.05f + Mathf.Cos(0.72f + 0.50f * n) * 0.56f, -0.16f));
            }
        }
        for (int n = -2; n <= 2; n++) s.Paint(n % 2 == 0 ? Cream : green, 0, Cloth).Triangle(new(n * 0.09f - 0.05f, -0.40f, 0.94f), new(n * 0.09f + 0.05f, -0.40f, 0.94f), new(n * 0.12f, -0.82f + 0.06f * Math.Abs(n), 0.62f)); // its beard
    }
}
