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
}
