using Godot;

namespace TidebreakWars.Game;

// What the warriors of the big arsenal do: jumps, tunnels, storms, copies and spells.
public partial class Effects
{
    private static readonly Color Spell = new(1.6f, 0.45f, 0.85f), Mirror = new(0.35f, 1.1f, 1.4f), Sand = new(0.52f, 0.38f, 0.21f, 0.5f), Drum = new(1.6f, 0.75f, 0.2f);

    /// <summary>Somebody leaves the ground, or comes down on it.</summary>
    public void Stamp(Vector3 place, bool up)
    {
        for (int n = 0; n < 12; n++) Add(Kind.Smoke, place + Vector3.Up * 0.3f, new Vector3(Mathf.Sin(n * Mathf.Tau / 12), 0.12f, Mathf.Cos(n * Mathf.Tau / 12)) * Any(5, 8), 0.8f, 1.6f, Any(0.5f, 0.9f), Dust);
        if (!up) return;
        Add(Kind.Light, place + Vector3.Up * 0.6f, Vector3.Zero, 3.2f, 0, 0.25f, Azure);
        for (int n = 0; n < 5; n++) Add(Kind.Fire, place + Vector3.Up * 0.8f, Vector3.Down * 3 + Around(2), 0.7f, 1.2f, Any(0.2f, 0.4f), Colors.White);
    }

    /// <summary>The flame of a pack that carries a soldier, and the thin line that it draws. Call it every frame.</summary>
    public void Pack(Vector3 place, float delta)
    {
        Add(Kind.Light, place, Vector3.Down * 5, 0.75f, 0, 0.10f, Azure);
        // He rises faster than a puff is wide, so two are born for each picture, each at its own height and of its own size: one trail and no string of beads.
        for (int n = 0; n < 2; n++)
            if (_random.NextSingle() < delta * 34) Add(Kind.Smoke, place + Vector3.Down * Any(0.3f, 1.3f) + Around(0.10f), Vector3.Down * Any(1, 3) + Around(0.3f), Any(0.28f, 0.55f), Any(0.7f, 1.3f), Any(0.5f, 1.2f), new Color(0.85f, 0.88f, 0.92f, Any(0.20f, 0.40f)));
        if (_random.NextSingle() < delta * 20) Add(Kind.Fire, place, Vector3.Down * 6, 0.35f, 0.3f, 0.16f, Colors.White);
    }

    /// <summary>The ground over somebody who digs: loose earth that breaks up. Call it every frame.</summary>
    /// <param name="near">He comes up here in a moment.</param>
    public void Furrow(Vector3 place, bool near, float delta)
    {
        float rate = near ? 34 : 13;
        if (_random.NextSingle() < delta * rate) Add(Kind.Smoke, place + new Vector3(Any(-1.4f, 1.4f), 0.2f, Any(-1.4f, 1.4f)), Vector3.Up * (near ? 3.5f : 1.4f) + Around(0.7f), 0.7f, 1.2f, Any(0.5f, 1.1f), Dust);
        if (near && _random.NextSingle() < delta * 24) Add(Kind.Spark, place + Around(1), new Vector3(Any(-3, 3), Any(5, 9), Any(-3, 3)), 0.12f, 0, Any(0.4f, 0.8f), new Color(0.30f, 0.21f, 0.12f));
    }

    /// <summary>The ground opens: earth goes up, and somebody climbs out or goes in.</summary>
    public void Dig(Vector3 place, bool up)
    {
        int count = up ? 16 : 9;
        for (int n = 0; n < count; n++) Add(Kind.Smoke, place + Around(1.2f), new Vector3(Any(-3, 3), up ? Any(4, 9) : Any(1, 4), Any(-3, 3)), 1, 1.8f, Any(0.7f, 1.4f), Dust with { A = 0.7f });
        for (int n = 0; n < count; n++) Add(Kind.Spark, place, new Vector3(Any(-5, 5), Any(5, up ? 12 : 7), Any(-5, 5)), 0.16f, 0, Any(0.5f, 1), new Color(0.30f, 0.21f, 0.12f));
    }

