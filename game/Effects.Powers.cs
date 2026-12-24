using Godot;

namespace TidebreakWars.Game;

// Fire and smoke for weapons of mass destruction.
public partial class Effects
{
    /// <summary>The engine of a rocket: a long flame and a trail that stays in the air. Call it every frame.</summary>
    /// <param name="way">Where it flies, 1 long.</param>
    public void Exhaust(Vector3 tail, Vector3 way, float speed, float size, float delta)
    {
        Add(Kind.Flash, tail, -way * 7 * size, 1.5f * size, 0, 0.07f, new Color(1f, 0.72f, 0.36f));
        Add(Kind.Light, tail - way * 2 * size, Vector3.Zero, 8 * size, 0, 0.08f, new Color(1f, 0.60f, 0.25f) * 0.6f);
        // As many puffs as the trail needs to have no gaps.
        int count = Math.Min(14, 1 + (int)(speed * delta / (1.5f * size)));
        for (int n = 0; n < count; n++)
        {
            Vector3 at = tail - way * (speed * delta * n / count);
            Add(Kind.Fire, at, -way * 7 + Around(0.7f), Any(0.8f, 1.2f) * size, 0.6f, Any(0.2f, 0.4f), Colors.White);
            Add(Kind.Smoke, at, -way * Any(1, 5) + Around(1), Any(1.0f, 1.5f) * size, 1.5f * size, Any(3.5f, 6.5f), new Color(0.62f, 0.60f, 0.57f, 0.8f));
        }
    }

    /// <summary>Smoke that a rocket presses out of its silo along the ground. Call it every frame.</summary>
    public void Gush(Vector3 place, float reach, float delta)
    {
        for (int n = 0; n < 3; n++)
        {
            if (_random.NextSingle() > delta * 24) continue;
            float angle = Any(0, Mathf.Tau);
            Vector3 way = new(Mathf.Cos(angle), 0.12f, Mathf.Sin(angle));
            Add(Kind.Smoke, place + way * reach, way * Any(9, 17), Any(1.8f, 2.8f), 2.4f, Any(2.2f, 4), new Color(0.58f, 0.56f, 0.53f, 0.85f));
        }
    }

    /// <summary>Sand, or spray over water, that the shock tears off the ground.</summary>
    public void Tear(Vector3 place, Vector3 way, bool wet) =>
        Add(wet ? Kind.Spray : Kind.Smoke, place + Around(1), way * Any(8, 16) + Vector3.Up * Any(1, wet ? 9 : 4), Any(1.4f, 2.4f), 2.2f, Any(0.8f, 1.7f), wet ? Foam : Dust);

    /// <summary>White water that is thrown through the air.</summary>
    public void Foaming(Vector3 place, Vector3 way, float size) =>
        Add(Kind.Spray, place + Around(1.2f), way * Any(0.6f, 1.2f) + Around(2.5f), size * Any(0.7f, 1.4f), 2.6f, Any(0.6f, 1.3f), Foam);

    /// <summary>A burning piece that is thrown far.</summary>
    public void Fling(Vector3 place, float speed)
    {
        Vector3 way = new Vector3(Any(-1, 1), Any(0.7f, 1.7f), Any(-1, 1)).Normalized() * speed * Any(0.5f, 1);
        Add(Kind.Spark, place, way, 0.35f, 0, Any(1.2f, 2.6f), Ember * 1.6f);
    }

    /// <summary>Something that falls out of the sky, faster than its sound.</summary>
    public void Streak(Vector3 place, Vector3 way, float delta)
    {
        for (int n = 0; n < 5; n++)
        {
            Vector3 at = place - way * 260 * delta * n / 5;
            Add(Kind.Smoke, at + Around(0.4f), Vector3.Zero, 1.1f, 0.9f, Any(1.2f, 2.2f), new Color(0.85f, 0.84f, 0.82f, 0.75f));
        }
        Add(Kind.Light, place + way * 14, Vector3.Zero, 7, 0, 0.09f, new Color(1f, 0.75f, 0.45f));
    }

