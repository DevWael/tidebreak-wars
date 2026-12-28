using Godot;

namespace TidebreakWars.Game;

// The small railway, 0.8 m between the rails; y = 0 is their top. And the cable car.
public static partial class LifeModels
{
    private static void Rail(LifeShape s, LifeKind kind)
    {
        switch (kind)
        {
            case LifeKind.Engine: Engine(s); break;
            case LifeKind.Wagon: Wagon(s); break;
            case LifeKind.Coach: Coach(s); break;
            case LifeKind.CableCar: CableCar(s); break;
            case LifeKind.Pylon: Pylon(s); break;
            case LifeKind.Halt: Halt(s); break;
        }
    }

    private static void Axles(LifeShape s, params float[] places)
    {
        foreach (float z in places) for (int side = -1; side <= 1; side += 2) Wheel(s, side * 0.40f, z, 0.32f, 0.10f, "9b9484");
    }

    /// <summary>Buffers and hooks at both ends.</summary>
    private static void Buffers(LifeShape s, float half)
    {
        s.Paint("4a4643");
        for (int end = -1; end <= 1; end += 2) s.Bar(new(0, 0.62f, end * (half - 0.05f)), new(0, 0.62f, end * (half + 0.16f)), 0.09f, 0.12f, 1, s.Few);
    }

