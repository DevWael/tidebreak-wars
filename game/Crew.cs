using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Those who look out of a hatch, from the waist up: with their hands on the rim, or with field glasses. Made like the people of the villages (LifeShape.cs)
/// and drawn with their shader. 0 is the rim of the hatch.
/// </summary>
public sealed partial class Crew : Node3D
{
    private const float Waist = 1.02f, Large = 1.32f; // as high as the rim, in m of a man; and larger than life like all soldiers here, but not so much: he has to fit through
    private readonly Throng[] _men = new Throng[4]; // of each union: with his hands on the rim, with field glasses

    public Crew(Aabb field)
    {
        var paint = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://life.gdshader") };
        paint.SetShaderParameter("stays", 0f);
        for (int n = 0; n < _men.Length; n++) _men[n] = Throng.Under(this, Man(n >= 2, n % 2 == 1), paint, field);
    }

    public void Begin() { foreach (Throng men in _men) men.Begin(); }
    public void End() { foreach (Throng men in _men) men.End(); }

    /// <param name="rim">Where the hatch is: up, and ahead.</param>
    /// <param name="up">From 0, inside, to 1.</param>
    /// <param name="looks">How far he has turned, in radians.</param>
    public void Stand(in Transform3D rim, bool soviet, bool glasses, float up, float looks, Color coat)
    {
        Basis turn = rim.Basis.Orthonormalized() * new Basis(Vector3.Up, looks) * Basis.FromScale(Vector3.One * Large);
        _men[(soviet ? 2 : 0) + (glasses ? 1 : 0)].Put(new Transform3D(turn, rim.Origin + turn.Y * (up * 0.96f - 0.98f)), coat with { A = 0 });
    }

