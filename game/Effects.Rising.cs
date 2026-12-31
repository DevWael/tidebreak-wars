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

    /// <summary>Steam that is let off: thin shreds that shoot up and are torn by the wind.</summary>
    public void Steaming(Vector3 place, float delta)
    {
        for (float left = delta * 26; left > 0; left--)
            if (_random.NextSingle() < left) Add(Kind.Smoke, place + Around(0.25f), Vector3.Up * Any(3.5f, 6.5f) + Around(0.9f) + Wind * Any(0.2f, 0.9f), Any(0.22f, 0.45f), Any(1.2f, 2.6f), Any(0.6f, 1.3f), new Color(0.80f, 0.82f, 0.82f, Any(0.10f, 0.24f)));
    }

    /// <summary>The proud moment of a new building of the Soviet Union: a red star of sparks over its roof, turned to the player.</summary>
    /// <param name="part">How far it is drawn, from 0 to 1.</param>
    public void Star(Vector3 place, Basis eye, float size, float from, float part)
    {
        const int points = 60;
        for (int n = (int)(from * points); n < (int)(part * points); n++)
        {
            float edge = n * 5f / points;
            int corner = (int)edge;
            Vector2 At(int c) => Vector2.FromAngle(Mathf.Pi / 2 + c * Mathf.Tau * 2 / 5) * size; // every second corner: one line without lifting the pen
            Vector2 at = At(corner).Lerp(At(corner + 1), edge - corner);
            Add(Kind.Light, place + eye.X * at.X + eye.Y * at.Y, Vector3.Zero, 0.36f + 0.07f * size, 0, 1.25f - 0.45f * part, new Color(1.5f, 0.26f, 0.10f));
        }
    }
}