    private static void Engine(LifeShape s)
    {
        // A small steam engine: its chimney ends at (0, 2.45, 1.75).
        s.Paint("4a4643").Box(new(0, 0.60f, 0), new(1.25f, 0.22f, 4.8f));
        Axles(s, 1.45f, 0.45f, -0.55f, -1.55f);
        int round = s.Fine ? 12 : 6;
        s.Paint("57544c").Tube([(new(0, 1.32f, 2.16f), 0.42f, 0.42f), (new(0, 1.32f, 1.30f), 0.46f, 0.46f), (new(0, 1.32f, -0.7f), 0.46f, 0.46f)], round, 1);
        s.Paint("3f3d3a").Bar(new(0, 1.32f, 2.14f), new(0, 1.32f, 2.24f), 0.40f, 0.34f, 1, round);
        // Dyed tanks on both sides, and the house of the driver.
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint(Dyed, 1).Box(new(side * 0.52f, 1.10f, 0.20f), new(0.34f, 0.76f, 1.9f), 0.92f, 0.98f);
            if (s.Fine) s.Paint("dcc58c").Box(new(side * 0.68f, 1.36f, 0.2f), new(0.03f, 0.035f, 1.7f)).Box(new(side * 0.69f, 0.86f, 0.2f), new(0.02f, 0.035f, 1.7f));
            s.Paint(Dyed, 1).Box(new(side * 0.68f, 1.20f, -1.50f), new(0.06f, 0.98f, 1.6f));
            s.Paint("dadada", 1).Box(new(side * 0.67f, 2.0f, -0.80f), new(0.07f, 0.66f, 0.20f)).Box(new(side * 0.67f, 2.0f, -2.20f), new(0.07f, 0.66f, 0.20f));
        }
        s.Paint(Dyed, 1).Quad(new(-0.7f, 2.32f, -0.72f), new(0.7f, 2.32f, -0.72f), new(0.7f, 0.72f, -0.72f), new(-0.7f, 0.72f, -0.72f)).Box(new(0, 1.15f, -2.28f), new(1.42f, 0.9f, 0.06f));
        Vector3[] Arch(float z) => [new(0, 2.56f, z), new(0.45f, 2.50f, z), new(0.82f, 2.32f, z)];
        s.Paint("5d5146").Skin([Arch(-0.45f), Arch(-2.55f)]);
        // Chimney, dome and lamps.
        s.Paint("3f3d3a").Up(0, 1.75f, [(1.70f, 0.17f, 0.17f), (1.85f, 0.12f, 0.12f), (2.28f, 0.13f, 0.13f), (2.34f, 0.18f, 0.18f), (2.45f, 0.17f, 0.17f)], 2);
        s.Paint("c7a55e").Up(0, 0.75f, [(1.70f, 0.22f, 0.22f), (1.92f, 0.20f, 0.20f), (2.04f, 0.09f, 0.09f)], 2);
        s.Paint(LampPaint, 0, 1.4f).Bar(new(0, 1.86f, 2.10f), new(0, 1.86f, 2.22f), 0.12f, 0.10f, 1, s.Fine ? 8 : 4);
        s.Paint("e9c98a", 0, 1).Quad(new(-0.5f, 2.2f, -0.71f), new(-0.2f, 2.2f, -0.71f), new(-0.2f, 1.9f, -0.71f), new(-0.5f, 1.9f, -0.71f)).Quad(new(0.2f, 2.2f, -0.71f), new(0.5f, 2.2f, -0.71f), new(0.5f, 1.9f, -0.71f), new(0.2f, 1.9f, -0.71f)).Paint(TailPaint, 0, -1).Box(new(0.5f, 1.0f, -2.33f), new(0.12f, 0.12f, 0.05f));
        Buffers(s, 2.45f);
        if (!s.Fine) return;
        s.Paint("c7a55e").Bar(new(0.16f, 1.76f, -0.4f), new(0.16f, 2.0f, -0.4f), 0.03f, 0.025f, 1, 5);
        foreach (float z in (ReadOnlySpan<float>)[1.35f, 1.9f]) s.Tube([(new(0, 1.32f, z + 0.03f), 0.472f, 0.472f), (new(0, 1.32f, z - 0.03f), 0.472f, 0.472f)], 12);
        s.Paint("3a3632").Ball(new(0, 1.50f, -2.0f), new(0.55f, 0.30f, 0.24f), 4, 7); // coal
        // The rod along the wheels, a hand rail, and the steam boxes.
        for (int side = -1; side <= 1; side += 2) s.Paint("a8a294").Box(new(side * 0.49f, 0.32f, -0.05f), new(0.03f, 0.06f, 2.7f)).Bar(new(side * 0.44f, 1.56f, 2.1f), new(side * 0.47f, 1.60f, -0.7f), 0.014f, 0.014f, 1, 4).Paint("4a4643").Box(new(side * 0.5f, 0.5f, 1.95f), new(0.26f, 0.28f, 0.62f), 0.9f);
        Standing(s, new(-0.25f, 0.71f, -1.45f), 0, "a8a488", 0, 0);
    }

    private static void Wagon(LifeShape s)
    {
        s.Paint("4a4643").Box(new(0, 0.60f, 0), new(1.2f, 0.16f, 3.3f));
        Axles(s, 1.05f, -1.05f);
        for (int side = -1; side <= 1; side += 2) Boards(s, new(side * 0.68f, 0.70f, 1.62f), new(side * 0.70f, 1.32f, 1.62f), new(0, 0, -3.24f), 3, 0.03f);
        Boards(s, new(-0.68f, 0.70f, 1.62f), new(-0.68f, 1.32f, 1.64f), new(1.36f, 0, 0), 3, 0.03f);
        Boards(s, new(-0.68f, 0.70f, -1.62f), new(-0.68f, 1.32f, -1.64f), new(1.36f, 0, 0), 3, 0.03f);
        // The load lies in two heaps.
        s.Paint("ffffff", 1).Ball(new(0, 1.10f, 0.72f), new(0.64f, 0.48f, 0.86f), 5, s.Fine ? 9 : 5).Paint("dedede", 1).Ball(new(0.03f, 1.10f, -0.70f), new(0.64f, 0.42f, 0.88f), 5, s.Fine ? 9 : 5);
        Buffers(s, 1.65f);
        s.Paint(TailPaint, 0, -1).Box(new(0.5f, 0.62f, -1.68f), new(0.1f, 0.1f, 0.04f));
    }

    private static void Coach(LifeShape s)
    {
        const float half = 2.7f;
        s.Paint("4a4643").Box(new(0, 0.60f, 0), new(1.2f, 0.18f, half * 2));
        Axles(s, 1.95f, 1.15f, -1.15f, -1.95f);
        // Dyed below, cream above, with a row of windows that shine.
        s.Paint(Dyed, 1).Box(new(0, 1.05f, 0), new(1.5f, 0.72f, half * 2 - 0.5f), 1.02f, 1);
        s.Paint("e9e0c8").Box(new(0, 1.80f, 0), new(1.5f, 0.80f, half * 2 - 0.5f), 0.98f, 1);
        s.Paint("55646a", 0, 1.1f);
        int windows = s.Fine ? 6 : 1;
        float room = (half * 2 - 0.7f) / windows;
        for (int side = -1; side <= 1; side += 2)
            for (int n = 0; n < windows; n++)
            {
                float z = (n - (windows - 1) / 2f) * room, w = room * (s.Fine ? 0.37f : 0.48f);
                s.Quad(new(side * 0.752f, 2.06f, z + w), new(side * 0.752f, 2.06f, z - w), new(side * 0.758f, 1.56f, z - w), new(side * 0.758f, 1.56f, z + w));
            }
        foreach (float end in (ReadOnlySpan<float>)[half - 0.245f, -half + 0.245f]) s.Quad(new(-0.5f, 2.02f, end), new(-0.15f, 2.02f, end), new(-0.15f, 1.58f, end), new(-0.5f, 1.58f, end)).Quad(new(0.15f, 2.02f, end), new(0.5f, 2.02f, end), new(0.5f, 1.58f, end), new(0.15f, 1.58f, end));
        Vector3[] Arch(float z) => s.Fine ? [new(0, 2.44f, z), new(0.45f, 2.38f, z), new(0.78f, 2.24f, z), new(0.82f, 2.17f, z)] : [new(0, 2.44f, z), new(0.80f, 2.18f, z)];
        s.Paint("75695a").Skin([Arch(half), Arch(-half)]).Paint("5a5044").Quad(new(-0.8f, 2.19f, half), new(0.8f, 2.19f, half), new(0.8f, 2.19f, -half), new(-0.8f, 2.19f, -half));
        Buffers(s, half);
        s.Paint(TailPaint, 0, -1).Box(new(0.6f, 0.9f, -half + 0.22f), new(0.1f, 0.12f, 0.05f)).Box(new(-0.6f, 0.9f, -half + 0.22f), new(0.1f, 0.12f, 0.05f));
        if (!s.Fine) return;
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint("dcc58c").Quad(new(side * 0.768f, 1.43f, 2.44f), new(side * 0.768f, 1.43f, -2.44f), new(side * 0.768f, 1.39f, -2.44f), new(side * 0.768f, 1.39f, 2.44f)).Paint("5a5044").Box(new(side * 0.72f, 0.50f, 0), new(0.16f, 0.04f, 4.6f));
            // Open platforms with rails at both ends.
            for (int end = -1; end <= 1; end += 2) s.Paint("55504a").Beam(new(side * 0.6f, 0.7f, end * 2.66f), new(side * 0.6f, 2.2f, end * 2.66f), 0.022f).Beam(new(side * 0.6f, 1.3f, end * 2.66f), new(side * 0.2f, 1.3f, end * 2.66f), 0.018f).Beam(new(side * 0.2f, 0.7f, end * 2.66f), new(side * 0.2f, 1.3f, end * 2.66f), 0.018f);
        }
        s.Paint("8a7e6b");
        foreach (float z in (ReadOnlySpan<float>)[1.5f, 0, -1.5f]) s.Box(new(0, 2.46f, z), new(0.22f, 0.12f, 0.34f), 0.8f, 0.8f);
    }

    private static void CableCar(LifeShape s)
    {
        // y = 0 is the rope. It rides along Z. Its floor is at -3.5.
        s.Paint("4f4d49").Box(new(0, 0.02f, 0), new(0.10f, 0.14f, 1.1f));
        for (int n = 0; n < (s.Fine ? 4 : 2); n++) { float z = s.Fine ? -0.45f + n * 0.3f : -0.4f + n * 0.8f; s.Bar(new(-0.06f, 0.09f, z), new(0.06f, 0.09f, z), 0.10f, 0.10f, 1, s.Fine ? 9 : 5); }
        s.Paint("6a665e").Tube([(new(0, 0, 0), 0.05f, 0.07f), (new(0.20f, -0.45f, 0), 0.045f, 0.06f), (new(0.14f, -1.15f, 0), 0.045f, 0.06f), (new(0, -1.55f, 0), 0.05f, 0.08f)], s.Few);
        // The cabin: dyed below, windows all round, a light roof.
        const float top = -1.62f, sill = -2.55f, low = -3.5f;
        Vector3[] Ring(float y, float w, float l) => s.Fine
            ? [new(0, y, l), new(w * 0.72f, y, l), new(w, y, l * 0.74f), new(w, y, 0), new(w, y, -l * 0.74f), new(w * 0.72f, y, -l), new(0, y, -l)]
            : [new(0, y, l), new(w, y, l * 0.8f), new(w, y, -l * 0.8f), new(0, y, -l)];
        s.Paint("ece4cf").Skin([Ring(top + 0.14f, 0, 0), Ring(top + 0.12f, 0.35f, 0.5f), Ring(top, 0.80f, 1.12f), Ring(top - 0.14f, 0.84f, 1.17f)]);
        s.Paint("54666c", 0, 1.1f).Skin([Ring(top - 0.14f, 0.80f, 1.12f), Ring(sill, 0.87f, 1.20f)]);
        s.Paint(Dyed, 1).Skin([Ring(sill, 0.89f, 1.22f), Ring(low + 0.25f, 0.87f, 1.18f), Ring(low, 0.70f, 0.98f)]).Paint("5a554c").Skin([Ring(low, 0.70f, 0.98f), Ring(low - 0.01f, 0, 0)]);
        if (!s.Fine) return;
        s.Paint("ece4cf").Skin([Ring(sill + 0.04f, 0.90f, 1.235f), Ring(sill - 0.06f, 0.90f, 1.235f)]);
        foreach (Vector3 post in Ring(0, 1, 1)[1..^1]) for (int side = -1; side <= 1; side += 2) s.Beam(new(side * post.X * 0.81f, top - 0.12f, post.Z * 1.13f), new(side * post.X * 0.88f, sill, post.Z * 1.21f), 0.03f);
        s.Paint("6f6b62").Beam(new(0.93f, low + 0.3f, 0.6f), new(0.93f, low + 0.3f, -0.6f), 0.025f).Beam(new(-0.93f, low + 0.3f, 0.6f), new(-0.93f, low + 0.3f, -0.6f), 0.025f);
    }

    private static void Pylon(LifeShape s)
    {
        // Four legs that lean together, crosses between them, and an arm at 12 m: the ropes lie at x = 1.6 and x = -1.6.
        const float foot = 1.05f, head = 0.28f, high = 11.6f;
        s.Paint("8f8f86");
        Vector3 Leg(int n, float up) { float w = Mathf.Lerp(foot, head, up / high); return new((n is 0 or 3 ? 1 : -1) * w, up, (n < 2 ? 1 : -1) * w); }
        for (int n = 0; n < 4; n++) s.Bar(Leg(n, 0), Leg(n, high), 0.075f, 0.055f, 1, s.Fine ? 4 : 3, 0);
        // A thin strip is enough for a brace.
        void Flat(Vector3 a, Vector3 b) { Vector3 across = (b - a).Cross((a + b) with { Y = 0 }).Normalized() * 0.035f; s.Quad(a - across, b - across, b + across, a + across); }
        int floors = s.Fine ? 6 : 3;
        float up = 0;
        for (int floor = 0; floor < floors; floor++)
        {
            float next = high * (1 - MathF.Pow(1 - (floor + 1f) / floors, 1.25f));
            for (int n = 0; n < 4; n++)
            {
                int m = (n + 1) % 4;
                Flat(Leg(n, up), Leg(m, next));
                if (s.Fine) { Flat(Leg(m, up), Leg(n, next)); Flat(Leg(n, next), Leg(m, next)); }
            }
            up = next;
        }
        s.Paint("7d7d75").Box(new(0, 11.75f, 0), new(3.9f, 0.18f, 0.32f));
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint("7d7d75").Beam(new(side * 0.25f, 11.0f, 0), new(side * 1.5f, 11.7f, 0), 0.05f);
            // The wheels on which the rope lies.
            for (int n = 0; n < (s.Fine ? 3 : 1); n++) { float z = s.Fine ? (n - 1) * 0.34f : 0; s.Paint("4f4d49").Bar(new(side * 1.6f - 0.05f, 11.87f, z), new(side * 1.6f + 0.05f, 11.87f, z), 0.13f, 0.13f, 1, s.Fine ? 8 : 4); }
            s.Paint("a8a294").Box(new(foot, 0.12f, side * foot), new(0.5f, 0.3f, 0.5f), 0.8f, 0.8f).Box(new(-foot, 0.12f, side * foot), new(0.5f, 0.3f, 0.5f), 0.8f, 0.8f);
        }
        s.Paint("f0d9a0", 0, 1.2f).Bar(new(0, 11.84f, 0), new(0, 12.02f, 0), 0.09f, 0.07f, 1, s.Few);
        if (!s.Fine) return;
        // A ladder.
        s.Paint("6f6f68").Beam(new(foot * 0.98f, 0.3f, 0.12f), new(head, high, 0.12f), 0.02f).Beam(new(foot * 0.98f, 0.3f, -0.12f), new(head, high, -0.12f), 0.02f);
        for (int n = 1; n < 24; n++) { float y = n * 0.47f, x = Mathf.Lerp(foot, head, y / high) + 0.005f; s.Quad(new(x, y + 0.02f, 0.12f), new(x, y + 0.02f, -0.12f), new(x, y - 0.02f, -0.12f), new(x, y - 0.02f, 0.12f)); }
    }

    private static void Halt(LifeShape s)
    {
        // A wooden platform of 7 m. The rails run along Z on its +X side, the wall is behind at -X.
        s.Paint("9b7e57").Box(new(0, 0.46f, 0), new(2.6f, 0.12f, 7.0f));
        s.Paint("6b5338");
        for (int n = 0; n < (s.Fine ? 5 : 2); n++) { float z = s.Fine ? -3.2f + n * 1.6f : -3 + n * 6; s.Box(new(1.1f, 0.2f, z), new(0.18f, 0.4f, 0.18f)).Box(new(-1.1f, 0.2f, z), new(0.18f, 0.4f, 0.18f)); }
        // The shelter: walls of boards, posts, and a roof that leans back.
        s.Paint("d8ccb0").Box(new(-1.12f, 1.55f, 0), new(0.08f, 2.1f, 3.8f)).Box(new(-0.72f, 1.55f, 1.88f), new(0.8f, 2.1f, 0.07f)).Box(new(-0.72f, 1.55f, -1.88f), new(0.8f, 2.1f, 0.07f));
        s.Paint("77603f").Beam(new(0.55f, 0.5f, 1.88f), new(0.55f, 2.95f, 1.88f), 0.07f).Beam(new(0.55f, 0.5f, -1.88f), new(0.55f, 2.95f, -1.88f), 0.07f);
        s.Paint("ffffff", 1).Quad(new(-1.5f, 2.55f, -2.3f), new(1.0f, 3.12f, -2.3f), new(1.0f, 3.12f, 2.3f), new(-1.5f, 2.55f, 2.3f)).Paint("7a6448").Quad(new(-1.5f, 2.47f, 2.3f), new(1.0f, 3.04f, 2.3f), new(1.0f, 3.04f, -2.3f), new(-1.5f, 2.47f, -2.3f)).Quad(new(1.0f, 3.12f, 2.3f), new(1.0f, 3.12f, -2.3f), new(1.0f, 3.02f, -2.3f), new(1.0f, 3.02f, 2.3f));
        s.Paint("8a6a48").Box(new(-0.82f, 0.95f, 0), new(0.45f, 0.06f, 2.6f));
        s.Paint("f0d9a0", 0, 1.5f).Bar(new(0.1f, 2.62f, 0), new(0.1f, 2.78f, 0), 0.12f, 0.07f, 1, s.Few);
        if (!s.Fine) return;
        s.Paint("745b3c");
        for (int n = 1; n < 12; n++) { float z = -3.5f + n * 0.583f; s.Quad(new(-1.3f, 0.523f, z - 0.014f), new(1.3f, 0.523f, z - 0.014f), new(1.3f, 0.523f, z + 0.014f), new(-1.3f, 0.523f, z + 0.014f)); }
        s.Paint("cfcfcf", 1);
        for (int n = 0; n < 9; n++) { float z = -2.24f + n * 0.56f; s.Quad(new(-1.5f, 2.558f, z - 0.03f), new(1.0f, 3.128f, z - 0.03f), new(1.0f, 3.128f, z + 0.03f), new(-1.5f, 2.558f, z + 0.03f)); }
        s.Paint("bcae90");
        for (int n = 1; n < 7; n++) { float z = -1.88f + n * 0.537f; s.Quad(new(-1.075f, 2.6f, z + 0.012f), new(-1.075f, 2.6f, z - 0.012f), new(-1.075f, 0.52f, z - 0.012f), new(-1.075f, 0.52f, z + 0.012f)); }
        s.Paint("6b5338").Box(new(-0.82f, 0.72f, 1.0f), new(0.36f, 0.42f, 0.08f)).Box(new(-0.82f, 0.72f, -1.0f), new(0.36f, 0.42f, 0.08f)).Beam(new(0.55f, 2.3f, 1.88f), new(0.0f, 2.86f, 1.88f), 0.04f).Beam(new(0.55f, 2.3f, -1.88f), new(0.0f, 2.86f, -1.88f), 0.04f);
        // Milk cans, a trunk and a crate wait for the train. A tub with flowers.
        s.Paint("a5a89f");
        foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(0.6f, 2.5f), (0.25f, 2.75f)]) s.Up(x, z, [(0.52f, 0.17f, 0.17f), (0.92f, 0.17f, 0.17f), (1.02f, 0.10f, 0.10f), (1.12f, 0.12f, 0.12f)], 2);
        s.Paint("7b5a3e").Box(new(-0.1f, 0.72f, -2.6f), new(0.8f, 0.4f, 0.5f)); Crate(s, new(-0.7f, 0.74f, -2.75f), new(0.5f, 0.44f, 0.5f));
        s.Paint("8a6a48").Up(-0.75f, 2.6f, [(0.52f, 0.24f, 0.24f), (0.86f, 0.30f, 0.30f)]).Paint("7f9156").Ball(new(-0.75f, 0.98f, 2.6f), new(0.34f, 0.24f, 0.34f), 4, 7).Paint("e0c08a").Ball(new(-0.65f, 1.16f, 2.7f), Vector3.One * 0.08f, 3, 5).Ball(new(-0.9f, 1.12f, 2.55f), Vector3.One * 0.08f, 3, 5).Ball(new(-0.7f, 1.14f, 2.42f), Vector3.One * 0.08f, 3, 5);
        s.Paint("8a6a48").Box(new(0, 0.28f, 3.65f), new(1.2f, 0.06f, 0.3f)).Box(new(0, 0.12f, 3.95f), new(1.2f, 0.06f, 0.3f)); // steps
    }
}
