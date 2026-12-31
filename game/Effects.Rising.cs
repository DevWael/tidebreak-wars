using Godot;

namespace TidebreakWars.Game;

// What new buildings throw up while they are put together: Battle.Rising.cs.
public partial class Effects
{
    /// <summary>A heavy plate is slammed on: a short flash, sparks to all sides, and a breath of dust.</summary>
    public void Slam(Vector3 place, float size, Color colour)
    {
        Add(Kind.Light, place, Vector3.Zero, 1.5f * size, 0, 0.12f, colour);
        for (int n = 0; n < 6; n++) Add(Kind.Spark, place + Around(0.7f * size), Around(5) + Vector3.Up * Any(0.5f, 4), 0.10f, 0, Any(0.25f, 0.6f), Warm);
        if (_random.NextSingle() < 0.5f) Add(Kind.Smoke, place, Around(1) + Vector3.Down * 0.4f, 0.6f * size, 1.4f, Any(0.6f, 1.1f), Dust with { A = 0.30f });
    }

    /// <summary>Dust that creeps away over the ground from the foot of something that grows.</summary>
    public void Billows(Vector3 place, Vector3 way) => Add(Kind.Smoke, place, way * Any(1.6f, 3.6f) + Vector3.Up * Any(0.2f, 0.9f), Any(0.8f, 1.4f), 1.9f, Any(1.0f, 1.9f), Dust with { A = 0.46f });
}
