using Godot;

namespace TidebreakWars.Game;

// What wheels and tracks throw up: see Battle.Weight.cs.
public partial class Effects
{
    /// <summary>A cloud behind a wheel, in the colour of the ground there. On snow it is snow, out of mud fly clods, and in shallow water it is spray.</summary>
    /// <param name="going">How the vehicle drives, in m/s.</param>
    /// <param name="much">From 0 to 1.</param>
    /// <param name="clods">Whether it has links or wheels that tear at the ground.</param>
    /// <param name="aside">Which way it is pressed out from under the hull, or nothing for what stays behind.</param>
    public void WheelDust(Vector3 place, Vector3 going, float size, float much, bool wet, Vector3 aside = default, bool clods = true)
    {
        if (!InView(place) || _random.NextSingle() > Calm) return;
        if (wet)
        {
            for (int n = 0; n < 2; n++) Add(Kind.Spray, place, going * -0.12f + Vector3.Up * Any(1.0f, 3.2f) * (0.6f + much) + Around(1.4f), Any(0.16f, 0.32f) * size, Any(0.4f, 0.7f) * size, Any(0.35f, 0.7f), Foam with { A = 0.55f });
            return;
        }
        Color dust = DustOf(place);
        bool heavy = dust == Mud, snow = dust.B > 0.8f, near = _far < 130;
        if (near && clods)
        {
            // Clods and grass that the links tear out: they fly in a bow behind it and stay lying for a moment.
            bool green = dust.R < 0.3f && !heavy;
            if (heavy || green || snow || much > 0.5f)
                for (int n = (heavy ? 2 : 1) + (much > 0.55f && _far < 70 ? 2 : 0); n > 0; n--)
                    Add(Kind.Chip, place, going * -Any(0.18f, 0.42f) + Vector3.Up * Any(1.6f, 4.2f) * (0.45f + much) + Around(0.8f), Any(0.06f, 0.18f) * size, 0, Any(0.7f, 1.1f), (snow ? new Color(0.62f, 0.67f, 0.72f) : green && _random.NextSingle() < 0.35f ? new Color(0.055f, 0.075f, 0.018f) : heavy ? Mud * 0.7f : dust * 0.5f) with { A = 1 }, low: place.Y - 0.2f, brake: 0.2f, more: 1.2f);
        }
        if (heavy && _random.NextSingle() > 0.45f) return; // wet ground does not fly
        // What hangs in the air is paler than the ground it comes from, or nobody would see it over that ground.
        dust = heavy ? dust : dust.Lerp(snow ? new Color(0.86f, 0.90f, 0.95f) : new Color(0.66f, 0.58f, 0.46f), snow ? 0.4f : near ? 0.36f : 0.22f);
        float thick = near ? 1.9f : 1.2f;
        Add(Kind.Smoke, place, going * 0.14f + aside * Any(1.2f, 2.8f) + Vector3.Up * Any(0.05f, 0.35f) + Around(0.7f), 0.42f * size, (0.8f + 1.05f * much) * size * (snow ? 0.7f : 1), (Any(1.2f, 2.1f) + 0.7f * much) * (snow ? 0.6f : 1), dust with { A = (0.15f + 0.20f * much) * thick * (snow ? 0.45f : 1) }, brake: 1.3f, fly: near ? 0.10f : 0.25f);
    }
}
