using Godot;
using static TidebreakWars.Game.LifePart;

namespace TidebreakWars.Game;

// The robot dog of an American squad: a machine of plates, motors and rubber. What the numbers of the paint mean stands in companion.gdshader.
public sealed partial class Companions
{
    private const float Metal = 5, Rubber = 6, Lamp = 2;

    /// <summary>A plate or a body with its edges cut off, along Z.</summary>
    /// <param name="cut">How much of each edge is gone.</param>
    private static void Hull(LifeShape s, Vector3 middle, Vector3 size, float cut)
    {
        Vector3 h = size / 2;
        float Z(int r) => r switch { 0 => -h.Z, 1 => -h.Z + cut, 2 => h.Z - cut, _ => h.Z };
        Vector3 At(int n, int r)
        {
            float less = r is 0 or 3 ? cut : 0, x = h.X - less, y = h.Y - less, c = Math.Min(cut, Math.Min(x, y));
            (float px, float py) = (n % 8) switch { 0 => (x, y - c), 1 => (x - c, y), 2 => (c - x, y), 3 => (-x, y - c), 4 => (-x, c - y), 5 => (c - x, -y), 6 => (x - c, -y), _ => (x, c - y) };
            return middle + new Vector3(px, py, Z(r));
        }
        for (int n = 0; n < 8; n++)
        {
            for (int r = 0; r < 3; r++) s.Quad(At(n, r), At(n, r + 1), At(n + 1, r + 1), At(n + 1, r));
            if (n is > 0 and < 7) s.Triangle(At(0, 3), At(n + 1, 3), At(n, 3)).Triangle(At(0, 0), At(n, 0), At(n + 1, 0));
        }
    }

