using Godot;

namespace TidebreakWars.Game;

/// <summary>Who serves on ships, guns and aircraft. The two unions dress differently: orange vests and white caps, or dark coats and striped shirts.</summary>
public enum CrewKind { Sailor, Gunner, Matros, Kanonier, Old }

// The crews of Dressing.cs: people like those of the villages, so life.gdshader moves them, in the colour of their side. What they lift is a pair of glasses.
public static partial class LifeModels
{
    private static readonly Dictionary<(CrewKind, bool), ArrayMesh> Crews = [];

    public static ArrayMesh CrewOf(CrewKind kind, bool near)
    {
        if (Crews.TryGetValue((kind, near), out ArrayMesh? mesh) && GodotObject.IsInstanceValid(mesh)) return mesh;
        var shape = new LifeShape(near ? 8 : 4);
        Crewman(shape, kind);
        return Crews[(kind, near)] = LifeShape.Made(shape.Data());
    }

    /// <summary>For the budget.</summary>
    public static int CrewTriangles(CrewKind kind, bool near) { var shape = new LifeShape(near ? 8 : 4); Crewman(shape, kind); return shape.Triangles; }

    private static void Crewman(LifeShape s, CrewKind kind)
    {
        Vector3 hips = new(0, HipsUp, 0), shoulders = new(0, ShouldersUp, 0);
        bool red = kind is CrewKind.Matros or CrewKind.Kanonier, gun = kind is CrewKind.Gunner or CrewKind.Kanonier, old = kind == CrewKind.Old;
        string trousers = old ? "d9d2be" : red ? "23262c" : gun ? "4d5340" : "2c3a52", boots = "1f1c1a", shirt = old ? "31405e" : red ? "2b2f37" : gun ? "59604a" : "6f8199";
        float wide = red ? 1.12f : 1.04f;
        for (int side = 1; side >= -1; side -= 2)
        {
            s.Part(side > 0 ? LifePart.LeftLeg : LifePart.RightLeg, hips).Paint(trousers);
            float x = side * 0.10f;
            s.Tube([(new(x, 0.96f, 0), 0.098f, 0.110f), (new(x * 1.05f, 0.52f, 0.015f), 0.076f, 0.082f), (new(x * 1.08f, 0.10f, -0.015f), 0.064f, 0.070f)], s.Few);
            s.Paint(boots);
            if (s.Fine) s.Up(x * 1.08f, -0.01f, [(0.05f, 0.070f, 0.078f), (0.34f, 0.076f, 0.084f)], 2, 6).Tube([(new(x * 1.12f, 0.055f, -0.095f), 0.050f, 0.057f), (new(x * 1.15f, 0.060f, 0.02f), 0.058f, 0.060f), (new(x * 1.25f, 0.038f, 0.18f), 0.044f, 0.036f)], 5, 3);
            else s.Bar(new(x * 1.12f, 0.06f, -0.11f), new(x * 1.2f, 0.045f, 0.18f), 0.07f, 0.05f, 1, 3, 0);
        }
        s.Part(LifePart.Torso, hips).Paint(shirt);
        s.Up(0, 0, [(0.88f, 0.166f * wide, 0.126f * wide), (1.08f, 0.162f * wide, 0.118f * wide), (1.29f, 0.196f * wide, 0.136f * wide), (1.42f, 0.202f * wide, 0.118f * wide), (1.50f, 0.08f, 0.08f)]);
        if (s.Fine) s.Paint("15161a").Up(0, 0, [(0.93f, 0.175f * wide, 0.134f * wide), (0.99f, 0.175f * wide, 0.133f * wide)]);
        // The vest wears the colour of the side: from the height of play it is what one sees of him.
        s.Paint(gun ? "dcdcdc" : "f4f4f4", 1);
        s.Up(0, 0, [(1.02f, 0.192f * wide, 0.146f * wide), (1.28f, 0.216f * wide, 0.164f * wide), (1.445f, 0.196f * wide, 0.140f * wide)], 1);
        if (s.Fine)
        {
            s.Paint(red ? "e8b64a" : "e9ecef").Up(0, 0, [(1.17f, 0.211f * wide, 0.158f * wide), (1.205f, 0.214f * wide, 0.160f * wide)]);
            foreach (float x in (ReadOnlySpan<float>)[-0.10f, 0.10f]) s.Paint("3a3b3d").Box(new(x, 1.09f, 0.155f * wide), new(0.085f, 0.11f, 0.05f));
            if (red && !gun) for (int n = 0; n < 3; n++) s.Paint(n % 2 == 0 ? "e6e8ea" : "2b3f6a").Up(0, 0.004f, [(1.425f + n * 0.022f, 0.132f - n * 0.014f, 0.128f - n * 0.012f), (1.447f + n * 0.022f, 0.118f - n * 0.014f, 0.116f - n * 0.012f)]);
        }
        Vector3 face = new(0, 1.648f, 0.018f);
        s.Flesh(0.9f);
        if (s.Fine) s.Up(0, 0.005f, [(1.46f, 0.062f, 0.064f), (1.58f, 0.056f, 0.060f)], 0, 6);
        s.Flesh(1).Ball(face, new Vector3(0.102f, 0.132f, 0.118f), 0);
        if (s.Fine)
        {
            s.Paint("33271f");
            for (int side = -1; side <= 1; side += 2) { Vector3 eye = face + new Vector3(side * 0.041f, 0.018f, 0.112f); s.Quad(eye + new Vector3(-0.011f, 0.010f, 0), eye + new Vector3(0.011f, 0.010f, 0), eye + new Vector3(0.011f, -0.010f, 0.001f), eye + new Vector3(-0.011f, -0.010f, 0.001f)); }
            s.Flesh(0.93f).Triangle(face + new Vector3(0, 0.02f, 0.115f), face + new Vector3(0.02f, -0.03f, 0.108f), face + new Vector3(0, -0.026f, 0.146f)).Triangle(face + new Vector3(0, 0.02f, 0.115f), face + new Vector3(0, -0.026f, 0.146f), face + new Vector3(-0.02f, -0.03f, 0.108f));
        }
        switch (kind)
        {
            case CrewKind.Gunner or CrewKind.Kanonier:
                // A steel helmet with ear pads, and a band in the colour of the side.
                s.Paint(red ? "3b4038" : "5b6350").Up(0, face.Z - 0.012f, [(1.655f, 0.152f, 0.168f), (1.72f, 0.144f, 0.156f), (1.80f, 0.112f, 0.122f), (1.845f, 0.04f, 0.045f)], 2);
                s.Paint("f2f2f2", 1).Up(0, face.Z - 0.012f, [(1.70f, 0.150f, 0.163f), (1.735f, 0.144f, 0.156f)]);
                if (s.Fine) for (int side = -1; side <= 1; side += 2) s.Paint("1c1d1f").Ball(face + new Vector3(side * 0.112f, -0.012f, -0.01f), new(0.035f, 0.055f, 0.05f), 3, 6);
                break;
            case CrewKind.Sailor or CrewKind.Old:
                // A round white cap.
                s.Paint("f3f4f2").Up(0, face.Z - 0.012f, [(1.695f, 0.118f, 0.126f), (1.735f, 0.126f, 0.134f), (1.79f, 0.128f, 0.136f), (1.81f, 0.10f, 0.108f)], 2);
                if (s.Fine) s.Paint(Hair).Ball(face + new Vector3(0, 0.004f, -0.028f), new Vector3(0.108f, 0.112f, 0.110f));
                if (old && s.Fine) s.Paint("b9ab98").Ball(face + new Vector3(0, -0.075f, 0.035f), new(0.085f, 0.075f, 0.092f), 4, 6);
                break;
            default:
                // A fur cap, or the flat one with two ribbons behind.
                s.Paint("1d2027").Up(0, face.Z - 0.012f, [(1.69f, 0.122f, 0.130f), (1.735f, 0.122f, 0.130f), (1.755f, 0.156f, 0.162f), (1.80f, 0.150f, 0.156f), (1.81f, 0.06f, 0.06f)], 2);
                if (s.Fine) s.Paint("d9b34c").Up(0, face.Z - 0.012f, [(1.70f, 0.125f, 0.133f), (1.722f, 0.125f, 0.133f)]).Paint("11131a").Quad(new(-0.03f, 1.70f, -0.115f), new(-0.005f, 1.70f, -0.115f), new(-0.005f, 1.46f, -0.155f), new(-0.045f, 1.46f, -0.155f)).Quad(new(0.005f, 1.70f, -0.115f), new(0.03f, 1.70f, -0.115f), new(0.045f, 1.48f, -0.150f), new(0.005f, 1.48f, -0.150f));
                break;
        }
        for (int side = 1; side >= -1; side -= 2)
        {
            s.Part(side > 0 ? LifePart.LeftArm : LifePart.RightArm, shoulders).Paint(shirt);
            Vector3 shoulder = new(side * 0.212f, 1.425f, 0), elbow = new(side * 0.255f, 1.17f, -0.015f), wrist = new(side * 0.20f, 0.935f, 0.045f);
            if (s.Fine)
            {
                s.Tube([(shoulder + new Vector3(-side * 0.045f, 0.030f, 0), 0.040f, 0.052f), (shoulder + new Vector3(side * 0.004f, -0.03f, 0), 0.072f, 0.078f), (elbow, 0.056f, 0.058f)], 6, 1);
                s.Tube([(elbow + new Vector3(0, 0.01f, 0), 0.052f, 0.054f), (wrist, 0.043f, 0.046f)], 6);
                s.Paint(gun || red ? "2a251f" : "b98a4e").Ball(wrist + new Vector3(-side * 0.004f, -0.055f, 0.012f), new(0.040f, 0.070f, 0.052f), 3, 5);
            }
            else s.Tube([(shoulder + new Vector3(0, 0.03f, 0), 0.074f, 0.074f), (elbow, 0.058f, 0.058f)], 3).Tube([(elbow, 0.058f, 0.058f), (wrist + new Vector3(0, -0.08f, 0.01f), 0.05f, 0.055f)], 3);
        }
        // Glasses in his hands when he lifts them, and a brush for the deck when he bends down.
        if (!gun)
        {
            s.Part(LifePart.Load, shoulders).In(Held(2.0f)).Paint("17181a");
            for (int side = -1; side <= 1; side += 2) s.Bar(new(side * 0.045f, 1.655f, 0.15f), new(side * 0.052f, 1.665f, 0.31f), 0.036f, 0.048f, 1, s.Few);
            s.Out();
        }
        s.Part(LifePart.Tool, shoulders).In(Held(0.9f, 0.35f)).Paint(Wood).Bar(new(-0.22f, 1.30f, 0.10f), new(-0.05f, 0.12f, 1.0f), 0.018f, 0.018f, 1, s.Fine ? 4 : 3, 0).Paint("d8c489").Box(new(-0.05f, 0.07f, 1.02f), new(0.30f, 0.10f, 0.09f));
        s.Out();
    }
}
