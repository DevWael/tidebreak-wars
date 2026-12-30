using Godot;

namespace TidebreakWars.Game;

// What upgrades leave in the air.
public partial class Effects
{
    /// <summary>What an upgrade adds to a shot: a ring of its colour at the barrel, a line that stays a moment, and a second flash where it lands.</summary>
    /// <param name="straight">The shot flies in a line. Otherwise only the muzzle has the colour.</param>
    /// <param name="flies">How long the shot flies, in s.</param>
    public void Tinge(Vector3 from, Vector3 to, Color colour, bool straight, float flies)
    {
        Color light = colour.SrgbToLinear();
        Glares(Glare.Cross, from, 3.2f, light * 1.2f);
        Add(Kind.Light, from, Vector3.Zero, 5, 0, 0.26f, light * 0.7f);
        if (!straight) { Add(Kind.Light, from + Vector3.Up, Vector3.Up * 3, 2.6f, 0.8f, 0.4f, light * 0.7f); return; }
        Add(Kind.Beam, from, to - from, 0.26f, 0, 0.38f, (light * 0.75f) with { A = 0.7f }, flies * 0.4f);
        Glares(Glare.Cross, to, 3.2f, light * 1.2f, flies);
        Add(Kind.Ring, to, Vector3.Zero, 0.6f, 11, 0.32f, light with { A = 0.1f }, flies, more: 0.25f, brake: 2.4f);
        for (int n = 0, all = Some(5); n < all; n++) Add(Kind.Spark, to, Around(8) + Vector3.Up * 4, 0.09f, 0, Any(0.25f, 0.5f), light * 1.5f, flies);
    }

    /// <summary>A shield that has swallowed something.</summary>
    public void Held(Vector3 place, float size, Color colour)
    {
        Add(Kind.Light, place, Vector3.Zero, size, 0.5f, 0.26f, colour.SrgbToLinear() * 0.55f);
        Sparks(place, 2, 5, colour.SrgbToLinear() * 1.4f);
    }

    /// <summary>A plate flies off.</summary>
    public void Shed(Vector3 place)
    {
        Sparks(place, 8, 9, Ember);
        for (int n = 0; n < 3; n++) Add(Kind.Smoke, place + Around(0.6f), Vector3.Up * 2 + Around(2), 0.6f, 1.6f, Any(0.5f, 1), Haze with { A = 0.5f });
    }

    /// <summary>A hit that pushes at everybody around: a low ring of light and dust that runs outwards.</summary>
    public void Shock(Vector3 place, float reach, Color colour)
    {
        const int count = 16;
        float turn = Any(0, 1);
        for (int n = 0; n < count; n++)
        {
            Vector3 way = new(Mathf.Sin((n + turn) * Mathf.Tau / count), 0.02f, Mathf.Cos((n + turn) * Mathf.Tau / count));
            Add(Kind.Light, place, way * reach * 3.4f, 1.1f, 0.4f, 0.32f, colour.SrgbToLinear() * 0.7f);
            if (n % 2 == 0) Add(Kind.Smoke, place + way * reach * 0.4f, way * reach * 1.6f, 0.8f, 1.8f, Any(0.5f, 0.9f), Dust with { A = 0.45f });
        }
    }

    /// <summary>Two jets of water behind a ship. Call it every frame.</summary>
    public void WaterJet(Vector3 stern, Vector3 way, float size, float delta)
    {
        for (float rate = delta * 34; rate > 0; rate--)
        {
            if (rate < 1 && _random.NextSingle() > rate) return;
            Add(Kind.Spray, stern + Around(0.25f * size), -way * Any(7, 12) * size + Vector3.Up * Any(2.5f, 5), 0.5f * size, 1.5f, Any(0.4f, 0.8f), new Color(0.72f, 0.92f, 1, 0.9f));
        }
    }

    /// <summary>The thick dust behind special wheels. Call it every frame.</summary>
    public void Dusty(Vector3 place, float size, float delta)
    {
        for (float rate = delta * 13; rate > 0; rate--)
        {
            if (rate < 1 && _random.NextSingle() > rate) return;
            Add(Kind.Smoke, place + Around(1.3f * size), Vector3.Up * Any(0.6f, 1.6f) + Around(1), Any(1.3f, 2) * size, 2.2f, Any(1.3f, 2.3f), new Color(0.62f, 0.49f, 0.31f, 0.5f));
        }
    }

    /// <summary>A low spray of snow behind the tracks: it falls at once, so that nobody takes it for the smoke of a damaged tank. Call it every frame.</summary>
    public void Powder(Vector3 place, Vector3 way, float half, float delta)
    {
        for (float rate = delta * 26; rate > 0; rate--)
        {
            if (rate < 1 && _random.NextSingle() > rate) return;
            float side = _random.NextSingle() < 0.5f ? -1 : 1;
            Vector3 aside = new Vector3(way.Z, 0, -way.X) * side;
            Add(Kind.Spray, place + aside * half * Any(0.5f, 0.95f), -way * Any(2, 4.5f) + aside * Any(0, 1.2f) + Vector3.Up * Any(0.8f, 2), Any(0.35f, 0.7f), 0.7f, Any(0.35f, 0.6f), new Color(0.95f, 0.98f, 1, 0.95f));
        }
    }
}