    /// <summary>A soft light for a moment. Call it every frame to keep it.</summary>
    public void Glow(Vector3 place, float size, Color colour, float life) => Add(Kind.Light, place, Vector3.Zero, size, 0, life, colour);

    /// <summary>Something very heavy and very fast drives into the ground: a tall jet of earth or water, not a ball of fire.</summary>
    /// <param name="size">1 for a hit that reaches 16 m.</param>
    public void Hammer(Vector3 place, float size, bool wet)
    {
        Add(Kind.Light, place + Vector3.Up * 3, Vector3.Zero, 26 * size, 0, 0.35f, new Color(1.5f, 1.05f, 0.7f));
        for (int n = 0; n < 16; n++)
        {
            float part = n / 16f;
            Vector3 way = new Vector3(Any(-3, 3), Any(16, 46) * (0.4f + part), Any(-3, 3)) * size;
            if (wet) Add(Kind.Spray, place + Around(1.5f), way * 0.7f, Any(1.6f, 3) * size, 2.4f * size, Any(1.1f, 2), Foam);
            else Add(Kind.Smoke, place + Around(1), way, Any(1.1f, 2) * size, 2.4f * size, Any(1.8f, 3.6f), Dust.Lerp(Soot, 0.5f * part) with { A = 0.9f }, Any(0, 0.05f));
        }
        for (int n = 0; n < 14; n++)
        {
            float angle = n * Mathf.Tau / 14 + Any(-0.2f, 0.2f);
            Vector3 out_ = new(Mathf.Cos(angle), 0.10f, Mathf.Sin(angle));
            Add(wet ? Kind.Spray : Kind.Smoke, place + out_ * 2 + Vector3.Up * 0.8f, out_ * Any(20, 30) * size, 1.6f * size, 3.2f * size, Any(0.8f, 1.6f), wet ? Foam : Dust with { A = 0.8f });
        }
        for (int n = 0; n < 7; n++) Add(Kind.Fire, place + Around(1.5f) + Vector3.Up, Around(6) + Vector3.Up * 9, Any(1.4f, 2.4f) * size, 2.4f * size, Any(0.25f, 0.5f), Colors.White);
        Sparks(place + Vector3.Up, 24, 34 * size, new Color(1.6f, 1.0f, 0.5f));
        for (int n = 0; n < 6; n++) Fling(place + Vector3.Up, 34 * size);
    }

    /// <summary>A thin white trail behind the engines of a high aircraft.</summary>
    public void Vapour(Vector3 place) => Add(Kind.Smoke, place, Vector3.Zero, 0.9f, 1.1f, Any(2.2f, 3.8f), new Color(0.86f, 0.88f, 0.90f, 0.32f));

    /// <summary>A railgun fires: blue light, sparks, and the air that it tears away.</summary>
    public void Discharge(Vector3 muzzle, Vector3 way)
    {
        var blue = new Color(0.45f, 0.8f, 1.6f);
        Add(Kind.Light, muzzle, Vector3.Zero, 22, 0, 0.3f, blue);
        Add(Kind.Flash, muzzle, way * 14, 3.2f, 0, 0.14f, blue);
        Sparks(muzzle, 26, 26, blue * 1.3f);
        for (int n = 0; n < 12; n++) Add(Kind.Smoke, muzzle + Around(1), way * Any(6, 26) + Around(5), Any(1.2f, 2.2f), 2.6f, Any(0.9f, 1.8f), new Color(0.72f, 0.76f, 0.80f, 0.6f));
    }