    /// <summary>A copy comes or goes: slips of mirror that fly apart.</summary>
    public void Shimmer(Vector3 place, float size, bool gone)
    {
        Add(Kind.Light, place, Vector3.Zero, size * 1.6f, gone ? 3 : -1, 0.35f, Mirror * 0.8f);
        for (int n = 0; n < (gone ? 22 : 12); n++)
        {
            Vector3 way = new(Mathf.Sin(n * 2.4f), Any(0.1f, 1.1f), Mathf.Cos(n * 2.4f));
            Add(Kind.Spark, gone ? place : place + way * size, way * (gone ? Any(4, 9) : -size * 1.6f), 0.14f, 0, Any(0.4f, 0.9f), Mirror);
        }
        if (gone) for (int n = 0; n < 5; n++) Add(Kind.Smoke, place + Around(size * 0.5f), Around(1.5f), size * 0.5f, 1.4f, Any(0.6f, 1.1f), new Color(0.72f, 0.86f, 0.90f, 0.45f));
    }

    /// <summary>A copy that the player owns glitters a little, so that he knows it. Call it every frame.</summary>
    public void Glitter(Vector3 place, float size, float delta)
    {
        if (_random.NextSingle() < delta * 7) Add(Kind.Light, place + new Vector3(Any(-1, 1), Any(0, 0.6f), Any(-1, 1)) * size, Vector3.Up * 1.2f, 0.5f, 0, 0.45f, Mirror);
    }

    /// <summary>A spell begins to hold, or breaks.</summary>
    public void Enchant(Vector3 place, float size, bool holds)
    {
        for (int n = 0; n < 18; n++)
        {
            Vector3 way = new(Mathf.Sin(n * Mathf.Tau / 18), 0.1f, Mathf.Cos(n * Mathf.Tau / 18));
            Add(Kind.Light, holds ? place + way * size * 2 : place, way * size * (holds ? -2.6f : 3), 0.8f, 0, 0.7f, holds ? Spell : new Color(0.5f, 1.3f, 0.6f));
        }
        Add(Kind.Light, place, Vector3.Zero, size * 1.8f, 0, 0.4f, (holds ? Spell : new Color(0.5f, 1.3f, 0.6f)) * 0.6f);
    }

    /// <summary>A beat of a drum: a warm wave over the ground.</summary>
    public void Beat(Vector3 place, float reach)
    {
        for (int n = 0; n < 22; n++) Add(Kind.Light, place, new Vector3(Mathf.Sin(n * Mathf.Tau / 22), 0, Mathf.Cos(n * Mathf.Tau / 22)) * reach * 1.7f, 0.55f, 0.6f, 0.7f, Drum * 0.55f);
    }

    /// <summary>Who hears the drums leaves sparks where he steps. Call it every frame.</summary>
    public void Drummed(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 4) Add(Kind.Light, place + Around(1) + Vector3.Up * 0.3f, Vector3.Up * 1.5f, 0.4f, 0, 0.4f, Drum);
    }

    /// <summary>Sand in the wind, all over a circle. It turns around the middle. Call it every frame.</summary>
    /// <param name="thick">From 0 to 1.</param>
    /// <param name="ours">Whoever hides in it has to see his own units, so it is thinner for him.</param>
    public void Sandstorm(Vector3 place, float reach, float thick, bool ours, float delta)
    {
        float wanted = delta * reach * (ours ? 3.0f : 3.6f) * thick;
        for (; wanted > 0; wanted--)
        {
            if (wanted < 1 && _random.NextSingle() > wanted) break;
            float round = Any(0, Mathf.Tau), far = reach * Mathf.Sqrt(_random.NextSingle()) * 0.96f;
            // More at the edge, so that one sees how far it goes.
            bool rim = _random.NextSingle() < 0.6f;
            if (rim) far = reach * Any(0.86f, 1.02f);
            Vector3 out1 = new(Mathf.Sin(round), 0, Mathf.Cos(round)), along = new(out1.Z, 0, -out1.X);
            Add(Kind.Smoke, place + out1 * far + Vector3.Up * Any(0.5f, 5), along * Any(9, 15) + Vector3.Up * Any(0, 1.2f), rim ? Any(3.4f, 5.4f) : Any(2.4f, 4), rim ? 2 : 1.2f, Any(1.3f, 2.2f), (_dark ? Sand * 2.2f : Sand) with { A = rim ? 0.95f : ours ? 0.42f : 0.7f });
        }
    }

    /// <summary>Cold air over the ice under somebody's feet. Call it every frame.</summary>
    public void IceStep(Vector3 place, float delta)
    {
        if (_random.NextSingle() < delta * 6) Add(Kind.Smoke, place + Around(1), Around(0.6f), 0.5f, 1, Any(0.6f, 1), Ice with { A = 0.4f });
    }
}
