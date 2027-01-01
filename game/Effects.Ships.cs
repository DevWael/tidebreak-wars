using Godot;

namespace TidebreakWars.Game;

// What comes out of ships: see ShipLife.cs.
public partial class Effects
{
    /// <summary>The smoke of a ship's fire: a thread at rest, a dark column when it pulls away. It gives way to what weapons need.</summary>
    /// <param name="pulls">How hard the engine works, 0 to 1.</param>
    /// <param name="dark">0 pale steam, 1 the smoke of coal.</param>
    /// <param name="moves">How the ship goes, in m for each second: the smoke stays behind.</param>
    public void Funnel(Vector3 place, float size, float dark, float pulls, Vector3 moves, float delta)
    {
        // Many small puffs and no large ones: from above a large one is a round blot.
        float near = _far < 150 ? 1 : 0.5f;
        if (_haze.Alive > MostHaze / 4 || !InView(place) || _random.NextSingle() > delta * (15 + 17 * pulls) * near * Calm) return;
        Color smoke = Haze.Lerp(Steam with { A = 0.5f }, 1 - dark).Lerp(Soot, dark * (0.45f + 0.5f * pulls)) with { A = (0.28f + 0.24f * pulls) * Any(0.5f, 1) };
        size *= 1 + 0.25f * (1 - near);
        // Half of it only lives in the mouth of the funnel, so that the plume begins there and not over it.
        bool mouth = _random.Next(2) == 0;
        Add(Kind.Smoke, place + Around(0.18f * size) + Vector3.Down * 0.4f, Vector3.Up * Any(0.5f, 1.1f) * (1 + 0.7f * pulls) + moves * 0.05f + Around(0.2f), Any(0.28f, 0.4f) * size, (mouth ? 0.5f : Any(0.5f, 0.95f)) * (1 + 0.3f * pulls) * size, mouth ? Any(0.4f, 0.8f) : Any(2.2f, 4.6f), smoke, brake: 0.8f, fly: 0.45f);
    }

    /// <summary>The fine spray that a foil at speed tears out of the water: low, and drawn out behind it.</summary>
    public void Foil(Vector3 place, Vector3 ahead, Vector3 aside, float pace, float delta, float size = 1)
    {
        for (float left = delta * 40 * Mathf.SmoothStep(0.35f, 0.9f, pace); left > 0; left--)
            if (_random.NextSingle() < left) Add(Kind.Spray, place - ahead * Any(0, 2.5f) + Around(0.2f), -ahead * Any(2, 6) + aside * Any(0.3f, 1.8f) + Vector3.Up * Any(0.5f, 1.9f), Any(0.16f, 0.34f), Any(0.4f, 0.8f), Any(0.3f, 0.6f), Foam with { A = 0.55f });
        // And a sheet of water that it throws up behind itself, with white that stays on the sea for a moment.
        for (float left = delta * 26 * Mathf.SmoothStep(0.45f, 0.95f, pace); left > 0; left--)
        {
            if (_random.NextSingle() < left) Add(Kind.Spray, place - ahead * Any(0.5f, 3.5f) + Around(0.25f), -ahead * Any(1, 4) + aside * Any(0.6f, 2.8f) + Vector3.Up * Any(2.2f, 5.2f) * size, Any(0.3f, 0.6f) * size, Any(0.9f, 1.7f) * size, Any(0.45f, 0.85f), Foam with { A = 0.50f });
            if (_random.NextSingle() < left * 0.5f) Add(Kind.Smoke, place - ahead * Any(1, 5) + Around(0.3f) + Vector3.Up * 0.25f, aside * Any(0.2f, 1.1f) + Vector3.Up * 0.25f, Any(0.5f, 0.8f) * size, Any(1.5f, 2.4f) * size, Any(0.9f, 1.6f), Foam with { A = 0.30f }, fly: 0);
        }
    }

    /// <summary>A breath that sinks down along a cold hull, or that leaves a nose.</summary>
    public void Vapour(Vector3 place, Vector3 way, float size, float thick, float rises) =>
        Add(Kind.Smoke, place + Around(0.1f * size), way + Around(0.15f), 0.30f * size, 1.1f * size, Any(1.3f, 2.2f), new Color(0.80f, 0.86f, 0.90f, 0.30f * thick), brake: 1.5f, fly: rises);

    /// <summary>Glowing ash over an open fire.</summary>
    public void Ash(Vector3 place, float reach) =>
        Add(Kind.Spark, place + Around(reach), new Vector3(Any(-0.5f, 0.9f), Any(2.2f, 4.2f), Any(-0.5f, 0.6f)), Any(0.05f, 0.09f), 0, Any(0.9f, 1.9f), Ember * Any(0.8f, 1.5f));

    /// <summary>A sheet of water that is pressed out from under a hull.</summary>
    public void Sheet(Vector3 place, Vector3 way, float size) =>
        Add(Kind.Spray, place + Around(0.3f), (way * Any(2.4f, 6.5f) + Vector3.Up * Any(0.8f, 3.6f)) * Mathf.Sqrt(size), Any(0.07f, 0.2f) * size, Any(0.25f, 0.5f) * size, Any(0.25f, 0.55f), Foam with { A = 0.5f });

    /// <summary>Wet sand that flies with it.</summary>
    public void WetSand(Vector3 place, Vector3 way, float size) =>
        Add(Kind.Chip, place, (way * Any(2, 4.5f) + Vector3.Up * Any(2, 4)) * Mathf.Sqrt(size), Any(0.025f, 0.055f) * size, 0, Any(0.4f, 0.8f), new Color(0.13f, 0.095f, 0.06f, 1));
}
