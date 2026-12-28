using Godot;

namespace TidebreakWars.Game;

// People: 1.75 m high, with slightly large heads, hands and shoes, so that they read from the height of the game's camera.
public static partial class LifeModels
{
    private const string Hair = "3a2a20", Straw = "d8b877", Wood = "8a6a48", DarkWood = "5e4632", Iron = "4a4d50", Dyed = "f0f0f0", DyedDark = "c4c4c4";

    /// <summary>The frame in which something is built just as it is held while the arms are lifted and the back is bent like this.</summary>
    private static Transform3D Held(float lift, float bend = 0)
    {
        Transform3D back = About(HipsUp, -bend), arms = About(ShouldersUp, lift);
        return arms * back;
        static Transform3D About(float up, float angle)
        {
            var pivot = new Vector3(0, up, 0);
            var turn = new Basis(Vector3.Right, angle);
            return new Transform3D(turn, pivot - turn * pivot);
        }
    }

    private static void Person(LifeShape s, LifeKind kind)
    {
        Vector3 hips = new(0, HipsUp, 0), shoulders = new(0, ShouldersUp, 0);
        bool child = kind == LifeKind.Child, skirt = kind == LifeKind.Woman, thick = kind is LifeKind.Winter or LifeKind.Fisher;
        // A child is a smaller person with a larger head. Its pivots are smaller too.
        float k = child ? 0.68f : 1;
        if (child) s.In(new Transform3D(Basis.FromScale(new Vector3(k * 1.05f, k, k * 1.05f)), Vector3.Zero));

        (string trousers, float trousersDye, string shoes) = kind switch
        {
            LifeKind.Farmer => ("6f6a58", 0f, "57452f"), LifeKind.Fisher => ("5d5a48", 0f, "39403a"), LifeKind.Winter => ("4f4a46", 0f, "4a3426"), LifeKind.Child => ("7d6f5a", 0f, "6a5038"),
            LifeKind.Worker => (DyedDark, 1f, "3b332b"), LifeKind.Cook => ("7c7a72", 0f, "3a3633"), LifeKind.Pilot => ("6d7158", 0f, "36302a"), LifeKind.Woman => ("", 0f, "5a4234"), _ => ("5c5548", 0f, "46362a"),
        };
        for (int side = 1; side >= -1; side -= 2)
        {
            s.Part(side > 0 ? LifePart.LeftLeg : LifePart.RightLeg, hips * k);
            float x = side * 0.092f;
            if (skirt) s.Flesh(0.88f); else s.Paint(trousers, trousersDye);
            float shank = skirt ? 0.047f : thick ? 0.068f : 0.06f;
            s.Tube([(new(x, 0.96f, 0), 0.092f, 0.105f), (new(x * 1.05f, 0.52f, 0.015f), shank + 0.012f, shank + 0.018f), (new(x * 1.08f, 0.09f, -0.015f), shank * 0.9f, shank)], s.Few);
            if (thick && s.Fine) s.Paint(shoes).Up(x * 1.08f, -0.01f, [(0.07f, 0.066f, 0.072f), (0.36f, 0.078f, 0.084f)], 2, 6);
            s.Paint(shoes);
            // A shoe: high at the heel, flat at the toes.
            if (s.Fine) s.Tube([(new(x * 1.12f, 0.055f, -0.095f), 0.048f, 0.055f), (new(x * 1.15f, 0.058f, 0.02f), 0.056f, 0.058f), (new(x * 1.25f, 0.036f, 0.175f), 0.042f, 0.034f)], 5, 3);
            else s.Bar(new(x * 1.12f, 0.06f, -0.11f), new(x * 1.2f, 0.045f, 0.18f), 0.07f, 0.05f, 1, 3, 0);
        }

        // The trunk, from the hips to the neck.
        string shirt = kind switch { LifeKind.Pilot => "7c8064", LifeKind.Cook => "e6e2d6", _ => Dyed };
        float dye = kind is LifeKind.Pilot or LifeKind.Cook ? 0 : 1, wide = thick ? 1.13f : skirt ? 0.92f : 1;
        s.Part(LifePart.Torso, hips * k).Paint(shirt, dye);
        s.Up(0, 0, [(s.Fine ? 0.95f : 0.88f, 0.163f * wide, 0.123f * wide), (1.08f, (skirt ? 0.135f : 0.158f) * wide, 0.112f * wide), (1.29f, 0.19f * wide, 0.132f * wide), (1.42f, 0.196f * wide, 0.114f * wide), (1.50f, 0.080f, 0.078f)]);
        if (!skirt && s.Fine) s.Paint(trousers, trousersDye).Up(0, 0, [(0.86f, 0.13f, 0.10f), (0.955f, 0.166f * wide, 0.125f * wide)], 1);
        if (skirt)
        {
            // The skirt widens with the steps. A darker band at its hem, an apron in front.
            s.Part(LifePart.Skirt, hips).Paint(Dyed, 1);
            s.Up(0, 0, [(1.06f, 0.132f, 0.112f), (0.90f, 0.182f, 0.160f), (0.42f, 0.245f, 0.225f)], 0);
            if (s.Fine) { s.Paint("b4b4b4", 1).Up(0, 0, [(0.42f, 0.248f, 0.228f), (0.33f, 0.256f, 0.236f)]); s.Paint("ded4bd"); Apron(s, 0.85f, (1.06f, 0.14f, 0.12f), (0.90f, 0.189f, 0.167f), (0.48f, 0.245f, 0.226f)); }
            s.Part(LifePart.Torso, hips);
        }
        else if (thick || kind == LifeKind.Cook)
        {
            // A long coat, or an apron.
            s.Part(LifePart.Skirt, hips).Paint(kind == LifeKind.Cook ? "eeebe2" : "dcdcdc", dye);
            if (kind == LifeKind.Cook) Apron(s, 1.35f, (1.06f, 0.168f, 0.124f), (0.93f, 0.178f, 0.138f), (0.50f, 0.205f, 0.168f));
            else s.Up(0, 0, [(0.95f, 0.188f, 0.144f), (0.64f, 0.212f, 0.172f)]);
            s.Part(LifePart.Torso, hips);
        }
        else if (s.Fine && kind != LifeKind.Pilot) s.Paint(kind == LifeKind.Worker ? "6a5136" : "4a3524").Up(0, 0, [(0.93f, 0.168f, 0.128f), (0.985f, 0.168f, 0.127f)]); // a belt
        if (s.Fine) switch (kind)
        {
            case LifeKind.Man or LifeKind.Child: // braces over the shoulders
                s.Paint("5b4a38");
                (float Y, float Z)[] strap = [(1.44f, 0.103f), (1.29f, 0.127f), (1.08f, 0.106f), (0.97f, 0.118f)];
                foreach (float x in (ReadOnlySpan<float>)[-0.085f, 0.085f])
                    for (int n = 0; n < 3; n++)
                        foreach (int side in (ReadOnlySpan<int>)[1, -1]) s.Quad(new(x - side * 0.016f, strap[n].Y, side * strap[n].Z), new(x + side * 0.016f, strap[n].Y, side * strap[n].Z), new(x + side * 0.016f, strap[n + 1].Y, side * strap[n + 1].Z), new(x - side * 0.016f, strap[n + 1].Y, side * strap[n + 1].Z));
                break;
            case LifeKind.Farmer: // a cloth around the neck
                s.Paint("c8bfa4").Up(0, 0.005f, [(1.44f, 0.125f, 0.105f), (1.52f, 0.085f, 0.085f)]); break;
            case LifeKind.Winter: s.Paint("b9a384").Up(0, 0.01f, [(1.44f, 0.12f, 0.115f), (1.50f, 0.135f, 0.128f), (1.56f, 0.095f, 0.1f)]).Quad(new(0.03f, 1.47f, 0.135f), new(0.11f, 1.47f, 0.125f), new(0.115f, 1.29f, 0.138f), new(0.035f, 1.29f, 0.156f)).Quad(new(0.035f, 1.29f, 0.156f), new(0.115f, 1.29f, 0.138f), new(0.115f, 1.10f, 0.122f), new(0.035f, 1.10f, 0.136f)); break;
            case LifeKind.Fisher: s.Paint("9a9a9a", 1).Box(new(0, 1.2f, 0.152f), new(0.035f, 0.5f, 0.012f)); break;
            case LifeKind.Pilot: s.Paint("a59a72").Quad(new(-0.13f, 1.36f, 0.128f), new(-0.05f, 1.36f, 0.140f), new(0.13f, 1.0f, 0.132f), new(0.06f, 1.0f, 0.138f)).Paint("55583f").Up(0, 0, [(0.93f, 0.17f, 0.13f), (0.99f, 0.17f, 0.129f)]); break;
        }
        if (kind == LifeKind.Worker)
        {
            s.Paint("d3b45c").Up(0, 0, [(1.03f, 0.172f, 0.126f), (1.29f, 0.200f, 0.143f), (1.415f, 0.196f, 0.124f)]);
            if (s.Fine) s.Paint("e9e4cf").Up(0, 0, [(1.13f, 0.186f, 0.137f), (1.18f, 0.193f, 0.141f)]);
        }

        // Neck and head, larger than in life by one part in eight.
        s.Flesh(0.9f);
        if (s.Fine) s.Up(0, 0.005f, [(1.46f, 0.062f, 0.064f), (1.58f, 0.056f, 0.060f)], 0, 6);
        float head = child ? 1.18f : 1;
        Vector3 face = new(0, 1.648f, 0.018f);
        s.Flesh(1).Ball(face, new Vector3(0.102f, 0.132f, 0.118f) * head, 0);
        if (s.Fine)
        {
            s.Paint("33271f");
            for (int side = -1; side <= 1; side += 2) { Vector3 eye = face + new Vector3(side * 0.041f, 0.018f, 0.112f) * head; s.Quad(eye + new Vector3(-0.011f, 0.010f, 0), eye + new Vector3(0.011f, 0.010f, 0), eye + new Vector3(0.011f, -0.010f, 0.001f), eye + new Vector3(-0.011f, -0.010f, 0.001f)); }
            s.Flesh(0.93f).Triangle(face + new Vector3(0, 0.02f, 0.115f), face + new Vector3(0.02f, -0.03f, 0.108f), face + new Vector3(0, -0.026f, 0.146f)).Triangle(face + new Vector3(0, 0.02f, 0.115f), face + new Vector3(0, -0.026f, 0.146f), face + new Vector3(-0.02f, -0.03f, 0.108f));
        }
        Headwear(s, kind, face, head);

        // Arms with hands. The sleeve ends at the elbow for warm work.
        bool rolled = kind is LifeKind.Man or LifeKind.Farmer or LifeKind.Cook or LifeKind.Woman or LifeKind.Child;
        float thickArm = thick ? 0.068f : skirt ? 0.047f : 0.056f;
        for (int side = 1; side >= -1; side -= 2)
        {
            s.Part(side > 0 ? LifePart.LeftArm : LifePart.RightArm, shoulders * k).Paint(kind is LifeKind.Pilot ? "747858" : kind == LifeKind.Cook ? "dfdbcf" : "e2e2e2", dye);
            Vector3 shoulder = new(side * 0.198f * (skirt ? 0.9f : 1), 1.425f, 0), elbow = new(side * 0.245f * (skirt ? 0.94f : 1), 1.17f, -0.015f), wrist = new(side * 0.238f, 0.935f, 0.045f);
            if (s.Fine)
            {
                s.Tube([(shoulder + new Vector3(-side * 0.045f, 0.030f, 0), thickArm * 0.6f, thickArm * 0.8f), (shoulder + new Vector3(side * 0.004f, -0.03f, 0), thickArm * 1.12f, thickArm * 1.25f), (elbow, thickArm * 0.88f, thickArm * 0.9f)], 6, 1);
                if (rolled) s.Flesh(0.95f);
                s.Tube([(elbow + new Vector3(0, 0.01f, 0), thickArm * 0.8f, thickArm * 0.85f), (wrist, thickArm * 0.66f, thickArm * 0.7f)], 6);
                if (kind is LifeKind.Winter or LifeKind.Worker) s.Paint(kind == LifeKind.Winter ? "6b5a48" : "a98d5e"); else s.Flesh(0.95f);
                s.Ball(wrist + new Vector3(-side * 0.004f, -0.055f, 0.012f), new(0.036f, 0.068f, 0.05f), 3, 5);
            }
            else
            {
                s.Tube([(shoulder + new Vector3(0, 0.03f, 0), 0.07f, 0.07f), (elbow, 0.055f, 0.055f)], 3);
                if (rolled) s.Flesh(0.95f);
                s.Tube([(elbow, 0.055f, 0.055f), (wrist + new Vector3(0, -0.08f, 0.01f), 0.05f, 0.055f)], 3);
            }
        }
        if (child) { s.Out(); return; }

        // What they work with, built where it is at the lowest point of a stroke, and what they carry, built as it is carried.
        s.Part(LifePart.Tool, shoulders);
        switch (kind)
        {
            case LifeKind.Farmer:
                s.In(Held(0.9f, 0.35f)).Paint(Wood).Bar(new(-0.24f, 1.30f, 0.10f), new(-0.05f, 0.10f, 1.02f), 0.02f, 0.02f, 1, s.Fine ? 4 : 3, s.Fine ? 3 : 0);
                s.Paint(Iron).Quad(new(-0.13f, 0.15f, 1.03f), new(0.05f, 0.15f, 1.03f), new(0.06f, 0.0f, 0.86f), new(-0.14f, 0.0f, 0.86f));
                break;
            case LifeKind.Worker:
                s.In(Held(0.9f, 0.1f)).Paint(Wood).Bar(new(-0.24f, 1.04f, 0.42f), new(-0.24f, 1.16f, 0.76f), 0.018f, 0.018f, 1, s.Fine ? 4 : 3, s.Fine ? 3 : 0).Paint(Iron).Bar(new(-0.24f, 1.24f, 0.71f), new(-0.24f, 1.06f, 0.77f), 0.034f, 0.030f, 1, 5);
                break;
            case LifeKind.Cook:
                s.In(Held(0.9f)).Paint("8c8f90").Bar(new(-0.22f, 1.16f, 0.40f), new(-0.12f, 0.86f, 0.62f), 0.013f, 0.013f, 1, s.Fine ? 4 : 3, s.Fine ? 3 : 0).Ball(new(-0.12f, 0.84f, 0.63f), new(0.05f, 0.035f, 0.05f), 3, 6);
                break;
            case LifeKind.Man or LifeKind.Winter:
                // A broom of twigs, or a wooden shovel for the snow.
                s.In(Held(0.7f)).Paint(Wood).Bar(new(-0.22f, 1.36f, 0.22f), new(-0.05f, 0.24f, 0.72f), 0.017f, 0.017f, 1, s.Fine ? 4 : 3, s.Fine ? 3 : 0);
                if (kind == LifeKind.Man) s.Paint("b89a5e").Bar(new(-0.06f, 0.32f, 0.69f), new(-0.02f, 0.02f, 0.82f), 0.03f, 0.10f, 0.6f, s.Few);
                else s.Paint("a98a5c").Quad(new(-0.20f, 0.32f, 0.70f), new(0.12f, 0.32f, 0.70f), new(0.14f, 0.0f, 0.92f), new(-0.22f, 0.0f, 0.92f));
                break;
        }
        s.Part(LifePart.Load, shoulders).In(Held(1.2f));
        switch (kind)
        {
            case LifeKind.Worker: Crate(s, new(0, 1.27f, 0.46f), new(0.46f, 0.32f, 0.36f)); break;
            case LifeKind.Fisher: Basket(s, new(0, 1.06f, 0.46f), 0.23f, 0.24f, "b99a63", "a9b4b3"); break;
            case LifeKind.Farmer: Basket(s, new(0, 1.06f, 0.46f), 0.23f, 0.22f, "b08d57", "9c9a4e"); break;
            case LifeKind.Woman: Basket(s, new(0, 1.08f, 0.44f), 0.22f, 0.19f, "c0a26c", "ddd6c6"); break;
            case LifeKind.Winter: s.Paint("8a6847"); for (int n = 0; n < (s.Fine ? 5 : 1); n++) s.Bar(new(-0.27f + n * 0.01f, 1.16f + n / 3 * 0.09f, 0.40f + n % 3 * 0.095f), new(0.27f, 1.16f + n / 3 * 0.09f, 0.40f + n % 3 * 0.095f), 0.05f, 0.05f, 1, 5); break;
            case LifeKind.Man: s.Paint("cdbb95").Ball(new(0, 1.24f, 0.45f), new(0.27f, 0.15f, 0.19f), s.Fine ? 4 : 3, s.Few); break;
            case LifeKind.Cook: s.Paint("83888a").Bar(new(0, 1.08f, 0.44f), new(0, 1.32f, 0.44f), 0.19f, 0.19f).Paint("c79c5a").Bar(new(0, 1.325f, 0.44f), new(0, 1.33f, 0.44f), 0.17f, 0.17f, closed: 2); break;
        }
        s.Out();
        if (kind == LifeKind.Pilot)
        {
            // The helmet under the left arm. It belongs to the arm.
            s.Part(LifePart.LeftArm, shoulders).Paint("bdb797").Ball(new(0.27f, 1.0f, 0.12f), new(0.115f, 0.125f, 0.135f), 4, s.Few);
            if (s.Fine) s.Paint("5b4c34").Ball(new(0.275f, 0.99f, 0.150f), new(0.105f, 0.055f, 0.118f), 4, 7).Paint("dcd6bd").Ball(new(0.27f, 1.06f, 0.12f), new(0.05f, 0.072f, 0.142f), 4, 6);
        }
    }

