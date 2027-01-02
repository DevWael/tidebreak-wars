using Godot;

namespace TidebreakWars.Game;

// What a special ability throws into the air while it works: Battle.Abilities.cs calls these. Each is large enough to be read from the
// usual height, and each has a form of its own, so that nobody needs a word for it. docs/abilities.md.
public partial class Effects
{
    internal static readonly Color Turbine = new(0.35f, 1.05f, 1.9f), Coal = new(2.0f, 0.72f, 0.16f), Brass = new(1.9f, 1.3f, 0.45f), Volt = new(0.75f, 0.9f, 2.1f), Spoiled = new(1.35f, 0.5f, 1.9f), Mended = new(0.35f, 1.6f, 0.65f), Gale = new(0.7f, 1.3f, 1.9f);

    /// <summary>Whether something that happens so many times in a second happens in this picture.</summary>
    private bool Now(float often, float delta) => _random.NextSingle() < delta * often;

    /// <summary>A tongue of fire out of an exhaust, with a light on the ground behind it. Call it every frame.</summary>
    public void Thrust(Vector3 place, Vector3 back, float size, Color colour, float delta)
    {
        if (delta <= 0) return;
        float beats = Any(0.85f, 1.2f);
        Add(Kind.Flash, place, back * 5.4f * size * beats, 0.95f * size, 0, delta * 1.4f, Colors.White.Lerp(colour, 0.6f), more: 3);
        Add(Kind.Light, place + back * 1.6f * size, Vector3.Zero, 2.5f * size * beats, 0, delta * 1.4f, colour * 0.75f);
        if (Now(26, delta)) Add(Kind.Spark, place, back * Any(9, 17) + Around(1.8f), 0.13f, 0, Any(0.25f, 0.5f), colour * 1.1f);
    }

    /// <summary>Lines of light that stay where somebody fast was a moment ago. Call it every frame.</summary>
    public void Rushes(Vector3 place, Vector3 ahead, float half, float length, Color colour, float delta)
    {
        if (!Now(30, delta)) return;
        Vector3 side = new(ahead.Z, 0, -ahead.X);
        Vector3 from = place + side * (_random.NextSingle() < 0.5f ? 1 : -1) * half * Any(0.85f, 1.25f) + Vector3.Up * Any(0.5f, 2.2f);
        Add(Kind.Beam, from, -ahead * length * Any(0.6f, 1.2f), 0.14f, 0, Any(0.16f, 0.3f), colour with { A = Spindle });
    }

    /// <summary>The air in front of somebody who rams: it glows, and the ground flies apart. Call it every frame.</summary>
    public void Prow(Vector3 nose, Vector3 ahead, float half, float delta)
    {
        Vector3 side = new(ahead.Z, 0, -ahead.X);
        for (int n = -4; n <= 4; n++)
        {
            float out_ = n / 4f;
            Add(Kind.Light, nose + side * out_ * half * 1.35f - ahead * (out_ * out_ * half * 1.1f) + Vector3.Up * 1.1f, Vector3.Zero, 1.15f - 0.35f * Math.Abs(out_), 0, delta * 1.4f, Coal * (0.85f - 0.4f * Math.Abs(out_)));
        }
        if (Now(40, delta)) Add(Kind.Spark, nose + side * Any(-half, half), ahead * Any(3, 8) + side * Any(-9, 9) + Vector3.Up * Any(3, 9), 0.14f, 0, Any(0.3f, 0.6f), Coal);
        if (Now(22, delta)) Add(Kind.Smoke, nose + side * Any(-half, half), side * Any(-6, 6) + Vector3.Up * 2, 1.0f, 2.6f, Any(0.6f, 1.1f), DustOf(nose));
    }

    /// <summary>Empty cases spring out of a gun that is loaded in a hurry. Call it every frame.</summary>
    public void Cases(Vector3 place, Vector3 side, float size, float often, float delta)
    {
        if (!Now(often, delta)) return;
        Add(Kind.Spark, place, side * Any(3, 6.5f) + Vector3.Up * Any(6, 11) + Around(1), 0.26f * size, 0, Any(0.55f, 0.95f), Brass * 1.3f, brake: 0.4f);
        Add(Kind.Light, place, Vector3.Up * 2, 1.7f * size, 0, 0.14f, Brass * 0.8f);
    }

