using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A place on the ground that does something to whoever is there: ice, or a crate of ammunition.</summary>
/// <param name="Left">Ticks until it is gone.</param>
/// <param name="Helps">It is for friends of the one who made it.</param>
public readonly record struct FieldView(Vector3 Place, float Radius, ConditionLook Look, int Since, int Left, bool Helps, bool Ours);

// Of the aircraft of the big arsenal: how high each of them is, who carries whom, and what they leave on the ground.
public sealed partial class Snapshot
{
    /// <summary>How far down one that lands anywhere is, from 0 to 1.</summary>
    public readonly float[] Sits = new float[Capacity];
    /// <summary>It has come up from behind a cliff; it flies without its engine; it is one of the small ones of a larger one.</summary>
    public readonly bool[] Risen = new bool[Capacity], Glides = new bool[Capacity], Young = new bool[Capacity];
    /// <summary>Who carries it, as a slot: a small one that stands on its mother, or a vehicle on a hook. -1 for nobody.</summary>
    public readonly int[] CarriedBy = new int[Capacity];
    /// <summary>Whom an aircraft has on its hook or is about to lift, or -1, and how far it is, from 0 to 1.</summary>
    public readonly int[] Slung = new int[Capacity];
    public readonly float[] Hook = new float[Capacity];
    /// <summary>How many small ones a larger one has now.</summary>
    public readonly int[] Brood = new int[Capacity];
    private readonly bool[] _drops = new bool[Capacity];    // its height changes only so fast
    /// <summary>Fields in sight.</summary>
    public readonly List<FieldView> Grounds = [];

    private const float LowOver = 3.8f, Feet = 1.7f, FallsBy = 1.1f, ClimbsBy = 0.75f; // m, and m in a tick

    /// <summary>The height of an aircraft: that of its kind, close over the ground, on the ground, or on the back of its mother.</summary>
    private float HeightInAir(World world, int i, float water, Snapshot? before = null)
    {
        UnitType type = world.TypeOf(i);
        int mother = world.MotherOf(i);
        float high = AltitudeOf(world, i, water, mother >= 0 ? HeightInAir(world, mother, water) + UnitModels.DeckOf(world.TypeOf(mother)) : null);
        if (world.Air[i] == AirState.Landed && type.Jet) return high;
        if (type.Low || type.Pops || type.Grounded >= 0 || type.Seats > 0)
        {
            // The highest ground a little around it, so that it is over an edge before it gets there.
            float under = water;
            for (int n = -1; n < 8; n++) under = Math.Max(under, GroundAt(_map, world.X[i] + (n < 0 ? 0 : (int)(5000 * Mathf.Sin(n * Mathf.Pi / 4))), world.Y[i] + (n < 0 ? 0 : (int)(5000 * Mathf.Cos(n * Mathf.Pi / 4)))));
            if (type.Low && !world.IsRisen(i)) high = under + LowOver;
            else high = Math.Max(high, under + 9);
            if (type.Seats > 0 && (world.LetsOut(i) || world.IsLoading(i))) high = under + LoadsAt;
            if (type.Seats > 0 && IsOnRopes(world, i, before)) high = under + RopesAt;
            if (Sits[i] > 0) high = Mathf.Lerp(high, Math.Max(GroundAt(_map, world.X[i], world.Y[i]), water) + Feet, Mathf.SmoothStep(0, 1, Sits[i]));
        }
        return high;
    }

    private void ReadFlyer(World world, int i, float water, Snapshot? before)
    {
        UnitType type = world.TypeOf(i);
        int by = world.LifterOf(i), mother = world.MotherOf(i);
        Sits[i] = world.SittingOf(i) / 1000f;
        Risen[i] = world.IsRisen(i);
        Glides[i] = world.IsGliding(i);
        Young[i] = world.IsYoung(i);
        Brood[i] = type.Brood >= 0 ? world.YoungOf(i) : 0;
        Slung[i] = type.Lifts > 0 && world.LoadOf(i) is >= 0 and var load && Alive[load] | world.Team[load] != _own ? world.LoadOf(i) : -1;
        Hook[i] = Slung[i] < 0 ? 0 : world.HookedOf(i) / 1000f;
        CarriedBy[i] = by >= 0 ? by : mother >= 0 && world.Air[i] == AirState.Landed ? mother : -1;
        if (Kind[i] == Mover.Air) Place[i].Y = HeightInAir(world, i, water, before);
        if (by >= 0) Place[i].Y = HeightInAir(world, by, water) - Hangs(type);
        // Somebody on a hook goes up and comes down again, a low one climbs over an edge: nothing of that happens in one tick.
        bool known = before != null && i < before.Count && before.Alive[i] && before.Id[i] == Id[i];
        _drops[i] = by >= 0 || type.Low || type.Pops || type.Grounded >= 0 || type.Seats > 0 || known && before!._drops[i] && Math.Abs(before.Place[i].Y - Place[i].Y) > 0.2f;
        if (_drops[i] && known) Place[i].Y = Mathf.Clamp(Place[i].Y, before!.Place[i].Y - FallsBy * (Tick - before.Tick), before.Place[i].Y + ClimbsBy * (Tick - before.Tick));
    }

    /// <summary>How far under an aircraft somebody hangs, in m.</summary>
    private static float Hangs(UnitType type) => UnitModels.HeightOf(type) + 1.6f;

    private void ReadFields(World world, TeamView view, bool all, float water)
    {
        Grounds.Clear();
        foreach (Field field in world.Fields)
            if (all || view.Sees(_map.CellAt(field.X, field.Y)))
                Grounds.Add(new FieldView(OnGroundAt(_map, field.X, field.Y, water), field.Radius / 1000f, world.Types.Conditions[field.What].Look, field.Since, field.Until - Tick, field.Helps, field.Side == _own));
    }
}
