using Godot;

namespace TidebreakWars.Game;

// What a giant does to air, water and ground: steam, dust, its beam, its slag, and its fall.
public partial class Effects
{
    private static readonly Color Billow = new(0.72f, 0.74f, 0.76f, 0.42f), Slag = new(1.9f, 0.62f, 0.10f), Lamp = new(0.75f, 1.15f, 1.7f);

    /// <summary>Steam that is blown out. Call it every frame.</summary>
    /// <param name="much">Clouds in a second.</param>
    public void Vent(Vector3 place, Vector3 way, float size, float much, float delta)
    {
        for (float rate = delta * much; rate > 0; rate--)
        {
            if (rate < 1 && _random.NextSingle() > rate) return;
            Add(Kind.Smoke, place + Around(size * 0.4f), way * Any(0.7f, 1.3f) + Around(size * 0.5f), Any(0.7f, 1.2f) * size, 1.5f * size, Any(1.6f, 3), Billow);
        }
    }

    /// <summary>The black smoke of a furnace, with sparks. Call it every frame.</summary>
    public void Stack(Vector3 place, float size, float delta)
    {
        if (_random.NextSingle() < delta * 7) Add(Kind.Smoke, place, Vector3.Up * Any(4, 7), Any(1.1f, 1.6f) * size, 1.9f * size, Any(3, 5), Soot with { A = 0.55f });
        if (_random.NextSingle() < delta * 4) Add(Kind.Spark, place + Around(0.8f), Vector3.Up * Any(8, 14) + Around(3), 0.13f, 0, Any(0.7f, 1.4f), Ember);
    }

    /// <summary>Water that runs down from it. Call it every frame.</summary>
    public void Drip(Vector3 place, float reach, float delta)
    {
        for (int n = 0; n < 6; n++) if (_random.NextSingle() < delta * 26) Add(Kind.Spark, place + new Vector3(Any(-reach, reach), Any(-3, 3), Any(-reach, reach)), Vector3.Down * Any(6, 12), Any(0.10f, 0.2f), 0, Any(0.8f, 1.2f), new Color(0.55f, 0.68f, 0.74f));
    }

    /// <summary>A foot comes down on land.</summary>
    public void Tread(Vector3 place, float size)
    {
        for (int n = 0; n < 20; n++)
        {
            float angle = n * Mathf.Tau / 20 + Any(-0.15f, 0.15f);
            var way = new Vector3(Mathf.Cos(angle), 0.10f, Mathf.Sin(angle));
            Add(Kind.Smoke, place + way * 3 * size + Vector3.Up * 0.6f, way * Any(9, 15) * size, 1.2f * size, 2.5f * size, Any(0.9f, 1.6f), Dust);
        }
        for (int n = 0; n < 8; n++) Add(Kind.Smoke, place + Around(2.5f * size) + Vector3.Up, Vector3.Up * Any(3, 8) + Around(3), Any(0.9f, 1.5f) * size, 1.8f, Any(0.9f, 1.6f), Dust with { A = 0.7f });
        for (int n = 0; n < 7; n++) Add(Kind.Spark, place + Vector3.Up, new Vector3(Any(-9, 9), Any(8, 15), Any(-9, 9)), 0.16f, 0, Any(0.6f, 1.1f), new Color(0.16f, 0.12f, 0.08f));
    }

    /// <summary>A foot comes down in the sea: a crown of water, and a ring of waves.</summary>
    public void Wade(Vector3 place, float size)
    {
        Splash(place, 2.4f * size);
        for (int n = 0; n < 26; n++)
        {
            float angle = n * Mathf.Tau / 26 + Any(-0.1f, 0.1f);
            var way = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Add(Kind.Spray, place + way * 3.2f * size, way * Any(7, 10) * size + Vector3.Up * Any(6, 9) * size, Any(0.8f, 1.3f) * size, 0.9f * size, Any(0.8f, 1.2f), Foam);
            Add(Kind.Smoke, place + way * 4 * size + Vector3.Up * 0.3f, way * Any(11, 13) * size, 0.7f * size, 1.4f * size, Any(1.3f, 1.8f), Foam with { A = 0.5f });
        }
    }