    /// <summary>A machine that is mended: a hard blue point, sparks that fall from it, and small green lights that rise. Call it every frame.</summary>
    public void Welded(Vector3 place, float half, float delta)
    {
        half = Math.Min(half, 9);
        if (Now(7, delta))
        {
            Vector3 at = place + new Vector3(Any(-half, half) * 0.6f, Any(1.5f, 2.8f), Any(-half, half) * 0.5f);
            Add(Kind.Light, at, Vector3.Zero, 2.9f, 0, 0.16f, new Color(0.55f, 0.95f, 1.9f));
            Sparks(at, 7, 6, new Color(0.9f, 1.1f, 1.7f));
        }
        if (Now(9, delta)) Add(Kind.Light, place + new Vector3(Any(-half, half) * 0.7f, 1, Any(-half, half) * 0.6f), Vector3.Up * Any(3, 5), 0.75f, 0, Any(0.7f, 1.1f), Mended);
    }

    /// <summary>A barrel that is hot: it glows, and its air trembles. Call it every frame.</summary>
    public void Hot(Vector3 from, Vector3 to, float size, Color colour, float delta)
    {
        for (int n = 0; n < 3; n++) Add(Kind.Light, from.Lerp(to, n / 2f), Vector3.Zero, size * (1.1f + 0.3f * n), 0, delta * 1.4f, colour * (0.45f + 0.25f * n));
        if (Now(18, delta)) Add(Kind.Smoke, to, Vector3.Up * Any(3, 6) + Around(1), 0.6f * size, 1.7f, Any(0.8f, 1.4f), new Color(0.9f, 0.9f, 0.9f, 0.5f));
    }

    /// <summary>Current runs up something that is charged far above what it was built for. Call it every frame.</summary>
    public void Overcharged(Vector3 foot, float high, float half, double clock, float delta)
    {
        float turn = (float)clock * 7;
        for (int n = 0; n < 3; n++)
        {
            float part = Mathf.PosMod((float)clock * 1.7f + n / 3f, 1);
            Add(Kind.Light, foot + new Vector3(Mathf.Sin(turn + n * 2.1f) * half, high * part, Mathf.Cos(turn + n * 2.1f) * half), Vector3.Zero, 1.5f, 0, 0.14f, Volt * (1 - 0.5f * part));
        }
        Add(Kind.Light, foot + Vector3.Up * high, Vector3.Zero, 2.3f + 0.5f * Mathf.Sin(turn * 2), 0, delta * 1.4f, Volt * 0.7f);
        if (Now(18, delta)) Arc(foot + Vector3.Up * high + Around(0.6f), foot + new Vector3(Any(-1, 1), Any(0.1f, 0.5f), Any(-1, 1)) * half * 2.2f);
    }

    /// <summary>A ring that runs over the ground to where something reaches now.</summary>
    public void Wave(Vector3 place, float reach, Color colour, float life = 0.9f)
    {
        float grow = reach * 1.6f / (1 - Mathf.Exp(-1.6f * life));
        Add(Kind.Ring, place, Vector3.Zero, 1, grow, life, colour with { A = 0.3f }, more: 0.12f);
    }

    /// <summary>The ground under a foot of steel gives way.</summary>
    public void Foot(Vector3 place)
    {
        for (int n = 0; n < 5; n++) Add(Kind.Smoke, place, new Vector3(Any(-4.5f, 4.5f), Any(0.5f, 1.8f), Any(-4.5f, 4.5f)), 0.7f, 1.9f, Any(0.7f, 1.2f), DustOf(place));
        for (int n = 0; n < 4; n++) Add(Kind.Chip, place, new Vector3(Any(-4, 4), Any(3, 6), Any(-4, 4)), 0.16f, 0, Any(0.5f, 0.9f), DustOf(place) with { A = 1 });
    }

