using Godot;

namespace TidebreakWars.Game;

public partial class Effects
{
    /// <summary>Drops that the bow of a fast ship throws to one side.</summary>
    public void BowSpray(Vector3 stem, Vector3 ahead, Vector3 side, float size)
    {
        // Several small ones: a single large one is a round blot, and a speckled ball when it comes apart.
        for (int n = 0; n < 3; n++)
            Add(Kind.Spray, stem + (side * Any(0.3f, 0.9f) - ahead * Any(0, 1.6f)) * size, (side * Any(2.0f, 4.6f) + ahead * Any(-0.5f, 2.2f) + Vector3.Up * Any(1.2f, 3.4f)) * size, Any(0.14f, 0.32f) * size, Any(0.35f, 0.65f) * size, Any(0.3f, 0.65f), Foam with { A = 0.7f });
    }
}
