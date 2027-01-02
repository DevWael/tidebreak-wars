namespace TidebreakWars.Rules;

/// <summary>A unit that is in a condition.</summary>
/// <param name="Unit">Its id.</param>
/// <param name="What">The number of the condition in Catalogue.Conditions.</param>
/// <param name="Until">The tick in which it ends, and from Again on the unit can get it once more.</param>
/// <param name="Step">How far it has grown.</param>
/// <param name="By">The player who did it.</param>
public readonly record struct Suffering(int Unit, int What, int Since, int Until, int Again, int Step, int By);

// Slowing, freezing, switching off and holding: data/game/effects.csv says what each of them does. Whoever is in none
// costs nothing: all of them stand in one list, and what they do to a unit is worked out from it once in a tick.
public sealed partial class World
{
    public readonly List<Suffering> Sufferings = [];
    private readonly int[] _drag, _brittle;         // percent of its speed that it has lost, and of damage that it takes more
    private readonly bool[] _stunned;
    private readonly int[] _slack;                  // percent of the time to load that it needs more
    private readonly int[] _haste, _rapid;          // percent of speed that it has gained, and of the time to load that it saves
    private readonly int[] _shelter;                // percent of a direct shot that something keeps from it

    /// <summary>It does nothing at all: frozen, or switched off.</summary>
    public bool IsStunned(int i) => _stunned[i];
    /// <summary>Percent of its speed that a unit has gained.</summary>
    public int HasteOf(int i) => _haste[i];
    /// <summary>Percent of its speed that a unit has lost.</summary>
    public int DragOf(int i) => _drag[i];

    /// <summary>Puts a unit into a condition, or one step further into it. Returns whether that is new for it.</summary>
    internal bool Afflict(int i, Condition what, int by)
    {
        if (!Alive[i] || IsGiant(i) || OfIsle(i) || !what.Works(TypeOf(i)) || IsBelow(i) || IsAboard(i) || BehindGates(i) != i) return false;
        int id = IdOf(i), at = -1;
        for (int n = 0; n < Sufferings.Count; n++)
        {
            Suffering old = Sufferings[n];
            if (old.Unit != id) continue;
            if (old.What == what.Then?.Index) return false;       // it is frozen already, or was a moment ago
            if (old.What == what.Index) at = n;
        }
        int step = 0;
        if (at >= 0)
        {
            Suffering old = Sufferings[at];
            if (what.Rest > 0 && Tick < old.Again) return false;
            step = Tick < old.Until ? old.Step : 0;
        }
        if (what.Then != null && ++step >= what.Steps)
        {
            if (at >= 0) Sufferings.RemoveAt(at);
            return Afflict(i, what.Then, by);
        }
        var now = new Suffering(id, what.Index, at >= 0 && Tick <= Sufferings[at].Until ? Sufferings[at].Since : Tick, Tick + what.Lasts, Tick + what.Lasts + what.Rest, step, by);
        if (at >= 0) Sufferings[at] = now; else Sufferings.Add(now);
        if (now.Since == Tick && KeepEvents) Events.Add(new Event(EventKind.Afflicted, i, what.Index, X[i], Y[i]));
        return now.Since == Tick;
    }

    /// <summary>What everybody suffers in this tick.</summary>
    private void Suffer()
    {
        if (Sufferings.Count == 0) return;
        int left = 0;
        foreach (Suffering one in Sufferings) { int slot = one.Unit & 0xFFFF; (_drag[slot], _brittle[slot], _stunned[slot], _haste[slot], _rapid[slot], _shelter[slot], _slack[slot]) = (0, 0, false, 0, 0, 0, 0); }
        for (int n = 0; n < Sufferings.Count; n++)
        {
            Suffering one = Sufferings[n];
            int i = SlotOf(one.Unit);
            if (i < 0 || Tick >= one.Again) continue;
            Sufferings[left++] = one;
            if (Tick >= one.Until) continue;                // it only rests from it
            Condition what = Types.Conditions[one.What];
            _drag[i] = Math.Max(_drag[i], (100 - what.Speed) * (what.Steps > 0 ? one.Step : 1) / Math.Max(1, what.Steps));
            if (what.Speed > 100) _haste[i] = Math.Max(_haste[i], what.Speed - 100);
            if (what.Reload < 100) _rapid[i] = Math.Max(_rapid[i], 100 - what.Reload);
            else if (what.Reload > 100) _slack[i] = Math.Max(_slack[i], what.Reload - 100);
            _brittle[i] = Math.Max(_brittle[i], what.Taken - 100);
            if (what.Taken < 100) _shelter[i] = Math.Max(_shelter[i], 100 - what.Taken);
            _stunned[i] |= what.Stops;
            if (what.Fells > 0 && Kind[i] == Mover.Air && Tick % WorkEvery == 0) Harm(i, (long)TypeOf(i).Health * what.Fells * WorkEvery / Tide.TicksPerSecond, one.By);
        }
        Sufferings.RemoveRange(left, Sufferings.Count - left);
    }

    /// <summary>What a condition leaves of a unit's speed.</summary>
    private int Dragged(int i, int speed) => (_drag[i] | _haste[i]) == 0 ? speed : speed * (100 - _drag[i]) / 100 * (100 + _haste[i]) / 100;
}