    private static void Headwear(LifeShape s, LifeKind kind, Vector3 face, float head)
    {
        // Hair is an egg a little larger than the head, moved back and up.
        void Mop(string colour, float dye = 0, float down = 0) => s.Paint(colour, dye).Ball(face + new Vector3(0, 0.022f - down, -0.026f) * head, new Vector3(0.112f, 0.130f + down, 0.114f) * head);
        void Brim(string colour, float up, float wide, float drop, float top, float high, string? band = null, float dye = 0, float tip = 0.7f)
        {
            s.Paint(colour, dye).Up(0, face.Z - 0.01f, [(up - drop, wide, wide), (up, top * 1.06f, top * 1.12f)]);
            if (!s.Fine) { s.Up(0, face.Z - 0.01f, [(up, top, top * 1.1f), (up + high, top * tip, top * tip)], 2); return; }
            if (band != null) s.Paint(band).Up(0, face.Z - 0.01f, [(up, top * 1.04f, top * 1.12f), (up + high * 0.3f, top * 1.03f, top * 1.1f)]).Paint(colour, dye);
            s.Up(0, face.Z - 0.01f, [(up + (band != null ? high * 0.3f : 0), top, top * 1.08f), (up + high * 0.75f, top * 0.92f, top), (up + high, top * tip * 0.7f, top * tip * 0.75f)], 2);
        }
        switch (kind)
        {
            case LifeKind.Man:
                if (s.Fine) Mop(Hair);
                // A flat cap with a short shade.
                s.Paint("7a705e").Tube([(face + new Vector3(0, 0.055f, 0), 0.119f, 0.128f), (face + new Vector3(0, 0.115f, 0.012f), 0.130f, 0.138f), (face + new Vector3(0, 0.150f, 0.0f), 0.07f, 0.08f)], 0, 2);
                s.Paint("62594a").Quad(face + new Vector3(-0.08f, 0.078f, 0.11f), face + new Vector3(0.08f, 0.078f, 0.11f), face + new Vector3(0.06f, 0.055f, 0.20f), face + new Vector3(-0.06f, 0.055f, 0.20f));
                break;
            case LifeKind.Child:
                Mop("4b3524");
                break;
            case LifeKind.Woman:
                // A light cloth over the hair, tied behind.
                Mop("d9cbb0", 0, 0.018f);
                if (s.Fine) s.Paint(Hair).Ball(face + new Vector3(0, 0.048f, 0.022f), new(0.094f, 0.088f, 0.094f)).Paint("c8b898").Triangle(face + new Vector3(-0.07f, -0.04f, -0.12f), face + new Vector3(0.07f, -0.04f, -0.12f), face + new Vector3(0, -0.2f, -0.15f));
                break;
            case LifeKind.Farmer:
                if (s.Fine) Mop(Hair);
                Brim(Straw, 1.735f, 0.275f, 0.045f, 0.118f, 0.125f, "8f7a55", tip: 0.75f);
                break;
            case LifeKind.Fisher:
                // A sou'wester: its brim is longer behind.
                s.Paint("c6c6c6", 1).Tube([(face + new Vector3(0, 0.028f, -0.045f), 0.165f, 0.205f), (face + new Vector3(0, 0.080f, -0.070f), 0.112f, 0.120f)]).Paint("e4e4e4", 1);
                s.Tube([(face + new Vector3(0, 0.045f, -0.012f), 0.121f, 0.130f), (face + new Vector3(0, 0.125f, -0.022f), 0.104f, 0.112f), (face + new Vector3(0, 0.168f, -0.028f), 0.045f, 0.05f)], 0, 2);
                if (s.Fine) s.Paint("b9ab98").Ball(face + new Vector3(0, -0.075f, 0.035f), new(0.085f, 0.075f, 0.092f), 4, 6); // a grey beard
                break;
            case LifeKind.Winter:
                if (s.Fine) Mop(Hair);
                s.Paint("8d7d68").Up(0, face.Z - 0.01f, [(1.665f, 0.122f, 0.130f), (1.72f, 0.126f, 0.134f)]).Paint("a8977e").Up(0, face.Z - 0.01f, [(1.72f, 0.116f, 0.124f), (1.79f, 0.092f, 0.098f), (1.825f, 0.03f, 0.03f)], 2);
                if (s.Fine) s.Paint("d8cdb8").Ball(new(0, 1.85f, face.Z - 0.01f), Vector3.One * 0.042f, 3, 6);
                break;
            case LifeKind.Worker:
                if (s.Fine) Mop(Hair);
                s.Paint("e8dfc4").Up(0, face.Z, [(1.70f, 0.150f, 0.172f), (1.712f, 0.128f, 0.140f)]).Up(0, face.Z - 0.005f, [(1.71f, 0.128f, 0.140f), (1.79f, 0.108f, 0.120f), (1.835f, 0.05f, 0.058f)], 2);
                break;
            case LifeKind.Cook:
                if (s.Fine) Mop(Hair);
                s.Paint("f0ede4").Up(0, face.Z - 0.015f, [(1.70f, 0.112f, 0.120f), (1.80f, 0.113f, 0.120f), (1.86f, 0.148f, 0.150f), (1.915f, 0.09f, 0.09f)], 2);
                break;
            case LifeKind.Pilot: Mop("5a4029"); break;
        }
    }

