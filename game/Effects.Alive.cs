using Godot;

namespace TidebreakWars.Game;

// What an engine breathes out: see Alive.cs. The dust behind the wheels is in Effects.Weight.cs.
public partial class Effects
{
    /// <summary>One breath of an engine.</summary>
    /// <param name="way">Where the pipe points.</param>
    /// <param name="pulls">How hard it works, from 0 at rest to 1.</param>
    public void Breath(Vector3 place, Vector3 way, float size, float pulls, bool cold)
    {
        if (!InView(place) || _random.NextSingle() > Calm) return;
        Color smoke = cold ? new Color(0.80f, 0.84f, 0.88f, 0.62f) : new Color(0.22f, 0.215f, 0.21f, 0.62f);
        if (pulls > 0.12f) smoke = new Color(0.055f, 0.050f, 0.048f, 0.16f + 0.34f * pulls);
        Add(Kind.Smoke, place, way * Any(1.1f, 2) * (1 + 1.6f * pulls) + Around(0.15f), 0.20f * size, (1.15f + 0.6f * pulls) * size, Any(1.5f, 2.4f) + 0.4f * pulls, smoke, brake: 1.5f, fly: 0.55f);
    }
}
