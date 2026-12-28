using Godot;

namespace TidebreakWars.Game;

// Boats: y = 0 is the waterline, so on the sand they stand as much higher as they go deep (KeelOf).
public static partial class LifeModels
{
    /// <summary>How deep a boat goes, in m: so much higher does it lie on the sand.</summary>
    public static float KeelOf(LifeKind kind) => kind switch
    {
        LifeKind.Dinghy or LifeKind.DinghyEmpty or LifeKind.Skiff => 0.16f, LifeKind.Sailboat or LifeKind.SailboatEmpty => 0.42f, LifeKind.Longboat or LifeKind.LongboatEmpty or LifeKind.WeddingBoat => 0.26f, LifeKind.Smack or LifeKind.SmackEmpty => 0.95f, _ => 0,
    };

    /// <summary>How much higher than its waterline a boat is drawn, in m: the sea has waves and no hole for a boat, so it would show through the floor.</summary>
    public static float RideOf(LifeKind kind) => kind switch
    {
        LifeKind.Dinghy or LifeKind.DinghyEmpty or LifeKind.Skiff => 0.10f, LifeKind.Sailboat or LifeKind.SailboatEmpty => 0.26f, LifeKind.Longboat or LifeKind.LongboatEmpty => 0.18f, LifeKind.WeddingBoat => 0.34f, _ => 0,
    };

    private static void Boat(LifeShape s, LifeKind kind)
    {
        switch (kind)
        {
            case LifeKind.Dinghy: Dinghy(s, true); break;
            case LifeKind.DinghyEmpty: Dinghy(s, false); break;
            case LifeKind.Skiff: Skiff(s); break;
            case LifeKind.Sailboat: Sailboat(s, true); break;
            case LifeKind.SailboatEmpty: Sailboat(s, false); break;
            case LifeKind.Longboat: Longboat(s, true); break;
            case LifeKind.LongboatEmpty: Longboat(s, false); break;
            case LifeKind.WeddingBoat: WeddingBoat(s); break;
            case LifeKind.Smack: Smack(s, true); break;
            case LifeKind.SmackEmpty: Smack(s, false); break;
        }
    }

    /// <summary>One cross-section of a hull: half its width at the rail, the height of the rail, and of the keel.</summary>
    private readonly record struct Rib(float Z, float Wide, float Rail, float Keel);

    private static readonly Vector3 Mirror = new(-1, 1, 1);

