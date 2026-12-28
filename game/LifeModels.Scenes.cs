using Godot;

namespace TidebreakWars.Game;

// What one finds by chance: see LifeView.Scenes.cs. For the animals of the sea y = 0 is the middle of the body, for the tail of the whale the water.
public static partial class LifeModels
{
    private static void Seal(LifeShape s)
    {
        // It lies on its belly, with the head up. y = 0 is the ground.
        s.Paint("7f7a72", 1).Tube([(new(0, 0.10f, -0.95f), 0.06f, 0.04f), (new(0, 0.15f, -0.70f), 0.15f, 0.12f), (new(0, 0.25f, -0.15f), 0.29f, 0.25f), (new(0, 0.30f, 0.30f), 0.27f, 0.26f), (new(0, 0.42f, 0.62f), 0.17f, 0.17f), (new(0, 0.52f, 0.78f), 0.12f, 0.12f)], s.Fine ? 8 : 5, 3);
        s.Ball(new(0, 0.56f, 0.86f), new(0.125f, 0.115f, 0.15f), 0, s.Fine ? 8 : 5);
        s.Paint("a9a398", 1).Ball(new(0, 0.52f, 0.98f), new(0.07f, 0.055f, 0.06f), 3, 5);
        s.Paint("5f5a53", 1);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Triangle(new(side * 0.22f, 0.14f, 0.35f), new(side * 0.52f, 0.02f, 0.12f), new(side * 0.24f, 0.10f, 0.10f)); // the fins it stands on
            s.Triangle(new(side * 0.03f, 0.10f, -0.90f), new(side * 0.20f, 0.09f, -1.22f), new(side * 0.02f, 0.10f, -1.12f));
            if (s.Fine) s.Paint("1c1917").Ball(new(side * 0.085f, 0.60f, 0.94f), Vector3.One * 0.024f, 3, 4).Paint("5f5a53", 1);
        }
        if (s.Fine) { s.Paint("1c1917").Ball(new(0, 0.545f, 1.035f), new(0.022f, 0.016f, 0.015f), 3, 4); s.Paint("645f57", 1); foreach ((float x, float y, float z) in (ReadOnlySpan<(float, float, float)>)[(0.12f, 0.47f, -0.05f), (-0.15f, 0.45f, 0.15f), (0.05f, 0.52f, 0.2f), (-0.05f, 0.40f, -0.35f)]) s.Ball(new(x, y, z), new(0.05f, 0.02f, 0.06f), 3, 5); }
    }

    private static void Dolphin(LifeShape s)
    {
        int round = s.Fine ? 9 : 5;
        s.Paint("5d6b75").Tube([(new(0, 0, -1.25f), 0.05f, 0.09f), (new(0, 0.03f, -0.75f), 0.13f, 0.17f), (new(0, 0.05f, -0.1f), 0.25f, 0.28f), (new(0, 0.04f, 0.45f), 0.24f, 0.26f), (new(0, 0.02f, 0.85f), 0.15f, 0.17f)], round, 3);
        s.Paint("6d7a83").Bar(new(0, -0.03f, 0.88f), new(0, -0.05f, 1.18f), 0.06f, 0.04f, 1, s.Few);
        s.Paint("cdd3d4").Ball(new(0, -0.10f, 0.25f), new(0.20f, 0.17f, 0.72f), 0, round);
        s.Paint("4a5760").Triangle(new(0, 0.28f, 0.10f), new(0, 0.62f, -0.30f), new(0, 0.26f, -0.32f)); // the fin on its back
        for (int side = -1; side <= 1; side += 2)
        {
            s.Triangle(new(side * 0.20f, -0.05f, 0.42f), new(side * 0.55f, -0.22f, 0.08f), new(side * 0.20f, -0.08f, 0.20f));
            s.Triangle(new(0, 0, -1.10f), new(side * 0.40f, 0.02f, -1.48f), new(0, 0, -1.32f));
            if (s.Fine) s.Paint("1b1d20").Ball(new(side * 0.155f, 0.05f, 0.76f), Vector3.One * 0.022f, 3, 4).Paint("4a5760");
        }
    }

    private static void Whale(LifeShape s)
    {
        // 14 m long. From above it must never look like a submarine: long white arms, a broad pale head with knobs, a waist, and a wide tail.
        int round = s.Fine ? 12 : 6;
        s.Paint("5b6f7c").Tube([(new(0, 0.30f, -6.6f), 0.20f, 0.22f), (new(0, 0.25f, -5.0f), 0.42f, 0.50f), (new(0, 0.12f, -2.8f), 1.05f, 1.10f), (new(0, 0, 0.2f), 1.75f, 1.55f), (new(0, -0.02f, 2.6f), 1.95f, 1.45f), (new(0, -0.10f, 4.8f), 1.55f, 1.05f), (new(0, -0.18f, 6.2f), 1.00f, 0.65f), (new(0, -0.2f, 6.9f), 0.45f, 0.30f)], round, 3);
        s.Paint("dfe5e4").Ball(new(0, -0.55f, 3.6f), new(1.85f, 0.95f, 3.5f), 0, round); // the pale throat shows as a rim around the head
        s.Paint("4a5c68").Skin([[new(0.02f, 1.22f, -1.4f), new(0.14f, 1.02f, -1.4f)], [new(0.02f, 1.60f, -2.5f), new(0.10f, 1.00f, -2.3f)], [new(0.01f, 1.00f, -3.1f), new(0.02f, 0.94f, -3.1f)]]);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 P(float x, float y, float z) => new(side * x, y, z);
            s.Paint("eef2f0").Quad(P(1.55f, 0.35f, 3.3f), P(3.2f, 0.45f, 2.5f), P(3.0f, 0.42f, 1.6f), P(1.6f, 0.32f, 1.9f)).Quad(P(3.2f, 0.45f, 2.5f), P(5.0f, 0.38f, 0.7f), P(4.7f, 0.36f, 0.3f), P(3.0f, 0.42f, 1.6f));
            s.Paint("4a5c68").Quad(P(0, 0.42f, -6.2f), P(1.4f, 0.48f, -6.9f), P(1.5f, 0.46f, -7.8f), P(0, 0.42f, -7.1f)).Triangle(P(1.4f, 0.48f, -6.9f), P(2.9f, 0.44f, -8.3f), P(1.5f, 0.46f, -7.8f));
        }
        s.Paint("8fa0a9"); // knobs on the head
        foreach ((float x, float y, float z) in s.Fine ? (ReadOnlySpan<(float, float, float)>)[(0, 0.52f, 6.0f), (0.42f, 0.66f, 5.4f), (-0.42f, 0.66f, 5.4f), (0, 0.92f, 5.0f), (0.7f, 0.86f, 4.5f), (-0.7f, 0.86f, 4.5f), (0, 1.12f, 4.3f)] : [(0, 0.80f, 5.2f)]) s.Ball(new(x, y, z), Vector3.One * 0.17f, 3, 5);
        if (s.Fine) s.Paint("2b343a").Ball(new(0.10f, 1.40f, 3.2f), new(0.08f, 0.05f, 0.24f), 3, 5).Ball(new(-0.10f, 1.40f, 3.2f), new(0.08f, 0.05f, 0.24f), 3, 5);
    }

    /// <summary>The tail of the whale as it stands out of the water before a deep dive.</summary>
    private static void Fluke(LifeShape s)
    {
        s.Paint("3f4a52").Tube([(new(0, -2.2f, 0.5f), 0.55f, 0.75f), (new(0, 0.2f, 0.15f), 0.36f, 0.5f), (new(0, 1.7f, 0), 0.20f, 0.26f)], s.Fine ? 9 : 5, 2);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 root = new(0, 1.35f, 0.06f), notch = new(0, 2.15f, 0), tip = new(side * 2.35f, 2.75f, -0.35f), front = new(side * 1.2f, 1.75f, 0.10f), back = new(side * 1.25f, 2.55f, -0.12f), lift = new(0, 0, 0.09f);
            s.Paint("343e45").Quad(root + lift, front + lift, back + lift, notch + lift).Triangle(front + lift, tip, back + lift);
            s.Paint("d3d8d6").Quad(notch - lift, back - lift, front - lift, root - lift).Paint("4a555d").Triangle(back - lift, tip, front - lift); // pale below, and every one has its own pattern
        }
    }

    private static void WeddingBoat(LifeShape s)
    {
        Rib[] ribs = [new(-4.3f, 0.36f, 0.66f, 0.10f), new(-3.5f, 0.66f, 0.50f, -0.12f), new(-1.8f, 0.86f, 0.42f, -0.25f), new(0.3f, 0.90f, 0.42f, -0.26f), new(2.2f, 0.74f, 0.55f, -0.22f), new(3.6f, 0.38f, 0.90f, -0.02f), new(4.5f, 0.17f, 1.45f, 0.45f), new(5.0f, 0.03f, 2.05f, 1.35f)];
        Hull(s, ribs, [(0.18f, "f4ecd8", 0), (0.40f, "e2b04a", 0), (1, "7e5b3c", 0)], 0.62f, "c99a4e", "a4814f", "9a7850", 0.42f, 0.05f);
        // A light roof with a garland at its edge.
        s.Paint("8a6a44");
        foreach (float z in (ReadOnlySpan<float>)[-1.5f, 1.3f]) for (int side = -1; side <= 1; side += 2) s.Bar(new(side * 0.80f, 0.42f, z), new(side * 0.80f, 1.85f, z), 0.03f, 0.03f, 1, s.Few, 0);
        Vector3[] Bow(float z) => s.Fine ? [new(0, 2.25f, z), new(0.45f, 2.14f, z), new(0.90f, 1.84f, z)] : [new(0, 2.25f, z), new(0.90f, 1.84f, z)];
        s.Paint("f6efe0").Skin([Bow(-1.75f), Bow(1.55f)]);
        string[] blossoms = ["f0a040", "f7f2e6", "e58aa8", "f4c95a"];
        int many = s.Fine ? 9 : 3;
        for (int side = -1; side <= 1; side += 2)
            for (int n = 0; n < many; n++)
            {
                float u = (n + 0.5f) / many;
                s.Paint(blossoms[n % 4]).Ball(new(side * 0.93f, 1.80f - 0.16f * Mathf.Abs(Mathf.Sin(u * Mathf.Pi * 3)), Mathf.Lerp(-1.75f, 1.55f, u)), Vector3.One * (s.Fine ? 0.10f : 0.17f), 3, s.Fine ? 5 : 4);
            }
        // Flowers around the bow, and a white ribbon that flies from it.
        for (int n = 0; n < (s.Fine ? 6 : 2); n++) s.Paint(blossoms[(n + 1) % 4]).Ball(new(0.24f * Mathf.Sin(n * 1.05f), 1.30f + 0.20f * Mathf.Cos(n * 1.05f), 4.42f), Vector3.One * 0.12f, 3, 5);
        s.Part(LifePart.Cloth, new(0, 1.95f, 0)).Paint("fbf7ee").Quad(new(-0.02f, 1.95f, 4.95f), new(0.02f, 1.95f, 4.95f), new(0.10f, 1.05f, 4.80f), new(-0.10f, 1.05f, 4.80f)).Part(LifePart.Still);
        // The two of them under the roof, and their guests.
        Sitting(s, new(0.24f, 0.42f, 0.35f), 0, "fbf8f0", 0, 4, 0.25f, 0.25f, true, "f4efe4");
        Sitting(s, new(-0.24f, 0.42f, 0.35f), 0, "e9d8b0", 0, 2, 0.25f, 0.25f, true, "cdb98e");
        if (s.Fine) s.Paint("f7f2e6").Ball(new(0.24f, 1.24f, 0.30f), new(0.15f, 0.10f, 0.15f), 3, 6);
        Sitting(s, new(0.30f, 0.38f, -2.3f), -0.35f, "8f9b57", 0, 1, 0.38f, 0.62f, s.Fine);
        Sitting(s, new(-0.25f, 0.46f, 2.35f), 2.7f, "c98a5a", 0, 0, 0.38f, 0.62f, s.Fine);
        if (!s.Fine) return;
        Sitting(s, new(0, 0.62f, -3.55f), 0, "b8a184", 0, 1, 0.3f, 0.2f, false);
        // Lanterns under the roof.
        s.Paint("f3c878", 0, 1.4f);
        foreach (float z in (ReadOnlySpan<float>)[-1.7f, 1.5f]) s.Ball(new(0, 2.02f, z), new(0.10f, 0.13f, 0.10f), 4, 6);
    }

    private static void Easel(LifeShape s)
    {
        s.Paint(Wood);
        foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(0.38f, 0.10f), (-0.38f, 0.10f), (0, -0.55f)]) s.Bar(new(x, 0, z), new(x * 0.12f, 1.75f, -0.10f), 0.03f, 0.025f, 1, s.Few, 0);
        s.Bar(new(-0.40f, 0.78f, 0.04f), new(0.40f, 0.78f, 0.04f), 0.03f, 0.03f, 1, s.Few);
        // The picture looks to +Z: sky, sea, sand, and one small sail.
        void Band(float from, float to, string colour) { Vector3 P(float x, float y) => new(x, y, 0.07f - (y - 0.8f) * 0.10f); s.Paint(colour).Quad(P(-0.42f, to), P(0.42f, to), P(0.42f, from), P(-0.42f, from)); }
        Band(0.80f, 0.96f, "d9c08a"); Band(0.96f, 1.18f, "4f8f94"); Band(1.18f, 1.46f, "bcd3d6");
        s.Paint("f6efe0").Triangle(new(0.05f, 1.30f, 0.045f), new(0.20f, 1.10f, 0.06f), new(0.04f, 1.10f, 0.06f));
        s.Paint("cbb891").Quad(new(-0.43f, 0.79f, 0.05f), new(0.43f, 0.79f, 0.05f), new(0.43f, 1.47f, -0.02f), new(-0.43f, 1.47f, -0.02f));
    }

    private static void Campfire(LifeShape s)
    {
        int stones = s.Fine ? 9 : 5;
        for (int n = 0; n < stones; n++) { (float sin, float cos) = MathF.SinCos(n * Mathf.Tau / stones); s.Paint(n % 2 == 0 ? "77736b" : "8b867c").Ball(new(sin * 0.62f, 0.06f, cos * 0.62f), new(0.15f, 0.12f, 0.13f), 3, 5); }
        s.Paint("4a3a2c");
        for (int n = 0; n < 4; n++) { (float sin, float cos) = MathF.SinCos(n * 1.57f + 0.4f); s.Bar(new(sin * 0.45f, 0.05f, cos * 0.45f), new(-sin * 0.05f, 0.42f, -cos * 0.05f), 0.06f, 0.05f, 1, s.Few); }
        // Logs to sit on.
        s.Paint("7d6447").Bar(new(-1.0f, 0.20f, -2.1f), new(1.0f, 0.20f, -2.0f), 0.19f, 0.17f, 1, s.Fine ? 7 : 4).Bar(new(2.0f, 0.20f, -0.8f), new(2.1f, 0.20f, 1.0f), 0.18f, 0.18f, 1, s.Fine ? 7 : 4);
    }
}