    /// <summary>Earth that is thrown out of a hole.</summary>
    public void Spade(Vector3 place, Vector3 way)
    {
        for (int n = 0; n < 5; n++) Add(Kind.Chip, place, way * Any(1.5f, 3.5f) + new Vector3(Any(-1, 1), Any(3, 5.5f), Any(-1, 1)), Any(0.12f, 0.22f), 0, Any(0.5f, 0.9f), DustOf(place) with { A = 1 });
        Add(Kind.Smoke, place, way * 2 + Vector3.Up, 0.5f, 1.3f, Any(0.6f, 1), DustOf(place));
    }

    /// <summary>A shield of pressed air in front of a nose. Call it every frame.</summary>
    public void Shell(Vector3 nose, Vector3 ahead, float size, double clock, float delta)
    {
        Vector3 side = new Vector3(ahead.Z, 0, -ahead.X).Normalized(), up = ahead.Cross(side).Normalized();
        for (int ring = 0; ring < 2; ring++)
            for (int n = 0, all = 5 + ring * 5; n < all; n++)
            {
                float turn = n * Mathf.Tau / all + (float)clock * (ring == 0 ? 5 : -3), wide = size * (0.35f + 0.55f * ring);
                Add(Kind.Light, nose + (side * Mathf.Sin(turn) + up * Mathf.Cos(turn)) * wide - ahead * ring * size * 0.7f, Vector3.Zero, 1.7f, 0, delta * 1.4f, Gale * (0.9f - 0.25f * ring));
            }
        if (Now(24, delta)) Add(Kind.Beam, nose + side * Any(-size, size) * 0.9f + up * Any(-0.6f, 0.6f), -ahead * size * Any(2.4f, 4), 0.16f, 0, 0.18f, Gale with { A = Spindle });
    }

    /// <summary>White steam in two thick lines behind an airship that gives all it has. Call it every frame.</summary>
    public void FullSteam(Vector3 place, Vector3 back, float size, float delta)
    {
        if (Now(34, delta)) Add(Kind.Smoke, place, back * Any(9, 15) + Around(1.2f), 0.9f * size, 2.6f * size, Any(1.1f, 1.9f), new Color(0.90f, 0.91f, 0.92f, 0.62f));
        Add(Kind.Light, place, Vector3.Zero, 1.5f * size, 0, delta * 1.4f, Coal * 0.6f);
    }

    /// <summary>The open belly of a bomber: red light in it, and lines of wet air from the wings. Call it every frame.</summary>
    public void OpenBay(Vector3 belly, Vector3 ahead, float half, double clock, float delta)
    {
        float blink = Mathf.PosMod((float)clock * 3, 1) < 0.6f ? 1 : 0.45f;
        for (int n = -1; n <= 1; n++) Add(Kind.Light, belly + ahead * n * 2f, Vector3.Zero, 2.6f, 0, delta * 1.4f, new Color(2.1f, 0.2f, 0.12f) * blink);
        Vector3 side = new(ahead.Z, 0, -ahead.X);
        for (int n = -1; n <= 1; n += 2) Add(Kind.Smoke, belly + side * n * half, Vector3.Zero, 0.8f, 1.1f, Any(0.9f, 1.3f), new Color(0.95f, 0.97f, 1f, 0.75f));
    }

    /// <summary>The line in the grass of somebody who is suddenly there. Call it every frame.</summary>
    public void Dashes(Vector3 place, Vector3 ahead, Color colour, float delta)
    {
        Add(Kind.Light, place + Vector3.Up, -ahead * 2, 1.5f, 0.4f, 0.3f, colour * 0.9f);
        if (Now(18, delta)) Add(Kind.Beam, place + Vector3.Up * Any(0.5f, 1.7f), -ahead * Any(4, 8), 0.22f, 0, 0.26f, colour with { A = Spindle });
        if (Now(14, delta)) Add(Kind.Smoke, place, Around(1), 0.5f, 1.2f, Any(0.5f, 0.8f), DustOf(place));
    }

    /// <summary>Green signs that fall out of the air and go out around somebody who wipes his traces. Call it every frame.</summary>
    public void Wiped(Vector3 place, float delta)
    {
        if (!Now(34, delta)) return;
        Vector3 at = place + new Vector3(Any(-3.4f, 3.4f), Any(2.4f, 5), Any(-3.4f, 3.4f));
        Add(Kind.Light, at, Vector3.Down * 2.6f, 0.8f, -0.4f, Any(0.5f, 0.9f), new Color(0.3f, 1.9f, 0.8f));
    }

