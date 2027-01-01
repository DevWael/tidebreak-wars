using Godot;

namespace TidebreakWars.Game;

// Things that stand around where people live and work.
public static partial class LifeModels
{
    private static void Thing(LifeShape s, LifeKind kind)
    {
        switch (kind)
        {
            case LifeKind.Washing: Washing(s); break;
            case LifeKind.Stall: Stall(s); break;
            case LifeKind.Nets: Nets(s); break;
            case LifeKind.FishRack: FishRack(s); break;
            case LifeKind.Woodpile: Woodpile(s); break;
            case LifeKind.Hay: Hay(s); break;
            case LifeKind.Baskets: Baskets(s); break;
            case LifeKind.CrabPots: CrabPots(s); break;
            case LifeKind.Well: Well(s); break;
            case LifeKind.Bench: Bench(s); break;
            case LifeKind.Hive: Hive(s); break;
            case LifeKind.FieldKitchen: FieldKitchen(s); break;
            case LifeKind.ToolCart: ToolCart(s); break;
            case LifeKind.WeldSet: WeldSet(s); break;
            case LifeKind.CrateStack: CrateStack(s); break;
            case LifeKind.LampPost: LampPost(s); break;
            case LifeKind.Fence: Fence(s); break;
            case LifeKind.Scarecrow: Scarecrow(s); break;
            case LifeKind.Kite: Kite(s); break;
            case LifeKind.KiteLine: s.Paint("e9e2cf").Quad(new(-0.035f, 0, 0), new(0.035f, 0, 0), new(0.035f, 0, 1), new(-0.035f, 0, 1)); break; // 1 m along Z: whoever draws it stretches it
            case LifeKind.Easel: Easel(s); break;
            // A door that stands open: what is dark behind it, and its leaf. Both 1 m wide and high: whoever draws them stretches them.
            case LifeKind.Doorway: s.Paint("15110d", 0, 0.5f).Quad(new(-0.5f, 1, 0), new(0.5f, 1, 0), new(0.5f, 0, 0), new(-0.5f, 0, 0)); break;
            case LifeKind.DoorLeaf: s.Paint("ffffff", 1).Box(new(0.5f, 0.5f, 0), new(1, 1, 0.05f)); break;
            case LifeKind.Lantern: s.Paint("4f4a40").Up(0, 0, [(0.16f, 0.20f, 0.20f), (0.34f, 0.03f, 0.03f)], 2).Paint("f6e3b0", 0, 2).Up(0, 0, [(-0.16f, 0.10f, 0.10f), (0.16f, 0.14f, 0.14f)], 1); break;
            case LifeKind.Broom: s.Paint("9a7a50").Bar(new(0, 1.25f, 0.05f), new(0, 0.28f, 0.62f), 0.022f, 0.022f, 1, s.Few).Paint("c9a860").Tube([(new(0, 0.32f, 0.60f), 0.05f, 0.05f), (new(0, 0.02f, 0.82f), 0.20f, 0.07f)], s.Few, 2); break;
            case LifeKind.Campfire: Campfire(s); break;
        }
    }

