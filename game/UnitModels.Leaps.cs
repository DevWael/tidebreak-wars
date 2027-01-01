using Godot;

namespace TidebreakWars.Game;

// Who leaps with an engine on his back goes up head first and lands feet first. For the eye only. docs/motion-two.md
public partial class UnitModels
{
    /// <summary>How the body of one of them lies in the air, on top of what his joints do.</summary>
    /// <param name="part">How far the leap is, from 0 to 1. Null when he is on the ground again: then he straightens up.</param>
    private Basis Leaps(ref Man man, int n, float? part)
    {
        if (_delta > 0)
        {
            (float head, float aside) = part is { } far ? (0.62f * Mathf.SmoothStep(0.02f, 0.22f, far) - 0.90f * Mathf.SmoothStep(0.58f, 0.88f, far), 0.16f * Mathf.Sin(far * Mathf.Tau + n * 2.4f)) : (0, 0);
            float soon = 1 - Mathf.Exp(-10 * _delta);
            (man.Nods, man.Tilts) = (man.Nods + (head - man.Nods) * soon, man.Tilts + (aside - man.Tilts) * soon); // each holds his balance for himself
            if (part == null && Math.Abs(man.Nods) < 0.01f) (man.Nods, man.Tilts) = (0, 0);
        }
        return new Basis(Vector3.Back, -man.Tilts) * new Basis(Vector3.Right, man.Nods);
    }
}