    /// <summary>Something heavy comes down on its feet: the dust runs away from it on all sides.</summary>
    public void SetsDown(Vector3 place, float half)
    {
        for (int n = 0, all = Some(18); n < all; n++)
        {
            float turn = n * Mathf.Tau / all + Any(-0.15f, 0.15f);
            Vector3 out_ = new(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            Add(Kind.Smoke, place + out_ * half * 0.5f, out_ * Any(9, 14) + Vector3.Up * 0.6f, 1.5f, 2.8f, Any(1.1f, 1.8f), DustOf(place).Lerp(new Color(0.86f, 0.80f, 0.68f, 0.9f), 0.6f), brake: 2);
        }
    }

    /// <summary>Green lights that rise from somebody who gets well. Call it every frame.</summary>
    public void Heals(Vector3 place, float half, float delta)
    {
        if (Now(13, delta)) Add(Kind.Light, place + new Vector3(Any(-half, half) * 0.8f, 1, Any(-half, half) * 0.8f), Vector3.Up * Any(4, 7), 1.5f, 0, Any(0.8f, 1.2f), Mended);
    }

    /// <summary>A thing that is put together in a moment: a ring of sparks, and its light.</summary>
    public void PutTogether(Vector3 place)
    {
        SetsDown(place, 2);
        Add(Kind.Light, place + Vector3.Up * 2, Vector3.Zero, 5, 0, 0.45f, new Color(0.55f, 0.95f, 1.9f));
        for (int n = 0; n < 3; n++) Sparks(place + Vector3.Up * (1 + n), 10, 8, new Color(0.9f, 1.1f, 1.7f));
    }

    /// <summary>A mortar on the deck throws a light: one sees which ship it was.</summary>
    public void ThrowsLight(Vector3 place, Vector3 way, Color colour)
    {
        Add(Kind.Flash, place, way * 11, 2.2f, 0, 0.2f, Colors.White.Lerp(colour, 0.4f), more: 3);
        Add(Kind.Light, place, Vector3.Zero, 7, 0, 0.3f, colour);
        for (int n = 0; n < 7; n++) Add(Kind.Smoke, place, way * Any(2, 8) + Around(1.5f), 1.0f, 2.4f, Any(1.1f, 1.9f), new Color(0.9f, 0.9f, 0.88f, 0.6f));
    }

    /// <summary>The last air of a boat that goes quiet.</summary>
    public void GoesQuiet(Vector3 place, float reach)
    {
        for (int n = 0, all = Some(26); n < all; n++) Bubble(place + new Vector3(Any(-reach, reach), 0, Any(-reach, reach)) * 0.7f, 1.6f, 1);
        Wave(place, reach * 2.2f, new Color(0.35f, 0.9f, 1f), 1.1f);
    }

    /// <summary>A drone that leads the others: a blue lamp high up, and its beam that feels its way over the ground. Call it every frame.</summary>
    public void Searches(Vector3 lamp, Vector3 spot, float strength, float delta)
    {
        float lasts = Math.Max(0.05f, delta * 1.5f);
        Color blue = new Color(0.45f, 1.15f, 2.0f) * strength;
        Add(Kind.Light, lamp, Vector3.Zero, 2.4f, 0, lasts, blue);
        Add(Kind.Light, lamp, Vector3.Zero, 1, 0, lasts, Colors.White * strength);
        Vector3 way = spot - lamp, side = new Vector3(way.Z, 0, -way.X).Normalized() * 5;
        for (int n = -1; n <= 1; n++) Add(Kind.Beam, lamp, way + side * n, 0.45f, 0, lasts, (blue * (n == 0 ? 0.35f : 0.5f)) with { A = Spindle });
        Add(Kind.Glow, spot + Vector3.Up * 0.3f, Vector3.Zero, 11, 0, lasts, blue * 0.8f);
        Add(Kind.Light, spot + Vector3.Up, Vector3.Zero, 6, 0, lasts, blue * 0.3f);
    }
}
