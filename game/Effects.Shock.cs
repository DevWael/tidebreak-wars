using Godot;

namespace TidebreakWars.Game;

// Fire, dust and spray of what falls down after a blast: trees, bridges, and the marks of the great weapons.
public partial class Effects
{
    /// <summary>A tree that burns from its root to its top. Few puffs, because many burn at once. Call it every frame.</summary>
    /// <param name="up">From the root to the top.</param>
    public void Torch(Vector3 root, Vector3 up, float amount, float delta)
    {
        if (_random.NextSingle() < delta * 13 * amount) Add(Kind.Fire, root + up * Any(0.25f, 0.95f) + Around(0.4f), Vector3.Up * Any(1.5f, 3.5f) + Wind * 0.4f, Any(0.7f, 1.3f) * (0.5f + 0.5f * amount), 0.5f, Any(0.4f, 0.75f), Colors.White);
        if (_random.NextSingle() < delta * 2.2f * amount) Add(Kind.Smoke, root + up * 0.95f, Vector3.Up * Any(2, 4), Any(0.8f, 1.2f), 1.7f, Any(2, 3.6f), Soot with { A = 0.6f });
        if (_random.NextSingle() < delta * 2 * amount) Add(Kind.Spark, root + up * 0.8f, Around(1.5f) + Vector3.Up * 6, 0.06f, 0, Any(0.5f, 1), Ember);
    }

    /// <summary>A blast tears leaves out of a crown.</summary>
    public void Leaves(Vector3 place, float size, Vector3 way)
    {
        for (int n = 0; n < 7; n++) Add(Kind.Smoke, place + Around(size), way * Any(3, 9) + new Vector3(Any(-1, 1), Any(-1.5f, 2), Any(-1, 1)), Any(0.16f, 0.34f), 0.1f, Any(0.9f, 1.9f), new Color(0.20f, 0.27f, 0.09f, 0.95f));
    }

    /// <summary>Something long falls on the ground.</summary>
    public void Thud(Vector3 place) { for (int n = 0; n < 2; n++) Add(Kind.Smoke, place + Around(1.2f), Around(2), Any(0.7f, 1.1f), 1.6f, Any(0.7f, 1.3f), Dust with { A = 0.4f }); }

    /// <summary>A heavy piece falls into the sea: a tall column, and drops that fall back in a ring.</summary>
    public void Plunge(Vector3 place, float size)
    {
        for (int n = 0; n < 7; n++) Add(Kind.Spray, place + Around(size * 0.5f) + Vector3.Up * n * 0.3f * size, Vector3.Up * Any(3, 5.2f + 1.5f * n) * size + Around(0.7f), Any(0.7f, 1.1f) * size, 0.8f * size, Any(0.9f, 1.5f), Foam);
        for (int n = 0; n < 10; n++)
        {
            float angle = n * Mathf.Tau / 10 + Any(-0.25f, 0.25f);
            Add(Kind.Spray, place + Vector3.Up * 0.3f, new Vector3(Mathf.Cos(angle) * 1.0f, Any(0.5f, 1.1f), Mathf.Sin(angle)) * Any(5, 7.5f) * size, 0.55f * size, 0.9f * size, Any(0.7f, 1.2f), Foam);
        }
    }

    /// <summary>Dust and chips where stone breaks.</summary>
    public void Snap(Vector3 place, float size)
    {
        for (int n = 0; n < 5; n++) Add(Kind.Smoke, place + Around(1.4f * size), Around(2.4f * size), Any(0.9f, 1.6f) * size, 2.1f * size, Any(1.1f, 2.2f), new Color(0.46f, 0.43f, 0.38f, 0.62f));
        Sparks(place, 4, 9, Ember * 0.7f);
    }

    /// <summary>A crown of earth: walls of soil that rise in a ring, lean outwards and fall back.</summary>
    /// <param name="size">1 for a hit that reaches 16 m.</param>
    public void Crown(Vector3 place, float size, bool wet)
    {
        const int points = 15;
        float first = Any(0, 1);
        for (int n = 0; n < points; n++)
        {
            float angle = (n + first) * Mathf.Tau / points, tall = n % 2 == 0 ? 1 : 0.68f;
            Vector3 out_ = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            for (int k = 0; k < 4; k++)
                Add(Kind.Spray, place + out_ * 2.6f * size, (out_ * (7.5f + 3.6f * k) + Vector3.Up * (9 + 6.2f * k) * tall) * size, (1.5f - 0.24f * k) * size, 1.1f * size, 1.25f + 0.16f * k, wet ? Foam : new Color(0.105f, 0.074f, 0.046f, 1.0f).Lerp(new Color(0.25f, 0.19f, 0.12f), 0.5f * _random.NextSingle()));
        }
    }

    /// <summary>An ember that flies.</summary>
    public void Cinder(Vector3 place, Vector3 way, float size, float life) => Add(Kind.Spark, place, way, size, 0, life, Ember);
}
