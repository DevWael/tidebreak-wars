using Godot;

namespace TidebreakWars.Game;

// Animals. The colour of the single one is laid over the natural coat: white leaves it as it is, light greys and browns vary it.
public static partial class LifeModels
{
    /// <summary>The measures of an animal with four legs, in m.</summary>
    /// <param name="Long">From the breast to the tail.</param>
    /// <param name="Back">The height of the back.</param>
    /// <param name="Deep">Half the depth of the trunk.</param>
    /// <param name="Neck">Where the neck begins (height, ahead).</param>
    /// <param name="Poll">Where the head sits (height, ahead).</param>
    /// <param name="Nose">Where the mouth is (height, ahead).</param>
    private sealed record Beast(float Long, float Back, float Deep, float Wide, float Leg, Vector2 Neck, Vector2 Poll, Vector2 Nose, float NeckThick, float HeadThick, string Coat, string Legs, string Face, string Muzzle, float Ear, bool EarsHang, string Hoof = "3a322b");

    private static void Animal(LifeShape s, LifeKind kind)
    {
        switch (kind)
        {
            case LifeKind.Sheep: Sheep(s, 1); break;
            case LifeKind.Lamb: Sheep(s, 0.6f); break;
            case LifeKind.Dog: Dog(s); break;
            case LifeKind.Cow: Cow(s); break;
            case LifeKind.Buffalo: Buffalo(s); break;
            case LifeKind.Donkey: Donkey(s); break;
            case LifeKind.Goat: Goat(s); break;
            case LifeKind.Hen: Hen(s); break;
            case LifeKind.Goose: Goose(s); break;
            case LifeKind.Heron: Heron(s); break;
            case LifeKind.Wader: Wader(s); break;
            case LifeKind.Gull: Gull(s); break;
            case LifeKind.HeronFlying: HeronFlying(s); break;
            case LifeKind.WaderFlying: WaderFlying(s); break;
        }
    }

    private static Vector3 Ahead(Vector2 at, float x = 0) => new(x, at.X, at.Y);

