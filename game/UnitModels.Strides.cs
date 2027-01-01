using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// A man has a weight. He throws himself into the first step ("off"), leans into a turn, digs in a heel when he has to stop, and sways once before he stands ("halt").
/// The movements are made by tools/soldiers/moves.py; the lean is a spring, so it goes too far and comes back. For the eye only. docs/soldiers-two.md
/// </summary>
public partial class UnitModels
{
    private const float Halted = 0.42f, HaltsIn = 0.42f; // HALTED and HALTS in moves.py: when he has come to a stand, and how far he comes until then, in m of his own size
    private const float FirstSteps = 0.55f; // s

    /// <summary>A single man comes a little after the place where the rules have him, so that he can start and stop like the others.</summary>
    private float Trails(float far) => far * (1 - Mathf.Exp(-7 * _delta));

    /// <summary>He makes his last step now. It begins when his left foot comes down, or a little later when he is there already.</summary>
    private static bool Halts(ref Man man, float far, float scale, SoldierMoves all, bool busy)
    {
        if (busy) return false;
        if (man.Does == "halt") return man.Part < 1;
        float own = far / scale;
        if (man.Speed < 0.75f || own > HaltsIn * 1.35f || !Gait(man.Does) || !all.Knows("halt") || man.Part is > 0.06f and < 0.90f && own > HaltsIn * 0.62f) return false;
        man.Comes = far;
        return true;
    }

    /// <summary>Some need a little longer than others, so that no squad rises in one moment.</summary>
    private bool SetsOff(in Man man, SoldierMoves all) => _clock - man.SetOff < FirstSteps + 0.3f * Mathf.PosMod((float)man.SetOff * 7.3f + man.At.X, 1) && all.Knows("off");

    /// <summary>How far he leans, to his left and ahead: into the start, against the stop, into the turn, and up a slope. Near the camera only.</summary>
    private Vector2 Tips(ref Man man, float went, Func<float, float, float>? ground, Vector3 at)
    {
        if (_delta <= 0) return man.Tips;
        if (man.Speed < 0.05f && man.Tips.LengthSquared() + man.Sways.LengthSquared() * 0.01f < 1e-5f || (at - _eye).LengthSquared() > SeesSmall * SeesSmall) return man.Tips = man.Sways = Vector2.Zero;
        Vector2 wants = Vector2.Zero;
        if (man.Speed > 0.05f && man.Does != "halt" && (Gait(man.Does) || man.Does == "idle"))
        {
            wants = new Vector2(Mathf.Clamp(man.Speed * man.Turns * 0.095f, -0.44f, 0.44f), Mathf.Clamp((man.Speed - went) / _delta * 0.11f, -0.32f, 0.35f));
            if (man.Speed > 0.35f && ground != null) wants.Y += Mathf.Clamp((ground(at.X + 0.9f * Mathf.Sin(man.Faces), at.Z + 0.9f * Mathf.Cos(man.Faces)) - at.Y) * 0.32f, -0.07f, 0.17f);
        }
        for (float left = Math.Min(_delta, 0.1f); left > 0; left -= 0.02f)
        {
            float step = Math.Min(left, 0.02f);
            man.Sways += ((wants - man.Tips) * 110 - man.Sways * 10.5f) * step;
            man.Tips += man.Sways * step;
        }
        return man.Tips = man.Tips.Clamp(-0.46f, 0.46f);
    }
}
