using Godot;

namespace TidebreakWars.Game;

// What walls throw up: dust when they come out of the ground, chips when they are hit, and a cloud when a piece falls.
public partial class Effects
{
    private static readonly Color Mortar = new(0.36f, 0.33f, 0.29f, 0.75f); // the dust of concrete is paler than sand

    /// <summary>Earth and dust at the foot of a piece that comes up. Call it for every picture.</summary>
    public void WallRises(Vector3 place, float delta)
    {
        if (_random.NextSingle() > delta * 16) return;
        Vector3 side = new(Any(-1.9f, 1.9f), 0.3f, Any(-1.9f, 1.9f));
        Add(Kind.Smoke, place + side, side * 0.9f + Vector3.Up * Any(0.5f, 2), Any(0.6f, 1), 1.5f, Any(0.7f, 1.3f), Dust with { A = 0.55f });
    }

    /// <summary>A piece that is sold goes back into the ground.</summary>
    public void WallSinks(Vector3 place)
    {
        for (int n = 0; n < 4; n++) Add(Kind.Smoke, place + Around(1.5f) + Vector3.Up * 0.5f, Around(1.4f) + Vector3.Up, 0.9f, 1.5f, Any(0.8f, 1.4f), Dust with { A = 0.5f });
    }

    /// <summary>A shot hits it: bits of concrete fly and pale dust stays for a moment.</summary>
    public void Chip(Vector3 place)
    {
        Sparks(place, 3, 12, Ember);
        for (int n = 0; n < 4; n++) Add(Kind.Smoke, place + Around(0.7f), new Vector3(Any(-5, 5), Any(1, 5), Any(-5, 5)), Any(0.5f, 0.9f), 1.8f, Any(0.7f, 1.3f), Mortar);
    }

    /// <summary>A piece falls: a flash behind it, and a heavy cloud that rolls out to all sides and hides the hole for a moment.</summary>
    public void WallFalls(Vector3 place)
    {
        Add(Kind.Light, place + Vector3.Up, Vector3.Zero, 9, 0, 0.28f, Warm);
        for (int n = 0; n < 5; n++) Add(Kind.Fire, place + Around(1) + Vector3.Up, Around(4) + Vector3.Up * 3, Any(0.8f, 1.4f), 1.8f, Any(0.25f, 0.5f), Colors.White);
        Sparks(place + Vector3.Up, 10, 14, Ember);
        for (int n = 0; n < 8; n++) Add(Kind.Smoke, place + Around(1.5f) + Vector3.Up, new Vector3(Any(-3, 3), Any(3, 8), Any(-3, 3)), Any(1.2f, 1.9f), 2, Any(1.4f, 2.6f), Mortar, Any(0, 0.15f));
        for (int n = 0; n < 9; n++)
        {
            float angle = n * Mathf.Tau / 9 + Any(-0.3f, 0.3f);
            Add(Kind.Smoke, place + Vector3.Down * 0.4f, new Vector3(Mathf.Cos(angle), 0.12f, Mathf.Sin(angle)) * Any(8, 12), 1.1f, 2.3f, Any(0.9f, 1.6f), Mortar with { A = 0.6f });
        }
    }
}