    /// <summary>Trunk, legs, neck and head. What is typical for one kind is added by its own method.</summary>
    private static void Trunk(LifeShape s, Beast b)
    {
        float half = b.Long / 2, middle = b.Back - b.Deep;
        s.Part(LifePart.Still).Paint(b.Coat, 1);
        s.Tube([(new(0, b.Back - b.Deep * 0.85f, -half), b.Wide * 0.42f, b.Deep * 0.45f), (new(0, b.Back - b.Deep * 0.95f, -half * 0.86f), b.Wide * 0.86f, b.Deep * 0.85f), (new(0, middle - b.Deep * 0.02f, -half * 0.35f), b.Wide, b.Deep * 1.0f),
            (new(0, middle - b.Deep * 0.04f, half * 0.25f), b.Wide * 1.02f, b.Deep * 1.04f), (new(0, middle + b.Deep * 0.04f, half * 0.78f), b.Wide * 0.82f, b.Deep * 0.92f), (new(0, middle + b.Deep * 0.15f, half), b.Wide * 0.42f, b.Deep * 0.55f)], 0, 3);
        // Shoulders and thighs stand out of the trunk, and the withers rise above it: without them it is a barrel.
        if (s.Fine && b.Long > 0.9f)
        {
            for (int side = -1; side <= 1; side += 2) s.Ball(new(side * b.Wide * 0.55f, middle + b.Deep * 0.05f, -half * 0.66f), new(b.Wide * 0.48f, b.Deep * 0.86f, half * 0.30f), 4, 6).Ball(new(side * b.Wide * 0.52f, middle - b.Deep * 0.05f, half * 0.62f), new(b.Wide * 0.44f, b.Deep * 0.88f, half * 0.24f), 4, 6);
            s.Ball(new(0, b.Back - b.Deep * 0.22f, half * 0.55f), new(b.Wide * 0.42f, b.Deep * 0.34f, half * 0.34f), 4, 6);
        }
        float hip = middle - b.Deep * 0.1f;
        for (int n = 0; n < 4; n++)
        {
            int side = n % 2 == 0 ? 1 : -1;
            bool front = n < 2;
            float x = side * b.Wide * 0.58f, z = front ? half * 0.66f : -half * 0.74f, bend = front ? 0.01f : -0.07f * b.Back;
            s.Part(side > 0 == front ? LifePart.LeftLeg : LifePart.RightLeg, new(0, hip, z)).Paint(b.Legs, 1);
            if (s.Fine)
            {
                s.Tube([(new(x, hip, z), b.Leg * (front ? 1.5f : 1.9f), b.Leg * (front ? 1.9f : 2.6f)), (new(x, hip * 0.55f, z + bend), b.Leg * 0.92f, b.Leg * 1.1f), (new(x, 0.06f * b.Back, z + bend * 0.5f), b.Leg * 0.7f, b.Leg * 0.75f)], 5);
                s.Paint(b.Hoof).Bar(new(x, 0.07f * b.Back, z + bend * 0.5f), new(x, 0, z + bend * 0.5f + b.Leg * 0.3f), b.Leg * 0.8f, b.Leg * 1.05f, 1, 5, 0);
            }
            else s.Tube([(new(x, hip, z), b.Leg * 1.5f, b.Leg * 1.9f), (new(x, 0, z), b.Leg * 0.9f, b.Leg * 0.9f)], 3);
        }
        s.Part(LifePart.Neck, Ahead(b.Neck)).Paint(b.Coat, 1);
        Vector3 neck = Ahead(b.Neck), poll = Ahead(b.Poll), nose = Ahead(b.Nose), brow = poll.Lerp(nose, 0.45f);
        s.Tube([(neck - new Vector3(0, b.NeckThick * 0.3f, b.NeckThick * 0.7f), b.NeckThick, b.NeckThick * 1.35f), (neck.Lerp(poll, 0.55f), b.NeckThick * 0.8f, b.NeckThick), (poll, b.HeadThick * 0.85f, b.HeadThick * 0.9f)], s.Fine ? 7 : 4);
        s.Paint(b.Face, 1);
        Vector3 along = (nose - poll).Normalized();
        s.Tube([(poll - along * b.HeadThick * 0.75f, b.HeadThick * 0.55f, b.HeadThick * 0.55f), (poll + along * b.HeadThick * 0.15f, b.HeadThick, b.HeadThick * 1.08f), (brow, b.HeadThick * 0.82f, b.HeadThick * 0.86f), (nose - along * b.HeadThick * 0.35f, b.HeadThick * 0.6f, b.HeadThick * 0.6f)], s.Fine ? 7 : 4, 1);
        s.Paint(b.Muzzle, 1).Tube([(nose - along * b.HeadThick * 0.4f, b.HeadThick * 0.62f, b.HeadThick * 0.62f), (nose, b.HeadThick * 0.5f, b.HeadThick * 0.48f)], s.Fine ? 7 : 4, 2);
        s.Paint(b.Face, 1);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 root = poll + new Vector3(side * b.HeadThick * 0.7f, b.HeadThick * 0.6f, -b.HeadThick * 0.1f), tip = root + new Vector3(side * b.Ear * 0.75f, b.EarsHang ? -b.Ear * 0.45f : b.Ear * 0.85f, -b.Ear * 0.15f);
            Vector3 wide = (b.EarsHang ? Vector3.Forward : new Vector3(0, 0.15f, 1)) * b.Ear * 0.28f;
            s.Triangle(root + wide, tip, root - wide);
            if (!s.Fine) continue;
            s.Triangle(root + wide, root.Lerp(tip, 0.5f) + new Vector3(0, b.Ear * 0.1f, b.Ear * 0.22f), tip);
        }
        if (!s.Fine) return;
        s.Paint("1f1a17");
        for (int side = -1; side <= 1; side += 2) s.Ball(poll + along * b.HeadThick * 0.55f + new Vector3(side * b.HeadThick * 0.84f, b.HeadThick * 0.34f, 0), Vector3.One * b.HeadThick * 0.15f, 3, 4);
    }

    /// <summary>A tail that hangs, with a tuft.</summary>
    private static void Tail(LifeShape s, Beast b, float down, float thick, string tuft)
    {
        float z = -b.Long / 2;
        s.Part(LifePart.Still).Paint(b.Coat, 1).Tube([(new(0, b.Back - b.Deep * 0.4f, z + 0.03f), thick, thick), (new(0, b.Back - b.Deep * 0.8f, z - thick * 2), thick * 0.8f, thick * 0.8f), (new(0, b.Back - down * 0.72f, z - thick * 2.2f), thick * 0.7f, thick * 0.7f)], s.Fine ? 4 : 3);
        s.Paint(tuft, 1).Tube([(new(0, b.Back - down * 0.7f, z - thick * 2.2f), thick * 0.7f, thick * 0.7f), (new(0, b.Back - down * 0.86f, z - thick * 2.4f), thick * 1.6f, thick * 1.6f), (new(0, b.Back - down, z - thick * 2), thick * 0.3f, thick * 0.3f)], s.Fine ? 5 : 3);
    }

    private static void Sheep(LifeShape s, float k)
    {
        bool lamb = k < 1;
        float leg = lamb ? 1.25f : 1;
        var b = new Beast(1.02f * k, 0.80f * k * (lamb ? 1.08f : 1), 0.235f * k, 0.215f * k, 0.034f * k * leg, new Vector2(0.60f, 0.42f) * k, new Vector2(0.83f, 0.66f) * k, new Vector2(0.71f, 0.90f) * k, 0.105f * k, 0.078f * k * (lamb ? 1.15f : 1), "e6dfcd", "5b5046", lamb ? "d8cfbc" : "544a42", lamb ? "a89684" : "3b332e", 0.15f * k, true);
        Trunk(s, b);
        s.Part(LifePart.Still).Paint("ece6d6", 1);
        if (!lamb)
        {
            // Wool: soft lumps that break the line of the back.
            float up = b.Back - b.Deep;
            foreach ((float x, float y, float z, float size) in s.Fine ? (ReadOnlySpan<(float, float, float, float)>)[(0, 0.05f, 0.30f, 0.225f), (0.07f, 0.06f, 0.0f, 0.225f), (-0.07f, 0.05f, -0.10f, 0.225f), (0, 0.04f, -0.34f, 0.215f)] : [(0, 0.04f, 0.0f, 0.25f)])
                s.Ball(new(x, up + y, z), new(size, size * 0.98f, size * (s.Fine ? 1.0f : 1.9f)), 4, s.Fine ? 7 : 5);
            if (s.Fine) s.Part(LifePart.Neck, Ahead(b.Neck)).Paint("ece6d6", 1).Ball(Ahead(b.Neck).Lerp(Ahead(b.Poll), 0.35f), new(0.135f, 0.155f, 0.15f), 4, 7).Ball(Ahead(b.Poll) + new Vector3(0, 0.05f, -0.045f), new(0.075f, 0.055f, 0.07f), 3, 6);
        }
        s.Part(LifePart.Still).Paint("ded6c3", 1).Bar(new(0, b.Back - 0.12f * k, -b.Long / 2 + 0.02f), new(0, b.Back - 0.34f * k, -b.Long / 2 - 0.05f * k), 0.05f * k, 0.035f * k, 1, s.Few);
    }

    private static void Dog(LifeShape s)
    {
        // A herding dog: dark back, white breast, and a white tip on the tail.
        var b = new Beast(0.74f, 0.56f, 0.125f, 0.105f, 0.026f, new Vector2(0.50f, 0.30f), new Vector2(0.70f, 0.46f), new Vector2(0.65f, 0.68f), 0.075f, 0.072f, "4d4038", "a08564", "4d4038", "2b2522", 0.10f, false, "e6dfd0");
        Trunk(s, b);
        s.Part(LifePart.Still).Paint("e9e2d2", 1).Ball(new(0, 0.40f, 0.31f), new(0.082f, 0.105f, 0.095f), 3, s.Fine ? 6 : 4);
        if (s.Fine) s.Part(LifePart.Neck, Ahead(b.Neck)).Paint("e9e2d2", 1).Tube([(new(0, 0.735f, 0.55f), 0.022f, 0.03f), (new(0, 0.672f, 0.655f), 0.03f, 0.02f)], 4).Ball(new(0, 0.55f, 0.39f), new(0.078f, 0.09f, 0.07f), 4, 6);
        s.Part(LifePart.Still).Paint("4d4038", 1).Tube([(new(0, 0.50f, -0.35f), 0.03f, 0.03f), (new(0, 0.45f, -0.50f), 0.048f, 0.052f), (new(0, 0.52f, -0.63f), 0.045f, 0.045f)], s.Few).Paint("e9e2d2", 1).Tube([(new(0, 0.52f, -0.63f), 0.045f, 0.045f), (new(0, 0.62f, -0.70f), 0.008f, 0.008f)], s.Few);
    }

    private static void Cow(LifeShape s)
    {
        var b = new Beast(1.85f, 1.38f, 0.385f, 0.325f, 0.060f, new Vector2(1.08f, 0.80f), new Vector2(1.36f, 1.17f), new Vector2(1.08f, 1.52f), 0.18f, 0.125f, "85624a", "725440", "8d6b53", "d9b9a0", 0.19f, true);
        Trunk(s, b);
        // White patches lie on the coat as slightly larger pieces of the same body.
        s.Part(LifePart.Still).Paint("ece2d0", 1);
        if (s.Fine)
        {
            Patch(s, new(0.285f, 1.02f, 0.16f), new(0.05f, 0.22f, 0.27f)); Patch(s, new(-0.28f, 1.06f, -0.30f), new(0.05f, 0.24f, 0.30f)); Patch(s, new(0.235f, 1.10f, -0.70f), new(0.05f, 0.16f, 0.15f)); Patch(s, new(-0.25f, 1.0f, 0.52f), new(0.05f, 0.17f, 0.14f)); Patch(s, new(0, 1.335f, -0.12f), new(0.2f, 0.05f, 0.24f));
            s.Paint("dcae9b", 1).Ball(new(0, 0.66f, -0.48f), new(0.15f, 0.13f, 0.19f), 4, 7);
        }
        else s.Box(new(0, 1.03f, 0.05f), new(0.655f, 0.46f, 0.46f), 0.6f, 0.7f);
        Tail(s, b, 0.95f, 0.026f, "e6dac6");
        s.Part(LifePart.Neck, Ahead(b.Neck)).Paint("e0d6bf", 1);
        for (int side = -1; side <= 1; side += 2) s.Tube([(new(side * 0.08f, 1.465f, 1.13f), 0.032f, 0.032f), (new(side * 0.24f, 1.52f, 1.17f), 0.024f, 0.024f), (new(side * 0.27f, 1.63f, 1.22f), 0.006f, 0.006f)], s.Fine ? 5 : 3);
        if (s.Fine) s.Paint("ece2d0", 1).Tube([(new(0, 1.445f, 1.27f), 0.05f, 0.03f), (new(0, 1.24f, 1.445f), 0.045f, 0.03f)], 5);
    }

    private static void Patch(LifeShape s, Vector3 at, Vector3 size) => s.Ball(at, size, 4, 7);

    private static void Buffalo(LifeShape s)
    {
        var b = new Beast(1.92f, 1.36f, 0.42f, 0.37f, 0.072f, new Vector2(1.02f, 0.82f), new Vector2(1.18f, 1.22f), new Vector2(0.90f, 1.58f), 0.21f, 0.145f, "5e5853", "4d4843", "57514c", "3b3633", 0.2f, true);
        Trunk(s, b);
        Tail(s, b, 0.95f, 0.026f, "38332f");
        // Great horns that sweep out and back.
        s.Part(LifePart.Neck, Ahead(b.Neck)).Paint("8f8678", 1);
        for (int side = -1; side <= 1; side += 2) s.Tube([(new(side * 0.10f, 1.29f, 1.16f), 0.055f, 0.045f), (new(side * 0.34f, 1.33f, 1.06f), 0.045f, 0.038f), (new(side * 0.50f, 1.42f, 0.87f), 0.032f, 0.028f), (new(side * 0.47f, 1.53f, 0.70f), 0.006f, 0.006f)], s.Fine ? 5 : 3);
        // The breast is lighter, and mud has dried on the belly.
        s.Part(LifePart.Still).Paint("877a69", 1).Ball(new(0, 0.70f, 0.02f), new(0.30f, 0.16f, 0.72f), 4, s.Few);
    }

    private static void Donkey(LifeShape s)
    {
        var b = new Beast(1.32f, 1.12f, 0.255f, 0.215f, 0.044f, new Vector2(0.96f, 0.56f), new Vector2(1.32f, 0.86f), new Vector2(1.08f, 1.17f), 0.115f, 0.10f, "8e8378", "a1968a", "877c72", "e2d8c8", 0.29f, false);
        Trunk(s, b);
        Tail(s, b, 0.75f, 0.022f, "3e352e");
        s.Part(LifePart.Neck, Ahead(b.Neck)).Paint("3e352e", 1);
        if (s.Fine) s.Tube([(new(0, 1.08f, 0.44f), 0.022f, 0.05f), (new(0, 1.30f, 0.70f), 0.022f, 0.055f), (new(0, 1.43f, 0.86f), 0.018f, 0.03f)], 4, 3);
        // A blanket and two baskets for the market.
        s.Part(LifePart.Still).Paint("b08d62").Tube([(new(0, 0.90f, -0.30f), 0.232f, 0.250f), (new(0, 0.90f, 0.20f), 0.232f, 0.252f)], s.Fine ? 9 : 5);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Paint("c0a06a").Up(side * 0.335f, -0.05f, [(0.62f, 0.11f, 0.17f), (0.97f, 0.135f, 0.215f)], 1, s.Fine ? 7 : 4);
            s.Paint(side > 0 ? "8f9a55" : "c9964f").Ball(new(side * 0.335f, 0.97f, -0.05f), new(0.12f, 0.085f, 0.19f), 3, s.Fine ? 6 : 4);
        }
    }

    private static void Goat(LifeShape s)
    {
        var b = new Beast(0.94f, 0.76f, 0.175f, 0.15f, 0.028f, new Vector2(0.63f, 0.38f), new Vector2(0.90f, 0.57f), new Vector2(0.77f, 0.77f), 0.085f, 0.068f, "d9cdb6", "6a5442", "7c614b", "4a3a2e", 0.15f, true);
        Trunk(s, b);
        s.Part(LifePart.Still).Paint("80634b", 1).Tube([(new(0, 0.60f, 0.12f), 0.158f, 0.186f), (new(0, 0.605f, 0.40f), 0.122f, 0.160f)], s.Fine ? 8 : 5);
        s.Paint("6a5442", 1).Bar(new(0, 0.70f, -0.45f), new(0, 0.83f, -0.54f), 0.035f, 0.015f, 1, s.Few);
        s.Part(LifePart.Neck, Ahead(b.Neck)).Paint("a89a84", 1);
        for (int side = -1; side <= 1; side += 2) s.Tube([(new(side * 0.03f, 0.95f, 0.57f), 0.022f, 0.026f), (new(side * 0.055f, 1.08f, 0.50f), 0.017f, 0.02f), (new(side * 0.10f, 1.11f, 0.37f), 0.004f, 0.004f)], s.Fine ? 5 : 3);
        s.Paint("cbbda4", 1).Bar(new(0, 0.76f, 0.71f), new(0, 0.63f, 0.71f), 0.026f, 0.004f, 1, s.Few);
    }

    /// <summary>The egg of a bird, with a tail that ends in a flat fan.</summary>
    private static void BirdBody(LifeShape s, string back, float up, float ahead, float wide, float deep, float half, float tail, float tailUp)
    {
        s.Part(LifePart.Still).Paint(back, 1).Tube([(new(0, up + tailUp, ahead - half - tail), wide * 0.42f, deep * 0.08f), (new(0, up + deep * 0.25f, ahead - half * 0.75f), wide * 0.62f, deep * 0.6f), (new(0, up, ahead - half * 0.15f), wide, deep), (new(0, up, ahead + half * 0.5f), wide * 0.86f, deep * 0.92f), (new(0, up + deep * 0.12f, ahead + half), wide * 0.3f, deep * 0.4f)], s.Fine ? 8 : 4, 3);
    }

    private static void BirdLegs(LifeShape s, string colour, float up, float x, float z, float thick, float foot, float knee = 0)
    {
        for (int side = 1; side >= -1; side -= 2)
        {
            s.Part(side > 0 ? LifePart.LeftLeg : LifePart.RightLeg, new(0, up, z)).Paint(colour);
            s.Tube([(new(side * x, up, z), thick * 1.5f, thick * 1.5f), (new(side * x, up * 0.5f, z - knee), thick, thick), (new(side * x, 0.005f, z), thick, thick)], s.Fine ? 4 : 3);
            if (s.Fine) s.Triangle(new(side * x, 0.012f, z - foot * 0.25f), new(side * x + foot * 0.45f, 0.004f, z + foot), new(side * x - foot * 0.45f, 0.004f, z + foot));
        }
    }

    private static void Hen(LifeShape s)
    {
        BirdBody(s, "a9683c", 0.255f, 0, 0.115f, 0.12f, 0.17f, 0.07f, 0.17f);
        if (s.Fine)
        {
            s.Paint("8a4f2c", 1);
            for (int side = -1; side <= 1; side += 2) s.Ball(new(side * 0.098f, 0.27f, -0.02f), new(0.028f, 0.075f, 0.12f), 4, 6);
            s.Paint("3b3029", 1).Triangle(new(0, 0.32f, -0.17f), new(0, 0.50f, -0.24f), new(0.03f, 0.36f, -0.31f)).Triangle(new(0, 0.32f, -0.17f), new(0, 0.50f, -0.24f), new(-0.03f, 0.36f, -0.31f));
        }
        BirdLegs(s, "c8a04e", 0.17f, 0.05f, 0, 0.010f, 0.06f);
        s.Part(LifePart.Neck, new(0, 0.29f, 0.10f)).Paint("c08548", 1).Tube([(new(0, 0.26f, 0.09f), 0.075f, 0.085f), (new(0, 0.37f, 0.165f), 0.045f, 0.05f), (new(0, 0.435f, 0.175f), 0.036f, 0.04f)], s.Fine ? 6 : 4);
        s.Ball(new(0, 0.445f, 0.18f), new(0.038f, 0.04f, 0.045f), 4, s.Fine ? 6 : 4);
        s.Paint("b0503a").Triangle(new(0, 0.465f, 0.145f), new(0, 0.53f, 0.165f), new(0, 0.475f, 0.215f)); // the comb
        if (s.Fine) s.Triangle(new(0, 0.42f, 0.20f), new(0, 0.42f, 0.225f), new(0, 0.375f, 0.21f));
        s.Paint("d8b45a").Bar(new(0, 0.445f, 0.215f), new(0, 0.435f, 0.26f), 0.016f, 0.002f, 1, 3, 0);
    }

    private static void Goose(LifeShape s)
    {
        BirdBody(s, "a59c90", 0.36f, 0, 0.16f, 0.15f, 0.29f, 0.11f, 0.05f);
        if (s.Fine)
        {
            for (int side = -1; side <= 1; side += 2) s.Paint("7d746a", 1).Ball(new(side * 0.13f, 0.40f, -0.06f), new(0.045f, 0.10f, 0.24f), 4, 6);
            s.Paint("ece7da", 1).Ball(new(0, 0.32f, -0.22f), new(0.10f, 0.09f, 0.15f), 4, 6);
        }
        BirdLegs(s, "d08a48", 0.25f, 0.075f, 0.0f, 0.016f, 0.10f);
        s.Part(LifePart.Neck, new(0, 0.42f, 0.22f)).Paint("9b9186", 1).Tube([(new(0, 0.38f, 0.19f), 0.085f, 0.095f), (new(0, 0.54f, 0.31f), 0.045f, 0.05f), (new(0, 0.72f, 0.31f), 0.036f, 0.04f), (new(0, 0.80f, 0.33f), 0.036f, 0.038f)], s.Fine ? 6 : 4);
        s.Paint("8c8278", 1).Ball(new(0, 0.81f, 0.35f), new(0.045f, 0.047f, 0.065f), 4, s.Fine ? 6 : 4).Paint("d08a48").Bar(new(0, 0.80f, 0.40f), new(0, 0.785f, 0.49f), 0.030f, 0.010f, 1, 4, 2);
    }

    private static void Heron(LifeShape s)
    {
        BirdBody(s, "9aa0a0", 0.70f, -0.02f, 0.105f, 0.115f, 0.25f, 0.13f, -0.07f);
        if (s.Fine)
        {
            for (int side = -1; side <= 1; side += 2) s.Paint("7f8788", 1).Tube([(new(side * 0.075f, 0.74f, 0.14f), 0.035f, 0.07f), (new(side * 0.09f, 0.70f, -0.08f), 0.035f, 0.095f), (new(side * 0.04f, 0.63f, -0.38f), 0.01f, 0.02f)], 5, 1);
            s.Paint("3f4648", 1).Triangle(new(0.05f, 0.68f, -0.2f), new(-0.05f, 0.68f, -0.2f), new(0, 0.59f, -0.42f));
        }
        BirdLegs(s, "8f8455", 0.60f, 0.04f, -0.02f, 0.012f, 0.12f, 0.03f);
        // The neck is an S, light in front.
        s.Part(LifePart.Neck, new(0, 0.74f, 0.17f)).Paint("dedcd2", 1);
        (Vector3, float, float)[] neck = [(new(0, 0.71f, 0.13f), 0.06f, 0.075f), (new(0, 0.80f, 0.29f), 0.036f, 0.04f), (new(0, 0.93f, 0.27f), 0.028f, 0.032f), (new(0, 1.06f, 0.21f), 0.025f, 0.028f), (new(0, 1.16f, 0.25f), 0.028f, 0.03f)];
        s.Tube(neck, s.Fine ? 6 : 3);
        s.Paint("ebe9e0", 1).Ball(new(0, 1.175f, 0.285f), new(0.034f, 0.036f, 0.062f), 4, s.Fine ? 6 : 4);
        s.Paint("3b4144").Triangle(new(0.02f, 1.205f, 0.29f), new(-0.02f, 1.205f, 0.29f), new(0, 1.15f, 0.08f));
        s.Paint("c39b4a").Bar(new(0, 1.172f, 0.33f), new(0, 1.15f, 0.51f), 0.019f, 0.003f, 1, s.Fine ? 4 : 3, 0);
    }

    private static void Wader(LifeShape s)
    {
        BirdBody(s, "8b7763", 0.185f, 0, 0.052f, 0.052f, 0.105f, 0.045f, 0.01f);
        if (s.Fine) s.Paint("efe9dc", 1).Ball(new(0, 0.168f, 0.015f), new(0.045f, 0.043f, 0.085f), 4, 6);
        BirdLegs(s, "c07b42", 0.14f, 0.022f, 0, 0.006f, 0.04f, 0.01f);
        s.Part(LifePart.Neck, new(0, 0.20f, 0.075f)).Paint("8b7763", 1).Tube([(new(0, 0.19f, 0.06f), 0.034f, 0.036f), (new(0, 0.255f, 0.105f), 0.023f, 0.025f)], s.Fine ? 5 : 3).Ball(new(0, 0.265f, 0.115f), new(0.026f, 0.026f, 0.032f), 4, s.Fine ? 6 : 4);
        s.Paint("b8683c").Bar(new(0, 0.262f, 0.14f), new(0, 0.245f, 0.225f), 0.008f, 0.002f, 1, 3, 0);
        s.Paint("3f362e", 1).Tube([(new(0, 0.21f, 0.10f), 0.034f, 0.02f), (new(0, 0.215f, 0.112f), 0.032f, 0.02f)], s.Fine ? 5 : 3);
    }

    private static void Gull(LifeShape s)
    {
        // It flies: y = 0 is the middle of its body.
        BirdBody(s, "f1efe8", 0, 0, 0.065f, 0.062f, 0.19f, 0.10f, 0.0f);
        s.Paint("f1efe8", 1).Ball(new(0, 0.022f, 0.205f), new(0.042f, 0.042f, 0.055f), 4, s.Fine ? 6 : 4);
        s.Paint("d9a944").Bar(new(0, 0.016f, 0.25f), new(0, 0.004f, 0.315f), 0.013f, 0.003f, 1, 3, 0);
        for (int side = 1; side >= -1; side -= 2)
        {
            // Wide near the body, then swept back to a dark tip.
            s.Part(side > 0 ? LifePart.LeftWing : LifePart.RightWing, new(side * 0.045f, 0.02f, 0)).Paint("a9b0b2", 1);
            Vector3 a = new(side * 0.03f, 0.03f, 0.10f), b = new(side * 0.03f, 0.02f, -0.10f), c = new(side * 0.33f, 0.09f, 0.135f), d = new(side * 0.31f, 0.075f, -0.045f), e = new(side * 0.58f, 0.055f, 0.015f), f = new(side * 0.52f, 0.05f, -0.075f), g = new(side * 0.72f, 0.02f, -0.12f);
            s.Quad(a, c, d, b).Quad(c, e, f, d).Paint("35383a", 1).Triangle(e, g, f);
            if (s.Fine) s.Paint("f1efe8", 1).Quad(b, d, d + new Vector3(0, -0.003f, -0.03f), b + new Vector3(0, -0.003f, -0.03f)).Quad(d, f, f + new Vector3(0, -0.003f, -0.02f), d + new Vector3(0, -0.003f, -0.03f)).Quad(a, c, c + new Vector3(0, -0.012f, 0.012f), a + new Vector3(0, -0.012f, 0.012f));
        }
    }

    /// <summary>One wing on each side: broad near the body, and swept back to a tip in a darker colour. It turns at the shoulder.</summary>
    private static void Wings(LifeShape s, float root, float up, float span, float broad, string colour, string tip)
    {
        for (int side = 1; side >= -1; side -= 2)
        {
            Vector3 P(float x, float y, float z) => new(side * (root + x * span), up + y * span, z * broad);
            s.Part(side > 0 ? LifePart.LeftWing : LifePart.RightWing, new(side * root, up, 0)).Paint(colour, 1);
            Vector3 a = P(-0.06f, 0, 0.5f), b = P(-0.06f, 0, -0.5f), c = P(0.45f, 0.08f, 0.62f), d = P(0.44f, 0.06f, -0.42f), e = P(0.82f, 0.03f, 0.22f), f = P(0.78f, 0.02f, -0.46f), g = P(1, 0, -0.38f);
            s.Quad(a, c, d, b).Paint(tip, 1).Quad(c, e, f, d).Triangle(e, g, f);
            if (s.Fine) s.Quad(b, d, d + new Vector3(0, -0.002f, -0.22f * broad), b + new Vector3(0, -0.002f, -0.22f * broad));
        }
    }

    private static void HeronFlying(LifeShape s)
    {
        // It flies with its neck folded and its legs straight behind. y = 0 is the middle of its body.
        BirdBody(s, "9aa0a0", 0, 0, 0.105f, 0.10f, 0.25f, 0.12f, -0.01f);
        s.Paint("dedcd2", 1).Tube([(new(0, 0.0f, 0.20f), 0.055f, 0.07f), (new(0, -0.06f, 0.31f), 0.045f, 0.05f), (new(0, 0.02f, 0.37f), 0.034f, 0.045f)], s.Fine ? 6 : 3).Ball(new(0, 0.045f, 0.40f), new(0.036f, 0.038f, 0.065f), 4, s.Fine ? 6 : 4);
        s.Paint("3b4144").Triangle(new(0.02f, 0.075f, 0.40f), new(-0.02f, 0.075f, 0.40f), new(0, 0.05f, 0.20f)).Paint("c39b4a").Bar(new(0, 0.042f, 0.45f), new(0, 0.03f, 0.63f), 0.019f, 0.003f, 1, s.Fine ? 4 : 3, 0);
        s.Paint("8f8455");
        for (int side = -1; side <= 1; side += 2) s.Bar(new(side * 0.03f, -0.03f, -0.25f), new(side * 0.018f, -0.03f, -0.82f), 0.014f, 0.01f, 1, 3, 0);
        Wings(s, 0.07f, 0.03f, 0.86f, 0.36f, "9aa0a0", "4a5153");
    }

    private static void WaderFlying(LifeShape s)
    {
        BirdBody(s, "8b7763", 0, 0, 0.05f, 0.048f, 0.105f, 0.05f, 0);
        if (s.Fine) s.Paint("efe9dc", 1).Ball(new(0, -0.015f, 0.01f), new(0.043f, 0.04f, 0.085f), 4, 6);
        s.Paint("8b7763", 1).Ball(new(0, 0.02f, 0.125f), new(0.027f, 0.027f, 0.038f), 4, s.Fine ? 6 : 4).Paint("b8683c").Bar(new(0, 0.018f, 0.155f), new(0, 0.008f, 0.24f), 0.008f, 0.002f, 1, 3, 0).Bar(new(0, -0.02f, -0.10f), new(0, -0.02f, -0.20f), 0.010f, 0.006f, 1, 3, 0);
        Wings(s, 0.035f, 0.015f, 0.25f, 0.105f, "8b7763", "473d34");
    }
}