    /// <summary>Ground that a beam burns: glowing sand and smoke, or steam over water. Call it every frame.</summary>
    public void Scorch(Vector3 place, float reach, bool wet, float delta)
    {
        Add(Kind.Light, place + Vector3.Up * 1.5f, Vector3.Zero, reach * 2.6f, 0, 0.06f, new Color(1.5f, 0.95f, 0.45f));
        for (float often = delta * 60; often > 0 && _random.NextSingle() < often; often--)
        {
            float angle = Any(0, Mathf.Tau), far = reach * Mathf.Sqrt(_random.NextSingle());
            Vector3 at = place + new Vector3(Mathf.Cos(angle) * far, 0.6f, Mathf.Sin(angle) * far);
            if (wet) { Add(Kind.Smoke, at, Vector3.Up * Any(6, 14) + Around(3), Any(1.6f, 3), 3.4f, Any(1.6f, 3), new Color(0.82f, 0.85f, 0.87f, 0.75f)); continue; }
            Add(Kind.Fire, at, Vector3.Up * Any(3, 9), Any(0.9f, 1.8f), 1.2f, Any(0.35f, 0.7f), Colors.White);
            if (_random.NextSingle() < 0.45f) Add(Kind.Smoke, at, Vector3.Up * Any(5, 11) + Around(2), Any(1.4f, 2.4f), 3, Any(2.2f, 4.5f), Soot);
            if (_random.NextSingle() < 0.5f) Sparks(at, 1, 13, Ember * 1.5f);
        }
    }

    /// <summary>Lightning hits the ground or the sea.</summary>
    public void Strike(Vector3 place, bool wet)
    {
        var blue = new Color(0.75f, 0.9f, 1.5f);
        Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 20, 0, 0.3f, blue);
        Sparks(place + Vector3.Up, 22, 24, blue * 1.3f);
        if (wet) { Splash(place, 3.2f); return; }
        for (int n = 0; n < 5; n++) Add(Kind.Fire, place + Around(1.4f) + Vector3.Up, Around(4) + Vector3.Up * 5, Any(0.9f, 1.7f), 1.8f, Any(0.25f, 0.5f), Colors.White);
        for (int n = 0; n < 8; n++) Add(Kind.Smoke, place + Around(1.5f) + Vector3.Up, Around(6) + Vector3.Up * 7, Any(0.9f, 1.6f), 2, Any(1, 2.2f), Dust.Lerp(Soot, 0.5f));
    }

    /// <summary>The flame and the thin trail of a small rocket. Call it every frame.</summary>
    public void Trace(Vector3 place, Vector3 way, float speed, float size, float delta)
    {
        Add(Kind.Flash, place - way * 2, -way * 4 * size, 0.7f * size, 0, 0.06f, new Color(1.4f, 0.8f, 0.35f));
        Add(Kind.Light, place, Vector3.Zero, 2.6f * size, 0, 0.06f, Warm);
        // Many fly at the same time, so each leaves only a few puffs.
        for (int n = 0; n < 3; n++)
            if (_random.NextSingle() < delta * 22) Add(Kind.Smoke, place - way * (2 + speed * delta * _random.NextSingle()), Around(0.6f), 0.7f * size, 1.3f, Any(1.1f, 2.2f), Haze with { A = 0.5f });
    }

    /// <summary>Sand that a storm drives along.</summary>
    public void Blow(Vector3 place, Vector3 way) => Add(Kind.Smoke, place, way, Any(1.4f, 2.6f), 2, Any(0.7f, 1.4f), new Color(0.58f, 0.43f, 0.25f, 0.42f));

    /// <summary>A small thing is shot out of the air.</summary>
    public void Burst(Vector3 place)
    {
        Add(Kind.Light, place, Vector3.Zero, 4, 0, 0.15f, Warm);
        for (int n = 0; n < 3; n++) Add(Kind.Fire, place + Around(0.4f), Around(3), Any(0.6f, 1), 1.2f, Any(0.2f, 0.4f), Colors.White);
        for (int n = 0; n < 3; n++) Add(Kind.Smoke, place + Around(0.5f), Around(2), 0.7f, 1.2f, Any(0.8f, 1.5f), Soot with { A = 0.6f });
        Sparks(place, 6, 9, Ember);
    }

    /// <summary>A laser for the blink of an eye.</summary>
    public void Ray(Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        for (int n = 0; n < 3; n++) Add(Kind.Flash, from + way * n / 3, way / 3 * 1.25f, 0.16f, 0, 0.16f, new Color(0.55f, 1.1f, 1.8f));
        Add(Kind.Light, from, Vector3.Zero, 2.4f, 0, 0.16f, new Color(0.4f, 0.9f, 1.6f));
    }
}
