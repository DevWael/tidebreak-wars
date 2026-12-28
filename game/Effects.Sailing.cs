using Godot;

namespace TidebreakWars.Game;

public partial class Effects
{
    /// <summary>Drops that the bow of a fast ship throws to one side.</summary>
    public void BowSpray(Vector3 stem, Vector3 ahead, Vector3 side, float size) =>
        Add(Kind.Spray, stem + side * 0.5f * size, (side * Any(2.2f, 4.2f) + ahead * Any(0.5f, 2.5f) + Vector3.Up * Any(1.8f, 3.6f)) * size, Any(0.5f, 0.9f) * size, 1.1f * size, Any(0.45f, 0.8f), Foam with { A = 0.8f });
}