    /// <summary>A wooden box with gaps between its boards.</summary>
    private static void Crate(LifeShape s, Vector3 middle, Vector3 size, string colour = "a5835a")
    {
        s.Paint(colour).Box(middle, size);
        if (!s.Fine) return;
        s.Paint("7b5e3e");
        Vector3 h = size / 2;
        for (int side = -1; side <= 1; side += 2)
            foreach (float up in (ReadOnlySpan<float>)[-0.12f, 0.2f])
            {
                float y = middle.Y + up * size.Y, t = size.Y * 0.05f;
                s.Quad(new(middle.X - h.X, y + t, middle.Z + side * (h.Z + 0.004f)), new(middle.X + h.X, y + t, middle.Z + side * (h.Z + 0.004f)), new(middle.X + h.X, y - t, middle.Z + side * (h.Z + 0.004f)), new(middle.X - h.X, y - t, middle.Z + side * (h.Z + 0.004f)));
                s.Quad(new(middle.X + side * (h.X + 0.004f), y + t, middle.Z - h.Z), new(middle.X + side * (h.X + 0.004f), y + t, middle.Z + h.Z), new(middle.X + side * (h.X + 0.004f), y - t, middle.Z + h.Z), new(middle.X + side * (h.X + 0.004f), y - t, middle.Z - h.Z));
            }
    }

