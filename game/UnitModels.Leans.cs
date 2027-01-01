using Godot;

namespace TidebreakWars.Game;

// Who has an engine on his back or around his legs moves faster than a man can: he lies into his curves, and in a leap he goes head first and lands feet first.
// For the eye only. docs/motion-two.md
public partial class UnitModels
{
    /// <summary>How the body of one of them stands, near the camera: a part of his pose on top of what his joints do.</summary>
    private Basis Leans(ref Man man, int unit, int n, Model model, float went, Func<float, float, float>? ground, Vector3 at)
    {
        bool flies = _deeds[unit].Deed == Deed.Flies;
        float tips = flies ? man.Tips : Tips(ref man, went, ground, at);
        if (!model.Driven || _delta <= 0 || (at - _eye).LengthSquared() > SeesSmall * SeesSmall) return tips != 0 ? new Basis(Vector3.Right, tips) : Basis.Identity;
        float turns = Mathf.AngleDifference(man.Steers, man.Faces) / _delta, wants = 0;
        man.Steers = man.Faces; // he does not ride: here it is the way he faced in the last picture
        if (flies)
        {
            // From 0 to 1 over the leap: he crouches back, goes up head first, and brings his feet ahead for the landing.
            float part = _deeds[unit].Rise, head = 0.62f * Mathf.SmoothStep(0.02f, 0.22f, part) - 0.90f * Mathf.SmoothStep(0.58f, 0.88f, part);
            tips = man.Tips += (head - man.Tips) * (1 - Mathf.Exp(-10 * _delta));
            wants = 0.16f * Mathf.Sin(part * Mathf.Tau + n * 2.4f); // each holds his balance for himself
        }
        else if (man.Speed > 0.35f) wants = Mathf.Clamp(turns * man.Speed * 0.055f, -0.30f, 0.30f);
        man.Tilts += (wants - man.Tilts) * (1 - Mathf.Exp(-8 * _delta));
        return new Basis(Vector3.Back, -man.Tilts) * new Basis(Vector3.Right, tips);
    }
}
