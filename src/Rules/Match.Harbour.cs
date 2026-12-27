namespace TidebreakWars.Rules;

/// <summary>Where a match about the harbour stands. Everybody knows all of it.</summary>
/// <param name="places">The cell of the first harbour, and of the one it moves to.</param>
public sealed class Harbour(int[] places, int sides)
{
    /// <summary>So long a side has to hold it, in all.</summary>
    public const int Goal = 10 * 60 * Tide.TicksPerSecond;
    /// <summary>When the first side has held it for so long, the move is announced, and after so much time it comes. Nobody can have won by then, so every match sees it once.</summary>
    public const int AnnouncedAt = 4 * 60 * Tide.TicksPerSecond, Notice = 2 * 60 * Tide.TicksPerSecond;

    public readonly int[] Places = places;
    /// <summary>How long each side has held it, in ticks.</summary>
    public readonly int[] Held = new int[sides];
    /// <summary>The number of the place that counts now.</summary>
    public int Now { get; internal set; }
    public int Cell => Places[Now];
    /// <summary>The tick in which it moves, or -1 while nothing is announced. It keeps its value after the move.</summary>
    public int MovesAt { get; internal set; } = -1;
    /// <summary>The place it moves to, once that is announced and not over yet, or -1.</summary>
    public int NextCell => MovesAt >= 0 && Now == 0 ? Places[1] : -1;
    /// <summary>The side whose clock runs while nobody contests it, or -1.</summary>
    public int Holder { get; internal set; } = -1;
    /// <summary>The side that takes it now, and how far it is, from 0 to Match.CaptureTime. -1 when nobody does.</summary>
    public int Taker { get; internal set; } = -1;
    public int Taken { get; internal set; }
    /// <summary>Somebody stands there who does not belong to the holder: no clock runs.</summary>
    public bool Contested { get; internal set; }

    /// <summary>The side that has held it longest, or -1 while nobody has. Of two equal ones the first.</summary>
    public int Leader { get { int best = -1; for (int side = 0; side < Held.Length; side++) if (Held[side] > (best < 0 ? 0 : Held[best])) best = side; return best; } }
}

// King of the harbour: a match with bases in which one place counts. It is taken like a vent, by whoever stands there
// alone, and it stays his when he drives away, so nobody has to die there when the sea turns. As long as an enemy stands
// there no clock runs. Ten minutes in all win. Whoever is the last one there wins too, as in every match with bases.
public sealed partial class Match
{
    public const int HarbourRadius = 40_000;        // mm
    private const int WatchHarbour = 4;             // ticks between two looks at who stands there

    /// <summary>The harbour that a match is about, or null in every other match.</summary>
    public Harbour? Harbour { get; private set; }

    private void LayHarbour()
    {
        if (!Setup.Harbour) return;
        if (!HasBases || Setup.Survival) throw new ArgumentException("A match about the harbour needs bases, and no waves", nameof(Setup));
        int[] places = HarbourPlan.Lay(Map, [.. Enumerable.Range(0, Players.Length).Select(World.StartOf)], [.. Landmarks.Select(l => l.Cell), .. Gold.Select(g => g.Cell)], Setup.Seed);
        if (places.Length == 0) throw new ArgumentException($"{Setup.Map} has no place for a harbour with this sea", nameof(Setup));
        Harbour = new Harbour(places, World.Sides);
        foreach (int place in places) Map.Block(Beacon, place, true);
    }

    /// <summary>What stands in the middle of a harbour takes as much room as a radio mast.</summary>
    private UnitType Beacon => World.Types[World.Types.Find("radio-mast")];

    /// <summary>Whether a building would stand inside of a harbour, now or later.</summary>
    private bool IsAtHarbour(UnitType building, int cell)
    {
        foreach (int place in Harbour?.Places ?? [])
            if (Math.Abs(Map.CentreX(place) - Map.MiddleX(building, cell)) < HarbourRadius + building.Wide * Map.CellSize / 2 && Math.Abs(Map.CentreY(place) - Map.MiddleY(building, cell)) < HarbourRadius + building.Deep * Map.CellSize / 2) return true;
        return false;
    }

    /// <summary>Whether a unit counts at the harbour: it is armed, stands on the ground or floats, and can be seen.</summary>
    internal bool CountsAtHarbour(int i) => World.Alive[i] && World.Kind[i] is not (Mover.Fixed or Mover.Air) && World.TypeOf(i).Damage > 0 && World.Holds(i) && !World.IsUnder(i);

