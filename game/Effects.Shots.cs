using Godot;

namespace TidebreakWars.Game;

// Shots that got a manner of their own in the second round: docs/firepower.md, "The second round".
public partial class Effects
{
    private static readonly Color SunGold = new(1.9f, 1.12f, 0.20f);

    /// <summary>A mirror that burns: rays leave its whole rim and meet at the target, so from above one sees a wedge of gold. It glows more the longer it holds on.</summary>
    /// <param name="size">1 for the wagon, more for a tower and a ship.</param>
    /// <param name="heat">What it has gained, from 0 to 1.</param>
    public void Sunray(Vector3 from, Vector3 to, float size, float heat, float life)
    {
        Vector3 way = (to - from).Normalized(), side = new Vector3(way.Z, 0, -way.X).Normalized();
        float hot = 0.75f + 0.5f * heat;
        foreach (int rim in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Beam, from + side * rim * 0.95f * size, to - from - side * rim * 0.95f * size, 1.0f * size, 0, life, (SunGold * 0.50f * hot) with { A = 0.3f });
        Add(Kind.Beam, from, to - from, (0.75f + 0.5f * heat) * size, 0, life, (SunGold * 0.55f * hot) with { A = 0.9f });
        Glares(Glare.Petals, from, 1.7f * size, SunGold, life: 0.14f);
        Add(Kind.Light, from, Vector3.Zero, 2.4f * size, 0, life, SunGold * 0.30f);
        // Where the rays meet it melts: a spot that grows, sparks, and a small flame.
        Glares(Glare.Burn, to, (1.0f + 1.0f * heat) * size, WhiteHot, 0, life + 0.5f);
        Add(Kind.Light, to, Vector3.Zero, (1.8f + 1.2f * heat) * size, 0, life, SunGold * 0.45f);
        for (int n = 0, all = Some((int)(4 * size)); n < all; n++) Add(Kind.Spark, to, Around(5) - way * 3 + Vector3.Up * Any(2, 6), 0.08f, 0, Any(0.25f, 0.5f), Ember, Any(0, life * 0.6f));
        if (heat > 0.3f) Flame(to + Around(0.6f), Any(0.9f, 1.4f) * size, Any(0.5f, 0.9f), 0.1f);
        Add(Kind.Smoke, to, Vector3.Up * 3, 0.3f * size, 1.2f, Any(0.7f, 1.2f), Haze with { A = 0.45f }, life * 0.3f);
    }

    /// <summary>A round that skips over the water: where it touches, a small spout stands up.</summary>
    private void Skips(Vector3 from, Vector3 there, float wait, float flies)
    {
        for (int n = 1; n < 4; n++)
        {
            Vector3 at = from + there * (n * 0.25f);
            if (!Wet(at)) continue;
            at.Y = _level + 0.1f;
            float when = wait + flies * n * 0.25f;
            Add(Kind.Spray, at, there.Normalized() * 4 + Vector3.Up * Any(4, 6), 0.42f, 0.9f, 0.5f, Foam, when);
            Add(Kind.Ring, at, Vector3.Zero, 0.4f, 5, 0.6f, Foam with { A = 0.5f }, when, more: 0.35f, brake: 2.4f);
        }
    }

    /// <summary>Forty barrels: each dome of the ship spits in its turn, and all lines meet in the sky.</summary>
    private void Bristle(in Dress dress, Vector3 from, Vector3 way, Vector3 side, float length)
    {
        Vector3 to = from + way * length;
        for (int n = 0; n < 16; n++)
        {
            int dome = n % 4;
            Vector3 start = from + side * ((dome - 1.5f) * 2.4f + Any(-0.5f, 0.5f)) + Vector3.Up * Any(-0.9f, 0.5f), end = to + Around(2.8f);
            float wait = n * 0.045f, flies = Math.Max(0.05f, length / 300);
            Add(Kind.Tracer, start, end - start, 0.11f, 0, flies + 0.10f, dress.Shot, wait, fly: flies + 0.06f, more: 4.5f);
            Add(Kind.Flash, start, (end - start).Normalized() * Any(2.2f, 3.0f), 0.75f, 0, 0.07f, dress.Hot, wait);
        }
        Add(Kind.Light, from, Vector3.Zero, 4, 0, 0.75f, dress.Hot * 0.25f);
        for (int n = 0; n < Some(4); n++) Add(Kind.Smoke, from + side * (n - 1.5f) * 2.4f, way * Any(2, 5) + Vector3.Up, 0.6f, 1.6f, Any(0.9f, 1.5f), dress.Smoke with { A = 0.4f }, 0.1f + n * 0.12f, brake: 2.6f);
    }

