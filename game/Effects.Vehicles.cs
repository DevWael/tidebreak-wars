using Godot;

namespace TidebreakWars.Game;

// What the vehicles of the big arsenal do: rails, magnets, mirrors, and fire on all sides.
public partial class Effects
{
    private static readonly Color Magnetic = new(0.75f, 0.65f, 1.7f), Silver = new(1.5f, 1.8f, 2f);

    /// <summary>A rail gun: a straight line of light that stands in the air for a moment, with rings that open around it.</summary>
    public void Rail(Vector3 from, Vector3 to, Color colour)
    {
        Vector3 way = (to - from).Normalized();
        Beam(from, to, colour, 2.6f, 0.55f);
        Beam(from, to, Colors.White, 0.9f, 0.8f);
        float length = from.DistanceTo(to);
        for (int n = 1; n < 12; n++) Add(Kind.Light, from + way * length * n / 12, Vector3.Zero, 1.4f, 2.2f, 0.45f, colour.SrgbToLinear() * 0.5f, n * 0.012f);
        Add(Kind.Ribbon, from, to - from, 0.35f, 1.1f, 1.5f, new Color(0.82f, 0.90f, 0.97f, 0.5f), 0.15f, brake: _random.NextSingle());
        Add(Kind.Light, from, Vector3.Zero, 7, 0, 0.3f, colour.SrgbToLinear());
    }

    /// <summary>Light gathers in front of a barrel. Call it every frame.</summary>
    public void Gather(Vector3 place, float part, Color colour, float delta)
    {
        Add(Kind.Light, place, Vector3.Zero, 0.6f + 2.2f * part, 0, 0.06f, colour.SrgbToLinear() * (0.5f + part));
        if (_random.NextSingle() > delta * (14 + 30 * part)) return;
        Vector3 far = Around(1).Normalized() * Any(2, 3.4f);
        Add(Kind.Spark, place + far, -far * 3, 0.09f, 0, 0.3f, colour.SrgbToLinear() * 1.5f);
    }

    /// <summary>Flames that run outwards on all sides.</summary>
    public void FlameRing(Vector3 place, float reach)
    {
        const float life = 0.62f;
        float speed = reach * 1.6f / (1 - Mathf.Exp(-1.6f * life)), turn = Any(0, 1);
        // A closed front, and behind it single flames.
        for (int n = 0; n < 84; n++)
        {
            Vector3 way = new(Mathf.Sin((n + turn) * Mathf.Tau / 84), Any(0, n % 5 == 0 ? 0.32f : 0.08f), Mathf.Cos((n + turn) * Mathf.Tau / 84));
            Add(Kind.Fire, place + way * 3, way * speed * (n % 4 != 0 ? Any(0.80f, 0.88f) : Any(0.4f, 0.6f)), Any(0.8f, 1.5f), Any(5.8f, 8f), life * Any(0.8f, 1.2f), Colors.White, Any(0, 0.04f));
        }
        Add(Kind.Ring, place, Vector3.Zero, 2, reach * 2.2f, 0.5f, new Color(1.9f, 0.62f, 0.12f, 0.2f), more: 0.35f, brake: 1.8f);
        for (int n = 0, all = Some(14); n < all; n++) Add(Kind.Smoke, place + new Vector3(Mathf.Sin(n * Mathf.Tau / all), 0.1f, Mathf.Cos(n * Mathf.Tau / all)) * reach * Any(0.7f, 0.9f), Vector3.Up * Any(3, 6) + Around(1), 1.2f, 2.2f, Any(0.9f, 1.6f), Soot with { A = 0.6f }, Any(0.25f, 0.4f));
        Add(Kind.Light, place, Vector3.Zero, reach * 0.8f, 0, 0.45f, Warm * 0.5f);
    }

    /// <summary>Ground that burns, over a circle. Call it every frame.</summary>
    /// <param name="left">From 1 to 0.</param>
    public void Embers(Vector3 place, float reach, float left, float delta)
    {
        float rate = delta * (6 + 14 * Mathf.Min(1, left * 2));
        for (; rate > 0; rate--)
        {
            if (rate < 1 && _random.NextSingle() > rate) return;
            float round = Any(0, Mathf.Tau), far = reach * Mathf.Sqrt(_random.NextSingle()) * 0.9f;
            Vector3 spot = place + new Vector3(Mathf.Sin(round) * far, 0.3f, Mathf.Cos(round) * far);
            if (_random.NextSingle() < 0.24f) Flame(spot + Vector3.Down * 0.3f, (_random.NextSingle() < 0.3f ? Any(2.8f, 3.8f) : Any(1.3f, 2.2f)) * (0.6f + 0.4f * Math.Min(1, left * 2)), Any(1.1f, 1.8f));
            if (_random.NextSingle() < 0.06f) Lights(spot, reach * 1.3f, 0.7f, Warm * 0.25f);
            if (_random.NextSingle() < 0.25f) Add(Kind.Light, spot, Vector3.Zero, 2.4f, 0, 0.4f, Warm * 0.4f);
        }
    }

    /// <summary>A magnet gets hold of something: rings fall in on it.</summary>
    public void Magnet(Vector3 place, float size)
    {
        for (int ring = 0; ring < 3; ring++)
            for (int n = 0; n < 14; n++)
            {
                Vector3 way = new(Mathf.Sin(n * Mathf.Tau / 14), 0.12f * ring, Mathf.Cos(n * Mathf.Tau / 14));
                Add(Kind.Light, place + way * size * 2.2f, way * size * -3.2f, 0.6f, 0, 0.55f, Magnetic, ring * 0.12f);
            }
        Sparks(place, 12, 9, Magnetic * 1.2f);
    }

    /// <summary>A mirror flashes.</summary>
    public void Glint(Vector3 place, float size)
    {
        Add(Kind.Light, place, Vector3.Zero, size, 0, 0.22f, Silver * 0.7f);
        for (int n = 0; n < 9; n++) Add(Kind.Spark, place, Around(1).Normalized() * Any(6, 13), 0.11f, 0, Any(0.25f, 0.5f), Silver);
    }

    /// <summary>What it was hidden under flies off.</summary>
    public void Leaves(Vector3 place, float size)
    {
        for (int n = 0; n < 26; n++) Add(Kind.Spark, place + Around(size * 0.4f), Around(1).Normalized() * Any(4, 10) + Vector3.Up * 4, Any(0.12f, 0.24f), 0, Any(0.6f, 1.2f), n % 3 == 0 ? new Color(0.45f, 0.36f, 0.20f) : new Color(0.16f, 0.36f, 0.12f));
        for (int n = 0; n < 7; n++) Add(Kind.Smoke, place + Around(size * 0.5f), Around(2.5f), 1.2f, 1.8f, Any(0.5f, 1), Dust);
    }
}
