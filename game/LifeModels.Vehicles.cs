using Godot;

namespace TidebreakWars.Game;

// What rolls: old friendly cars, carts and bicycles, and the small helpers of a base. The phase is the angle of the wheels.
public static partial class LifeModels
{
    private const string Glass = "39474b", Rubber = "2c2b2a", Hub = "c9c2b2", Chrome = "bdbab0", LampPaint = "f3e6bf", TailPaint = "8a3a30", Dark = "2a2927";

    private static void Vehicle(LifeShape s, LifeKind kind)
    {
        switch (kind)
        {
            case LifeKind.Car: Car(s); break;
            case LifeKind.Pickup: Pickup(s); break;
            case LifeKind.Van: Van(s); break;
            case LifeKind.Tractor: Tractor(s); break;
            case LifeKind.Trailer: Trailer(s); break;
            case LifeKind.Cart: Cart(s); break;
            case LifeKind.Bicycle: Bicycle(s); break;
            case LifeKind.Handcart: Handcart(s); break;
            case LifeKind.Moped: Moped(s); break;
            case LifeKind.Forklift: Forklift(s); break;
            case LifeKind.Tug: Tug(s); break;
            case LifeKind.Lorry: Lorry(s); break;
            case LifeKind.FuelCart: FuelCart(s); break;
        }
    }

    /// <summary>A wheel with a tyre and a light hub. A darker slot in the hub shows that it turns.</summary>
    private static void Wheel(LifeShape s, float x, float z, float r, float wide, string hub = Hub)
    {
        float out_ = Math.Sign(x), face = x + out_ * wide / 2;
        s.Part(LifePart.Wheel, new(0, r, z)).Paint(Rubber).Bar(new(x - out_ * wide / 2, r, z), new(face, r, z), r, r, 1, s.Fine ? 14 : 6, s.Fine ? 3 : 2);
        if (!s.Fine) { s.Paint(hub).Triangle(new(face + out_ * 0.02f, r * 1.6f, z), new(face + out_ * 0.02f, r * 0.7f, z + r * 0.55f), new(face + out_ * 0.02f, r * 0.7f, z - r * 0.55f)).Part(LifePart.Still); return; }
        s.Paint(hub).Bar(new(face - out_ * 0.02f, r, z), new(face + out_ * 0.012f, r, z), r * 0.62f, r * 0.55f, 1, s.Fine ? 9 : 5, 2);
        if (s.Fine) s.Paint("6d685e").Quad(new(face + out_ * 0.015f, r + r * 0.09f, z - r * 0.48f), new(face + out_ * 0.015f, r + r * 0.09f, z + r * 0.48f), new(face + out_ * 0.015f, r - r * 0.09f, z + r * 0.48f), new(face + out_ * 0.015f, r - r * 0.09f, z - r * 0.48f));
        s.Part(LifePart.Still);
    }

    private static void Wheels(LifeShape s, float x, float front, float back, float r, float wide, string hub = Hub)
    {
        foreach (float z in (ReadOnlySpan<float>)[front, back]) for (int side = -1; side <= 1; side += 2) Wheel(s, side * x, z, r, wide, hub);
    }

    /// <summary>A wheel with a thin rim and spokes, for carts and bicycles.</summary>
    private static void Spokes(LifeShape s, float x, float z, float r, float wide, string rim, string spoke, int count, float thick = 0.12f)
    {
        s.Part(LifePart.Wheel, new(0, r, z)).Paint(rim).Hoop(new(x, r, z), r, r * (1 - thick), wide, s.Fine ? 14 : 8);
        s.Paint(spoke);
        int spokes = s.Fine ? count : 2;
        for (int n = 0; n < spokes; n++)
        {
            float turn = n * Mathf.Pi / spokes;
            Vector3 way = new(0, Mathf.Cos(turn), Mathf.Sin(turn)), across = new Vector3(0, -way.Z, way.Y) * wide * 0.45f, hub = new(x, r, z);
            s.Quad(hub + way * r * 0.92f + across, hub + way * r * 0.92f - across, hub - way * r * 0.92f - across, hub - way * r * 0.92f + across);
        }
        if (s.Fine) s.Bar(new(x - wide * 1.2f, r, z), new(x + wide * 1.2f, r, z), r * 0.16f, r * 0.13f, 1, 6);
        s.Part(LifePart.Still);
    }

    /// <summary>The body of a car: from the front to the back, each with half a width, the lower edge, the shoulder and the top.</summary>
    private static void Shell(LifeShape s, params (float Z, float Wide, float Low, float Shoulder, float Top)[] stations)
    {
        var rows = new List<Vector3[]>();
        for (int n = -1; n <= stations.Length; n++)
        {
            bool lid = n < 0 || n == stations.Length;
            (float z, float w, float low, float shoulder, float top) = stations[Math.Clamp(n, 0, stations.Length - 1)];
            Vector3[] row = s.Fine ? [new(0, top + 0.012f, z), new(w * 0.86f, top, z), new(w, shoulder, z), new(w * 1.01f, (shoulder + low) * 0.5f, z), new(w * 0.97f, low, z), new(0, low, z)] : [new(0, top, z), new(w * 0.9f, top, z), new(w, shoulder, z), new(w, low, z)];
            if (lid) for (int p = 0; p < row.Length; p++) row[p].X = 0;
            rows.Add(row);
        }
        s.Skin([.. rows]);
    }