    /// <summary>A cloth in the X-Y plane, in strips so that it can wave. It hangs from its upper edge.</summary>
    /// <param name="line">The four corners in turn: upper left, upper right, lower right, lower left, as (x, y).</param>
    private static void Hanging(LifeShape s, float z, Vector2 a, Vector2 b, Vector2 c, Vector2 d, int wide = 3, int high = 3)
    {
        if (!s.Fine) (wide, high) = (1, 1);
        Vector3 At(int x, int y) { Vector2 p = a.Lerp(b, x / (float)wide).Lerp(d.Lerp(c, x / (float)wide), y / (float)high); return new(p.X, p.Y, z); }
        for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) s.Quad(At(x, y), At(x + 1, y), At(x + 1, y + 1), At(x, y + 1));
    }

    private static void Washing(LifeShape s)
    {
        // The line runs along X from -2.5 to 2.5 and hangs through a little.
        const float up = 1.95f;
        static float Line(float x) => up - 0.16f * (1 - x * x / 6.25f);
        foreach (float x in (ReadOnlySpan<float>)[-2.5f, 2.5f])
        {
            s.Paint("8a6a48").Bar(new(x, -0.1f, 0), new(x, up + 0.12f, 0), 0.05f, 0.04f, 1, s.Few, 2);
            if (s.Fine) s.Beam(new(x, up, -0.32f), new(x, up, 0.32f), 0.025f).Beam(new(x * 1.25f, 0, 0), new(x, 1.3f, 0), 0.02f);
        }
        s.Paint("d9d0b8");
        for (int n = 0; n < (s.Fine ? 6 : 2); n++) { float step = s.Fine ? 5f / 6 : 2.5f, a = -2.5f + n * step, b = a + step; s.Bar(new(a, Line(a), 0), new(b, Line(b), 0), 0.009f, 0.009f, 1, 3, 0); }
        // A sheet, a shirt, trousers, a towel and a child's dress.
        void Cloth(string colour, float y) => s.Part(LifePart.Cloth, new(0, y, 0)).Paint(colour);
        Cloth("efe9da", Line(-1.7f));
        Hanging(s, 0, new(-2.2f, Line(-2.2f)), new(-1.15f, Line(-1.15f)), new(-1.17f, 0.72f), new(-2.18f, 0.76f), 4, 4);
        Cloth("b9a98a", Line(-0.6f));
        float l = Line(-0.6f);
        Hanging(s, 0, new(-0.88f, l), new(-0.42f, l), new(-0.42f, l - 0.72f), new(-0.88f, l - 0.72f));
        if (s.Fine) { Hanging(s, 0, new(-1.05f, l - 0.02f), new(-0.88f, l), new(-0.88f, l - 0.17f), new(-1.10f, l - 0.44f), 1, 2); Hanging(s, 0, new(-0.42f, l), new(-0.25f, l - 0.02f), new(-0.20f, l - 0.44f), new(-0.42f, l - 0.17f), 1, 2); s.Paint("8f8064").Quad(new(-0.67f, l, 0.012f), new(-0.63f, l, 0.012f), new(-0.63f, l - 0.7f, 0.012f), new(-0.67f, l - 0.7f, 0.012f)); }
        l = Line(0.3f);
        Cloth("7f8a78", l);
        Hanging(s, 0, new(0.08f, l), new(0.50f, l), new(0.51f, l - 0.32f), new(0.07f, l - 0.32f), 2, 1);
        Hanging(s, 0, new(0.07f, l - 0.32f), new(0.28f, l - 0.32f), new(0.25f, l - 0.95f), new(0.09f, l - 0.95f), 1, 3);
        Hanging(s, 0, new(0.30f, l - 0.32f), new(0.51f, l - 0.32f), new(0.49f, l - 0.95f), new(0.33f, l - 0.95f), 1, 3);
        l = Line(1.0f);
        Cloth("d8b98c", l);
        Hanging(s, 0, new(0.76f, l), new(1.24f, l), new(1.24f, l - 0.78f), new(0.76f, l - 0.78f));
        if (s.Fine) s.Paint("efe6d0").Quad(new(0.76f, l - 0.60f, 0.01f), new(1.24f, l - 0.60f, 0.01f), new(1.24f, l - 0.68f, 0.01f), new(0.76f, l - 0.68f, 0.01f)).Quad(new(1.24f, l - 0.60f, -0.01f), new(0.76f, l - 0.60f, -0.01f), new(0.76f, l - 0.68f, -0.01f), new(1.24f, l - 0.68f, -0.01f));
        l = Line(1.8f);
        Cloth("c9927a", l);
        Hanging(s, 0, new(1.62f, l), new(1.94f, l), new(1.93f, l - 0.34f), new(1.63f, l - 0.34f), 2, 1);
        Hanging(s, 0, new(1.63f, l - 0.34f), new(1.93f, l - 0.34f), new(2.06f, l - 0.84f), new(1.50f, l - 0.84f), 3, 2);
        // The basket below.
        if (s.Fine) { s.Part(LifePart.Still); Basket(s, new(0.9f, 0, 0.55f), 0.26f, 0.26f, "b99a63", "e6decb"); }
    }

    private static void Stall(LifeShape s)
    {
        // The seller stands at z = -0.9 and looks along +Z. 2.6 m wide.
        s.Paint("8a6a48");
        foreach (float x in (ReadOnlySpan<float>)[-1.25f, 1.25f]) s.Beam(new(x, 0, 0.55f), new(x, 2.05f, 0.55f), 0.04f).Beam(new(x, 0, -0.55f), new(x, 2.45f, -0.55f), 0.04f);
        s.Paint("a5835a").Box(new(0, 0.80f, 0.15f), new(2.5f, 0.06f, 1.0f));
        s.Paint("b99c70").Quad(new(-1.22f, 0.80f, 0.64f), new(1.22f, 0.80f, 0.64f), new(1.22f, 0.12f, 0.62f), new(-1.22f, 0.12f, 0.62f));
        // The awning in cream and the colour of the one, with a hem that waves.
        int stripes = s.Fine ? 8 : 4;
        for (int n = 0; n < stripes; n++)
        {
            float a = -1.45f + n * 2.9f / stripes, b = a + 2.9f / stripes;
            s.Part(LifePart.Still).Paint(n % 2 == 0 ? "efe6d0" : Dyed, n % 2);
            s.Quad(new(a, 2.5f, -0.75f), new(b, 2.5f, -0.75f), new(b, 1.98f, 0.95f), new(a, 1.98f, 0.95f));
            s.Part(LifePart.Cloth, new(0, 1.98f, 0));
            if (s.Fine) s.Quad(new(a, 1.98f, 0.95f), new(b, 1.98f, 0.95f), new(b - 0.03f, 1.76f, 0.97f), new(a + 0.03f, 1.76f, 0.97f));
        }
        s.Part(LifePart.Still);
        // Trays with fruit and fish.
        (float X, string Colour)[] goods = [(-0.98f, "c98d45"), (-0.49f, "8f9e52"), (0, "b9684c"), (0.49f, "d8bb62"), (0.98f, "a9b4b4")];
        foreach ((float x, string colour) in goods)
        {
            if (s.Fine) s.Paint("8c6f4b").Box(new(x, 0.89f, 0.22f), new(0.44f, 0.12f, 0.72f), 1.05f, 1.03f);
            s.Paint(colour);
            if (!s.Fine) { s.Box(new(x, 0.90f, 0.22f), new(0.46f, 0.16f, 0.72f), 0.8f, 0.85f); continue; }
            if (x > 0.9f) for (int n = 0; n < 4; n++) s.Tube([(new(x - 0.17f, 0.965f, 0.02f + n * 0.14f), 0.02f, 0.02f), (new(x - 0.04f, 0.975f, 0.02f + n * 0.14f), 0.05f, 0.045f), (new(x + 0.12f, 0.965f, 0.02f + n * 0.14f), 0.02f, 0.015f)], 4);
            else for (int n = 0; n < 6; n++) s.Ball(new(x - 0.105f + n % 2 * 0.21f, 0.97f, 0.0f + n / 2 * 0.22f), new(0.10f, 0.075f, 0.105f), 3, 5);
        }
        if (!s.Fine) return;
        Basket(s, new(-0.85f, 0, 1.05f), 0.25f, 0.28f, "b99a63", "93a05a"); Basket(s, new(-0.25f, 0, 1.10f), 0.22f, 0.24f, "c4a66e", "cf9a54");
        s.Paint("c9b98f").Bar(new(0.8f, 2.3f, -0.4f), new(0.8f, 1.75f, -0.4f), 0.012f, 0.012f, 1, 3).Ball(new(0.8f, 1.68f, -0.4f), new(0.10f, 0.16f, 0.10f), 3, 6);
        s.Paint("f0d9a0", 0, 1.3f).Bar(new(0, 1.98f, 0.35f), new(0, 2.12f, 0.35f), 0.09f, 0.05f, 1, 6);
    }

    private static void Nets(LifeShape s)
    {
        // Nets dry over a rail between three poles, along X. 5 m.
        foreach (float x in (ReadOnlySpan<float>)[-2.4f, 0, 2.4f]) s.Paint("7f6446").Bar(new(x, -0.1f, 0), new(x * 1.01f, 1.95f, 0), 0.06f, 0.045f, 1, s.Few, 2);
        s.Paint("937652").Bar(new(-2.6f, 1.78f, 0), new(2.6f, 1.82f, 0), 0.035f, 0.03f, 1, s.Few);
        (float X, float Wide, float Low, string Colour)[] nets = [(-1.75f, 1.25f, 0.35f, "66796e"), (-0.35f, 1.35f, 0.55f, "8c7c5f"), (1.15f, 1.5f, 0.28f, "587068")];
        foreach ((float x, float wide, float low, string colour) in nets)
        {
            int folds = s.Fine ? 6 : 2;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Part(LifePart.Cloth, new(0, 1.82f, 0));
                for (int n = 0; n < folds; n++)
                {
                    // It hangs in folds and widens a little below.
                    float a = x - wide / 2 + n * wide / folds, b = a + wide / folds, da = n % 2 * 0.09f, db = (n + 1) % 2 * 0.09f;
                    s.Paint(colour);
                    Vector3 p = new(a, 1.84f, 0), q = new(b, 1.84f, 0), r = new(b, low + (n + 1) % 3 * 0.06f, side * (0.20f + db)), t = new(a, low + n % 3 * 0.06f, side * (0.20f + da));
                    if (side > 0) s.Quad(p, q, r, t); else s.Quad(q, p, t, r);
                }
            }
            if (s.Fine) for (int n = 0; n < 4; n++) { s.Part(LifePart.Still).Paint("d9a55c").Ball(new(x - wide * 0.4f + n * wide * 0.27f, 1.86f, 0.02f), new(0.06f, 0.05f, 0.05f), 3, 5); }
        }
        s.Part(LifePart.Still).Paint("6f8377").Ball(new(0.6f, 0.08f, 0.75f), new(0.55f, 0.24f, 0.38f), 4, s.Few);
        if (s.Fine) { s.Paint("d9a55c").Ball(new(0.4f, 0.30f, 0.82f), Vector3.One * 0.08f, 3, 6).Ball(new(0.75f, 0.28f, 0.66f), Vector3.One * 0.08f, 3, 6); Basket(s, new(-0.7f, 0, 0.7f), 0.25f, 0.26f, "b99a63", "7d9086"); }
    }

    private static void FishRack(LifeShape s)
    {
        // Two frames like an A, three rails, and fish in pairs over them.
        s.Paint("8f7350");
        foreach (float x in (ReadOnlySpan<float>)[-1.6f, 1.6f]) s.Beam(new(x, 0, 0.75f), new(x, 2.15f, -0.06f), 0.04f).Beam(new(x, 0, -0.75f), new(x, 2.15f, 0.06f), 0.04f);
        (float Y, float Z)[] rails = [(2.02f, 0), (1.35f, 0.27f), (1.35f, -0.27f)];
        foreach ((float y, float z) in rails)
        {
            s.Paint("a08258").Bar(new(-1.85f, y, z), new(1.85f, y, z), 0.028f, 0.028f, 1, s.Few);
            int count = s.Fine ? 8 : 3;
            for (int n = 0; n < count; n++)
            {
                float x = -1.4f + n * 2.8f / (count - 1), w = s.Fine ? 0.078f : 0.28f, down = 0.46f + n * 7 % 3 * 0.05f;
                s.Part(LifePart.Cloth, new(0, y, 0)).Paint((n % 3) switch { 0 => "b9b3a0", 1 => "c9bfa6", _ => "a9a797" });
                // A flat fish: narrow at the tail above, broad in the middle.
                s.Quad(new(x - w * 0.35f, y, z + 0.04f), new(x + w * 0.35f, y, z + 0.04f), new(x + w, y - down * 0.55f, z + 0.045f), new(x - w, y - down * 0.55f, z + 0.045f)).Triangle(new(x - w, y - down * 0.55f, z + 0.045f), new(x + w, y - down * 0.55f, z + 0.045f), new(x, y - down, z + 0.04f));
                if (s.Fine) s.Quad(new(x + 0.05f + w * 0.35f, y, z - 0.04f), new(x + 0.05f - w * 0.35f, y, z - 0.04f), new(x + 0.05f - w, y - down * 0.5f, z - 0.045f), new(x + 0.05f + w, y - down * 0.5f, z - 0.045f)).Triangle(new(x + 0.05f + w, y - down * 0.5f, z - 0.045f), new(x + 0.05f - w, y - down * 0.5f, z - 0.045f), new(x + 0.05f, y - down * 0.92f, z - 0.04f));
                s.Part(LifePart.Still);
            }
        }
        if (s.Fine) { s.Paint("8f7350").Beam(new(-1.6f, 0.5f, 0.56f), new(1.6f, 0.5f, 0.56f), 0.03f); Basket(s, new(0.9f, 0, 1.05f), 0.24f, 0.24f, "b99a63", "b4b7ab"); }
    }

    private static void Woodpile(LifeShape s)
    {
        // Logs along Z between two posts, light at their ends.
        int across = s.Fine ? 7 : 4, high = s.Fine ? 4 : 2;
        float thick = s.Fine ? 0.105f : 0.19f;
        for (int row = 0; row < high; row++)
            for (int n = 0; n < across - row % 2; n++)
            {
                float x = (n - (across - 1 - row % 2) / 2f) * thick * 2.02f, y = thick + row * thick * 1.76f, slip = (n * 5 + row * 3) % 4 * 0.03f;
                if (n == 0 || n == across - 1 - row % 2 || row == high - 1) s.Paint((n + row) % 3 == 0 ? "7d6247" : "8e7152").Bar(new(x, y, -0.42f + slip), new(x, y, 0.42f + slip), thick, thick, 1, s.Fine ? 5 : 3, 0);
                s.Paint((n + row) % 2 == 0 ? "d3b283" : "c6a273").Bar(new(x, y, 0.415f + slip), new(x, y, 0.42f + slip), thick, thick * 0.98f, 1, s.Fine ? 6 : 4, 2);
                if (s.Fine) s.Bar(new(x, y, -0.415f + slip), new(x, y, -0.42f + slip), thick, thick * 0.98f, 1, 6, 2);
            }
        s.Paint("6b5338");
        for (int side = -1; side <= 1; side += 2) s.Beam(new(side * 0.80f, 0, 0), new(side * 0.80f, 1.02f, 0), 0.04f);
        if (!s.Fine) return;
        // A roof of bark, a block, and the axe beside it is left out: nothing here looks like a weapon.
        s.Paint("5f4a34").Box(new(0, 0.86f, 0), new(1.75f, 0.05f, 1.0f)).Paint("8e7152").Bar(new(1.2f, 0, 0.35f), new(1.2f, 0.38f, 0.35f), 0.22f, 0.20f, 1, 8, 0).Paint("d3b283").Bar(new(1.2f, 0.375f, 0.35f), new(1.2f, 0.38f, 0.35f), 0.20f, 0.20f, 1, 8, 2).Paint("c6a273").Bar(new(1.45f, 0.06f, 0.75f), new(1.05f, 0.06f, 0.85f), 0.06f, 0.06f, 1, 5);
    }

    private static void Hay(LifeShape s)
    {
        // Three stooks of sheaves that lean together. The colour of the one is laid over it: white leaves it golden.
        foreach ((float x, float z, float k) in s.Fine ? (ReadOnlySpan<(float, float, float)>)[(-0.75f, 0.1f, 1), (0.7f, 0.35f, 0.92f), (0.25f, -0.8f, 0.86f)] : [(-0.75f, 0.1f, 1), (0.7f, 0.35f, 0.92f)])
        {
            s.Paint("cfae68", 1).Up(x, z, [(0, 0.58f * k, 0.58f * k), (0.62f * k, 0.42f * k, 0.42f * k), (1.02f * k, 0.25f * k, 0.25f * k)], 0, s.Fine ? 9 : 5);
            s.Paint("dfc484", 1).Up(x, z, [(1.0f * k, 0.25f * k, 0.25f * k), (1.24f * k, 0.31f * k, 0.31f * k)], 0, s.Fine ? 9 : 5).Paint("c8a55c", 1).Up(x, z, [(1.24f * k, 0.31f * k, 0.31f * k), (1.30f * k, 0.03f, 0.03f)], 0, s.Fine ? 9 : 5);
            if (!s.Fine) continue;
            s.Paint("8f7242").Up(x, z, [(0.97f * k, 0.268f * k, 0.268f * k), (1.05f * k, 0.268f * k, 0.268f * k)]);
            // The ears stand out above.
            for (int n = 0; n < 11; n++)
            {
                (float sa, float ca) = MathF.SinCos(n * Mathf.Tau / 11 + z);
                float r = n % 2 == 0 ? 0.26f : 0.14f, tip = r + 0.16f;
                s.Paint(n % 3 == 0 ? "e8d096" : "d6b970", 1).Triangle(new(x + (ca * r - sa * 0.08f) * k, 1.18f * k, z + (sa * r + ca * 0.08f) * k), new(x + ca * tip * k, (1.46f + n % 3 * 0.05f) * k, z + sa * tip * k), new(x + (ca * r + sa * 0.08f) * k, 1.18f * k, z + (sa * r - ca * 0.08f) * k));
            }
            for (int n = 0; n < 5; n++) { (float sa, float ca) = MathF.SinCos(n * Mathf.Tau / 5 + x); s.Paint("b99852", 1).Triangle(new(x + ca * 0.27f * k, 1.0f * k, z + sa * 0.27f * k), new(x + ca * 0.62f * k - sa * 0.07f, 0, z + sa * 0.62f * k + ca * 0.07f), new(x + ca * 0.62f * k + sa * 0.07f, 0, z + sa * 0.62f * k - ca * 0.07f)); }
        }
    }

    private static void Baskets(LifeShape s)
    {
        Basket(s, new(-0.42f, 0, 0.05f), 0.33f, 0.36f, "b99a63", "93a05a"); Basket(s, new(0.32f, 0, 0.22f), 0.28f, 0.30f, "a88a56", "cf9a54"); Basket(s, new(0.10f, 0, -0.45f), 0.31f, 0.42f, "c4a66e", "ded3b6");
        if (!s.Fine) return;
        // Empty ones lie in each other.
        s.In(new Transform3D(new Basis(Vector3.Back, 1.35f), new(0.95f, 0.27f, -0.25f))).Paint("b08f58").Up(0, 0, [(0, 0.2f, 0.2f), (0.34f, 0.27f, 0.27f)], 1).Paint("6d5535").Up(0, 0, [(0.34f, 0.27f, 0.27f), (0.12f, 0.2f, 0.2f)], 2).Out();
        s.Paint("cdbd99").Ball(new(-0.95f, 0.22f, -0.35f), new(0.24f, 0.30f, 0.22f), 5, 7).Paint("8f7f5e").Bar(new(-0.95f, 0.46f, -0.35f), new(-0.94f, 0.60f, -0.36f), 0.05f, 0.09f, 1, 6);
    }

    private static void CrabPots(LifeShape s)
    {
        void Pot(Vector3 at, float turn, string colour)
        {
            s.In(at, turn);
            // A half barrel of laths on a board: dark inside, light bows outside.
            Vector3[] Bow(float z, float k) => s.Fine ? [new(0, 0.42f * k, z), new(0.17f * k, 0.38f * k, z), new(0.28f * k, 0.24f * k, z), new(0.30f * k, 0.03f, z)] : [new(0, 0.42f * k, z), new(0.26f * k, 0.28f * k, z), new(0.30f * k, 0.03f, z)];
            Vector3[] Flat(float z) { Vector3[] row = Bow(z, 0.94f); for (int n = 0; n < row.Length; n++) row[n].X = 0; return row; }
            s.Paint("4d5148").Skin([Flat(0.40f), Bow(0.40f, 0.94f), Bow(-0.40f, 0.94f), Flat(-0.40f)]).Paint(colour).Box(new(0, 0.02f, 0), new(0.64f, 0.05f, 0.86f));
            if (s.Fine)
            {
                foreach (float z in (ReadOnlySpan<float>)[0.40f, 0, -0.40f]) s.Skin([Bow(z + 0.02f, 1), Bow(z - 0.02f, 1)]);
                for (int n = 0; n < 5; n++) { float turnUp = Mathf.Pi * (0.1f + n * 0.2f); Vector3 p = new(MathF.Cos(turnUp) * 0.295f, 0.05f + MathF.Sin(turnUp) * 0.37f, 0); s.Bar(p + Vector3.Back * 0.41f, p + Vector3.Forward * 0.41f, 0.014f, 0.014f, 1, 3, 0); }
            }
            s.Out();
        }
        Pot(new(-0.45f, 0, 0), 0.1f, "a78a5e"); Pot(new(0.35f, 0, 0.08f), -0.15f, "96794f"); Pot(new(-0.06f, 0.44f, 0.02f), 0.05f, "b0936a");
        if (s.Fine) Pot(new(1.15f, 0, -0.1f), 0.7f, "a78a5e");
        s.Paint("d9a55c").Ball(new(-0.35f, 0.12f, 0.68f), new(0.13f, 0.12f, 0.12f), 3, s.Few).Paint("ece2cc").Ball(new(-0.02f, 0.12f, 0.74f), new(0.13f, 0.12f, 0.12f), 3, s.Few);
        if (s.Fine) s.Paint("c9b98f").Ball(new(0.45f, 0.05f, 0.72f), new(0.24f, 0.08f, 0.2f), 3, 8);
    }

    private static void Well(LifeShape s)
    {
        int sides = s.Fine ? 12 : 6;
        s.Paint("a39a87").Up(0, 0, [(0, 0.78f, 0.78f), (0.78f, 0.72f, 0.72f)], 0, sides).Paint("bcb3a0").Up(0, 0, [(0.78f, 0.80f, 0.80f), (0.90f, 0.80f, 0.80f)], 0, sides);
        // The edge is a ring; below it is dark.
        for (int n = 0; n < sides; n++)
        {
            Vector3 P(int m, float r, float y) { (float sin, float cos) = MathF.SinCos((m + 0.5f) * Mathf.Tau / sides); return new(cos * r, y, sin * r); }
            s.Paint("c7bfac").Quad(P(n, 0.56f, 0.90f), P(n, 0.80f, 0.90f), P(n + 1, 0.80f, 0.90f), P(n + 1, 0.56f, 0.90f)).Paint("35332e").Triangle(P(n, 0.57f, 0.72f), P(n + 1, 0.57f, 0.72f), new(0, 0.72f, 0));
            if (s.Fine && n % 2 == 0) s.Paint(n % 4 == 0 ? "8f8674" : "b5ac98").Quad(P(n, 0.775f, 0.52f), P(n + 1, 0.775f, 0.52f), P(n + 1, 0.785f, 0.28f), P(n, 0.785f, 0.28f));
        }
        s.Paint("7a5d3e").Beam(new(-0.68f, 0.88f, 0), new(-0.68f, 2.05f, 0), 0.05f).Beam(new(0.68f, 0.88f, 0), new(0.68f, 2.05f, 0), 0.05f);
        s.Paint("8d6d48").Bar(new(-0.85f, 1.55f, 0), new(0.85f, 1.55f, 0), 0.07f, 0.07f, 1, s.Few);
        // A small roof of wooden tiles.
        s.Paint("8a6b4a").Quad(new(-1.0f, 2.42f, 0), new(1.0f, 2.42f, 0), new(1.0f, 1.94f, 0.68f), new(-1.0f, 1.94f, 0.68f)).Paint("795c3e").Quad(new(1.0f, 2.42f, 0), new(-1.0f, 2.42f, 0), new(-1.0f, 1.94f, -0.68f), new(1.0f, 1.94f, -0.68f));
        if (!s.Fine) return;
        s.Paint("6d5237");
        foreach (float down in (ReadOnlySpan<float>)[0.33f, 0.66f, 0.97f]) for (int side = -1; side <= 1; side += 2) s.Bar(new(-1.01f, 2.43f - down * 0.48f, side * down * 0.68f), new(1.01f, 2.43f - down * 0.48f, side * down * 0.68f), 0.018f, 0.018f, 1, 3);
        s.Paint("cdbb92").Bar(new(0, 1.55f, 0.07f), new(0, 1.16f, 0.07f), 0.014f, 0.014f, 1, 3, 0).Paint("957650").Up(0, 0.07f, [(0.92f, 0.12f, 0.12f), (1.16f, 0.15f, 0.15f)], 1).Paint(Iron).Beam(new(0.85f, 1.55f, 0), new(0.85f, 1.33f, 0.16f), 0.02f).Beam(new(0.85f, 1.33f, 0.16f), new(1.02f, 1.33f, 0.16f), 0.02f);
        s.Paint("957650").Up(0.98f, 0.45f, [(0, 0.13f, 0.13f), (0.28f, 0.16f, 0.16f)], 1).Paint("7f8f90").Up(0.98f, 0.45f, [(0.24f, 0.155f, 0.155f), (0.245f, 0.01f, 0.01f)]);
    }

    private static void Bench(LifeShape s)
    {
        // One sits on it at y = 0.45 and looks along +Z.
        s.Paint("a5835a");
        for (int n = 0; n < (s.Fine ? 3 : 1); n++) s.Box(new(0, 0.45f, s.Fine ? -0.14f + n * 0.15f : 0), new(1.7f, 0.045f, s.Fine ? 0.13f : 0.44f));
        s.Paint("957650").Box(new(0, 0.74f, -0.27f), new(1.7f, 0.13f, 0.04f)).Box(new(0, 0.92f, -0.31f), new(1.7f, 0.13f, 0.04f));
        s.Paint("6b5338");
        for (int side = -1; side <= 1; side += 2) s.Box(new(side * 0.68f, 0.21f, 0.14f), new(0.07f, 0.43f, 0.07f)).Beam(new(side * 0.68f, 0, -0.20f), new(side * 0.68f, 1.0f, -0.34f), 0.04f);
        if (s.Fine) Basket(s, new(0.52f, 0.47f, 0), 0.14f, 0.16f, "b99a63", "cf9a54");
    }

    private static void Hive(LifeShape s)
    {
        // Two hives on legs, painted in soft colours, with a stone on the roof.
        foreach ((float x, string colour) in (ReadOnlySpan<(float, string)>)[(-0.42f, "e6dbbd"), (0.42f, "c3cbb0")])
        {
            s.Paint(colour).Box(new(x, 0.50f, 0), new(0.52f, 0.34f, 0.50f)).Box(new(x, 0.80f, 0), new(0.50f, 0.24f, 0.48f)).Paint("8d9389").Box(new(x, 0.96f, 0), new(0.60f, 0.07f, 0.58f), 0.95f, 0.95f);
            s.Paint("6b5338");
            if (s.Fine) for (int n = 0; n < 4; n++) s.Box(new(x + (n % 2 * 2 - 1) * 0.2f, 0.16f, (n / 2 * 2 - 1) * 0.19f), new(0.06f, 0.33f, 0.06f));
            else s.Box(new(x, 0.16f, 0), new(0.4f, 0.33f, 0.38f));
            if (!s.Fine) continue;
            s.Paint("4a3c2c").Quad(new(x - 0.14f, 0.40f, 0.254f), new(x + 0.14f, 0.40f, 0.254f), new(x + 0.14f, 0.365f, 0.254f), new(x - 0.14f, 0.365f, 0.254f)).Paint("a5835a").Box(new(x, 0.345f, 0.32f), new(0.34f, 0.025f, 0.16f)).Paint("b3aa97").Ball(new(x + 0.05f, 1.02f, 0), new(0.12f, 0.06f, 0.10f), 3, 6).Paint("8d9389").Box(new(x, 0.675f, 0), new(0.535f, 0.022f, 0.515f));
        }
        s.Paint("7f9156").Ball(new(-0.95f, 0.05f, 0.2f), new(0.24f, 0.20f, 0.24f), 3, s.Few);
        if (s.Fine) s.Paint("e0c08a").Ball(new(-0.92f, 0.24f, 0.28f), Vector3.One * 0.05f, 3, 5).Ball(new(-1.04f, 0.21f, 0.16f), Vector3.One * 0.05f, 3, 5).Ball(new(-0.88f, 0.22f, 0.10f), Vector3.One * 0.05f, 3, 5);
    }

    private static void FieldKitchen(LifeShape s)
    {
        // An iron stove on wheels. The smoke leaves its pipe at (-0.75, 2.5, 0); the big pot is at (0.35, 1.2, 0). The cook stands at z = 0.95 and looks back.
        s.Paint("6c6f62").Box(new(0, 0.72f, 0), new(1.9f, 0.62f, 0.86f), 0.98f, 0.98f).Paint("4d4f48").Box(new(0, 1.05f, 0), new(2.0f, 0.06f, 0.94f));
        for (int side = -1; side <= 1; side += 2) { s.Part(LifePart.Still); Still(side * 0.1f); }
        void Still(float x) => s.Paint(Rubber).Bar(new(x * 1.0f + Math.Sign(x) * 0.35f, 0.30f, -0.50f), new(x + Math.Sign(x) * 0.35f, 0.30f, -0.38f), 0.30f, 0.30f, 1, s.Fine ? 10 : 6);
        s.Paint("4d4f48").Beam(new(-0.85f, 0, 0.36f), new(-0.85f, 0.45f, 0.36f), 0.03f).Beam(new(0.85f, 0, 0.36f), new(0.85f, 0.45f, 0.36f), 0.03f);
        s.Paint("55574f").Bar(new(-0.75f, 1.05f, -0.1f), new(-0.75f, 2.4f, -0.1f), 0.085f, 0.085f, 1, s.Few).Up(-0.75f, -0.1f, [(2.36f, 0.17f, 0.17f), (2.52f, 0.02f, 0.02f)]);
        s.Paint("a3a69c").Up(0.35f, 0, [(1.08f, 0.30f, 0.30f), (1.50f, 0.31f, 0.31f)], 0, s.Fine ? 11 : 6).Paint("b57f45").Up(0.35f, 0, [(1.45f, 0.30f, 0.30f), (1.46f, 0.01f, 0.01f)], 0, s.Fine ? 11 : 6);
        s.Paint("8d9087").Up(-0.28f, 0.1f, [(1.08f, 0.20f, 0.20f), (1.34f, 0.20f, 0.20f), (1.40f, 0.05f, 0.05f)], 2);
        // The fire behind its door.
        s.Paint("d98a45", 0, 1.4f).Quad(new(-0.72f, 0.88f, 0.437f), new(-0.36f, 0.88f, 0.437f), new(-0.36f, 0.62f, 0.437f), new(-0.72f, 0.62f, 0.437f));
        // A folding table with bread and bowls at its side, under a cloth on poles.
        s.Paint("a5835a").Box(new(1.75f, 0.78f, 0), new(1.0f, 0.04f, 0.72f)).Paint("6b5338").Beam(new(1.35f, 0, 0.3f), new(2.15f, 0.77f, 0.3f), 0.022f).Beam(new(2.15f, 0, 0.3f), new(1.35f, 0.77f, 0.3f), 0.022f);
        if (!s.Fine) return;
        s.Beam(new(1.35f, 0, -0.3f), new(2.15f, 0.77f, -0.3f), 0.022f).Beam(new(2.15f, 0, -0.3f), new(1.35f, 0.77f, -0.3f), 0.022f);
        s.Paint("c99a5c").Ball(new(1.5f, 0.86f, 0.05f), new(0.16f, 0.085f, 0.10f), 4, 7).Ball(new(1.54f, 0.86f, -0.2f), new(0.16f, 0.085f, 0.10f), 4, 7).Paint("e9e3d2");
        for (int n = 0; n < 3; n++) s.Up(2.0f, 0.2f - n * 0.22f, [(0.80f, 0.045f, 0.045f), (0.86f, 0.09f, 0.09f)], 1, 7);
        s.Paint("45463f").Quad(new(0.0f, 0.90f, 0.434f), new(0.70f, 0.90f, 0.434f), new(0.70f, 0.55f, 0.434f), new(0.0f, 0.55f, 0.434f)).Paint("b9b3a0").Box(new(0.35f, 0.80f, 0.46f), new(0.3f, 0.025f, 0.03f));
        for (int side = -1; side <= 1; side += 2) s.Paint("7d8077").Bar(new(0.35f + side * 0.30f, 1.36f, 0), new(0.35f + side * 0.40f, 1.36f, 0), 0.03f, 0.03f, 1, 5);
        s.Paint("8a6847"); for (int n = 0; n < 5; n++) s.Bar(new(-1.45f + n % 3 * 0.13f, 0.07f + n / 3 * 0.12f, -0.3f), new(-1.43f + n % 3 * 0.13f, 0.07f + n / 3 * 0.12f, 0.3f), 0.065f, 0.065f, 1, 6);
    }

    private static void ToolCart(LifeShape s)
    {
        // A cabinet with drawers on small wheels.
        s.Paint(Dyed, 1).Box(new(0, 0.56f, 0), new(0.92f, 0.72f, 0.52f)).Paint("55574f").Box(new(0, 0.94f, 0), new(0.98f, 0.05f, 0.58f));
        for (int n = 0; n < (s.Fine ? 4 : 0); n++) { float x = (n % 2 * 2 - 1) * 0.36f, z = (n / 2 * 2 - 1) * 0.19f; s.Paint(Rubber).Bar(new(x - 0.03f, 0.10f, z), new(x + 0.03f, 0.10f, z), 0.10f, 0.10f, 1, 8); }
        if (!s.Fine) { s.Paint(Rubber).Box(new(0, 0.10f, 0), new(0.8f, 0.2f, 0.4f)); return; }
        for (int n = 0; n < 4; n++) s.Paint("bdbdbd", 1).Box(new(0, 0.82f - n * 0.17f, 0.262f), new(0.84f, 0.145f, 0.02f)).Paint("d8d4c6").Box(new(0, 0.85f - n * 0.17f, 0.28f), new(0.5f, 0.022f, 0.02f));
        s.Paint("8f938c").Beam(new(-0.62f, 0.86f, 0.2f), new(-0.62f, 0.86f, -0.2f), 0.018f).Beam(new(-0.47f, 0.80f, 0.2f), new(-0.62f, 0.86f, 0.2f), 0.018f).Beam(new(-0.47f, 0.80f, -0.2f), new(-0.62f, 0.86f, -0.2f), 0.018f);
        // On top: a vice, a can, a cloth and a lamp.
        s.Paint("5d6a62").Box(new(0.30f, 1.02f, 0), new(0.14f, 0.13f, 0.22f), 0.8f).Paint("b9a35e").Up(-0.05f, -0.1f, [(0.965f, 0.06f, 0.06f), (1.10f, 0.06f, 0.06f), (1.15f, 0.02f, 0.02f)], 2, 7).Paint("d8c9a6").Ball(new(-0.28f, 0.98f, 0.08f), new(0.14f, 0.035f, 0.11f), 3, 6).Paint("a8aaa2").Bar(new(0.05f, 0.98f, 0.16f), new(0.2f, 0.98f, 0.05f), 0.014f, 0.014f, 1, 4);
    }

    private static void WeldSet(LifeShape s)
    {
        // Two gas bottles on a two-wheeled truck, and a screen that keeps the light in.
        foreach ((float x, string colour, float high, float r) in (ReadOnlySpan<(float, string, float, float)>)[(-0.16f, "6f7d6a", 1.35f, 0.125f), (0.15f, "b5965a", 1.12f, 0.145f)])
        {
            s.Paint(colour).Up(x, 0, [(0.10f, r, r), (high - 0.12f, r, r), (high, r * 0.42f, r * 0.42f)], 0).Paint("c3bfb2").Up(x, 0, [(high, r * 0.35f, r * 0.35f), (high + 0.12f, r * 0.35f, r * 0.35f)], 2);
            if (s.Fine) s.Paint("e6ddc6").Up(x, 0, [(high - 0.26f, r * 1.02f, r * 1.02f), (high - 0.18f, r * 1.02f, r * 1.02f)]).Paint("4a4d50").Bar(new(x, high + 0.07f, 0), new(x, high + 0.09f, 0.10f), 0.035f, 0.045f, 1, 6);
        }
        s.Paint("55574f").Box(new(0, 0.07f, 0.02f), new(0.68f, 0.05f, 0.36f)).Beam(new(-0.30f, 0.1f, -0.16f), new(-0.30f, 1.25f, -0.26f), 0.022f).Beam(new(0.30f, 0.1f, -0.16f), new(0.30f, 1.25f, -0.26f), 0.022f);
        for (int side = -1; side <= 1; side += 2) s.Paint(Rubber).Bar(new(side * 0.36f, 0.16f, -0.16f), new(side * 0.42f, 0.16f, -0.16f), 0.16f, 0.16f, 1, s.Fine ? 9 : 5);
        // The screen.
        s.Paint("6b6250").Beam(new(0.75f, 0, 0.35f), new(0.75f, 1.65f, 0.35f), 0.025f).Beam(new(1.75f, 0, -0.1f), new(1.75f, 1.65f, -0.1f), 0.025f);
        s.Part(LifePart.Still).Paint("9b8a62").Quad(new(0.75f, 1.60f, 0.35f), new(1.75f, 1.60f, -0.1f), new(1.75f, 0.25f, -0.1f), new(0.75f, 0.25f, 0.35f));
        if (!s.Fine) return;
        s.Paint("8a7a54").Quad(new(1.08f, 1.60f, 0.215f), new(1.12f, 1.60f, 0.197f), new(1.12f, 0.25f, 0.197f), new(1.08f, 0.25f, 0.215f)).Quad(new(1.42f, 1.60f, 0.062f), new(1.46f, 1.60f, 0.044f), new(1.46f, 0.25f, 0.044f), new(1.42f, 0.25f, 0.062f));
        // The hoses lie in a ring on the ground.
        s.Paint("5d5146");
        for (int n = 0; n < 12; n++) { (float sa, float ca) = MathF.SinCos(n * Mathf.Tau / 12); (float sb, float cb) = MathF.SinCos((n + 1) * Mathf.Tau / 12); s.Bar(new(ca * 0.30f - 0.1f, 0.03f, 0.62f + sa * 0.24f), new(cb * 0.30f - 0.1f, 0.03f, 0.62f + sb * 0.24f), 0.026f, 0.026f, 1, 4, 0); }
        s.Bar(new(-0.16f, 1.4f, 0.10f), new(-0.30f, 0.6f, 0.36f), 0.018f, 0.018f, 1, 4, 0).Bar(new(-0.30f, 0.6f, 0.36f), new(-0.32f, 0.03f, 0.5f), 0.018f, 0.018f, 1, 4, 0);
    }

    private static void CrateStack(LifeShape s)
    {
        s.Paint("8c6f4b").Box(new(0, 0.06f, 0), new(2.0f, 0.12f, 1.3f));
        Crate(s, new(-0.50f, 0.50f, 0), new(0.92f, 0.76f, 1.1f)); Crate(s, new(0.50f, 0.42f, 0.1f), new(0.88f, 0.60f, 0.9f), "b39364"); Crate(s, new(-0.42f, 1.18f, -0.08f), new(0.74f, 0.56f, 0.8f), "b8996b");
        s.Paint("cdbd99").Ball(new(0.46f, 0.86f, 0.08f), new(0.38f, 0.17f, 0.27f), 4, s.Few);
        if (!s.Fine) return;
        s.Paint("bfae88").Ball(new(0.55f, 1.09f, 0.02f), new(0.35f, 0.15f, 0.25f), 4, 7).Paint("7c8069").Up(1.25f, 0.2f, [(0, 0.27f, 0.27f), (0.78f, 0.27f, 0.27f)], 2, 10).Paint("6a6e5a").Up(1.25f, 0.2f, [(0.24f, 0.285f, 0.285f), (0.28f, 0.285f, 0.285f)], 0, 10).Up(1.25f, 0.2f, [(0.50f, 0.285f, 0.285f), (0.54f, 0.285f, 0.285f)], 0, 10);
        s.Paint("6f5a3e").Box(new(-0.42f, 1.18f, -0.08f), new(0.05f, 0.575f, 0.815f)).Box(new(-0.42f, 1.18f, -0.08f), new(0.755f, 0.575f, 0.05f));
    }

    private static void LampPost(LifeShape s)
    {
        // The lamp is at (0, 3.55, 0.55).
        s.Paint("4f524b").Up(0, 0, [(0, 0.13f, 0.13f), (0.35f, 0.11f, 0.11f), (0.42f, 0.055f, 0.055f), (3.7f, 0.04f, 0.04f)], 2);
        s.Beam(new(0, 3.62f, 0), new(0, 3.78f, 0.32f), 0.024f).Beam(new(0, 3.78f, 0.32f), new(0, 3.70f, 0.55f), 0.024f);
        s.Up(0, 0.55f, [(3.60f, 0.21f, 0.21f), (3.74f, 0.05f, 0.05f)], 2).Paint("f6e3b0", 0, 2).Up(0, 0.55f, [(3.46f, 0.06f, 0.06f), (3.60f, 0.12f, 0.12f)], 1);
        if (!s.Fine) return;
        s.Paint("6b6e65").Up(0, 0, [(0.42f, 0.075f, 0.075f), (0.48f, 0.075f, 0.075f)], 2).Up(0, 0, [(3.66f, 0.055f, 0.055f), (3.78f, 0.02f, 0.02f)], 2).Beam(new(0, 3.35f, 0), new(0, 3.72f, 0.24f), 0.014f);
    }

    private static void Fence(LifeShape s)
    {
        // Along X from -1.5 to 1.5. The next piece brings its own first post, so this one has none at its right end.
        s.Paint("7a6045");
        foreach (float x in s.Fine ? (ReadOnlySpan<float>)[-1.5f, 0] : [-1.5f]) s.Bar(new(x, -0.15f, 0), new(x + 0.02f, 1.08f, 0.01f), 0.06f, 0.05f, 1, s.Fine ? 6 : 4, 2);
        s.Paint("9a7d58").Beam(new(-1.55f, 0.90f, 0.05f), new(1.52f, 0.86f, 0.05f), 0.042f).Paint("8c704d").Beam(new(-1.55f, 0.58f, 0.05f), new(1.52f, 0.61f, 0.05f), 0.042f).Paint("93764f").Beam(new(-1.55f, 0.28f, 0.05f), new(1.52f, 0.27f, 0.05f), 0.042f);
        if (!s.Fine) return;
        s.Paint("8a9a5c");
        for (int n = 0; n < 7; n++) { float x = -1.45f + n * 0.47f, h = 0.18f + n * 3 % 4 * 0.05f; s.Triangle(new(x - 0.03f, 0, -0.03f), new(x + 0.05f, h, -0.05f), new(x + 0.05f, 0, 0.0f)).Triangle(new(x + 0.03f, 0, 0.03f), new(x - 0.06f, h * 0.8f, 0.06f), new(x - 0.03f, 0, 0.0f)); }
    }

    private static void Scarecrow(LifeShape s)
    {
        s.Paint(Wood).Bar(new(0, -0.1f, 0), new(0, 1.5f, 0), 0.035f, 0.03f, 1, s.Few).Bar(new(-0.78f, 1.36f, 0), new(0.78f, 1.40f, 0), 0.026f, 0.026f, 1, s.Few);
        // An old coat on the cross, a sack for a head, a straw hat. It leans a little.
        s.Paint("e4e4e4", 1).Up(0, 0, [(0.86f, 0.20f, 0.13f), (1.15f, 0.17f, 0.11f), (1.42f, 0.21f, 0.10f), (1.50f, 0.07f, 0.06f)], 0);
        s.Part(LifePart.Cloth, new(0, 0.9f, 0)).Paint("cfcfcf", 1).Up(0, 0, [(0.90f, 0.21f, 0.14f), (0.62f, 0.27f, 0.17f)], 0);
        s.Part(LifePart.Cloth, new(0, 1.42f, 0)).Paint("d8d8d8", 1);
        for (int side = -1; side <= 1; side += 2) s.Quad(new(side * 0.16f, 1.44f, 0.05f), new(side * 0.66f, 1.44f, 0.04f), new(side * 0.64f, 1.18f, 0.04f), new(side * 0.17f, 1.22f, 0.05f)).Quad(new(side * 0.66f, 1.44f, -0.03f), new(side * 0.16f, 1.44f, -0.05f), new(side * 0.17f, 1.22f, -0.05f), new(side * 0.64f, 1.18f, -0.03f));
        s.Part(LifePart.Still).Paint("d6c39a").Ball(new(0, 1.63f, 0.01f), new(0.12f, 0.145f, 0.125f)).Paint(Straw).Up(0, 0, [(1.69f, 0.29f, 0.28f), (1.745f, 0.13f, 0.13f)]).Up(0, 0, [(1.74f, 0.13f, 0.13f), (1.90f, 0.085f, 0.085f)], 2);
        for (int side = -1; side <= 1; side += 2) for (int n = 0; n < (s.Fine ? 4 : 1); n++) s.Paint("dcc077").Triangle(new(side * 0.64f, 1.40f, 0), new(side * (0.86f - n * 0.03f), 1.24f + n * 0.09f, 0.04f - n * 0.03f), new(side * 0.64f, 1.35f, 0.02f));
        if (s.Fine) { s.Paint("9c7d4e").Quad(new(0.02f, 1.30f, 0.115f), new(0.13f, 1.30f, 0.108f), new(0.12f, 1.18f, 0.118f), new(0.02f, 1.18f, 0.122f)).Paint("8f7a55").Up(0, 0, [(1.485f, 0.085f, 0.085f), (1.525f, 0.085f, 0.085f)]).Paint("dcc077"); for (int n = 0; n < 6; n++) { (float sa, float ca) = MathF.SinCos(n * Mathf.Tau / 6); s.Triangle(new(ca * 0.10f, 0.72f, sa * 0.08f), new(ca * 0.2f, 0.48f, sa * 0.14f), new(ca * 0.06f - sa * 0.06f, 0.70f, sa * 0.06f + ca * 0.04f)); } }
    }

    private static void Kite(LifeShape s)
    {
        // It flies: y = 0 is where its line is tied, and it leans back against the wind, which blows along +Z. Its tail hangs behind.
        Vector3 top = new(0, 0.62f, 0.20f), left = new(0.46f, 0.18f, 0.02f), right = new(-0.46f, 0.18f, 0.02f), foot = new(0, -0.62f, -0.10f), heart = new(0, 0.16f, -0.05f);
        s.Paint(Dyed, 1).Triangle(top, left, heart).Triangle(right, foot, heart).Paint("f0e4c6").Triangle(top, heart, right).Triangle(left, foot, heart);
        for (int n = 0; n < (s.Fine ? 5 : 2); n++)
        {
            float y = -0.62f - n * 0.26f, z = -0.10f + n * 0.10f;
            s.Part(LifePart.Cloth, new(0, -0.62f, 0)).Paint("cdbb92").Quad(new(-0.008f, y, z), new(0.008f, y, z), new(0.008f, y - 0.26f, z + 0.10f), new(-0.008f, y - 0.26f, z + 0.10f));
            s.Paint(n % 2 == 0 ? "dcdcdc" : "f0e4c6", n % 2 == 0 ? 1 : 0).Triangle(new(0, y - 0.24f, z + 0.10f), new(0.11f, y - 0.19f, z + 0.10f), new(0.11f, y - 0.30f, z + 0.10f)).Triangle(new(0, y - 0.24f, z + 0.10f), new(-0.11f, y - 0.30f, z + 0.10f), new(-0.11f, y - 0.19f, z + 0.10f));
        }
        if (s.Fine) s.Part(LifePart.Still).Paint(Wood).Bar(top, foot, 0.012f, 0.012f, 1, 3, 0).Bar(left, right, 0.012f, 0.012f, 1, 3, 0);
    }
}
