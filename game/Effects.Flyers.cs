using Godot;

namespace TidebreakWars.Game;

// What the aircraft of the big arsenal leave in the air and on the ground.
public partial class Effects
{
    private static readonly Color Sunny = new(1.5f, 1.05f, 0.42f);

    /// <summary>Rotors close over the ground: a ring of dust or spray that runs outwards.</summary>
    public void Downwash(Vector3 place, float size, bool onWater)
    {
        float round = Any(0, Mathf.Tau);
        for (int n = 0; n < 3; n++, round += Mathf.Tau / 3)
        {
            Vector3 way = new(Mathf.Sin(round), 0.06f, Mathf.Cos(round));
            Add(onWater ? Kind.Spray : Kind.Smoke, place + way * size * 0.5f + Vector3.Up * 0.3f, way * Any(5, 9), onWater ? 0.6f : 0.9f, 1.6f, Any(0.5f, 0.9f), onWater ? Foam with { A = 0.6f } : Dust with { A = 0.32f });
        }
    }

    /// <summary>A flash that shows a piece of ground for a moment.</summary>
    public void Photo(Vector3 place, float reach)
    {
        Add(Kind.Light, place, Vector3.Zero, reach * 0.55f, 0, 0.16f, new Color(0.30f, 0.38f, 0.48f));
        for (int n = 0; n < 4; n++)
        {
            float round = Mathf.Pi / 4 + n * Mathf.Pi / 2;
            Add(Kind.Light, place + new Vector3(Mathf.Sin(round), 0, Mathf.Cos(round)) * reach * 0.6f, Vector3.Zero, 2.2f, 0, 0.3f, new Color(0.8f, 1.1f, 1.4f));
        }
    }

    /// <summary>The line of hot air behind something that is much faster than all others. Call it every frame.</summary>
    public void FastTrail(Vector3 place, Vector3 way, float delta)
    {
        if (delta <= 0) return;
        Add(Kind.Flash, place, -way * 11, 0.75f, 0, delta * 1.4f, Colors.White, more: 3);
        if (_random.NextSingle() < delta * 60) Add(Kind.Smoke, place - way * Any(0, 3), Vector3.Zero, 0.55f, 0.5f, Any(1.6f, 2.4f), new Color(0.85f, 0.90f, 0.96f, 0.34f));
    }

    public void Sunbeam(Vector3 from, Vector3 to)
    {
        Add(Kind.Flash, from, to - from, 0.9f, 0, 0.35f, Sunny * 0.05f);
        Add(Kind.Light, to, Vector3.Zero, Any(3, 6), 0.5f, 0.9f, Sunny * 0.35f);
    }

    /// <summary>Who stands in that light glows at the edges. Call it every frame.</summary>
    public void Lit(Vector3 place, float size, float delta)
    {
        if (_random.NextSingle() < delta * 5) Add(Kind.Light, place + new Vector3(Any(-1, 1), Any(0, 0.6f), Any(-1, 1)) * size, Vector3.Up * 0.8f, 0.8f, 0, 0.6f, Sunny * 0.8f);
    }

    /// <summary>A small light goes from a crate to somebody who loads there. Call it every frame.</summary>
    public void Supplies(Vector3 place, float reach, float delta)
    {
        if (_random.NextSingle() < delta * 3) Add(Kind.Light, place + Vector3.Up * 1.2f, Vector3.Up * 2 + Around(1), 0.6f, 0, 0.7f, new Color(1.4f, 0.95f, 0.3f));
        if (_random.NextSingle() < delta * 0.8f) for (int n = 0; n < 18; n++) Add(Kind.Light, place + Vector3.Up * 0.6f, new Vector3(Mathf.Sin(n * Mathf.Tau / 18), 0, Mathf.Cos(n * Mathf.Tau / 18)) * reach, 0.5f, 0.4f, 0.9f, new Color(0.9f, 0.6f, 0.2f));
    }

    public void Supplied(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 3) Add(Kind.Spark, place + Around(1), Vector3.Up * 4, 0.10f, 0, 0.5f, new Color(1.6f, 1.1f, 0.35f));
    }

    /// <summary>Cold air over a field of ice. Call it every frame.</summary>
    public void ColdGround(Vector3 place, float reach, float delta)
    {
        if (_random.NextSingle() > delta * 9) return;
        float round = Any(0, Mathf.Tau), far = reach * Mathf.Sqrt(_random.NextSingle());
        Add(Kind.Smoke, place + new Vector3(Mathf.Sin(round) * far, 0.5f, Mathf.Cos(round) * far), Around(0.8f) + Vector3.Up * 0.5f, 1.2f, 1.3f, Any(1, 1.8f), Ice with { A = 0.32f });
    }

    /// <summary>Flares fall behind an aircraft, and the missile goes after them.</summary>
    public void Flares(Vector3 place, Vector3 way)
    {
        for (int n = 0; n < 10; n++)
        {
            Vector3 side = new(Any(-9, 9), Any(-3, 5), Any(-9, 9));
            Add(Kind.Light, place, side - way * 6, 2.2f, -0.6f, Any(0.8f, 1.3f), new Color(1.8f, 1.3f, 0.7f), n * 0.03f);
            Add(Kind.Smoke, place + side * 0.2f, side * 0.7f, 0.5f, 1, Any(1, 1.8f), Steam with { A = 0.4f }, n * 0.03f);
        }
    }
}
