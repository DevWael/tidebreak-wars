using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Air that is pressed down and runs off over the ground: Battle.Wind.cs says where.
public partial class Effects
{
    /// <summary>Snow lies on much of this coast, so it lies on its grass too.</summary>
    private bool Winter => _winter ??= Ground is { } map && Enumerable.Range(0, map.Kind.Length / 97).Count(n => GroundKind.All[map.Kind[n * 97]].Id is "snow" or "packed" or "ice") * 97 * 10 > map.Kind.Length;
    private bool? _winter;

    /// <summary>What the wind finds there: its colour in the air, and how easily it flies.</summary>
    private (Color Dust, float Loose) Stirs(Vector3 place)
    {
        Color dust = DustOf(place);
        // Powder in the sun is brighter than what lies on the ground, or nobody would see it there.
        if (dust.B > 0.8f || dust != Mud && dust.R < 0.3f && Winter) return (new Color(1.10f, 1.15f, 1.22f), 1.45f);
        if (dust == Mud) return (Mud, 0.45f); // wet earth hardly flies, but clods do
        return dust.R < 0.3f ? (dust.Lerp(new Color(0.62f, 0.56f, 0.42f), 0.45f), 0.8f) : dust.R > 0.44f ? (new Color(0.98f, 0.84f, 0.61f), 1.3f) : (dust.Lerp(new Color(0.70f, 0.61f, 0.47f), 0.45f), 1);
    }

    /// <summary>One puff of the ring under a rotor: it starts below the blades and runs outwards, low over the ground.</summary>
    /// <param name="reach">How far from the middle it begins.</param>
    /// <param name="force">How near the rotor is, 0 to 1.</param>
    /// <param name="power">How large it is: 1 for a helicopter.</param>
    /// <param name="wide">How much wider each puff is, because it is seen from high above.</param>
    public void Blown(Vector3 middle, float reach, float force, float power, float wide, bool water)
    {
        if (!InView(middle) || _random.NextSingle() > Calm) return;
        float round = Any(0, Mathf.Tau);
        Vector3 way = new(Mathf.Sin(round), 0, Mathf.Cos(round)), at = middle + way * reach * Any(0.55f, 1);
        float pace = Any(7, 11) * (0.55f + 0.45f * power);
        at.Y = Bottom(at);
        if (water)
        {
            // Mist runs out low over the waves, with a few drops in it. The sea itself shows the ring that is pressed into it.
            Add(Kind.Smoke, at + Vector3.Up * 0.2f, way * pace * 1.1f + Vector3.Up * Any(0.1f, 0.5f), (0.5f + 0.4f * power) * wide, (1.8f + 1.4f * power) * wide, Any(0.7f, 1.2f), Foam with { A = 0.20f * force }, low: at.Y, brake: 1.3f, fly: 0.08f);
            if (_random.NextSingle() < 0.35f) Add(Kind.Spray, at + Vector3.Up * 0.15f, way * pace * 1.2f + Vector3.Up * Any(0.6f, 1.8f), 0.16f * power * wide, 0.9f * power * wide, Any(0.4f, 0.7f), Foam with { A = 0.22f * force }, low: at.Y);
            return;
        }
        (Color dust, float loose) = Stirs(at);
        if (loose < 0.5f && _random.NextSingle() > 0.5f) return;
        Add(Kind.Smoke, at + Vector3.Up * 0.12f, way * pace, (0.55f + 0.35f * power) * wide, (1.5f + 1.3f * power) * wide, Any(0.9f, 1.5f), dust with { A = (0.20f + 0.34f * force) * loose * (1.12f - 0.24f * power) }, low: at.Y, brake: 1.5f, fly: 0.10f);
        // Blades of grass and grains fly with it.
        if (_far < 110 && _random.NextSingle() < 0.35f * force)
            Add(Kind.Chip, at + Vector3.Up * 0.1f, way * pace * Any(0.7f, 1.1f) + Vector3.Up * Any(0.8f, 2.6f), Any(0.035f, 0.08f), 0, Any(0.5f, 0.9f), (loose is > 0.75f and < 0.85f ? new Color(0.085f, 0.115f, 0.030f) : dust * 0.6f) with { A = 1 }, low: at.Y, brake: 1.2f, more: Any(1, 2.4f));
    }

    /// <summary>What comes out from under a skirt.</summary>
    /// <param name="way">Away from the hull.</param>
    /// <param name="going">How the hull goes, in m/s.</param>
    /// <param name="much">From 0 to 1.</param>
    public void Cushion(Vector3 place, Vector3 way, Vector3 going, float much, float size, bool water)
    {
        if (!InView(place) || _random.NextSingle() > Calm) return;
        float pace = Any(2.5f, 4.5f) + 4.5f * much;
        if (water)
        {
            // Many small ones that hardly grow: a large one comes apart into a speckled ball.
            for (int n = 0; n < 3; n++)
                Add(Kind.Spray, place + Around(0.35f * size) with { Y = 0.1f }, way * pace * Any(0.7f, 1.25f) + going * 0.25f + Vector3.Up * Any(0.7f, 2.6f) * (0.35f + much), Any(0.12f, 0.26f) * size, Any(0.35f, 0.65f) * size, Any(0.35f, 0.75f), Foam with { A = 0.30f + 0.32f * much }, low: place.Y);
            return;
        }
        (Color dust, float loose) = Stirs(place);
        if (loose < 0.5f && _random.NextSingle() > 0.5f) return;
        Add(Kind.Smoke, place + Vector3.Up * 0.14f, way * pace + going * 0.18f, 0.46f * size, (1.1f + 1.3f * much) * size, Any(0.9f, 1.4f) + 0.7f * much, dust with { A = (0.20f + 0.46f * much) * loose }, low: place.Y, brake: 1.7f, fly: 0.16f);
        if (_far < 90 && _random.NextSingle() < 0.3f * much)
            Add(Kind.Chip, place + Vector3.Up * 0.1f, way * pace * Any(0.6f, 1.1f) + going * 0.3f + Vector3.Up * Any(0.8f, 2.8f), Any(0.03f, 0.08f), 0, Any(0.5f, 0.9f), (loose is > 0.75f and < 0.85f ? new Color(0.085f, 0.115f, 0.030f) : dust * 0.6f) with { A = 1 }, low: place.Y, brake: 1.2f, more: Any(1, 2.4f));
    }

    /// <summary>A heavy foot of steel comes down.</summary>
    public void FootDown(Vector3 place, float size)
    {
        if (!InView(place)) return;
        (Color dust, float loose) = Stirs(place);
        for (int n = 0, all = Some(loose < 0.5f ? 3 : 6); n < all; n++)
        {
            float round = (n + Any(0, 1)) * Mathf.Tau / all;
            Vector3 way = new(Mathf.Sin(round), 0, Mathf.Cos(round));
            Add(Kind.Smoke, place + way * 0.35f * size + Vector3.Up * 0.12f, way * Any(1.6f, 3.2f), 0.34f * size, 1.0f * size, Any(0.7f, 1.2f), dust with { A = 0.50f * loose + 0.1f }, low: place.Y, brake: 2.2f, fly: 0.15f);
            if (_far < 110) Add(Kind.Chip, place + way * 0.5f * size, way * Any(1, 2.6f) + Vector3.Up * Any(1.2f, 3), Any(0.05f, 0.12f) * size, 0, Any(0.6f, 1.0f), (dust * 0.5f) with { A = 1 }, low: place.Y, more: Any(1, 1.8f));
        }
    }
}