    /// <summary>A round basket with something in it.</summary>
    /// <param name="foot">The middle of its bottom.</param>
    private static void Basket(LifeShape s, Vector3 foot, float radius, float high, string colour, string inside)
    {
        s.Paint(colour).Up(foot.X, foot.Z, [(foot.Y, radius * 0.78f, radius * 0.78f), (foot.Y + high * 0.82f, radius, radius)], 1);
        if (s.Fine) s.Paint("8b6d42").Up(foot.X, foot.Z, [(foot.Y + high * 0.80f, radius * 1.06f, radius * 1.06f), (foot.Y + high, radius * 1.06f, radius * 1.06f)]);
        if (!s.Fine) { s.Paint(inside).Up(foot.X, foot.Z, [(foot.Y + high * 0.82f, radius, radius), (foot.Y + high, radius * 0.5f, radius * 0.5f)], 2); return; }
        s.Paint(inside).Ball(foot + new Vector3(0, high * 0.86f, 0), new(radius * 0.92f, high * 0.34f, radius * 0.92f), 3, 7);
    }

    /// <summary>A person who sits: in a tractor, a boat or on a cart. Nothing of him moves. The seat is at 0, he looks along +Z.</summary>
    /// <param name="hat">0 a cap, 1 a straw hat, 2 a wool hat, 3 a helmet, 4 a cloth over the hair.</param>
    /// <param name="reach">How far the hands reach ahead, and how high above the seat.</param>
    private static void Sitting(LifeShape s, Vector3 seat, float turn, string shirt, float dye, int hat, float reach = 0.42f, float reachUp = 0.32f, bool legs = true, string trousers = "5c5548")
    {
        s.Part(LifePart.Still).In(seat, turn);
        if (legs)
            for (int side = -1; side <= 1; side += 2)
            {
                s.Paint(trousers).Bar(new(side * 0.09f, 0.07f, 0), new(side * 0.12f, 0.12f, 0.40f), 0.085f, 0.07f, 1, s.Few, 0);
                if (s.Fine) s.Bar(new(side * 0.12f, 0.14f, 0.40f), new(side * 0.12f, -0.34f, 0.44f), 0.07f, 0.055f, 1, s.Few, 1);
                if (s.Fine) s.Paint("46362a").Box(new(side * 0.12f, -0.36f, 0.50f), new(0.10f, 0.09f, 0.25f), 0.8f, 0.8f);
            }
        s.Paint(shirt, dye).Up(0, 0, [(0, 0.165f, 0.13f), (0.38f, 0.19f, 0.132f), (0.52f, 0.18f, 0.11f), (0.6f, 0.07f, 0.07f)]);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 shoulder = new(side * 0.2f, 0.5f, 0), hand = new(side * 0.15f, reachUp, reach), elbow = new(side * 0.25f, Math.Min(0.5f, reachUp) * 0.5f + 0.12f, reach * 0.42f);
            if (!s.Fine) { s.Paint(shirt, dye).Bar(shoulder, hand, 0.065f, 0.045f, 1, 3, 0); continue; }
            s.Paint(shirt, dye).Bar(shoulder, elbow, 0.06f, 0.05f, 1, s.Few, s.Fine ? 1 : 0).Flesh(0.95f).Bar(elbow, hand, 0.045f, 0.045f, 1, s.Few, s.Fine ? 2 : 0);
        }
        Vector3 face = new(0, 0.745f, 0.02f);
        s.Flesh(1).Ball(face, new(0.102f, 0.132f, 0.118f), 0, s.Fine ? 7 : 4);
        if (s.Fine) s.Paint(hat == 4 ? "d3c4a6" : Hair).Ball(face + new Vector3(0, 0.02f, -0.028f), new(0.110f, 0.128f, 0.112f), 0, 7);
        switch (hat)
        {
            case 1: s.Paint(Straw).Up(0, 0.01f, [(0.795f, 0.27f, 0.27f), (0.835f, 0.12f, 0.12f)]).Up(0, 0.01f, [(0.83f, 0.118f, 0.122f), (0.95f, 0.08f, 0.08f)], 2); break;
            case 2: s.Paint("8f7f68").Up(0, 0.01f, [(0.77f, 0.122f, 0.128f), (0.87f, 0.10f, 0.105f), (0.915f, 0.03f, 0.03f)], 2); break;
            case 3: s.Paint("e8dfc4").Up(0, 0.02f, [(0.80f, 0.146f, 0.164f), (0.83f, 0.125f, 0.136f), (0.92f, 0.06f, 0.07f)], 2); break;
            case 4: break;
            default: s.Paint("756b5a").Up(0, 0.02f, [(0.80f, 0.122f, 0.136f), (0.86f, 0.13f, 0.14f), (0.895f, 0.07f, 0.08f)], 2); break;
        }
        s.Out();
    }
}
