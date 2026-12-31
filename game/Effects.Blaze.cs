using Godot;

namespace TidebreakWars.Game;

// Whole blasts, flames that stand and burn, and the light that they throw on the ground: blaze.gdshaderinc has the films. One of them does what ten puffs did.
public partial class Effects
{
    /// <summary>A blast from its white heart to its black smoke.</summary>
    /// <param name="size">Half the width of the picture in m: the fire is about as wide as this, the smoke in the end twice.</param>
    /// <param name="soot">How much of the smoke is left, 0 to 1.</param>
    private void Blow(Vector3 place, float size, float life, float soot = 0.85f, float wait = 0, Vector3 way = default) =>
        Add(Kind.Blast, place, way, size, size * 0.10f, life, Fume with { A = 1 }, wait, brake: 1.6f, more: soot);

    /// <summary>The smoke of a blast: warm and brown, not black.</summary>
    private static readonly Color Fume = new(0.062f, 0.047f, 0.036f);

    /// <summary>Something that happens a number of times in a second, evenly for each who burns, so that its smoke is one ribbon and not a row of dots.</summary>
    private bool Due(float often, int who, float delta)
    {
        if (who == 0 || _frame <= 0) return _random.NextSingle() < delta * often;
        float now = (float)(_clock % 600);
        often *= delta / _frame; // who burns three times as much is called with three times the time
        return Mathf.Floor(now * often + who * 0.618f) > Mathf.Floor((now - _frame) * often + who * 0.618f);
    }
    private float _frame;

    /// <summary>A soldier is lost.</summary>
    public void ManDown(Vector3 place, bool flies, bool burnt, bool zapped)
    {
        if (zapped) for (int n = 0; n < 7; n++) Add(Kind.Bolt, place + Around(0.4f) + Vector3.Up * Any(0.2f, 1.6f), Around(1).Normalized() * Any(0.7f, 1.5f), 0.26f, 0, 0.09f, new Color(0.45f, 0.65f, 1.6f), n * 0.07f);
        for (int n = 0; n < (flies ? 3 : 1); n++) Add(Kind.Smoke, place + Around(0.4f) + Vector3.Up * 0.3f, Around(2) + Vector3.Up * 1.2f, 0.6f, 1.5f, Any(0.8f, 1.3f), DustOf(place) with { A = 0.6f }, brake: 2.5f);
        if (!burnt) return;
        Flame(place, 1.5f, 1.6f, 0.5f);
        for (int n = 0; n < 3; n++) Add(Kind.Smoke, place + Vector3.Up, Vector3.Up * Any(2.5f, 3.5f), 0.7f, 0.8f, Any(1.6f, 2.4f), Fume with { A = 0.8f }, 0.3f + 0.3f * n, brake: 0.8f);
    }

    /// <summary>A flame that stands on a place and burns. As high as its size, or a little higher.</summary>
    private void Flame(Vector3 place, float size, float life, float wait = 0, Vector3 way = default, float bright = 1) =>
        Add(Kind.Flame, place, way, size, 0, life, new Color(bright, bright, bright), wait, brake: 0.05f);

    /// <summary>The ground around a fire is lit for a moment.</summary>
    private void Lights(Vector3 place, float reach, float life, Color colour, float wait = 0)
    {
        // What burns high in the sky lights nothing below it.
        float ground = Bottom(place), near = 1 - Mathf.SmoothStep(4, 16, place.Y - ground);
        if (near > 0.05f) Add(Kind.Glow, place with { Y = ground + 0.25f }, Vector3.Zero, reach, 0, life, colour * near, wait);
    }

    /// <summary>Glowing pieces that draw a thread of smoke behind them.</summary>
    private void Comets(Vector3 place, int count, float speed, float size)
    {
        for (int n = 0, all = Some(count); n < all; n++)
        {
            float round = (n + _random.NextSingle()) * Mathf.Tau / all, climbs = Any(0.9f, 1.7f);
            Vector3 way = new Vector3(Mathf.Cos(round), climbs, Mathf.Sin(round)) * speed * Any(0.6f, 1);
            Add(Kind.Spark, place, way, 0.09f * size, 0, Any(0.7f, 1.2f), Ember * 1.5f, brake: 0.5f);
            for (int k = 1; k < 5; k++)
            {
                float t = k * 0.13f, slow = (1 - Mathf.Exp(-0.5f * t)) / 0.5f;
                Add(Kind.Smoke, place + way * slow + Vector3.Down * 7 * t * t, Vector3.Zero, (0.42f - 0.04f * k) * size, 0.5f * size, Any(0.8f, 1.3f), Soot with { A = 0.62f }, t, fly: 0.3f);
            }
        }
    }

    /// <summary>The ammunition of a wreck goes up: a jet of fire that stands as high as a house, and what flies out of it.</summary>
    public void CookOff(Vector3 place, float size)
    {
        Glares(Glare.Ball, place + Vector3.Up * 2, 3.6f * size, Warm * 1.4f, life: 0.10f);
        Lights(place, 15 * size, 0.6f, new Color(1.0f, 0.42f, 0.10f) * 0.8f);
        Blow(place + Vector3.Up * 1.5f, 6.2f * size, 2.4f, 0.8f, 0, Vector3.Up * 5);
        Blow(place + Vector3.Up * 4.5f * size, 5.0f * size, 2.1f, 0.8f, 0.07f, Vector3.Up * 13);
        Blow(place + Vector3.Up * 7.5f * size, 3.6f * size, 1.8f, 0.7f, 0.15f, Vector3.Up * 17);
        Sparks(place + Vector3.Up * 2, 20, 20 * size, Ember);
        Comets(place + Vector3.Up * 2, 6, 18 * Mathf.Sqrt(size), 1.1f * size);
    }

    /// <summary>What fire, lightning, a laser or cold leave on a hull for a moment. Call it every frame.</summary>
    /// <param name="what">1 flames, 2 arcs, 3 heat, 4 cold.</param>
    public void Lingers(int what, Vector3 on, float wide, float delta)
    {
        float luck = _random.NextSingle();
        switch (what)
        {
            case 1 when luck < delta * 7: Flame(on + Vector3.Down * 0.4f, Any(1.1f, 1.9f) * wide, Any(0.6f, 1.1f)); break;
            case 2 when luck < delta * 14: Add(Kind.Bolt, on, Around(1).Normalized() * Any(1.2f, 2.6f) * wide, 0.38f * wide, 0, 0.10f, new Color(0.45f, 0.65f, 1.6f)); break;
            case 3 when luck < delta * 9:
                Add(Kind.Spark, on, Around(1.5f) + Vector3.Up * Any(1.5f, 4), 0.07f, 0, Any(0.4f, 0.8f), Ember);
                Add(Kind.Light, on, Vector3.Zero, 0.9f * wide, 0, 0.7f, new Color(1.5f, 0.42f, 0.06f));
                break;
            case 4 when luck < delta * 6: Add(Kind.Smoke, on, Vector3.Down * 0.5f, 0.7f * wide, 0.9f * wide, Any(0.8f, 1.4f), new Color(0.80f, 0.92f, 1f, 0.42f), fly: 0.1f); break;
        }
    }
}
