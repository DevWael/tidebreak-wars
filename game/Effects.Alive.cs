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
        Color smoke = cold ? new Color(0.74f, 0.78f, 0.82f, 0.13f) : new Color(0.16f, 0.155f, 0.15f, 0.10f);
        if (pulls > 0.12f) smoke = new Color(0.055f, 0.050f, 0.048f, 0.16f + 0.34f * pulls);
        Add(Kind.Smoke, place, way * Any(1.1f, 2) * (1 + 1.6f * pulls) + Around(0.15f), 0.13f * size, (0.42f + 0.85f * pulls) * size, Any(0.9f, 1.5f) + 0.6f * pulls, smoke, brake: 1.5f, fly: 0.55f);
    }
}