    private void RunHarbour()
    {
        if (Harbour is not { } harbour || Winner >= 0) return;
        if (harbour.Holder >= 0 && IsOut(harbour.Holder)) harbour.Holder = -1;
        if (harbour.Taker >= 0 && IsOut(harbour.Taker)) (harbour.Taker, harbour.Taken) = (-1, 0);
        if (World.Tick == 1) for (int n = 0; n < harbour.Places.Length; n++) ShowHarbour(harbour.Places[n], n);
        if (World.Tick % WatchHarbour == 0) TakeHarbour(harbour);
        if (harbour.Holder >= 0 && !harbour.Contested && ++harbour.Held[harbour.Holder] >= Harbour.Goal) { Winner = harbour.Holder; return; }
        if (harbour.MovesAt < 0 && harbour.Holder >= 0 && harbour.Held[harbour.Holder] >= Harbour.AnnouncedAt)
        {
            harbour.MovesAt = World.Tick + Harbour.Notice;
            Tell(EventKind.HarbourMoves, harbour.Places[1], harbour.Holder, Map.CentreX(harbour.Places[1]), Map.CentreY(harbour.Places[1]));
        }
        if (harbour.Now == 0 && harbour.MovesAt >= 0 && World.Tick >= harbour.MovesAt)
        {
            (harbour.Now, harbour.Holder, harbour.Taker, harbour.Taken, harbour.Contested) = (1, -1, -1, 0, false);
            Tell(EventKind.HarbourMoved, harbour.Cell, -1, Map.CentreX(harbour.Cell), Map.CentreY(harbour.Cell));
        }
        if (harbour.Holder >= 0 && World.Tick % Tide.TicksPerSecond == 0)
            World.Views[harbour.Holder].Light(World.X.Length + 600_000, Map.CentreX(harbour.Cell), Map.CentreY(harbour.Cell), TeamView.FromAbove, HarbourRadius + 10_000, World.Tick + Tide.TicksPerSecond + 1);
    }

    /// <summary>Everybody sees the ground of both harbours for a moment, so that from then on it is known. Only when the match begins: later somebody could stand there whom nobody else has found.</summary>
    private void ShowHarbour(int cell, int which)
    {
        foreach (TeamView view in World.Views) view.Light(World.X.Length + 600_001 + which, Map.CentreX(cell), Map.CentreY(cell), TeamView.FromAbove, HarbourRadius + 20_000, World.Tick + Tide.TicksPerSecond + 1);
    }

    private void TakeHarbour(Harbour harbour)
    {
        int side = -1, x = Map.CentreX(harbour.Cell), y = Map.CentreY(harbour.Cell);
        bool several = false, strangers = false;
        for (int i = 0; i < World.Count; i++)
        {
            long dx = x - World.X[i], dy = y - World.Y[i];
            if (dx * dx + dy * dy > (long)HarbourRadius * HarbourRadius || !CountsAtHarbour(i)) continue;
            several |= side >= 0 && side != World.Team[i];
            strangers |= World.Team[i] != harbour.Holder;
            side = World.Team[i];
        }
        harbour.Contested = harbour.Holder >= 0 ? strangers : several; // who takes a free one alone is no stranger
        if (several) return;                        // nobody gets on with it
        if (side < 0 || side == harbour.Holder)
        {
            // What somebody has begun is forgotten as fast as he did it.
            harbour.Taken = Math.Max(0, harbour.Taken - WatchHarbour);
            if (harbour.Taken == 0) harbour.Taker = -1;
            return;
        }
        if (harbour.Taker != side)
        {
            harbour.Taken = Math.Max(0, harbour.Taken - WatchHarbour);
            if (harbour.Taken > 0) return;
            harbour.Taker = side;
        }
        harbour.Taken += WatchHarbour;
        if (harbour.Taken < CaptureTime) return;
        int before = harbour.Holder;
        (harbour.Holder, harbour.Taker, harbour.Taken, harbour.Contested) = (side, -1, 0, false);
        Tell(EventKind.HarbourTaken, before, side, x, y);
    }

    private void AddHarbour(ref Hash hash)
    {
        if (Harbour is not { } harbour) return;
        foreach (int place in harbour.Places) hash.Add(place);
        foreach (int held in harbour.Held) hash.Add(held);
        hash.Add(harbour.Now);
        hash.Add(harbour.MovesAt);
        hash.Add((long)harbour.Holder << 32 | (uint)harbour.Taker);
        hash.Add((long)harbour.Taken << 1 | (harbour.Contested ? 1L : 0));
    }
}