    /// <summary>The upper part of a car: windows all round, a roof and posts.</summary>
    private static void Cabin(LifeShape s, float front, float roofFront, float roofBack, float back, float low, float high, float wide, float roofWide, string roof, float dye, float middlePost = 0)
    {
        Vector3 At(int side, float w, float y, float z) => new(side * w, y, z);
        s.Paint(Glass);
        for (int side = -1; side <= 1; side += 2) s.Quad(At(side, wide, low, front), At(side, roofWide, high, roofFront), At(side, roofWide, high, roofBack), At(side, wide, low, back));
        s.Quad(new(-roofWide, high, roofFront), new(roofWide, high, roofFront), new(wide, low, front), new(-wide, low, front));
        s.Quad(new(roofWide, high, roofBack), new(-roofWide, high, roofBack), new(-wide, low, back), new(wide, low, back));
        s.Paint(roof, dye);
        float t = 0.035f;
        if (!s.Fine) { s.Quad(new(-roofWide, high + t, roofBack), new(roofWide, high + t, roofBack), new(roofWide, high + t, roofFront), new(-roofWide, high + t, roofFront)); return; }
        RoofOf(s, roofWide, roofFront, roofBack, high, t);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Beam(At(side, wide, low, front), At(side, roofWide, high, roofFront), t).Beam(At(side, wide, low, back), At(side, roofWide, high, roofBack), t * 1.5f);
            if (middlePost != 0) s.Beam(At(side, wide, low, middlePost), At(side, roofWide * 1.005f, high, middlePost), t);
        }
    }

    private static void RoofOf(LifeShape s, float wide, float front, float back, float high, float thick) => s.Skin(
    [
        [new(0, high + thick * 0.6f, front + 0.05f), new(wide * 0.9f, high + thick * 0.5f, front + 0.05f), new(wide * 1.0f, high - thick * 0.4f, front + 0.05f)],
        [new(0, high + thick * 2.2f, front - 0.16f), new(wide * 0.86f, high + thick * 1.7f, front - 0.16f), new(wide * 1.04f, high - thick * 0.4f, front - 0.16f)],
        [new(0, high + thick * 2.2f, back + 0.16f), new(wide * 0.86f, high + thick * 1.7f, back + 0.16f), new(wide * 1.04f, high - thick * 0.4f, back + 0.16f)],
        [new(0, high + thick * 0.6f, back - 0.05f), new(wide * 0.9f, high + thick * 0.5f, back - 0.05f), new(wide * 1.0f, high - thick * 0.4f, back - 0.05f)],
    ]);

    /// <summary>Two lamps in front or two behind.</summary>
    private static void Lamps(LifeShape s, float x, float y, float z, float size, bool behind = false)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            if (!s.Fine) { s.Paint(behind ? TailPaint : LampPaint, 0, behind ? -1 : 1).Quad(new(side * x - size, y + size, z + (behind ? -0.03f : 0.04f)), new(side * x + size, y + size, z + (behind ? -0.03f : 0.04f)), new(side * x + size, y - size, z + (behind ? -0.03f : 0.04f)), new(side * x - size, y - size, z + (behind ? -0.03f : 0.04f))); continue; }
            if (behind) { s.Paint(TailPaint, 0, -1).Box(new(side * x, y, z), new(size * 1.1f, size * 1.7f, 0.05f)); continue; }
            if (s.Fine) s.Paint(Chrome).Bar(new(side * x, y, z - 0.09f), new(side * x, y, z + 0.015f), size * 0.8f, size * 1.12f, 1, 8, 2);
            s.Paint(LampPaint, 0, 1).Bar(new(side * x, y, z), new(side * x, y, z + 0.03f), size * 0.9f, size * 0.7f, 1, s.Fine ? 8 : 4, 2);
        }
    }

    /// <summary>The dark hole in which a wheel stands: a disc on the side of the body.</summary>
    private static void Arches(LifeShape s, float x, float front, float back, float r)
    {
        if (!s.Fine) return;
        s.Paint(Dark);
        foreach (float z in (ReadOnlySpan<float>)[front, back]) for (int side = -1; side <= 1; side += 2) s.Bar(new(side * (x - 0.1f), r * 1.02f, z), new(side * x, r * 1.02f, z), r * 1.2f, r * 1.2f, 1, 12, 2);
    }

    /// <summary>A thin upright line on the side of a body: the edge of a door.</summary>
    private static void Seam(LifeShape s, float x, float z, float high, float low, string colour = "8c8c8c")
    {
        for (int side = -1; side <= 1; side += 2) s.Paint(colour, 1).Quad(new(side * x, high, z + 0.01f), new(side * x, high, z - 0.01f), new(side * (x + 0.008f), low, z - 0.01f), new(side * (x + 0.008f), low, z + 0.01f));
    }

    private static void Car(LifeShape s)
    {
        // A round little hatchback of 3.6 m.
        s.Paint(Dyed, 1);
        Shell(s, (1.80f, 0.60f, 0.34f, 0.56f, 0.63f), (1.68f, 0.70f, 0.26f, 0.66f, 0.76f), (1.10f, 0.76f, 0.24f, 0.76f, 0.86f), (0.70f, 0.78f, 0.24f, 0.82f, 0.91f), (-0.60f, 0.79f, 0.24f, 0.83f, 0.91f), (-1.48f, 0.76f, 0.26f, 0.80f, 0.90f), (-1.76f, 0.68f, 0.34f, 0.70f, 0.82f));
        Cabin(s, 0.80f, 0.22f, -1.10f, -1.66f, 0.89f, 1.36f, 0.68f, 0.55f, "f7f7f7", 1, -0.38f);
        Arches(s, 0.795f, 1.14f, -1.12f, 0.30f);
        Wheels(s, 0.72f, 1.14f, -1.12f, 0.30f, 0.17f);
        Lamps(s, 0.47f, 0.57f, 1.795f, 0.10f);
        Lamps(s, 0.57f, 0.64f, -1.76f, 0.09f, true);
        if (!s.Fine) return;
        s.Paint(Chrome).Bar(new(-0.66f, 0.38f, 1.82f), new(0.66f, 0.38f, 1.82f), 0.045f, 0.045f, 1, 6).Bar(new(-0.68f, 0.40f, -1.79f), new(0.68f, 0.40f, -1.79f), 0.045f, 0.045f, 1, 6);
        s.Paint("3c3b38").Quad(new(-0.30f, 0.60f, 1.815f), new(0.30f, 0.60f, 1.815f), new(0.28f, 0.48f, 1.82f), new(-0.28f, 0.48f, 1.82f)).Paint("d8d3c4").Quad(new(0.2f, 0.54f, -1.785f), new(-0.2f, 0.54f, -1.785f), new(-0.2f, 0.45f, -1.785f), new(0.2f, 0.45f, -1.785f));
        Seam(s, 0.800f, 0.49f, 0.84f, 0.30f);
        Seam(s, 0.800f, -0.51f, 0.84f, 0.30f);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint("a8a8a8", 1).Quad(new(side * 0.803f, 0.56f, 0.76f), new(side * 0.803f, 0.56f, -0.74f), new(side * 0.803f, 0.52f, -0.74f), new(side * 0.803f, 0.52f, 0.76f));
            s.Paint(Chrome).Box(new(side * 0.81f, 0.74f, -0.36f), new(0.03f, 0.03f, 0.14f)).Box(new(side * 0.80f, 0.98f, 0.56f), new(0.12f, 0.08f, 0.04f));
        }
        // A trunk and a rolled blanket on the roof.
        s.Paint("6a563c").Beam(new(-0.5f, 1.47f, -0.02f), new(0.5f, 1.47f, -0.02f), 0.02f).Beam(new(-0.5f, 1.47f, -0.86f), new(0.5f, 1.47f, -0.86f), 0.02f);
        s.Paint("a98757").Box(new(-0.14f, 1.57f, -0.45f), new(0.56f, 0.17f, 0.72f), 0.95f, 0.95f).Paint("c5b491").Bar(new(0.32f, 1.57f, -0.86f), new(0.32f, 1.57f, -0.02f), 0.10f, 0.10f, 1, 7);
    }

    private static void Pickup(LifeShape s)
    {
        s.Paint(Dyed, 1);
        Shell(s, (2.10f, 0.70f, 0.46f, 0.80f, 0.88f), (1.98f, 0.76f, 0.40f, 0.90f, 1.00f), (1.05f, 0.80f, 0.36f, 0.98f, 1.07f), (-0.30f, 0.82f, 0.36f, 0.98f, 1.06f));
        Cabin(s, 1.02f, 0.62f, -0.16f, -0.27f, 1.05f, 1.62f, 0.73f, 0.62f, "f4f4f4", 1);
        // The bed is open, with boards inside.
        s.Paint("e4e4e4", 1).Box(new(0, 0.50f, -1.28f), new(1.62f, 0.24f, 1.92f));
        for (int side = -1; side <= 1; side += 2) s.Box(new(side * 0.80f, 0.80f, -1.28f), new(0.05f, 0.44f, 1.92f));
        s.Box(new(0, 0.80f, -2.22f), new(1.62f, 0.44f, 0.05f)).Paint("86684a").Quad(new(-0.77f, 0.63f, -2.19f), new(0.77f, 0.63f, -2.19f), new(0.77f, 0.63f, -0.34f), new(-0.77f, 0.63f, -0.34f));
        Arches(s, 0.832f, 1.36f, -1.42f, 0.36f);
        Wheels(s, 0.76f, 1.36f, -1.42f, 0.36f, 0.2f);
        Lamps(s, 0.56f, 0.72f, 2.10f, 0.11f);
        Lamps(s, 0.70f, 0.72f, -2.25f, 0.07f, true);
        // Its load: crates with greens, a sack, a can.
        if (s.Fine) { Crate(s, new(-0.42f, 0.80f, -0.68f), new(0.58f, 0.34f, 0.48f)); Crate(s, new(-0.40f, 0.80f, -1.28f), new(0.58f, 0.34f, 0.48f), "b08e62"); }
        else s.Paint("a5835a").Box(new(-0.40f, 0.80f, -0.98f), new(0.58f, 0.34f, 1.08f));
        s.Paint("8a9854").Ball(new(-0.42f, 0.98f, -0.68f), new(0.25f, 0.11f, 0.2f), 3, s.Few).Paint("c88f4c").Ball(new(-0.40f, 0.98f, -1.28f), new(0.25f, 0.10f, 0.2f), 3, s.Few).Paint("cfbf9b").Ball(new(0.36f, 0.80f, -0.92f), new(0.27f, 0.20f, 0.40f), 4, s.Few);
        if (!s.Fine) return;
        s.Ball(new(0.32f, 0.86f, -1.62f), new(0.30f, 0.26f, 0.26f), 4, 7).Paint("8f938c").Bar(new(-0.42f, 0.63f, -1.88f), new(-0.42f, 1.02f, -1.88f), 0.15f, 0.13f, 1, 8);
        s.Paint("4c4a45").Quad(new(-0.38f, 0.82f, 2.115f), new(0.38f, 0.82f, 2.115f), new(0.38f, 0.60f, 2.115f), new(-0.38f, 0.60f, 2.115f)).Paint(Chrome).Bar(new(-0.78f, 0.46f, 2.15f), new(0.78f, 0.46f, 2.15f), 0.055f, 0.055f, 1, 6);
        for (int n = 0; n < 4; n++) s.Quad(new(-0.36f, 0.80f - n * 0.055f, 2.12f), new(0.36f, 0.80f - n * 0.055f, 2.12f), new(0.36f, 0.78f - n * 0.055f, 2.12f), new(-0.36f, 0.78f - n * 0.055f, 2.12f));
        Seam(s, 0.822f, 0.83f, 1.0f, 0.42f);
        for (int side = -1; side <= 1; side += 2) s.Paint(Chrome).Box(new(side * 0.83f, 0.90f, -0.10f), new(0.03f, 0.03f, 0.14f)).Box(new(side * 0.87f, 1.16f, 0.78f), new(0.14f, 0.12f, 0.04f));
    }

    private static void Van(LifeShape s)
    {
        // A round delivery van in two colours: light above, dyed below.
        s.Paint(Dyed, 1);
        Shell(s, (2.05f, 0.66f, 0.40f, 0.80f, 0.92f), (1.92f, 0.78f, 0.30f, 0.90f, 1.02f), (1.45f, 0.84f, 0.28f, 1.02f, 1.10f), (-1.95f, 0.85f, 0.28f, 1.02f, 1.10f), (-2.06f, 0.80f, 0.34f, 1.00f, 1.08f));
        s.Paint("ece6d6").Skin(
        [
            [new(0, 1.76f, 0.95f), new(0.60f, 1.74f, 0.95f), new(0.72f, 1.62f, 0.95f), new(0.80f, 1.08f, 0.95f)],
            [new(0, 1.90f, 0.70f), new(0.62f, 1.86f, 0.70f), new(0.76f, 1.70f, 0.70f), new(0.82f, 1.08f, 0.70f)],
            [new(0, 1.92f, -1.85f), new(0.62f, 1.88f, -1.85f), new(0.76f, 1.70f, -1.85f), new(0.83f, 1.08f, -1.85f)],
            [new(0, 1.80f, -2.02f), new(0.58f, 1.76f, -2.02f), new(0.70f, 1.64f, -2.02f), new(0.78f, 1.08f, -2.02f)],
            [new(0, 1.80f, -2.02f), new(0, 1.76f, -2.02f), new(0, 1.64f, -2.02f), new(0, 1.08f, -2.02f)],
        ]);
        s.Paint(Glass).Quad(new(-0.64f, 1.70f, 1.00f), new(0.64f, 1.70f, 1.00f), new(0.74f, 1.08f, 1.48f), new(-0.74f, 1.08f, 1.48f));
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint(Glass).Triangle(new(side * 0.70f, 1.68f, 0.98f), new(side * 0.79f, 1.08f, 1.46f), new(side * 0.79f, 1.08f, 0.94f)).Quad(new(side * 0.768f, 1.66f, 0.90f), new(side * 0.774f, 1.66f, 0.30f), new(side * 0.832f, 1.14f, 0.30f), new(side * 0.830f, 1.14f, 0.92f));
            if (!s.Fine) continue;
            s.Paint("ece6d6").Beam(new(side * 0.76f, 1.08f, 1.47f), new(side * 0.66f, 1.72f, 0.98f), 0.035f);
            s.Paint(Chrome).Box(new(side * 0.86f, 0.92f, 0.34f), new(0.03f, 0.03f, 0.13f)).Box(new(side * 0.90f, 1.22f, 1.10f), new(0.13f, 0.15f, 0.04f)).Quad(new(side * 0.862f, 1.065f, 1.4f), new(side * 0.862f, 1.065f, -1.95f), new(side * 0.866f, 1.03f, -1.95f), new(side * 0.866f, 1.03f, 1.4f));
        }
        s.Paint(Glass).Quad(new(0.5f, 1.62f, -2.03f), new(-0.5f, 1.62f, -2.03f), new(-0.55f, 1.22f, -2.03f), new(0.55f, 1.22f, -2.03f));
        Arches(s, 0.862f, 1.36f, -1.30f, 0.33f);
        Wheels(s, 0.79f, 1.36f, -1.30f, 0.33f, 0.18f);
        Lamps(s, 0.52f, 0.70f, 2.045f, 0.11f);
        Lamps(s, 0.70f, 0.78f, -2.07f, 0.08f, true);
        if (!s.Fine) return;
        Seam(s, 0.858f, 0.23f, 1.02f, 0.34f);
        Seam(s, 0.850f, 0.93f, 1.02f, 0.34f);
        s.Paint(Chrome).Bar(new(-0.76f, 0.42f, 2.06f), new(0.76f, 0.42f, 2.06f), 0.05f, 0.05f, 1, 6).Bar(new(-0.76f, 0.42f, -2.10f), new(0.76f, 0.42f, -2.10f), 0.05f, 0.05f, 1, 6);
        // A rack with a ladder on the roof.
        s.Paint("7f7a6e");
        foreach (float z in (ReadOnlySpan<float>)[0.4f, -0.6f, -1.6f]) s.Beam(new(-0.62f, 1.97f, z), new(0.62f, 1.97f, z), 0.022f);
        s.Paint("b39564").Beam(new(0.12f, 2.02f, 0.75f), new(0.12f, 2.02f, -1.85f), 0.028f).Beam(new(0.46f, 2.02f, 0.75f), new(0.46f, 2.02f, -1.85f), 0.028f);
        for (int n = 0; n < 7; n++) s.Quad(new(0.12f, 2.03f, 0.50f - n * 0.36f), new(0.46f, 2.03f, 0.50f - n * 0.36f), new(0.46f, 2.03f, 0.55f - n * 0.36f), new(0.12f, 2.03f, 0.55f - n * 0.36f));
    }

    private static void Tractor(LifeShape s)
    {
        // Large wheels behind, small ones in front, and a farmer on the seat. The phase belongs to the large ones.
        s.Paint(Dyed, 1).Skin(
        [
            [new(0, 1.10f, 1.52f), new(0, 1.06f, 1.52f), new(0, 0.70f, 1.52f)], [new(0, 1.10f, 1.52f), new(0.20f, 1.05f, 1.52f), new(0.22f, 0.70f, 1.52f)],
            [new(0, 1.20f, 1.30f), new(0.23f, 1.14f, 1.30f), new(0.25f, 0.70f, 1.30f)], [new(0, 1.26f, 0.25f), new(0.25f, 1.19f, 0.25f), new(0.27f, 0.70f, 0.25f)], [new(0, 1.26f, 0.25f), new(0, 1.19f, 0.25f), new(0, 0.70f, 0.25f)],
        ]);
        s.Paint("4b4844").Box(new(0, 0.62f, 0.35f), new(0.36f, 0.30f, 2.3f)).Box(new(0, 0.70f, -0.62f), new(0.5f, 0.42f, 0.62f));
        for (int side = -1; side <= 1; side += 2)
        {
            Wheel(s, side * 0.62f, -0.66f, 0.68f, 0.30f, "d6b879");
            Wheel(s, side * 0.50f, 1.16f, 0.36f, 0.17f, "d6b879");
            // A mudguard over each large wheel.
            s.Paint("e2e2e2", 1);
            for (int n = 0; n < (s.Fine ? 5 : 2); n++)
            {
                float step = s.Fine ? 1 : 2.5f, a = -0.55f + n * 0.42f * step, b = a + 0.42f * step;
                Vector3 P(float turn, float x) => new(x, 0.68f + 0.77f * MathF.Cos(turn), -0.66f - 0.77f * MathF.Sin(turn));
                s.Quad(P(b, side * 0.42f), P(b, side * 0.80f), P(a, side * 0.80f), P(a, side * 0.42f));
            }
        }
        if (s.Fine)
        {
            s.Paint("4b4844").Bar(new(-0.5f, 0.42f, 1.16f), new(0.5f, 0.42f, 1.16f), 0.05f, 0.05f, 1, 6).Paint("3a3835").Quad(new(-0.17f, 1.02f, 1.528f), new(0.17f, 1.02f, 1.528f), new(0.18f, 0.74f, 1.528f), new(-0.18f, 0.74f, 1.528f));
            s.Paint("6b655c").Bar(new(0.13f, 1.2f, 0.95f), new(0.13f, 1.72f, 0.95f), 0.032f, 0.032f, 1, 7).Bar(new(0.13f, 1.34f, 0.95f), new(0.13f, 1.56f, 0.95f), 0.055f, 0.055f, 1, 7);
            s.Paint("3a3835").Bar(new(0, 1.12f, 0.2f), new(0, 1.34f, -0.02f), 0.02f, 0.02f, 1, 5);
            // The steering wheel.
            for (int n = 0; n < 8; n++)
            {
                (float sa, float ca) = MathF.SinCos(n * Mathf.Tau / 8);
                (float sb, float cb) = MathF.SinCos((n + 1) * Mathf.Tau / 8);
                s.Bar(new(ca * 0.17f, 1.35f + sa * 0.10f, -0.04f + sa * 0.13f), new(cb * 0.17f, 1.35f + sb * 0.10f, -0.04f + sb * 0.13f), 0.014f, 0.014f, 1, 3, 0);
            }
            for (int side = -1; side <= 1; side += 2) s.Paint("8c8c8c", 1).Quad(new(side * 0.262f, 1.08f, 1.2f), new(side * 0.268f, 1.08f, 0.4f), new(side * 0.274f, 1.02f, 0.4f), new(side * 0.268f, 1.02f, 1.2f));
        }
        else s.Paint("6b655c").Bar(new(0.13f, 1.2f, 0.95f), new(0.13f, 1.72f, 0.95f), 0.05f, 0.05f, 1, 3);
        Lamps(s, 0.27f, 0.98f, 1.50f, 0.075f);
        s.Paint("3f3a34").Box(new(0, 0.97f, -0.58f), new(0.44f, 0.08f, 0.40f)).Box(new(0, 1.12f, -0.78f), new(0.42f, 0.24f, 0.06f));
        Sitting(s, new(0, 1.02f, -0.56f), 0, "b7a98a", 0, 1, 0.48f, 0.36f);
        s.Paint(TailPaint, 0, -1).Box(new(-0.62f, 1.28f, -1.12f), new(0.08f, 0.08f, 0.05f));
    }

    /// <summary>Boards above each other, with a gap and two tones: a wall from one lower corner to its upper one, along a way.</summary>
    private static void Boards(LifeShape s, Vector3 low, Vector3 high, Vector3 along, int count, float gap)
    {
        if (!s.Fine) { s.Paint("987a54").Quad(low, low + along, high + along, high); return; }
        for (int n = 0; n < count; n++)
        {
            Vector3 a = low.Lerp(high, (n + gap) / count), b = low.Lerp(high, (n + 1 - gap) / count), thick = along.Cross(high - low).Normalized() * 0.02f;
            s.Paint((n % 3) switch { 0 => "987a54", 1 => "a88a62", _ => "8c6f4b" });
            s.Quad(b + thick, b + along + thick, a + along + thick, a + thick).Quad(a - thick, a + along - thick, b + along - thick, b - thick).Quad(b - thick, b + along - thick, b + along + thick, b + thick);
        }
        s.Paint("6b5338");
        foreach (float at in (ReadOnlySpan<float>)[0.04f, 0.5f, 0.96f]) s.Beam(low + along * at, low + along * at + (high - low) * 1.04f, 0.032f);
    }

    private static void Trailer(LifeShape s)
    {
        // It follows a tractor: the hook is at (0, 0.55, 1.95).
        s.Paint("8c6d49").Box(new(0, 0.74f, -0.1f), new(1.6f, 0.10f, 2.9f));
        for (int side = -1; side <= 1; side += 2)
        {
            Boards(s, new(side * 0.79f, 0.79f, 1.33f), new(side * 0.84f, 1.24f, 1.33f), new(0, 0, -2.86f), 3, 0.04f);
            s.Paint("5a5046").Beam(new(side * 0.05f, 0.62f, 1.95f), new(side * 0.55f, 0.66f, 1.2f), 0.035f);
        }
        Boards(s, new(-0.79f, 0.79f, 1.34f), new(-0.79f, 1.24f, 1.38f), new(1.58f, 0, 0), 3, 0.04f);
        Boards(s, new(-0.79f, 0.79f, -1.54f), new(-0.79f, 1.24f, -1.58f), new(1.58f, 0, 0), 3, 0.04f);
        Wheels(s, 0.66f, 0.62f, -0.88f, 0.38f, 0.2f, "d6b879");
        // Hay, higher than the boards.
        s.Paint("ffffff", 1).Skin(
        [
            [new(0, 1.05f, 1.36f), new(0.4f, 1.05f, 1.36f), new(0.74f, 1.0f, 1.36f)], [new(0, 1.58f, 1.10f), new(0.52f, 1.50f, 1.12f), new(0.88f, 1.16f, 1.2f)], [new(0, 1.74f, 0.3f), new(0.60f, 1.62f, 0.3f), new(0.93f, 1.20f, 0.3f)],
            [new(0, 1.70f, -0.6f), new(0.56f, 1.60f, -0.6f), new(0.92f, 1.18f, -0.6f)], [new(0, 1.56f, -1.32f), new(0.50f, 1.46f, -1.34f), new(0.86f, 1.14f, -1.42f)], [new(0, 1.05f, -1.56f), new(0.4f, 1.05f, -1.56f), new(0.74f, 1.0f, -1.56f)],
        ]);
        s.Paint(TailPaint, 0, -1).Box(new(-0.68f, 0.70f, -1.57f), new(0.12f, 0.08f, 0.04f)).Box(new(0.68f, 0.70f, -1.57f), new(0.12f, 0.08f, 0.04f));
        if (!s.Fine) return;
        s.Paint("6f5a3e");
        foreach (float z in (ReadOnlySpan<float>)[0.7f, -0.9f]) s.Bar(new(-0.93f, 1.17f, z), new(-0.565f, 1.58f, z), 0.014f, 0.014f, 1, 3).Bar(new(-0.565f, 1.58f, z), new(0, 1.68f, z), 0.014f, 0.014f, 1, 3).Bar(new(0, 1.68f, z), new(0.565f, 1.58f, z), 0.014f, 0.014f, 1, 3).Bar(new(0.565f, 1.58f, z), new(0.93f, 1.17f, z), 0.014f, 0.014f, 1, 3);
    }

    private static void Cart(LifeShape s)
    {
        // Two high wheels; the shafts reach ahead to 2.6 m. The animal stands with its middle at z = 2.0 (PullOf).
        s.Paint("8c6d49").Box(new(0, 0.80f, -0.05f), new(1.15f, 0.08f, 1.75f));
        for (int side = -1; side <= 1; side += 2)
        {
            Boards(s, new(side * 0.57f, 0.84f, 0.80f), new(side * 0.66f, 1.20f, 0.84f), new(0, 0, -1.70f), 2, 0.05f);
            Spokes(s, side * 0.70f, -0.08f, 0.55f, 0.07f, "6e5338", "8d6d48", 5, 0.17f);
            s.Paint("7a5d3e").Tube([(new(side * 0.44f, 0.76f, 0.7f), 0.03f, 0.035f), (new(side * 0.50f, 0.76f, 1.65f), 0.028f, 0.03f), (new(side * 0.34f, 0.84f, 2.6f), 0.022f, 0.022f)], s.Few, 3);
        }
        Boards(s, new(-0.57f, 0.84f, -0.90f), new(-0.60f, 1.14f, -0.94f), new(1.16f, 0, 0), 2, 0.05f);
        s.Paint("4a4038").Bar(new(-0.7f, 0.55f, -0.08f), new(0.7f, 0.55f, -0.08f), 0.045f, 0.045f, 1, s.Few);
        // The load: hay, or whatever colour it is given.
        s.Paint("ffffff", 1).Ball(new(0, 1.08f, -0.32f), new(0.62f, 0.44f, 0.62f), 5, s.Fine ? 9 : 5).Paint("dcdcdc", 1).Ball(new(0.22f, 1.18f, -0.55f), new(0.40f, 0.34f, 0.38f), 4, s.Fine ? 7 : 4);
        s.Paint("7a5d3e").Box(new(0, 1.10f, 0.58f), new(1.24f, 0.05f, 0.30f));
        Sitting(s, new(-0.12f, 1.13f, 0.56f), 0, "a79a80", 0, 1, 0.46f, 0.24f);
        if (!s.Fine) return;
        // The reins.
        s.Paint("5b4a36").Bar(new(-0.26f, 1.36f, 1.02f), new(-0.12f, 1.26f, 2.65f), 0.008f, 0.008f, 1, 3, 0).Bar(new(0.02f, 1.36f, 1.02f), new(0.12f, 1.26f, 2.65f), 0.008f, 0.008f, 1, 3, 0);
    }

    private static void Bicycle(LifeShape s)
    {
        // The feet tread with the wheels: give a stride of about 0.35. Its lamp then shines a little too.
        Spokes(s, 0, 0.52f, 0.34f, 0.035f, "35322f", "a8a59c", 4, 0.11f);
        Spokes(s, 0, -0.52f, 0.34f, 0.035f, "35322f", "a8a59c", 4, 0.11f);
        s.Paint("6e7a66").Beam(new(0, 0.34f, -0.52f), new(0, 0.80f, -0.16f), 0.016f).Beam(new(0, 0.30f, -0.02f), new(0, 0.86f, -0.18f), 0.02f).Beam(new(0, 0.30f, -0.02f), new(0, 0.82f, 0.36f), 0.02f).Beam(new(0, 0.34f, 0.52f), new(0, 1.0f, 0.34f), 0.02f);
        if (s.Fine)
        {
            s.Beam(new(0, 0.34f, -0.52f), new(0, 0.30f, -0.02f), 0.016f).Beam(new(0, 0.80f, -0.16f), new(0, 0.84f, 0.36f), 0.018f);
            s.Paint("4a3a2c").Tube([(new(0, 0.90f, -0.32f), 0.09f, 0.03f), (new(0, 0.90f, -0.04f), 0.03f, 0.025f)], 5, 3).Paint("b3aea2").Bar(new(-0.27f, 1.02f, 0.24f), new(0, 1.03f, 0.34f), 0.014f, 0.014f, 1, 4).Bar(new(0.27f, 1.02f, 0.24f), new(0, 1.03f, 0.34f), 0.014f, 0.014f, 1, 4);
            // A basket in front and a rack behind.
            s.Paint("b8975f").Up(0, 0.56f, [(0.84f, 0.12f, 0.09f), (1.04f, 0.17f, 0.13f)], 1, 7).Paint("d7cba9").Ball(new(0, 1.03f, 0.56f), new(0.14f, 0.05f, 0.11f), 3, 6);
            s.Paint("5d584f").Box(new(0, 0.74f, -0.58f), new(0.16f, 0.02f, 0.36f));
            s.Paint(TailPaint, 0, -1.5f).Box(new(0, 0.68f, -0.78f), new(0.05f, 0.06f, 0.03f));
        }
        s.Paint(LampPaint, 0, 2).Bar(new(0, 0.86f, 0.42f), new(0, 0.86f, 0.47f), 0.045f, 0.035f, 1, s.Fine ? 6 : 3, 2);
        // The rider. The seat is at 0.92.
        Sitting(s, new(0, 0.92f, -0.20f), 0, Dyed, 1, 0, 0.46f, 0.16f, false);
        for (int side = 1; side >= -1; side -= 2)
        {
            s.Part(side > 0 ? LifePart.LeftLeg : LifePart.RightLeg, new(0, 0.95f, -0.18f)).Paint("6a6253", 0, 4);
            Vector3 hip = new(side * 0.085f, 0.95f, -0.18f), knee = new(side * 0.11f, 0.68f, 0.14f), foot = new(side * 0.10f, 0.26f, 0.0f);
            s.Bar(hip, knee, 0.085f, 0.065f, 1, s.Few, 0).Bar(knee, foot, 0.065f, 0.045f, 1, s.Few, s.Fine ? 1 : 0);
            if (s.Fine) s.Paint("46362a", 0, 4).Box(foot + new Vector3(0, -0.03f, 0.06f), new(0.08f, 0.07f, 0.23f), 0.8f, 0.8f);
        }
        s.Part(LifePart.Still);
    }

    private static void Handcart(LifeShape s)
    {
        // The person who pushes stands at z = -1.35 with the arms lifted by about 0.7.
        for (int side = -1; side <= 1; side += 2)
        {
            Spokes(s, side * 0.42f, 0.12f, 0.32f, 0.05f, "6e5338", "8d6d48", 4, 0.17f);
            Boards(s, new(side * 0.34f, 0.46f, 0.72f), new(side * 0.42f, 0.74f, 0.78f), new(0, 0, -1.20f), 2, 0.05f);
            s.Paint("7a5d3e").Beam(new(side * 0.30f, 0.44f, 0.6f), new(side * 0.24f, 0.98f, -1.0f), 0.022f);
            if (s.Fine) s.Beam(new(side * 0.30f, 0.50f, -0.40f), new(side * 0.30f, 0.0f, -0.46f), 0.022f);
        }
        s.Paint("8c6d49").Box(new(0, 0.45f, 0.12f), new(0.70f, 0.05f, 1.2f));
        Boards(s, new(-0.34f, 0.46f, 0.72f), new(-0.40f, 0.74f, 0.78f), new(0.72f, 0, 0), 2, 0.05f);
        s.Paint("ffffff", 1).Ball(new(-0.02f, 0.66f, 0.36f), new(0.33f, 0.23f, 0.32f), 4, s.Fine ? 7 : 4).Paint("d2d2d2", 1).Ball(new(0.05f, 0.64f, -0.10f), new(0.30f, 0.20f, 0.28f), 4, s.Fine ? 7 : 4);
        if (s.Fine) { s.Paint("b48f58").Ball(new(-0.16f, 0.80f, 0.12f), new(0.16f, 0.14f, 0.18f), 4, 6); s.Paint("7a5d3e").Bar(new(-0.25f, 0.96f, -0.94f), new(0.25f, 0.96f, -0.94f), 0.018f, 0.018f, 1, 5); }
    }

    private static void Moped(LifeShape s)
    {
        foreach (float z in (ReadOnlySpan<float>)[0.60f, -0.56f])
        {
            s.Part(LifePart.Wheel, new(0, 0.27f, z)).Paint(Rubber).Bar(new(-0.055f, 0.27f, z), new(0.055f, 0.27f, z), 0.27f, 0.27f, 1, s.Fine ? 12 : 6);
            if (s.Fine) for (int side = -1; side <= 1; side += 2) s.Paint(Hub).Bar(new(side * 0.05f, 0.27f, z), new(side * 0.065f, 0.27f, z), 0.15f, 0.13f, 1, 6, 2).Paint("6d685e").Box(new(side * 0.066f, 0.27f, z), new(0.004f, 0.05f, 0.24f));
        }
        // A leg shield, a step, and a round body under the seat: dyed.
        s.Part(LifePart.Still).Paint(Dyed, 1);
        s.Quad(new(-0.17f, 0.88f, 0.40f), new(0.17f, 0.88f, 0.40f), new(0.23f, 0.40f, 0.32f), new(-0.23f, 0.40f, 0.32f)).Box(new(0, 0.33f, 0.10f), new(0.36f, 0.06f, 0.52f));
        s.Tube([(new(0, 0.42f, -0.12f), 0.15f, 0.10f), (new(0, 0.50f, -0.32f), 0.20f, 0.19f), (new(0, 0.52f, -0.62f), 0.19f, 0.17f), (new(0, 0.50f, -0.88f), 0.07f, 0.07f)], s.Fine ? 8 : 4, 3);
        s.Tube([(new(0, 0.52f, 0.84f), 0.05f, 0.03f), (new(0, 0.60f, 0.66f), 0.10f, 0.05f), (new(0, 0.56f, 0.44f), 0.08f, 0.05f)], s.Fine ? 6 : 3, 3);
        s.Paint("a8a59c").Bar(new(0, 0.27f, 0.60f), new(0, 0.98f, 0.36f), 0.035f, 0.035f, 1, s.Few);
        s.Paint("453a30").Tube([(new(0, 0.70f, -0.76f), 0.12f, 0.05f), (new(0, 0.73f, -0.40f), 0.15f, 0.06f), (new(0, 0.71f, -0.10f), 0.09f, 0.045f)], s.Fine ? 6 : 4, 3);
        s.Paint(LampPaint, 0, 1).Bar(new(0, 0.94f, 0.42f), new(0, 0.94f, 0.48f), 0.075f, 0.06f, 1, s.Fine ? 8 : 4, 2);
        s.Paint(TailPaint, 0, -1).Box(new(0, 0.58f, -0.90f), new(0.09f, 0.07f, 0.03f));
        if (s.Fine)
        {
            s.Paint("a8a59c").Bar(new(-0.30f, 1.0f, 0.30f), new(0.30f, 1.0f, 0.30f), 0.017f, 0.017f, 1, 5).Bar(new(-0.24f, 1.0f, 0.31f), new(-0.29f, 1.18f, 0.33f), 0.008f, 0.008f, 1, 3).Box(new(-0.29f, 1.2f, 0.33f), new(0.10f, 0.07f, 0.02f));
            Crate(s, new(0, 0.86f, -0.92f), new(0.36f, 0.26f, 0.32f), "a98a5f");
        }
        Sitting(s, new(0, 0.77f, -0.30f), 0, "9a8c74", 0, 3, 0.56f, 0.22f);
    }

    private static void SteeringWheel(LifeShape s, float up, float ahead) => s.Paint("55514b").Bar(new(0, up - 0.3f, ahead + 0.2f), new(0, up, ahead), 0.022f, 0.022f, 1, 5).Bar(new(0, up, ahead), new(0, up + 0.015f, ahead - 0.01f), 0.16f, 0.16f, 1, 8);

    private static void Forklift(LifeShape s)
    {
        s.Paint("cfcfcf", 1);
        Shell(s, (0.62f, 0.44f, 0.22f, 0.52f, 0.56f), (0.10f, 0.48f, 0.20f, 0.62f, 0.68f), (-0.20f, 0.50f, 0.20f, 0.84f, 0.92f), (-0.95f, 0.50f, 0.20f, 0.84f, 0.92f), (-1.18f, 0.42f, 0.28f, 0.74f, 0.84f));
        s.Paint("4a4744").Box(new(0, 0.40f, -1.06f), new(0.92f, 0.26f, 0.30f), 0.95f, 0.8f); // the weight behind
        for (int side = -1; side <= 1; side += 2) { Wheel(s, side * 0.45f, 0.46f, 0.30f, 0.2f); Wheel(s, side * 0.42f, -0.78f, 0.30f, 0.17f); }
        // The guard over the driver.
        s.Paint("4a4744");
        foreach ((float x, float z, float zu) in (ReadOnlySpan<(float, float, float)>)[(0.42f, 0.46f, 0.30f), (-0.42f, 0.46f, 0.30f), (0.42f, -0.86f, -0.76f), (-0.42f, -0.86f, -0.76f)]) s.Beam(new(x, 0.55f, z), new(x, 1.98f, zu), 0.03f);
        if (s.Fine) { s.Beam(new(-0.42f, 1.98f, 0.3f), new(-0.42f, 1.98f, -0.76f), 0.03f).Beam(new(0.42f, 1.98f, 0.3f), new(0.42f, 1.98f, -0.76f), 0.03f); for (int n = 0; n < 6; n++) s.Box(new(0, 1.98f, 0.28f - n * 0.205f), new(0.86f, 0.03f, 0.06f)); }
        else s.Quad(new(-0.44f, 2f, -0.78f), new(0.44f, 2f, -0.78f), new(0.44f, 2f, 0.32f), new(-0.44f, 2f, 0.32f));
        // The mast, the forks, and a pallet with a crate and sacks on it.
        s.Paint("3d3b39");
        for (int side = -1; side <= 1; side += 2) s.Box(new(side * 0.28f, 1.10f, 0.78f), new(0.08f, 1.95f, 0.12f)).Box(new(side * 0.22f, 0.30f, 1.30f), new(0.11f, 0.04f, 1.0f));
        if (s.Fine) s.Box(new(0, 1.98f, 0.78f), new(0.6f, 0.08f, 0.10f)).Box(new(0, 0.52f, 0.85f), new(0.76f, 0.07f, 0.05f)).Box(new(0, 0.80f, 0.85f), new(0.76f, 0.07f, 0.05f)).Paint("8f8b80").Bar(new(0, 0.3f, 0.78f), new(0, 1.5f, 0.78f), 0.035f, 0.035f, 1, 6);
        s.Paint("a88a5e").Box(new(0, 0.385f, 1.38f), new(1.0f, 0.12f, 0.86f));
        if (s.Fine) { Crate(s, new(-0.22f, 0.70f, 1.38f), new(0.50f, 0.50f, 0.72f)); s.Paint("cdbd99").Ball(new(0.26f, 0.56f, 1.38f), new(0.23f, 0.13f, 0.36f), 4, 7).Ball(new(0.26f, 0.76f, 1.36f), new(0.22f, 0.12f, 0.34f), 4, 7); }
        else s.Paint("a5835a").Box(new(0, 0.68f, 1.38f), new(0.92f, 0.48f, 0.76f));
        if (s.Fine) { s.Paint("3f3a34").Box(new(0, 0.94f, -0.34f), new(0.42f, 0.07f, 0.4f)); SteeringWheel(s, 1.12f, 0.16f); }
        Sitting(s, new(0, 0.97f, -0.36f), 0, "c8a868", 0, 3, 0.44f, 0.26f, s.Fine);
        s.Paint(LampPaint, 0, 1).Box(new(0.36f, 1.86f, 0.36f), new(0.11f, 0.09f, 0.05f)).Box(new(-0.36f, 1.86f, 0.36f), new(0.11f, 0.09f, 0.05f)).Paint(TailPaint, 0, -1).Box(new(0.33f, 0.70f, -1.17f), new(0.10f, 0.07f, 0.04f)).Box(new(-0.33f, 0.70f, -1.17f), new(0.10f, 0.07f, 0.04f));
    }

    private static void Tug(LifeShape s)
    {
        // Low and heavy, to pull aircraft and small carts. The hook is behind at (0, 0.42, -1.4).
        s.Paint("d8d8d8", 1);
        Shell(s, (1.30f, 0.56f, 0.28f, 0.68f, 0.76f), (1.16f, 0.64f, 0.22f, 0.76f, 0.84f), (0.30f, 0.67f, 0.20f, 0.78f, 0.86f), (0.24f, 0.67f, 0.20f, 0.50f, 0.54f), (-0.40f, 0.67f, 0.20f, 0.50f, 0.54f), (-0.46f, 0.67f, 0.20f, 0.66f, 0.72f), (-1.12f, 0.66f, 0.22f, 0.66f, 0.72f), (-1.24f, 0.60f, 0.28f, 0.60f, 0.66f));
        Arches(s, 0.683f, 0.76f, -0.76f, 0.34f);
        Wheels(s, 0.62f, 0.76f, -0.76f, 0.34f, 0.2f);
        s.Paint("3f3a34").Box(new(0, 0.62f, -0.22f), new(0.5f, 0.12f, 0.40f)).Box(new(0, 0.84f, -0.46f), new(0.5f, 0.36f, 0.08f));
        Sitting(s, new(0, 0.68f, -0.20f), 0, "b9b090", 0, 0, 0.44f, 0.30f);
        Lamps(s, 0.42f, 0.60f, 1.28f, 0.085f);
        s.Paint(TailPaint, 0, -1).Box(new(0.48f, 0.56f, -1.25f), new(0.11f, 0.08f, 0.04f)).Box(new(-0.48f, 0.56f, -1.25f), new(0.11f, 0.08f, 0.04f));
        s.Paint("4a4744").Box(new(0, 0.38f, 1.31f), new(1.16f, 0.16f, 0.08f)).Beam(new(0, 0.42f, -1.2f), new(0, 0.42f, -1.42f), 0.05f);
        if (!s.Fine) return;
        SteeringWheel(s, 1.04f, 0.18f);
        // Light bands along the sides, a grille, a warm lamp on a post, a tool box.
        for (int side = -1; side <= 1; side += 2) s.Paint("e4d9b4").Quad(new(side * 0.684f, 0.46f, 0.34f), new(side * 0.684f, 0.46f, -0.34f), new(side * 0.684f, 0.38f, -0.34f), new(side * 0.684f, 0.38f, 0.34f));
        s.Paint("3a3835");
        for (int n = 0; n < 4; n++) s.Quad(new(-0.26f, 0.70f - n * 0.06f, 1.305f), new(0.26f, 0.70f - n * 0.06f, 1.305f), new(0.26f, 0.67f - n * 0.06f, 1.305f), new(-0.26f, 0.67f - n * 0.06f, 1.305f));
        s.Paint("6b665d").Bar(new(-0.5f, 0.7f, -0.9f), new(-0.5f, 1.62f, -0.9f), 0.02f, 0.02f, 1, 5).Paint("dba95a", 0, 1).Bar(new(-0.5f, 1.62f, -0.9f), new(-0.5f, 1.74f, -0.9f), 0.05f, 0.04f, 1, 7);
        s.Paint("8d8778").Box(new(0.18f, 0.80f, -0.86f), new(0.62f, 0.16f, 0.36f), 0.96f, 0.94f);
    }

    private static void Lorry(LifeShape s)
    {
        // The lorry of a base, 5.4 m: a cab with a short nose, and an open bed with crates and drums, by which one knows it from above.
        s.Paint("3f3d3a").Box(new(0, 0.66f, -0.35f), new(0.96f, 0.20f, 4.7f));
        s.Paint(Dyed, 1);
        Shell(s, (2.62f, 0.72f, 0.52f, 1.00f, 1.12f), (2.48f, 0.84f, 0.46f, 1.16f, 1.28f), (1.66f, 0.94f, 0.46f, 1.26f, 1.38f), (0.72f, 0.98f, 0.52f, 1.30f, 1.40f));
        Cabin(s, 1.62f, 1.36f, 0.80f, 0.74f, 1.36f, 2.10f, 0.90f, 0.80f, "f4f4f4", 1);
        // The bed: a floor of boards, and low sides.
        s.Paint("86684a").Box(new(0, 0.98f, -1.10f), new(2.06f, 0.14f, 3.3f));
        s.Paint("e0e0e0", 1);
        for (int side = -1; side <= 1; side += 2) s.Box(new(side * 1.03f, 1.24f, -1.10f), new(0.07f, 0.44f, 3.3f));
        s.Box(new(0, 1.24f, -2.74f), new(2.06f, 0.44f, 0.07f)).Box(new(0, 1.40f, 0.52f), new(2.06f, 0.76f, 0.08f));
        // Its load.
        if (s.Fine) { Crate(s, new(-0.48f, 1.44f, -0.10f), new(0.88f, 0.78f, 0.92f)); Crate(s, new(0.48f, 1.36f, -0.16f), new(0.82f, 0.62f, 0.84f), "b08e62"); Crate(s, new(-0.46f, 1.34f, -1.20f), new(0.92f, 0.58f, 0.96f), "98a078"); }
        else s.Paint("a5835a").Box(new(-0.48f, 1.44f, -0.10f), new(0.88f, 0.78f, 0.92f)).Paint("b08e62").Box(new(0.48f, 1.36f, -0.16f), new(0.82f, 0.62f, 0.84f)).Paint("98a078").Box(new(-0.46f, 1.34f, -1.20f), new(0.92f, 0.58f, 0.96f));
        foreach ((float x, float z, string colour) in (ReadOnlySpan<(float, float, string)>)[(0.34f, -1.06f, "b4552f"), (0.74f, -1.62f, "46708a"), (0.20f, -1.72f, "b4552f")]) s.Paint(colour).Bar(new(x, 1.05f, z), new(x, 1.76f, z), 0.27f, 0.27f, 1, s.Fine ? 10 : 6, 2);
        s.Paint("cdbd99").Ball(new(-0.44f, 1.20f, -2.22f), new(0.44f, 0.20f, 0.34f), 4, s.Few);
        Arches(s, 0.985f, 1.72f, 1.72f, 0.46f);
        Wheels(s, 0.90f, 1.72f, -1.80f, 0.46f, 0.26f);
        if (s.Fine) Wheels(s, 0.90f, -0.72f, -0.72f, 0.46f, 0.26f);
        Lamps(s, 0.60f, 0.90f, 2.62f, 0.12f);
        Lamps(s, 0.80f, 0.78f, -2.80f, 0.08f, true);
        if (!s.Fine) return;
        s.Paint(Chrome).Bar(new(-0.90f, 0.52f, 2.68f), new(0.90f, 0.52f, 2.68f), 0.07f, 0.07f, 1, 6);
        for (int n = 0; n < 4; n++) s.Paint("4c4a45").Box(new(0, 0.74f + n * 0.09f, 2.64f), new(0.66f, 0.04f, 0.04f));
        for (int side = -1; side <= 1; side += 2) s.Paint(Chrome).Box(new(side * 1.06f, 1.62f, 1.44f), new(0.16f, 0.24f, 0.04f));
    }

    private static void FuelCart(LifeShape s)
    {
        // A tank on wheels with a hose. It follows a tug: its eye is at (0, 0.42, 1.75).
        s.Paint("55514b").Box(new(0, 0.46f, 0), new(0.92f, 0.12f, 2.3f));
        Wheels(s, 0.52f, 0.72f, -0.72f, 0.32f, 0.17f);
        s.Paint(Dyed, 1);
        if (!s.Fine) s.Tube([(new(0, 0.95f, 1.03f), 0.46f, 0.42f), (new(0, 0.95f, -1.03f), 0.46f, 0.42f)], 6, 3);
        else s.Tube([(new(0, 0.95f, 1.06f), 0.16f, 0.16f), (new(0, 0.95f, 0.98f), 0.42f, 0.38f), (new(0, 0.95f, 0), 0.47f, 0.43f), (new(0, 0.95f, -0.98f), 0.42f, 0.38f), (new(0, 0.95f, -1.06f), 0.16f, 0.16f)], 12, 3);
        for (int side = -1; side <= 1; side += 2) s.Paint("55514b").Beam(new(side * 0.35f, 0.44f, 1.1f), new(0, 0.42f, 1.75f), 0.03f);
        s.Paint(TailPaint, 0, -1).Box(new(0.36f, 0.50f, -1.17f), new(0.1f, 0.07f, 0.04f)).Box(new(-0.36f, 0.50f, -1.17f), new(0.1f, 0.07f, 0.04f));
        if (!s.Fine) return;
        s.Paint("e4d9b4");
        foreach (float z in (ReadOnlySpan<float>)[0.55f, -0.55f]) s.Tube([(new(0, 0.95f, z + 0.045f), 0.468f, 0.428f), (new(0, 0.95f, z - 0.045f), 0.468f, 0.428f)], 12);
        s.Paint("6b665d").Bar(new(0, 1.36f, 0.1f), new(0, 1.46f, 0.1f), 0.16f, 0.14f, 1, 9).Bar(new(-0.3f, 1.2f, -0.9f), new(-0.3f, 1.5f, -0.9f), 0.02f, 0.02f, 1, 4).Bar(new(-0.3f, 1.5f, -0.9f), new(-0.3f, 1.5f, 0.9f), 0.02f, 0.02f, 1, 4).Bar(new(-0.3f, 1.5f, 0.9f), new(-0.3f, 1.2f, 0.9f), 0.02f, 0.02f, 1, 4);
        // The hose lies in rings on its hook.
        s.Paint("2f2d2b").Hoop(new(0.52f, 0.86f, -0.05f), 0.24f, 0.17f, 0.07f, 12).Hoop(new(0.56f, 0.83f, 0.02f), 0.21f, 0.15f, 0.06f, 11).Paint("b9a35e").Bar(new(0.56f, 0.66f, 0.18f), new(0.56f, 0.60f, 0.42f), 0.035f, 0.02f, 1, 6);
    }
}