    /// <summary>The ray of the lantern: as thick as a man, and it burns through all that stands on its line.</summary>
    public void LanternRay(Vector3 from, Vector3 to, Color colour)
    {
        const float life = 0.55f;
        Vector3 way = to - from;
        Add(Kind.Tracer, from, way, 1.5f, -1, life, colour * 0.45f);
        Add(Kind.Tracer, from, way, 0.75f, -1, life * 0.9f, colour * 1.3f);
        Add(Kind.Tracer, from, way, 0.30f, -1, life * 0.8f, new Color(2.2f, 2.3f, 2.5f));
        Add(Kind.Light, from, Vector3.Zero, 13, 0, 0.45f, colour);
        Add(Kind.Light, to, Vector3.Zero, 15, 0, 0.5f, colour);
        for (int n = 0; n < 12; n++)
        {
            float part = 0.35f + 0.65f * n / 12;
            if (from.Lerp(to, part) is var at && at.Y - to.Y > 9) continue;
            Add(Kind.Smoke, at, Vector3.Up * Any(2, 6), 1, 2.2f, Any(1, 2), Billow, n * 0.02f);
        }
        Sparks(to + Vector3.Up, 26, 20, new Color(1.6f, 1.5f, 1.1f));
        for (int n = 0; n < 5; n++) Add(Kind.Fire, to + Around(2) + Vector3.Up, Vector3.Up * Any(3, 7) + Around(3), Any(1, 2), 1.8f, Any(0.4f, 0.8f), Colors.White);
    }

    /// <summary>The ladle throws its slag: a sheet of glowing drops.</summary>
    public void Pour(Vector3 from, Vector3 to)
    {
        Vector3 way = (to - from) with { Y = 0 };
        float far = way.Length();
        way = way.Normalized() * far * 0.8f + Vector3.Up * (10 + far * 0.12f);
        Add(Kind.Light, from, Vector3.Zero, 12, 0, 0.5f, Slag * 0.7f);
        for (int n = 0; n < 34; n++) Add(Kind.Spark, from + Around(1.5f), way * Any(0.35f, 0.75f) + Around(5), Any(0.18f, 0.42f), 0, Any(0.7f, 1.3f), Slag, Any(0, 0.12f));
        for (int n = 0; n < 6; n++) Add(Kind.Fire, from + Around(1.5f), way * 0.3f + Around(3), Any(1.2f, 2), 1.6f, Any(0.35f, 0.7f), Colors.White);
    }

    /// <summary>A drop of slag, or a rock out of the chimneys, on its way. Call it every frame.</summary>
    public void Glowing(Vector3 place, float size, float delta)
    {
        Add(Kind.Light, place, Vector3.Zero, 3.4f * size, 0, 0.09f, Slag * 0.7f);
        for (float rate = delta * 70; rate > 0; rate--)
        {
            if (rate < 1 && _random.NextSingle() > rate) return;
            Add(Kind.Fire, place + Around(0.6f * size), Around(1), Any(0.8f, 1.4f) * size, 0.4f, Any(0.3f, 0.55f), Colors.White);
            Add(Kind.Smoke, place + Around(0.6f), Around(1), 0.8f * size, 1.5f, Any(0.9f, 1.6f), Soot with { A = 0.5f });
        }
    }

