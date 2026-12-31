using Godot;

namespace TidebreakWars.Game;

// What a bridge or a wall throws up where it breaks: docs/hits-buildings.md.
public partial class Effects
{
    /// <summary>Stone breaks and falls: one wide veil of dust that sinks with it, not a row of balls, and blocks that fall out of it.</summary>
    /// <param name="size">1 for a piece of 4 m.</param>
    public void Crumbles(Vector3 place, float size)
    {
        for (int n = 0, all = Some(6); n < all; n++) Add(Kind.Smoke, place + Around(2.6f * size) with { Y = Any(-1.5f, 0.3f) }, Around(1.6f * size) + Vector3.Down * Any(1.5f, 4), Any(1.7f, 2.5f) * size, 1.5f * size, Any(1.6f, 2.8f), new Color(0.44f, 0.40f, 0.34f, 0.34f), Any(0, 0.35f), brake: 0.9f);
        for (int n = 0, all = Some(5); n < all; n++) Add(Kind.Chip, place + Around(1.5f * size), Around(3) + Vector3.Up * Any(1, 5), Any(0.2f, 0.45f) * size, 0, 2.2f, Plaster * Any(0.45f, 0.9f), 0, Bottom(place) - 1, 0.1f, more: 1.4f);
        Sparks(place, 4, 9, Ember * 0.7f);
    }
}