    /// <summary>The guns of an aircraft: a close stream from its wing, and a line of earth or water that runs up to the target.</summary>
    private void Strafes(in Dress dress, Vector3 barrel, Vector3 there, Vector3 way, Vector3 side, float might, float wait, float flies)
    {
        for (int r = 0; r < 5; r++) Add(Kind.Tracer, barrel, there + (r == 0 ? Vector3.Zero : Around(1.1f)), 0.20f + 0.10f * might, 0, flies + 0.03f, dress.Shot, wait + r * 0.022f, fly: flies, more: 4.4f);
        Rattle(dress, barrel, way, side, might * 1.25f, wait, false);
        Vector3 flat = (way with { Y = 0 }).Normalized();
        for (int n = 1, all = Some(4); n <= all; n++)
        {
            Vector3 at = barrel + there - flat * (n * 1.7f) + side * Any(-0.6f, 0.6f);
            bool wet = Wet(at);
            at.Y = Bottom(at) + 0.1f;
            if (barrel.Y + there.Y > at.Y + 8) return; // at another aircraft
            float when = Math.Max(0, wait + flies - n * 0.03f);
            if (wet) Add(Kind.Spray, at, Vector3.Up * Any(4, 7), 0.35f, 0.7f, 0.5f, Foam, when);
            else Add(Kind.Smoke, at, Vector3.Up * Any(4, 7) + flat * 2, 0.32f, 1.3f, Any(0.5f, 0.8f), DustOf(at).Lerp(Colors.White, 0.15f) with { A = 0.78f }, when, at.Y, 3.4f, 0.1f);
        }
    }

    /// <summary>A charge that a man has thrown or dug in goes off: short, hard and low, with earth out of the ground.</summary>
    /// <param name="below">It went off under the target: the earth stands up in a spout.</param>
    private void Charge(Struck on, Vector3 place, bool below)
    {
        if (on == Struck.Water) { Column(place, 1.5f); return; }
        float low = Bottom(place);
        Vector3 ground = place with { Y = low + 0.5f };
        Glares(Glare.Ball, place, 3.6f, WhiteHot, life: 0.09f);
        Lights(ground, 9, 0.3f, Warm * 0.7f);
        // From below it is the greater one, and it carries the earth up with it.
        Blow(below ? ground + Vector3.Up : place, below ? 7.4f : 6.2f, below ? 1.1f : 1.3f, below ? 0.5f : 0.7f, 0.01f, Vector3.Up * (below ? 14 : 3));
        Add(Kind.Ring, ground, Vector3.Zero, 1, below ? 19 : 13, below ? 0.8f : 0.6f, DustOf(ground) with { A = 0.6f }, more: 0.5f, brake: 3);
        Color earth = DustOf(ground).Lerp(Clod, 0.55f);
        if (below) Spout(ground, low, earth);
        // From above a crown that flies to all sides.
        else for (int n = 0; n < 9; n++)
        {
            float angle = n * Mathf.Tau / 9;
            Add(Kind.Spray, ground, new Vector3(Mathf.Cos(angle) * 8, 9 + n % 3 * 2, Mathf.Sin(angle) * 8), 0.9f, 1.3f, 1.0f, Soil(n, DustOf(ground)), 0.02f, brake: 1.1f);
        }
        for (int n = 0, all = Some(4); n < all; n++) Add(Kind.Smoke, ground, Around(8) with { Y = 1.5f }, 0.8f, 2.2f, Any(0.9f, 1.5f), DustOf(ground).Lerp(Colors.White, 0.25f) with { A = 0.7f }, 0.04f, low, 2.8f, 0.2f);
        for (int n = 0, all = Some(below ? 9 : 5); n < all; n++) Add(Kind.Chip, ground, Around(5) + Vector3.Up * Any(6, 13), Any(0.16f, 0.34f), 0, 1.7f, earth with { A = 1 }, 0, low + 0.1f, 0.2f, more: 1.3f);
        for (int n = 0, all = Some(8); n < all; n++) Add(Kind.Spark, place, Around(13) + Vector3.Up * Any(3, 9), 0.12f, 0, Any(0.3f, 0.6f), Ember);
    }