    /// <summary>A hull in bands of colour, with an inside and a rail.</summary>
    /// <param name="bands">From the rail to the keel: up to which share of the way down each colour goes.</param>
    /// <param name="full">How round the hull is below: 0.5 a V, 1 a box.</param>
    /// <param name="deck">How far below the rail the deck or the inner bottom lies.</param>
    private static void Hull(LifeShape s, Rib[] ribs, (float To, string Colour, float Dye)[] bands, float full, string rail, string inside, string floor, float deck, float railThick = 0.035f)
    {
        if (!s.Fine && ribs.Length > 5) ribs = [ribs[0], ribs[ribs.Length / 3], ribs[ribs.Length * 2 / 3], ribs[^2], ribs[^1]];
        // Down the side: 0 the rail, 1 the keel.
        Vector3 Side(Rib r, float down)
        {
            float knee = 0.70f + 0.27f * full, bend = down < 0.55f ? Mathf.Lerp(1, knee, down / 0.55f) : knee * (1 - MathF.Pow((down - 0.55f) / 0.45f, 0.8f + full));
            return new(r.Wide * bend, Mathf.Lerp(r.Rail, r.Keel, down < 0.55f ? down * 1.25f : 0.6875f + (down - 0.55f) * 0.6944f), r.Z);
        }
        float from = 0;
        foreach ((float to, string colour, float dye) in bands)
        {
            s.Paint(colour, dye);
            int steps = !s.Fine ? to >= 1 ? 2 : 1 : Math.Max(1, (int)MathF.Round((to - from) / 0.2f));
            float first = from;
            s.Skin([.. ribs.Select(r => Enumerable.Range(0, steps + 1).Select(n => Side(r, Mathf.Lerp(first, to, n / (float)steps))).ToArray())]);
            // The flat back.
            for (int n = 0; n < steps && ribs[0].Wide > 0.02f; n++)
            {
                Vector3 a = Side(ribs[0], Mathf.Lerp(from, to, n / (float)steps)), b = Side(ribs[0], Mathf.Lerp(from, to, (n + 1f) / steps));
                s.Quad(a, a * Mirror, b * Mirror, b);
            }
            from = to;
        }
        // The inside is a little smaller, down to its floor.
        static Vector3 Inner(Vector3 at, float by) => new(Math.Max(0, at.X - by), at.Y, at.Z);
        Vector3 Floor(Rib r) { float down = Math.Clamp(deck / Math.Max(0.01f, r.Rail - r.Keel) / 1.25f, 0.05f, 0.9f); return Inner(Side(r, down), 0.045f) with { Y = r.Rail - deck }; }
        s.Paint(inside).Skin([.. ribs.Select(r => new[] { Inner(Side(r, 0), 0.03f), Floor(r) })]);
        s.Paint(floor);
        for (int n = 0; n < ribs.Length - 1; n++) { Vector3 a = Floor(ribs[n]), b = Floor(ribs[n + 1]); s.Quad(a * Mirror, a, b, b * Mirror); }
        // The rail: a flat board on the edge that stands out a little on both sides.
        s.Paint(rail);
        for (int n = 0; n < ribs.Length - 1; n++)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = Side(ribs[n], 0), b = Side(ribs[n + 1], 0), wa = new(railThick, 0, 0), wb = b.X < railThick ? new(railThick * 0.3f, 0, 0) : wa, lift = new(0, 0.02f, 0), drop = new(0, -railThick * 1.3f, 0);
                Vector3 P(Vector3 at) => at * new Vector3(side, 1, 1);
                if (side > 0) s.Quad(P(b - wb * 1.4f + lift), P(a - wa * 1.4f + lift), P(a + wa + lift), P(b + wb + lift));
                else s.Quad(P(b + wb + lift), P(a + wa + lift), P(a - wa * 1.4f + lift), P(b - wb * 1.4f + lift));
                if (!s.Fine) continue;
                if (side > 0) s.Quad(P(b + wb + lift), P(a + wa + lift), P(a + wa + drop), P(b + wb + drop));
                else s.Quad(P(a + wa + lift), P(b + wb + lift), P(b + wb + drop), P(a + wa + drop));
            }
        if (ribs[0].Wide > 0.02f && s.Fine) { Vector3 a = Side(ribs[0], 0); s.Box(a with { X = 0, Y = a.Y + 0.005f }, new(a.X * 2 + 0.04f, 0.06f, 0.07f)); }
    }

    /// <summary>A seat across the boat.</summary>
    private static void Thwart(LifeShape s, float z, float y, float half)
    {
        if (s.Fine) s.Box(new(0, y, z), new(half * 2, 0.045f, 0.24f));
        else s.Quad(new(-half, y, z - 0.12f), new(half, y, z - 0.12f), new(half, y, z + 0.12f), new(-half, y, z + 0.12f));
    }

    /// <summary>A person who stands in a boat or beside a machine: a whole small person who does not move.</summary>
    private static void Standing(LifeShape s, Vector3 place, float turn, string shirt, float dye, int hat, string trousers = "5d5a48")
    {
        s.Part(LifePart.Still).In(place, turn);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint(trousers).Bar(new(side * 0.09f, 0.94f, 0), new(side * 0.12f, 0.05f, 0), 0.1f, 0.06f, 1, s.Few, 0);
            if (s.Fine) s.Paint("39403a").Box(new(side * 0.12f, 0.05f, 0.04f), new(0.11f, 0.1f, 0.26f), 0.8f, 0.8f);
        }
        s.Out();
        Sitting(s, place + new Vector3(0, 0.90f, 0), turn, shirt, dye, hat, 0.36f, 0.16f, false);
    }

    private static readonly Rib[] Small = [new(-1.75f, 0.52f, 0.50f, -0.06f), new(-1.1f, 0.66f, 0.44f, -0.14f), new(-0.3f, 0.73f, 0.42f, -0.16f), new(0.5f, 0.69f, 0.45f, -0.16f), new(1.2f, 0.50f, 0.54f, -0.12f), new(1.7f, 0.25f, 0.64f, 0.0f), new(1.95f, 0.02f, 0.72f, 0.16f)];

    private static void Oar(LifeShape s, Vector3 blade, Vector3 grip)
    {
        s.Paint("c9ad7c").Bar(blade, grip, 0.022f, 0.022f, 1, s.Few);
        if (s.Fine) s.Tube([(blade + new Vector3(0, 0, 0.05f), 0.05f, 0.012f), (blade + (blade - grip) * 0.2f, 0.075f, 0.012f)], 5, 3);
    }

    private static void Dinghy(LifeShape s, bool people)
    {
        Hull(s, Small, [(0.17f, "e9e9e9", 1), (0.5f, "e8dfc8", 0), (1, "7d6e58", 0)], 0.62f, "7a5a3a", "a88b62", "8f7350", 0.36f);
        s.Paint("a5835a");
        Thwart(s, -1.15f, 0.30f, 0.60f); Thwart(s, 0.15f, 0.30f, 0.66f); Thwart(s, 1.1f, 0.36f, 0.46f);
        // The outboard engine, tipped up when nobody is there.
        s.In(new Transform3D(new Basis(Vector3.Right, people ? 0 : 0.95f), new(0, 0.56f, -1.80f)));
        s.Paint("5c625c").Tube([(new(0, 0.34f, -0.18f), 0.09f, 0.11f), (new(0, 0.32f, 0.0f), 0.115f, 0.15f), (new(0, 0.26f, 0.14f), 0.07f, 0.09f)], s.Fine ? 7 : 4, 3).Paint("8b9088").Bar(new(0, 0.18f, -0.06f), new(0, -0.72f, -0.12f), 0.055f, 0.035f, 1, s.Few);
        if (s.Fine) s.Paint("3a3c39").Bar(new(0, 0.22f, 0.12f), new(0.04f, 0.26f, 0.52f), 0.02f, 0.016f, 1, 5).Paint("8b9088").Quad(new(0, -0.5f, -0.04f), new(0, -0.5f, -0.26f), new(0, -0.75f, -0.2f), new(0, -0.75f, -0.08f));
        s.Out();
        // Oars along the boat, a net and a basket.
        Oar(s, new(0.42f, 0.46f, -0.95f), new(0.36f, 0.52f, 1.15f));
        if (s.Fine) Oar(s, new(-0.42f, 0.46f, -0.80f), new(-0.34f, 0.52f, 1.2f));
        s.Paint("5f7268").Ball(new(-0.04f, 0.18f, 0.66f), new(0.36f, 0.17f, 0.28f), 4, s.Few);
        Basket(s, new(0.22f, 0.08f, -0.35f), 0.19f, 0.24f, "b99a63", "aab4b4");
        if (s.Fine) { s.Paint("d9a55c").Ball(new(-0.28f, 0.27f, 0.62f), Vector3.One * 0.06f, 3, 6).Ball(new(0.12f, 0.33f, 0.76f), Vector3.One * 0.06f, 3, 6); s.Paint("cbbb94").Hoop(new(0.02f, 0.62f, 1.55f), 0.1f, 0.06f, 0.05f, 8); }
        if (people) { Sitting(s, new(-0.08f, 0.33f, -1.14f), 0.15f, "c9b368", 0, 0, 0.38f, 0.22f); Sitting(s, new(0.04f, 0.33f, 0.12f), Mathf.Pi, Dyed, 1, 1, 0.42f, 0.18f); }
    }

    private static void Skiff(LifeShape s)
    {
        Rib[] ribs = [.. Small.Select(r => r with { Z = r.Z * 0.86f, Wide = r.Wide * 0.9f })];
        Hull(s, ribs, [(0.16f, "f0f0f0", 1), (0.5f, "cfcfcf", 1), (1, "6b6153", 0)], 0.62f, "8b6a45", "9c8058", "86694a", 0.36f);
        s.Paint("a5835a");
        Thwart(s, -0.98f, 0.30f, 0.54f); Thwart(s, 0.12f, 0.30f, 0.60f); Thwart(s, 0.95f, 0.36f, 0.42f);
        Oar(s, new(0.30f, 0.36f, -1.0f), new(0.14f, 0.44f, 1.0f));
        Oar(s, new(-0.22f, 0.36f, -1.0f), new(0.02f, 0.44f, 1.02f));
        if (!s.Fine) return;
        s.Paint("cbbb94").Ball(new(0.05f, 0.16f, 0.55f), new(0.22f, 0.07f, 0.2f), 3, 7).Paint("8f9a92").Bar(new(-0.25f, 0.06f, -0.45f), new(-0.25f, 0.30f, -0.45f), 0.11f, 0.13f, 1, 8);
        // Ribs inside.
        s.Paint("75593a");
        foreach (float z in (ReadOnlySpan<float>)[-0.6f, -0.25f, 0.45f, 0.72f]) for (int side = -1; side <= 1; side += 2) s.Bar(new(side * 0.595f, 0.42f, z), new(side * 0.52f, 0.09f, z), 0.018f, 0.018f, 1, 4);
    }

    private static void Sailboat(LifeShape s, bool people)
    {
        // An open lugger of 7 m: tarred below, with a light band under the rail. The sail stands to the left of the mast.
        Rib[] ribs = [new(-3.35f, 0.50f, 0.92f, 0.02f), new(-2.6f, 0.90f, 0.80f, -0.30f), new(-1.3f, 1.14f, 0.70f, -0.42f), new(0.1f, 1.18f, 0.68f, -0.42f), new(1.5f, 1.02f, 0.76f, -0.38f), new(2.6f, 0.62f, 0.94f, -0.22f), new(3.2f, 0.28f, 1.08f, 0.0f), new(3.5f, 0.02f, 1.18f, 0.3f)];
        Hull(s, ribs, [(0.15f, "e6dcc2", 0), (0.42f, "4d4a42", 0), (1, "6e5a48", 0)], 0.7f, "8b6a45", "96794f", "80633f", 0.62f, 0.045f);
        s.Paint("a5835a");
        Thwart(s, -2.3f, 0.42f, 0.90f); Thwart(s, -0.6f, 0.36f, 1.08f); Thwart(s, 1.0f, 0.38f, 1.04f);
        s.Paint("9b7a50").Bar(new(0, 0.05f, 1.0f), new(0, 5.6f, 0.82f), 0.075f, 0.045f, 1, s.Few, s.Fine ? 2 : 0);
        if (people)
        {
            // The sail is full: a skin that bends to the left between the yard and its lower edge.
            Vector3 throat = new(0.10f, 4.15f, 1.35f), peak = new(0.34f, 5.95f, -0.95f), tack = new(0.10f, 1.10f, 1.55f), clew = new(0.62f, 1.25f, -2.25f);
            int high = s.Fine ? 6 : 2, wide = s.Fine ? 5 : 2;
            Vector3 On(float down, float back) { Vector3 at = throat.Lerp(peak, back).Lerp(tack.Lerp(clew, back), down); at.X += 0.62f * Mathf.Sin(Mathf.Pi * (0.1f + 0.8f * back)) * Mathf.Sin(Mathf.Pi * (0.16f + 0.7f * down)); return at; }
            for (int band = 0; band < high; band++)
            {
                // Its cloths have different tones.
                s.Paint((band % 3) switch { 0 => "f4f4f4", 1 => "e2e2e2", _ => "ececec" }, 1);
                float a = band / (float)high, b = (band + 1f) / high;
                s.Skin([.. Enumerable.Range(0, wide + 1).Select(n => new[] { On(a, n / (float)wide), On(b, n / (float)wide) })], false);
            }
            s.Paint("9b7a50").Bar(throat + new Vector3(0, 0, 0.2f), peak + new Vector3(0.01f, 0.05f, -0.12f), 0.05f, 0.03f, 1, s.Few);
            if (s.Fine) s.Paint("c9bc9c").Bar(clew, new(0.5f, 0.86f, -2.7f), 0.012f, 0.012f, 1, 3, 0);
        }
        else
        {
            // The sail is rolled around its yard and lies along the boat.
            s.Paint("f0f0f0", 1).Tube([(new(0.18f, 0.98f, 2.0f), 0.04f, 0.04f), (new(0.15f, 0.96f, 1.2f), 0.15f, 0.14f), (new(0.12f, 0.95f, -0.8f), 0.18f, 0.16f), (new(0.1f, 0.99f, -2.3f), 0.05f, 0.05f)], s.Fine ? 7 : 4, 3);
            if (s.Fine) { s.Paint("7d6545"); foreach (float z in (ReadOnlySpan<float>)[1.1f, 0.3f, -0.5f, -1.2f]) s.Tube([(new(0.135f, 0.955f, z + 0.03f), 0.19f, 0.175f), (new(0.135f, 0.955f, z - 0.03f), 0.19f, 0.175f)], 7); }
        }
        if (s.Fine)
        {
            s.Paint("bfb18f");
            foreach (Vector3 foot in (ReadOnlySpan<Vector3>)[new(1.0f, 0.74f, 0.5f), new(-1.0f, 0.74f, 0.5f), new(0, 1.12f, 3.35f)]) s.Bar(foot, new(0, 5.3f, 0.83f), 0.011f, 0.011f, 1, 3, 0);
            s.Paint("8b6a45").Bar(new(0, 0.95f, -3.4f), new(0, 1.05f, -2.55f), 0.03f, 0.025f, 1, 5).Paint("5c4a36").Quad(new(0, 0.98f, -3.36f), new(0, 0.98f, -3.7f), new(0, -0.3f, -3.75f), new(0, -0.3f, -3.25f));
            Basket(s, new(0.45f, 0.06f, -0.05f), 0.24f, 0.3f, "b99a63", "aab4b4"); Basket(s, new(-0.35f, 0.06f, 0.15f), 0.24f, 0.3f, "a88a56", "9caaa9");
            s.Paint("d9a55c").Ball(new(1.2f, 0.42f, -1.6f), new(0.10f, 0.14f, 0.12f), 4, 6).Ball(new(-1.22f, 0.40f, 0.4f), new(0.10f, 0.14f, 0.12f), 4, 6);
            s.Paint("f0d9a0", 0, 1.2f).Bar(new(0, 2.5f, 1.05f), new(0, 2.68f, 1.05f), 0.06f, 0.05f, 1, 6); // a lamp at the mast
        }
        s.Paint("5f7268").Ball(new(0, 0.26f, -1.45f), new(0.62f, 0.26f, 0.48f), 4, s.Few);
        if (people) { Sitting(s, new(-0.12f, 0.45f, -2.28f), 0, "b3a78c", 0, 0, 0.3f, 0.3f); Sitting(s, new(-0.5f, 0.40f, 0.98f), -0.5f, "cdbf9c", 0, 2, 0.38f, 0.2f); }
    }

    private static void Longboat(LifeShape s, bool people)
    {
        // Slim, with a high bow, a small roof, and a motor on a long pole.
        Rib[] ribs = [new(-4.3f, 0.36f, 0.66f, 0.10f), new(-3.5f, 0.60f, 0.50f, -0.12f), new(-1.8f, 0.76f, 0.42f, -0.25f), new(0.3f, 0.78f, 0.42f, -0.26f), new(2.2f, 0.66f, 0.55f, -0.22f), new(3.6f, 0.38f, 0.90f, -0.02f), new(4.5f, 0.17f, 1.45f, 0.45f), new(5.0f, 0.03f, 2.05f, 1.35f)];
        Hull(s, ribs, [(0.18f, "f0f0f0", 1), (0.34f, "e6d6b0", 0), (1, "7e5b3c", 0)], 0.62f, "a27a4a", "a4814f", "8f6e44", 0.42f, 0.04f);
        foreach (float z in (ReadOnlySpan<float>)[-2.9f, -1.6f, -0.3f, 1.0f, 2.3f]) if (s.Fine || z is -2.9f or 2.3f) Thwart(s.Paint("b08d5c"), z, 0.30f + (z > 2 ? 0.08f : 0), z > 2 ? 0.58f : 0.68f);
        // The roof: a light cloth over bows.
        s.Paint("6e5438");
        foreach (float z in (ReadOnlySpan<float>)[-1.9f, -0.5f, 0.9f]) if (s.Fine || z != -0.5f) for (int side = -1; side <= 1; side += 2) s.Bar(new(side * 0.70f, 0.42f, z), new(side * 0.68f, 1.62f, z), 0.022f, 0.022f, 1, s.Fine ? 4 : 3, 0);
        Vector3[] Bow(float z) => s.Fine ? [new(0, 1.90f, z), new(0.40f, 1.83f, z), new(0.70f, 1.66f, z), new(0.78f, 1.54f, z)] : [new(0, 1.90f, z), new(0.76f, 1.58f, z)];
        s.Paint("e4d8ba").Skin([Bow(-2.15f), Bow(1.15f)]);
        if (s.Fine) s.Paint("a9b08a").Skin([[new(0.70f, 1.667f, -2.16f), new(0.787f, 1.535f, -2.16f)], [new(0.70f, 1.667f, 1.16f), new(0.787f, 1.535f, 1.16f)]]);
        // The motor and its long shaft. When nobody is there it is tipped out of the water.
        float tip = people ? -0.22f : 0.72f;
        s.Paint("6a675f").Box(new(0, 0.98f, -4.05f), new(0.28f, 0.26f, 0.46f), 0.8f, 0.85f).Paint("8f8b80").Bar(new(0, 0.92f, -4.25f), new(0, tip, -6.4f), 0.03f, 0.022f, 1, s.Few);
        if (s.Fine)
        {
            s.Paint("4a4842").Bar(new(0, 1.0f, -3.85f), new(0.05f, 1.02f, -3.1f), 0.022f, 0.018f, 1, 5).Bar(new(0, 0.6f, -4.1f), new(0, 0.9f, -4.05f), 0.04f, 0.04f, 1, 5).Bar(new(0.1f, 1.08f, -4.1f), new(0.16f, 1.34f, -4.2f), 0.03f, 0.03f, 1, 6).Paint("b09a5a").Box(new(0, tip, -6.42f), new(0.22f, 0.05f, 0.03f));
            // A rope around the bow, and a folded net behind it.
            s.Paint("cdbb92").Tube([(new(0, 1.05f, 4.30f), 0.245f, 0.05f), (new(0, 1.12f, 4.42f), 0.235f, 0.05f)], 6);
            s.Paint("5f7268").Ball(new(0, 0.62f, 3.05f), new(0.34f, 0.20f, 0.42f), 4, 7);
        }
        Basket(s, new(0.2f, 0.02f, 1.65f), 0.27f, 0.32f, "bb9a5e", "a5a758"); Basket(s, new(-0.25f, 0.02f, 0.35f), 0.26f, 0.3f, "c3a468", "cf9a54");
        s.Paint("f0d9a0", 0, 1.2f).Bar(new(0, 1.60f, 1.0f), new(0, 1.76f, 1.0f), 0.06f, 0.05f, 1, s.Few);
        if (people) { Standing(s, new(-0.05f, 0.12f, -3.25f), 0, "a8a37e", 0, 1); Sitting(s, new(0.12f, 0.33f, -0.3f), 0, "d3c4a4", 0, 1, 0.3f, 0.12f); }
    }

    private static void Smack(LifeShape s, bool people)
    {
        // A decked cutter of 11 m with a wheelhouse behind and its nets on a boom.
        Rib[] ribs = [new(-5.2f, 0.95f, 1.45f, 0.10f), new(-4.4f, 1.45f, 1.28f, -0.55f), new(-2.6f, 1.75f, 1.12f, -0.90f), new(-0.4f, 1.82f, 1.10f, -0.95f), new(1.8f, 1.66f, 1.28f, -0.90f), new(3.6f, 1.18f, 1.66f, -0.72f), new(4.8f, 0.62f, 2.02f, -0.30f), new(5.6f, 0.04f, 2.34f, 0.5f)];
        Hull(s, ribs, [(0.10f, "ece5d2", 0), (0.38f, "dcdcdc", 1), (0.43f, "ece5d2", 0), (1, "6d4a3a", 0)], 0.78f, "7d5f40", "b5a27c", "9a7f58", 0.42f, 0.07f);
        // The wheelhouse: cream boards, windows that shine at night, and a roof.
        s.Paint("ebe4d0").Box(new(0, 1.55f, -2.75f), new(1.7f, 1.7f, 1.9f), 0.96f, 0.96f);
        s.Paint("4f6066", 0, 1);
        const float glassUp = 2.30f, glassLow = 1.86f;
        for (int n = -1; n <= 1; n++) s.Quad(new(n * 0.54f - 0.22f, glassUp, -1.825f), new(n * 0.54f + 0.22f, glassUp, -1.825f), new(n * 0.54f + 0.22f, glassLow, -1.805f), new(n * 0.54f - 0.22f, glassLow, -1.805f));
        for (int side = -1; side <= 1; side += 2)
            foreach (float z in (ReadOnlySpan<float>)[-2.3f, -3.1f]) s.Quad(new(side * 0.830f, glassUp, z + 0.28f), new(side * 0.830f, glassUp, z - 0.28f), new(side * 0.844f, glassLow, z - 0.28f), new(side * 0.844f, glassLow, z + 0.28f));
        s.Paint("8a6f4e").Box(new(0, 2.44f, -2.72f), new(1.95f, 0.10f, 2.2f), 0.94f, 0.94f);
        // The mast with its boom and a lamp on top, and a lower one behind.
        s.Paint("b28f5e").Bar(new(0, 0.8f, 0.9f), new(0, 6.3f, 0.75f), 0.10f, 0.06f, 1, s.Few).Bar(new(0, 1.6f, -3.85f), new(0, 4.7f, -3.9f), 0.055f, 0.035f, 1, s.Few).Bar(new(0, 2.0f, 0.95f), new(0, 4.0f, 3.9f), 0.06f, 0.045f, 1, s.Few);
        s.Paint("f0d9a0", 0, 1.6f).Bar(new(0, 6.3f, 0.75f), new(0, 6.5f, 0.75f), 0.09f, 0.07f, 1, s.Few).Paint("f0d9a0", 0, 1.2f).Bar(new(0, 2.5f, -1.66f), new(0, 2.68f, -1.66f), 0.1f, 0.08f, 1, s.Few);
        // The net hangs to dry on the boom, and more of it lies in a heap.
        int folds = s.Fine ? 9 : 3;
        for (int n = 0; n < folds; n++)
        {
            // In folds along the boom, longest in the middle.
            Vector3 On(int at) => new Vector3(0, 2.12f, 1.12f).Lerp(new(0, 3.90f, 3.75f), at / (float)folds);
            Vector3 Low(int at) => On(at) + new Vector3(at % 2 == 0 ? 0.13f : -0.13f, -0.35f - 0.95f * MathF.Sin(Mathf.Pi * (at + 0.6f) / (folds + 1.2f)), 0.05f);
            s.Paint(n % 2 == 0 ? "5f7268" : "6d8175").Quad(On(n), On(n + 1), Low(n + 1), Low(n));
            if (s.Fine) s.Paint("d9a55c").Ball(Low(n), Vector3.One * 0.07f, 3, 5);
        }
        s.Paint("6f8377").Ball(new(0.55f, 0.86f, 0.0f), new(0.62f, 0.42f, 0.75f), 4, s.Fine ? 8 : 5);
        s.Paint("8a6f4e").Box(new(-0.15f, 0.92f, -0.55f), new(0.9f, 0.26f, 0.9f), 0.95f, 0.95f);
        if (s.Fine)
        {
            s.Paint("d9a55c");
            foreach (Vector3 at in (ReadOnlySpan<Vector3>)[new(0.4f, 1.28f, 0.1f), new(0.8f, 1.2f, -0.25f), new(0.62f, 1.22f, 0.45f)]) s.Ball(at, Vector3.One * 0.10f, 3, 6);
            // Fish boxes, the winch, the pipe.
            Crate(s, new(-0.95f, 0.88f, 0.75f), new(0.7f, 0.3f, 0.45f), "b39364"); Crate(s, new(-0.95f, 1.19f, 0.75f), new(0.7f, 0.3f, 0.45f)); Crate(s, new(-1.0f, 0.86f, -0.4f), new(0.45f, 0.3f, 0.7f), "b39364");
            s.Paint("5d5f58").Bar(new(-0.45f, 1.1f, 1.6f), new(0.45f, 1.1f, 1.6f), 0.18f, 0.18f, 1, 9).Box(new(-0.5f, 0.95f, 1.6f), new(0.1f, 0.6f, 0.4f)).Box(new(0.5f, 0.95f, 1.6f), new(0.1f, 0.6f, 0.4f));
            s.Paint("4b4a45").Bar(new(0.55f, 2.45f, -3.35f), new(0.55f, 3.2f, -3.4f), 0.09f, 0.09f, 1, 8);
            // Ropes.
            s.Paint("b7a98a");
            foreach (Vector3 foot in (ReadOnlySpan<Vector3>)[new(1.7f, 1.2f, 0.2f), new(-1.7f, 1.2f, 0.2f), new(0, 2.36f, 5.5f), new(0, 4.6f, -3.9f), new(0, 4.0f, 3.9f)]) s.Bar(foot, new(0, 6.1f, 0.76f), 0.016f, 0.016f, 1, 3, 0);
            // Fenders of old rope, a ring at the wheelhouse, a door, the rudder.
            s.Paint("8d7d60"); foreach (float z in (ReadOnlySpan<float>)[-2.4f, 0.9f]) for (int side = -1; side <= 1; side += 2) s.Bar(new(side * 1.90f, 1.0f, z), new(side * 1.88f, 0.45f, z), 0.10f, 0.10f, 1, 6);
            s.Paint("d6925c").Hoop(new(0.90f, 1.45f, -2.7f), 0.26f, 0.15f, 0.07f, 12).Paint("7d6243").Quad(new(0.3f, 2.2f, -3.685f), new(-0.3f, 2.2f, -3.685f), new(-0.3f, 0.9f, -3.715f), new(0.3f, 0.9f, -3.715f));
            s.Paint("6d4a3a").Quad(new(0, 0.6f, -5.2f), new(0, 0.6f, -5.6f), new(0, -0.9f, -5.55f), new(0, -0.9f, -4.7f));
        }
        if (people) { Standing(s, new(-0.35f, 0.72f, 0.15f), 0.9f, "cbb368", 0, 2); Standing(s, new(0.5f, 1.02f, 3.0f), 2.7f, "a7a48c", 0, 0); }
    }
}