    /// <summary>1 m long. +Z is ahead, 0 is the ground.</summary>
    /// <param name="near">With seams, bolts, hoses and pistons.</param>
    private static void Dog(LifeShape s, bool near)
    {
        const string orange = "a5572c", dark = "3a3f44", steel = "8b9197", black = "1c1e20";
        int sides = near ? 10 : 5;
        // Its body: a long case, a belly of dark steel and a bumper at each end.
        s.Part(Still).Paint(orange); Hull(s, new(0, 0.60f, 0), new(0.28f, 0.19f, 0.84f), 0.040f);
        s.Paint(dark, 0, Metal); Hull(s, new(0, 0.495f, 0), new(0.20f, 0.07f, 0.66f), 0.02f);
        foreach (int end in (ReadOnlySpan<int>)[-1, 1]) Hull(s, new(0, 0.59f, end * 0.435f), new(0.22f, 0.14f, 0.05f), 0.02f);
        // On its back the colour of its side, strapped down, between two rails.
        s.Paint("ffffff", 1); Hull(s, new(0, 0.735f, -0.10f), new(0.20f, 0.085f, 0.36f), 0.025f);
        if (near)
        {
            s.Paint(black, 0, Rubber);
            foreach (float z in (ReadOnlySpan<float>)[-0.20f, 0.0f]) Hull(s, new(0, 0.735f, z), new(0.212f, 0.097f, 0.030f), 0.012f);
            foreach (float z in (ReadOnlySpan<float>)[-0.27f, 0.13f, 0.30f]) Hull(s, new(0, 0.60f, z), new(0.286f, 0.196f, 0.010f), 0.004f); // seams
            s.Paint("e6e0d0"); Hull(s, new(0, 0.615f, 0.215f), new(0.284f, 0.09f, 0.07f), 0.004f); // a field for its number
            for (int side = -1; side <= 1; side += 2)
            {
                s.Paint(steel, 0, Metal).Bar(new(side * 0.115f, 0.715f, -0.36f), new(side * 0.115f, 0.715f, 0.24f), 0.012f, 0.012f, 1, 5);
                for (int n = 0; n < 6; n++) s.Bar(new(side * 0.139f, 0.655f, -0.345f + 0.126f * n), new(side * 0.149f, 0.655f, -0.345f + 0.126f * n), 0.011f, 0.009f, 1, 6, 2);
                s.Paint(black, 0, Rubber).Bar(new(side * 0.07f, 0.52f, 0.28f), new(side * 0.10f, 0.455f, 0.05f), 0.014f, 0.014f, 1, 5, 0).Bar(new(side * 0.10f, 0.455f, 0.05f), new(side * 0.07f, 0.50f, -0.24f), 0.014f, 0.014f, 1, 5, 0); // hoses
                s.Paint(black, 0, Rubber); for (int n = 0; n < 4; n++) s.Box(new(side * 0.141f, 0.575f, -0.17f + 0.045f * n), new(0.006f, 0.07f, 0.018f)); // air for the motor
            }
            s.Paint("ff3a1c", 0, Lamp).Box(new(0.07f, 0.62f, -0.463f), new(0.05f, 0.022f, 0.01f)).Box(new(-0.07f, 0.62f, -0.463f), new(0.05f, 0.022f, 0.01f));
        }
        s.Paint(black, 0, Rubber).Bar(new(0.07f, 0.70f, -0.36f), new(0.09f, 1.10f, -0.52f), 0.012f, 0.005f, 1, near ? 5 : 3);
        // The head: a case full of eyes on a short neck, and a drum that feels how far everything is.
        s.Part(Neck, new(0, 0.67f, 0.34f)).Paint(steel, 0, Metal).Bar(new(0, 0.64f, 0.33f), new(0, 0.80f, 0.43f), 0.050f, 0.042f, 1, sides);
        if (near) s.Paint(black, 0, Rubber).Bar(new(0.055f, 0.66f, 0.30f), new(0.05f, 0.82f, 0.38f), 0.012f, 0.012f, 1, 5, 0).Bar(new(-0.055f, 0.66f, 0.30f), new(-0.05f, 0.82f, 0.38f), 0.012f, 0.012f, 1, 5, 0);
        s.Paint(orange); Hull(s, new(0, 0.865f, 0.49f), new(0.21f, 0.13f, 0.25f), 0.032f);
        s.Paint(black, 0, Metal); Hull(s, new(0, 0.865f, 0.608f), new(0.175f, 0.092f, 0.04f), 0.02f);
        s.Paint("58cfff", 0, Lamp);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) s.Bar(new(side * 0.045f, 0.872f, 0.62f), new(side * 0.045f, 0.872f, 0.636f), 0.021f, 0.016f, 1, near ? 8 : 4, 2);
        s.Paint(dark, 0, Metal).Bar(new(0, 0.925f, 0.45f), new(0, 0.985f, 0.45f), 0.050f, 0.046f, 1, sides);
        if (near)
        {
            s.Paint(steel, 0, Metal).Bar(new(0, 0.950f, 0.45f), new(0, 0.962f, 0.45f), 0.054f, 0.054f, 1, 10);
            for (int side = -1; side <= 1; side += 2) s.Paint(dark).Box(new(side * 0.098f, 0.94f, 0.40f), new(0.016f, 0.085f, 0.06f), 1, 0.4f); // two fins like ears
        }
        for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
            {
                float x = side * 0.215f, z = end * 0.31f, knee = z - 0.15f;
                // The motor at the hip does not move; thigh, knee, shin and paw do.
                s.Part(Still).Paint(dark, 0, Metal).Bar(new(side * 0.11f, 0.585f, z), new(side * 0.20f, 0.585f, z), 0.080f, 0.080f, 1, sides);
                s.Part(side * end > 0 ? LeftLeg : RightLeg, new(0, 0.585f, z)).Paint(orange).Bar(new(side * 0.20f, 0.585f, z), new(side * 0.255f, 0.585f, z), 0.072f, 0.060f, 1, sides);
                s.Bar(new(x + side * 0.012f, 0.585f, z), new(x + side * 0.012f, 0.335f, knee), 0.056f, 0.038f, 0.62f, near ? 8 : 4);
                s.Paint(steel, 0, Metal).Bar(new(x - side * 0.03f, 0.33f, knee), new(x + side * 0.05f, 0.33f, knee), 0.042f, 0.042f, 1, near ? 8 : 4);
                s.Paint(dark, 0, Metal).Bar(new(x, 0.33f, knee), new(x, 0.055f, z + 0.015f), 0.030f, 0.021f, 1, near ? 7 : 4);
                s.Paint(black, 0, Rubber).Ball(new(x, 0.040f, z + 0.02f), new(0.042f, 0.040f, 0.052f), near ? 4 : 3, near ? 8 : 5);
                if (!near) continue;
                s.Paint(steel, 0, Metal).Bar(new(side * 0.255f, 0.585f, z), new(side * 0.264f, 0.585f, z), 0.030f, 0.026f, 1, 6, 2); // the bolt of the hip
                s.Bar(new(x - side * 0.018f, 0.52f, z + 0.035f), new(x - side * 0.018f, 0.36f, knee + 0.055f), 0.011f, 0.011f, 1, 5); // a piston before the thigh
                s.Paint(black, 0, Rubber).Bar(new(x, 0.25f, knee + 0.045f), new(x, 0.15f, knee + 0.107f), 0.037f, 0.031f, 1, 7, 3); // a guard around the shin
            }
        s.Part(Still);
    }
}