    private static ArrayMesh Man(bool soviet, bool glasses)
    {
        LifeShape s = new LifeShape(10).In(new Vector3(0, -Waist, 0)).Part(LifePart.Still);
        Vector3 At(float x, float y, float z) => new(x, y, z);
        const string cloth = "e2e2e2", dark = "a8a8a8", strap = "3b372c", leather = "241f1b", steel = "4b4f45";
        // The trunk in overalls, a collar, and a vest with straps and pouches.
        s.Paint(cloth, 1).Tube([(At(0, 0.86f, 0), 0.170f, 0.130f), (At(0, 1.06f, 0), 0.165f, 0.120f), (At(0, 1.28f, 0), 0.196f, 0.138f), (At(0, 1.41f, -0.005f), 0.200f, 0.122f), (At(0, 1.50f, 0), 0.090f, 0.086f)]);
        s.Paint(dark, 1).Tube([(At(0, 1.455f, 0), 0.110f, 0.102f), (At(0, 1.535f, 0.004f), 0.086f, 0.088f)]);
        s.Paint(soviet ? leather : strap).Tube([(At(0, 1.00f, 0), 0.176f, 0.134f), (At(0, 1.05f, 0), 0.176f, 0.134f)]);
        for (int side = -1; side <= 1; side += 2)
        {
            s.Tube([(At(side * 0.095f, 1.03f, 0.128f), 0.022f, 0.010f), (At(side * 0.105f, 1.27f, 0.146f), 0.022f, 0.010f), (At(side * 0.100f, 1.43f, 0.095f), 0.022f, 0.010f), (At(side * 0.100f, 1.46f, 0), 0.022f, 0.010f), (At(side * 0.095f, 1.40f, -0.118f), 0.022f, 0.010f), (At(side * 0.08f, 1.03f, -0.128f), 0.022f, 0.010f)], 4);
            s.Box(At(side * 0.112f, 1.115f, 0.146f), At(0.075f, 0.095f, 0.045f), 0.9f);
        }
        if (!soviet) s.Paint("6d7158").Box(At(0, 1.27f, 0.150f), At(0.115f, 0.085f, 0.030f), 0.92f);

        // Head: neck, face, nose, eyes.
        Vector3 face = At(0, 1.650f, 0.020f);
        s.Flesh(0.9f).Tube([(At(0, 1.46f, 0), 0.060f, 0.062f), (At(0, 1.58f, 0.005f), 0.055f, 0.058f)], 7);
        s.Flesh(1).Ball(face, At(0.098f, 0.130f, 0.114f), 6);
        s.Flesh(0.93f).Triangle(face + At(0, 0.02f, 0.112f), face + At(0.02f, -0.03f, 0.105f), face + At(0, -0.026f, 0.143f)).Triangle(face + At(0, 0.02f, 0.112f), face + At(0, -0.026f, 0.143f), face + At(-0.02f, -0.03f, 0.105f));
        s.Paint("2b211a");
        for (int side = -1; side <= 1; side += 2) { Vector3 eye = face + At(side * 0.040f, 0.020f, 0.108f); s.Quad(eye + At(-0.012f, 0.008f, 0), eye + At(0.012f, 0.008f, 0), eye + At(0.012f, -0.008f, 0.001f), eye + At(-0.012f, -0.008f, 0.001f)); }

        if (soviet)
        {
            // The padded cap of tank crews, with its ridges from front to back and flaps over the ears.
            s.Paint(leather).Ball(face + At(0, 0.045f, -0.016f), At(0.122f, 0.125f, 0.130f), 7);
            for (int n = -1; n <= 1; n++)
            {
                (Vector3, float, float)[] ridge = [.. Enumerable.Range(0, 7).Select(k => { float a = -0.35f + k * 0.60f; return (face + At(n * 0.055f, 0.045f + Mathf.Sin(a) * 0.134f * (n == 0 ? 1 : 0.90f), -0.016f + Mathf.Cos(a) * 0.140f * (n == 0 ? 1 : 0.92f)), 0.017f, 0.017f); })];
                s.Tube(ridge, 5);
            }
            for (int side = -1; side <= 1; side += 2) s.Ball(face + At(side * 0.106f, -0.025f, -0.012f), At(0.032f, 0.078f, 0.056f), 5).Paint("5a5148").Ball(face + At(side * 0.128f, -0.005f, -0.010f), At(0.016f, 0.036f, 0.036f), 4).Paint(leather);
        }
        else
        {
            // A helmet with cups over the ears, goggles pushed up, and a microphone.
            s.Paint(steel).Ball(face + At(0, 0.050f, -0.014f), At(0.130f, 0.122f, 0.142f), 7);
            s.Tube([(face + At(0, 0.022f, -0.012f), 0.134f, 0.146f), (face + At(0, 0.048f, -0.012f), 0.134f, 0.146f)]);
            for (int side = -1; side <= 1; side += 2) s.Paint("34382f").Ball(face + At(side * 0.120f, -0.028f, -0.010f), At(0.034f, 0.062f, 0.052f), 5);
            s.Paint(leather).Tube([(face + At(0, 0.070f, -0.010f), 0.134f, 0.146f), (face + At(0, 0.092f, -0.010f), 0.128f, 0.140f)]);
            s.Paint("8fa3a6").Box(face + At(0, 0.083f, 0.128f), At(0.135f, 0.045f, 0.030f), 0.9f);
            s.Paint(leather).Bar(face + At(0.115f, -0.045f, 0.02f), face + At(0.035f, -0.072f, 0.118f), 0.007f, 0.012f, 1, 4);
        }

        // Arms, bent as they are held.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 shoulder = At(side * 0.200f, 1.415f, 0), elbow = glasses ? At(side * 0.285f, 1.305f, 0.190f) : At(side * 0.335f, 1.215f, 0.020f), hand = glasses ? At(side * 0.075f, 1.640f, 0.235f) : At(side * 0.300f, 1.045f, 0.225f);
            s.Paint(cloth, 1).Tube([(shoulder + At(-side * 0.05f, 0.03f, 0), 0.050f, 0.050f), (shoulder, 0.074f, 0.074f), (elbow, 0.056f, 0.056f)], 7, 1).Ball(elbow, Vector3.One * 0.058f, 4, 7);
            Vector3 cuff = elbow.Lerp(hand, 0.80f);
            s.Bar(elbow, cuff, 0.056f, 0.044f, 1, 7).Paint(dark, 1).Bar(elbow.Lerp(hand, 0.74f), cuff, 0.049f, 0.049f, 1, 7);
            s.Paint(soviet ? leather : "7c6b4c").Ball(hand, At(0.045f, glasses ? 0.052f : 0.034f, 0.058f), 4, 7);
        }
        if (glasses)
        {
            for (int side = -1; side <= 1; side += 2) s.Paint("1d1f1c").Bar(face + At(side * 0.040f, 0.014f, 0.120f), face + At(side * 0.046f, 0.010f, 0.255f), 0.027f, 0.038f, 1, 8).Paint("6b8fa8").Bar(face + At(side * 0.046f, 0.010f, 0.256f), face + At(side * 0.046f, 0.010f, 0.260f), 0.031f, 0.031f, 1, 8);
            s.Paint("1d1f1c").Box(face + At(0, 0.014f, 0.180f), At(0.06f, 0.025f, 0.05f));
        }
        else
        {
            // They hang on his chest.
            s.Paint("1d1f1c");
            for (int side = -1; side <= 1; side += 2) s.Bar(At(side * 0.034f, 1.27f, 0.172f), At(side * 0.036f, 1.18f, 0.180f), 0.024f, 0.032f, 1, 7);
        }
        return s.Done();
    }
}
