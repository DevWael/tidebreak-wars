using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The guns of ships against what stands ashore: docs/sea-power.md. Whoever is shelled from the sea has to see at once what does it.
public partial class Effects
{
    private static readonly Color Brick = new(0.40f, 0.21f, 0.14f);

    /// <summary>Whether the next shot leaves a ship: its shells are thicker, and draw a line of hot air behind them.</summary>
    public bool Naval { get; set; }

    /// <summary>A shell of a ship breaks into a building: fire comes back out of the hole, pieces of the wall fly, and the place burns on for a moment. On top of what every hit of that gun shows.</summary>
    /// <param name="way">The way the shell flew.</param>
    public void Broadside(Weapon gun, Vector3 place, Vector3 way)
    {
        if (!InView(place) || gun.Flight is Flight.Beam or Flight.Lightning or Flight.Flame or Flight.Instant || IsFlak(gun)) return;
        bool small = Rattles(gun);
        float might = small ? 0.55f : Math.Clamp(Might(gun), 1.15f, 1.7f), low = Bottom(place);
        Vector3 back = (-way with { Y = 0 }).Normalized();
        Vector3 hole = place + back * 1.2f + Vector3.Up * 1.4f * might;
        Glares(Glare.Ball, hole, 4.6f * might, WhiteHot, life: 0.09f);
        Add(Kind.Light, hole, Vector3.Zero, 11 * might, 0, 0.3f, Warm * 0.55f);
        // Fire out of the hole, back to where the shell came from.
        for (int n = 0, all = small ? 2 : 5; n < all; n++) Add(Kind.Fire, hole + Around(0.6f), back * Any(4, 11) * might + Vector3.Up * Any(2, 6) + Around(2), Any(0.8f, 1.3f) * might, 2.8f * might, Any(0.35f, 0.7f), Colors.White, Any(0, 0.05f), low, 3);
        // Dust of stone, and pieces of the wall that fall and stay on the ground for a while.
        for (int n = 0, all = Some(small ? 2 : 7); n < all; n++) Add(Kind.Smoke, hole + Around(0.8f), back * Any(4, 12) * might + Around(4) + Vector3.Up * Any(0, 5), 0.9f * might, 3.0f * might, Any(1.0f, 1.9f), Plaster with { A = 0.72f }, 0.02f, low, 2.8f);
        for (int n = 0, all = Some(small ? 3 : (int)(10 * might)); n < all; n++) Add(Kind.Chip, hole, back * Any(3, 11) + Around(6) + Vector3.Up * Any(5, 12) * Mathf.Sqrt(might), Any(0.22f, 0.55f) * might, 0, Any(1.8f, 2.6f), (n % 2 == 0 ? Brick : Plaster * 0.55f) * Any(0.45f, 1), 0, low + 0.12f, 0.2f, more: 1.5f);
        if (small) return;
        for (int n = 0, all = Some(6); n < all; n++) Add(Kind.Spark, hole, back * Any(5, 14) + Around(7) + Vector3.Up * Any(4, 10), 0.11f, 0, Any(0.4f, 0.9f), n % 3 == 0 ? WhiteHot : Ember);
        // The place burns on, and black smoke stands over it.
        for (int n = 0, all = Some(5); n < all; n++) Add(Kind.Fire, hole + Around(0.9f), Vector3.Up * Any(2, 4), Any(0.8f, 1.2f) * might, 0.5f, Any(0.5f, 0.9f), Colors.White, 0.25f + n * 0.35f, low);
        for (int n = 0, all = Some(7); n < all; n++) Add(Kind.Smoke, hole + Around(0.7f) + Vector3.Up, Vector3.Up * Any(5, 9) + Around(1.2f), 1.1f * might, 2.6f * might, Any(1.8f, 3.0f), Soot with { A = 0.82f }, 0.12f + n * 0.28f, low, 1.2f);
    }
}
