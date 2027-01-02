using Godot;

namespace TidebreakWars.Game;

// What goes around a man who works with light, sand or looks, while he only stands there: one knows him by it. Called from DrawOwnLife in Battle.Rest.cs. docs/long-run/third.md
public partial class Effects
{
    private static readonly Color[] Lanterns = [new(1.9f, 1.35f, 0.25f), new(0.2f, 1.35f, 1.9f), new(1.8f, 0.35f, 1.5f)];

    /// <summary>A spark out of one of the three lamps of the Illusionist: it winds down around him and leaves a thin thread of its colour.</summary>
    /// <param name="large">1 from near, more from high above.</param>
    public void Motes(Vector3 middle, float clock, float large)
    {
        for (int n = 0; n < 3; n++)
        {
            float turn = clock * 1.5f + n * Mathf.Tau / 3, falls = (clock * 0.33f + n * 0.31f) % 1, wide = 0.55f + 0.85f * Mathf.Sin(falls * Mathf.Pi);
            Vector3 out_ = new(Mathf.Sin(turn), 0, Mathf.Cos(turn)), along = new(out_.Z, 0, -out_.X);
            Vector3 at = middle + out_ * wide + Vector3.Up * (2.5f - 2.3f * falls);
            Add(Kind.Light, at, along * 0.7f, 0.34f * large, 0, 0.42f, Lanterns[n] * 0.8f);
            Add(Kind.Light, at, along * 0.7f, 0.11f * large, 0, 0.22f, new Color(2.2f, 2.1f, 2.0f));
        }
    }

    /// <summary>A picture that is not there stands beside him for a moment: petals of light that open and fade.</summary>
    public void Mirage(Vector3 place, int which) => Add(Kind.Star, place, Vector3.Zero, 1.5f, 0, 0.55f, Lanterns[which % 3] * 0.55f, fly: (int)Glare.Petals, more: Any(0, Mathf.Tau));

    /// <summary>Sand that walks around the feet of the Sand Conjurer, and a thread of it that climbs up to his wheel.</summary>
    public void Dervish(Vector3 feet, float clock, float large)
    {
        Color sand = new(0.84f, 0.68f, 0.43f, 0.85f);
        for (int n = 0; n < 2; n++)
        {
            float turn = clock * 3.1f + n * Mathf.Pi + Any(-0.3f, 0.3f), high = Any(0.05f, 1) * Any(0.1f, 1), wide = 1.25f - 0.65f * high;
            Vector3 out_ = new(Mathf.Sin(turn), 0, Mathf.Cos(turn)), along = new(out_.Z, 0, -out_.X);
            Add(Kind.Smoke, feet + out_ * wide + Vector3.Up * (0.12f + 1.7f * high), along * 3.4f - out_ * 1.2f + Vector3.Up * 0.5f, 0.16f * large, 0.50f * large, Any(0.5f, 0.8f), sand, 0, feet.Y, 1.2f, 0.1f);
        }
        if (_far < 110 && _random.NextSingle() < 0.5f) Add(Kind.Chip, feet + Around(1.1f) with { Y = 0.1f }, Around(1.4f) + Vector3.Up * Any(1, 2), 0.03f, 0, 0.6f, sand with { A = 1 }, 0, feet.Y, 0.3f, more: 1);
    }

    /// <summary>A slow ring goes out from the Mesmer over the ground, and sleep with it.</summary>
    public void Lull(Vector3 feet) => Add(Kind.Ring, feet + Vector3.Up * 0.15f, Vector3.Zero, 0.4f, 5.5f, 1.7f, new Color(0.75f, 0.16f, 0.30f, 0.16f), more: 0.35f, brake: 1.2f);

    /// <summary>A screen lights who reads it. It flickers as its pictures change.</summary>
    public void Screen(Vector3 place, Color colour) => Add(Kind.Light, place, Vector3.Zero, _dark ? 1.5f : 0.55f, 0, 0.16f, colour * (_dark ? Any(0.22f, 0.34f) : Any(0.14f, 0.30f)));

    /// <summary>The small flame that always burns under a pack that flies.</summary>
    public void Pilot(Vector3 nozzle)
    {
        Add(Kind.Flash, nozzle, Vector3.Down * Any(0.35f, 0.6f), 0.11f, 0, 0.09f, new Color(0.55f, 0.95f, 2.0f));
        if (_random.NextSingle() < 0.25f) Add(Kind.Smoke, nozzle + Vector3.Down * 0.3f, Vector3.Down * 1.2f + Around(0.4f), 0.10f, 0.45f, Any(0.5f, 0.9f), Steam with { A = 0.30f }, 0, Bottom(nozzle), 2, 0.1f);
    }

    /// <summary>Something changes what it looks like: its tiles turn over from the ground to the top, and a few leaves of light fly off.</summary>
    public void Changes(Vector3 place, float high)
    {
        if (!InView(place)) return;
        Color green = new(0.35f, 1.7f, 0.95f);
        for (int n = 0; n < 26; n++)
        {
            float turn = n * 2.4f, part = n / 26f, wide = 3.1f - 1.3f * part;
            Vector3 at = place + new Vector3(Mathf.Sin(turn) * wide, 0.3f + part * high * 1.25f, Mathf.Cos(turn) * wide);
            Add(Kind.Star, at, Vector3.Zero, 0.85f, 0, 0.16f, n % 3 == 0 ? new Color(1.5f, 1.7f, 1.8f) : green, part * 0.45f, fly: (int)Glare.Cross, more: Mathf.Pi / 4);
            if (n % 2 == 0) Add(Kind.Chip, at, Around(2.2f) + Vector3.Up * Any(0.5f, 2), 0.09f, 0, 1.2f, (green * 0.5f) with { A = 1 }, part * 0.45f, Bottom(at), 0.9f, more: 1);
        }
        Add(Kind.Ring, place + Vector3.Up * 0.3f, Vector3.Zero, 0.5f, 8, 0.6f, green with { A = 0.2f }, more: 0.35f, brake: 2);
    }

    /// <summary>A small bird of metal seen from high above: two bright tips of its wings, and light that it leaves behind.</summary>
    public void Firefly(Vector3 place, Vector3 ahead, float high, float delta)
    {
        if (delta <= 0 || !InView(place)) return;
        Vector3 side = new(ahead.Z, 0, -ahead.X);
        foreach (int to in (ReadOnlySpan<int>)[-1, 1]) Add(Kind.Light, place + side * to * 2.4f - ahead * 0.5f, Vector3.Zero, 0.75f * high, 0, delta * 1.4f, Turquoise * 0.9f);
        if (_random.NextSingle() < delta * 9) Add(Kind.Light, place - ahead * 1.6f, Around(0.3f), 0.5f * high, 0, 0.55f, Turquoise * 0.5f);
    }
}
