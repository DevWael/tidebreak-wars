using Godot;

namespace TidebreakWars.Game;

// What wheels and tracks throw up: see Battle.Weight.cs.
public partial class Effects
{
    /// <summary>A cloud behind a wheel, in the colour of the ground there. On snow it is snow, out of mud fly clods, and in shallow water it is spray.</summary>
    /// <param name="going">How the vehicle drives, in m/s.</param>
    /// <param name="much">From 0 to 1.</param>
    public void WheelDust(Vector3 place, Vector3 going, float size, float much, bool wet)
    {
        if (!InView(place) || _random.NextSingle() > Calm) return;
        if (wet)
        {
            Add(Kind.Spray, place, going * -0.12f + Vector3.Up * Any(1.4f, 3.2f) * (0.6f + much) + Around(1.2f), 0.45f * size, 1.1f * size, Any(0.45f, 0.75f), Foam with { A = 0.5f });
            return;
        }
        Color dust = DustOf(place);
        bool heavy = dust == Mud;
        if (heavy && _far < 130) Add(Kind.Chip, place, going * -0.25f + Vector3.Up * Any(2, 4.5f) * (0.5f + much) + Around(1), Any(0.06f, 0.13f) * size, 0, 0.9f, (Mud * 0.7f) with { A = 1 }, low: place.Y - 0.2f, brake: 0.2f, more: 1.2f);
        if (heavy && _random.NextSingle() > 0.45f) return; // wet ground does not fly
        // What hangs in the air is paler than the ground it comes from, or nobody would see it over that ground.
        dust = heavy ? dust : dust.Lerp(new Color(0.66f, 0.58f, 0.46f), 0.22f);
        Add(Kind.Smoke, place, going * 0.10f + Vector3.Up * Any(0.4f, 1.1f) + Around(0.7f), 0.55f * size, (0.9f + 0.8f * much) * size, Any(1.1f, 1.9f) + 0.7f * much, dust with { A = 0.15f + 0.20f * much }, brake: 1.3f, fly: 0.5f);
    }
}