    /// <summary>The hammer strikes the ground.</summary>
    public void Pound(Vector3 place)
    {
        Tread(place, 1.35f);
        Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 11, 0, 0.25f, Warm);
        Sparks(place + Vector3.Up * 2, 30, 22, Ember);
        for (int n = 0; n < 10; n++) Add(Kind.Smoke, place + Vector3.Up * 3, new Vector3(Mathf.Sin(n * 0.63f), 0.3f, Mathf.Cos(n * 0.63f)) * Any(9, 14), 1.3f, 2.6f, Any(0.8f, 1.5f), Billow);
    }

    /// <summary>The chimneys throw up what the furnace has. Rocks follow: see Glowing.</summary>
    public void Erupt(Vector3 place)
    {
        Add(Kind.Light, place, Vector3.Zero, 24, 0, 1.2f, Slag);
        for (int n = 0; n < 40; n++) Add(Kind.Fire, place + Around(2.5f), Vector3.Up * Any(16, 42) + Around(8), Any(1.8f, 3.4f), 2.8f, Any(0.6f, 1.4f), Colors.White, Any(0, 1.1f));
        for (int n = 0; n < 34; n++) Add(Kind.Smoke, place + Around(3) + Vector3.Up * 5, Vector3.Up * Any(12, 34) + Around(7), Any(2.2f, 3.6f), 3.6f, Any(3, 5.5f), Soot, Any(0.1f, 1.6f));
        for (int n = 0; n < 50; n++) Add(Kind.Spark, place + Around(2), Vector3.Up * Any(22, 46) + Around(16), Any(0.2f, 0.4f), 0, Any(1.2f, 2.4f), Slag, Any(0, 1));
    }

    /// <summary>The great light goes up: a wave of light over land and sea.</summary>
    public void GreatLight(Vector3 lamp, Vector3 ground, float reach)
    {
        Add(Kind.Light, lamp, Vector3.Zero, 60, 0, 0.9f, Lamp * 1.4f);
        Add(Kind.Light, lamp, Vector3.Zero, 26, 0, 1.6f, new Color(2.2f, 2.3f, 2.5f));
        for (int n = 0; n < 72; n++)
        {
            float angle = n * Mathf.Tau / 72;
            var way = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            Add(Kind.Light, ground + Vector3.Up * 2, way * reach * 1.75f, 4, 3, 1.3f, Lamp * 0.8f);
        }
    }

    /// <summary>It hits the ground, all along where it lies.</summary>
    public void Crash(Vector3 from, Vector3 way, float length, Func<Vector3, (Vector3 Place, bool Wet)> on)
    {
        Vector3 side = Vector3.Up.Cross(way);
        for (float far = 0; far <= length; far += 7)
        {
            (Vector3 place, bool wet) = on(from + way * far);
            float size = 1.5f + 0.5f * far / length;
            if (wet) { Burst(place, side, way, size); continue; }
            Explode(place + Vector3.Up * 2, size);
            for (int n = 0; n < 7; n++)
                foreach (int to in (ReadOnlySpan<int>)[-1, 1])
                    Add(Kind.Smoke, place + side * to * 6 + Vector3.Up * 0.8f, side * to * Any(17, 32) + Vector3.Up * Any(0.5f, 4) + way * Any(-6, 6), Any(2.2f, 3.4f), 3.4f, Any(2, 3.6f), Dust with { A = 0.75f });
        }
    }

    /// <summary>The sea where a giant falls into it. No two places throw the water equally high, or from near it would look like a wall.</summary>
    private void Burst(Vector3 place, Vector3 side, Vector3 way, float size)
    {
        float high = Any(0.45f, 1.15f);
        // Jets, that get thinner towards their top.
        for (int jet = 0; jet < 3; jet++)
        {
            Vector3 foot = place + side * Any(-7, 7) + way * Any(-3, 3), lean = side * Any(-5, 5) + way * Any(-3, 3);
            float strong = high * Any(0.7f, 1.1f);
            for (int n = 0; n < 5; n++) Add(Kind.Spray, foot, (Vector3.Up * (20 + 17 * n) + lean * (0.4f + 0.3f * n)) * strong, (3.4f - 0.5f * n) * size, (3.2f - 0.3f * n) * size, Any(1.5f, 2.5f), Foam with { A = 0.8f });
        }
        // Water that is pushed to both sides, low and wide.
        for (int n = 0; n < 8; n++)
        {
            int to = n % 2 * 2 - 1;
            Add(Kind.Spray, place + side * to * 6 + Vector3.Up * 0.8f, side * to * Any(14, 30) + Vector3.Up * Any(5, 13) + way * Any(-6, 6), Any(1.4f, 2.6f), 3.2f, Any(1.1f, 1.9f), Foam);
        }
        // Single drops fly out further than all of it.
        for (int n = 0; n < 22; n++) Add(Kind.Spray, place + side * Any(-5, 5) + way * Any(-4, 4), side * Any(-22, 22) + way * Any(-8, 8) + Vector3.Up * Any(30, 85) * high, Any(0.18f, 0.5f), 0.15f, Any(1.8f, 3.2f), Foam);
        // And mist that hangs there for a while and thins out.
        for (int n = 0; n < 4; n++) Add(Kind.Smoke, place + side * Any(-9, 9) + Vector3.Up * Any(3, 20) * high, side * Any(-4, 4) + Vector3.Up * Any(0.5f, 3), Any(3.5f, 5.5f), 3, Any(3.5f, 6), Foam with { A = 0.26f }, Any(0.3f, 1.1f));
    }
}