    /// <summary>The ground itself comes up: a thick column of earth higher than a house, a wide skirt around it that falls back, and heavy clods that come down last and lie there.</summary>
    private void Spout(Vector3 ground, float low, Color earth)
    {
        Color dark = new(0.060f, 0.034f, 0.017f), pale = new(0.27f, 0.145f, 0.066f);
        // Thick as smoke and not thin as spray: seen from above it has to cover the tank that stands over it.
        for (int n = 0; n < 12; n++) Add(Kind.Smoke, ground + Vector3.Up * 3, Vector3.Up * (5 + 4.5f * n) + Around(7), 3.5f - 0.11f * n, 2.4f, 1.9f + 0.05f * n, n % 3 == 1 ? pale : dark, 0.03f, low, 2.4f, -0.5f);
        for (int n = 0; n < 10; n++)
        {
            float angle = (n + 0.5f) * Mathf.Tau / 10; Vector3 side = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Add(Kind.Smoke, ground + side * 2.5f + Vector3.Up, side * 15 + Vector3.Up * (9 + n % 3 * 4), 2.1f, 2.2f, 1.5f, n % 2 == 0 ? dark : pale, 0.03f, low, 2.8f, -0.4f);
        }
        for (int n = 0, all = Some(7); n < all; n++) Add(Kind.Chip, ground, Around(7) + Vector3.Up * Any(13, 21), Any(0.45f, 0.8f), 0, 2.8f, earth with { A = 1 }, 0.02f, low + 0.2f, 0.15f, more: 1.1f);
    }

    /// <summary>A bolt of burnt clay breaks: red dust and sherds, and no fire.</summary>
    private void Clay(Struck on, Vector3 place, Vector3 way)
    {
        if (on == Struck.Water) { Jet(place, 1.1f, 4); return; }
        Color clay = new(0.62f, 0.27f, 0.13f);
        Glares(Glare.Splinters, place, 1.8f, WhiteHot, life: 0.07f);
        for (int n = 0, all = Some(8); n < all; n++) Add(Kind.Smoke, place, -way * Any(1, 8) + Around(5) + Vector3.Up * Any(1, 4), 0.6f, 2.0f, Any(0.8f, 1.4f), clay with { A = 0.78f }, 0, brake: 3.2f, fly: 0.3f);
        for (int n = 0, all = Some(9); n < all; n++) Add(Kind.Chip, place, -way * Any(2, 7) + Around(6) + Vector3.Up * Any(4, 9), Any(0.16f, 0.32f), 0, 1.8f, (clay * Any(0.7f, 1.1f)) with { A = 1 }, 0, Bottom(place) + 0.1f, 0.3f, more: 1.4f);
    }

    /// <summary>A ray that is broken. Out of a prism come three colours side by side, out of a lens only one.</summary>
    public void Split(Vector3 from, Vector3 to, Color colour, float life, bool prism)
    {
        Beam(from, to, colour, prism ? 1.1f : 2, life);
        if (!prism) return;
        Vector3 way = (to - from).Normalized(), side = new Vector3(way.Z, 0, -way.X).Normalized();
        Add(Kind.Beam, from, to - from + side * 1.5f, 0.9f, 0, life, new Color(2.2f, 0.14f, 0.20f, 0.4f));
        Add(Kind.Beam, from, to - from - side * 1.5f, 0.9f, 0, life, new Color(0.14f, 1.9f, 0.35f, 0.4f));
    }
}
