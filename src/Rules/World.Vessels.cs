namespace TidebreakWars.Rules;

/// <summary>A ship that has broken: its parts come up in the next tick, each where a piece of the hull was.</summary>
public readonly record struct Breakup(int Type, byte Player, int X, int Y, int FaceX, int FaceY, int Rank);

// What the ships of the countries can do besides sailing and shooting: stand on wings, settle on the flats, give power to a
// base, break into parts that sail on, and keep small boats around them. All of it hangs on traits of units.csv, so any ship
// can have it. docs/rules.md has the list.
public sealed partial class World
{
    private bool _hasVessels;                               // most matches ask no further
    private readonly int[] _mother;                         // of a small boat: the id of the ship that made it, plus 1
    private readonly int[] _hatches;                        // of that ship: the tick in which its next boat is ready
    public readonly List<Breakup> Breakups = [];

    private void MeetVessel(UnitType type)
    {
        _hasVessels |= type.Breaks >= 0 || type.Broods >= 0;
        _hasVehicles |= type.Settles > 0;                   // what its hull does with a hit is asked there
    }

    private void RunVessels()
    {
        foreach (Breakup ship in Breakups) Part(ship);
        Breakups.Clear();
        if (Tick % WorkEvery != 0) return;
        for (int i = 0; i < Count; i++) if (Alive[i] && TypeOf(i).Broods >= 0 && !_stunned[i] && !IsCopy(i)) Brood(i);
    }

    // ---- On wings ----

    /// <summary>At speed its hull is out of the water: torpedoes, harpoons and snares pass below.</summary>
    public bool IsOnFoils(int i) => TypeOf(i).Foils && _moved[i] && _drag[i] < 40 && !_stunned[i];

    // ---- Settled on the flats ----

    /// <summary>The water has gone and it sits on the ground: a fort, as long as it stays there.</summary>
    public bool IsSettled(int i) => TypeOf(i).Settles > 0 && !_moved[i] && Map.IsClosed(Mover.Ship, CellOf(i), Tick);

    // ---- Power from the shore ----

    /// <summary>Whether a ship gives its power to a base: it lies still, near a building of its player that makes something.</summary>
    public bool IsPluggedIn(int i)
    {
        int reach = TypeOf(i).Plugs;
        if (reach == 0 || _moved[i] || _stunned[i] || IsCopy(i)) return false;
        for (int other = 0; other < Count; other++)
            if (Alive[other] && Player[other] == Player[i] && Kind[other] == Mover.Fixed && TypeOf(other).IsCore && DistanceBetween(i, other) < (long)reach * reach) return true;
        return false;
    }

    // ---- A ship that breaks into ships ----

    /// <summary>Only what is shot breaks. What leaves the match, or is sold, is gone. The parts go to whose ship it is, whoever led it.</summary>
    private void BreakUp(int i)
    {
        if (IsCopy(i)) return;
        UnitType type = TypeOf(i);
        int many = type.Parts, step = 2 * type.Reach / many;
        for (int n = 0; n < many; n++)
        {
            int along = -type.Reach + step / 2 + n * step;
            Breakups.Add(new Breakup(type.Breaks, (byte)NativeOf(i), X[i] + (int)((long)FaceX[i] * along / 1000), Y[i] + (int)((long)FaceY[i] * along / 1000), FaceX[i], FaceY[i], Rank[i]));
        }
    }

    private void Part(Breakup piece)
    {
        int up = Add(piece.Type, piece.Player, Map.CellAt(Math.Clamp(piece.X, 0, Map.Wide * Map.CellSize - 1), Math.Clamp(piece.Y, 0, Map.High * Map.CellSize - 1)), quietly: true);
        if (up < 0) return;
        (FaceX[up], FaceY[up], Rank[up]) = (piece.FaceX, piece.FaceY, (byte)piece.Rank);
        Note(EventKind.BrokeOff, up, -1);
    }

    // ---- A mother and her boats ----

    /// <summary>The ship that has made a small boat, or -1.</summary>
    public int MotherOf(int i) => SlotOf(_mother[i] - 1);

    /// <summary>One boat after another, up to as many as she can lead. They stay with her until they get an order.</summary>
    private void Brood(int i)
    {
        UnitType type = TypeOf(i);
        int id = IdOf(i) + 1, have = 0;
        for (int other = 0; other < Count; other++) if (Alive[other] && _mother[other] == id) have++;
        if (have >= type.Brood) { _hatches[i] = Tick + type.BroodTicks; return; }
        if (_hatches[i] == 0) _hatches[i] = Tick + type.BroodTicks / 3; // the first one is nearly ready
        if (Tick < _hatches[i] || !HasRoom) return;
        _hatches[i] = Tick + type.BroodTicks;
        int up = Add(type.Broods, Player[i], Map.CellAt(X[i] - (int)((long)FaceX[i] * type.Reach / 1000), Y[i] - (int)((long)FaceY[i] * type.Reach / 1000)), quietly: true);
        if (up < 0) return;
        _mother[up] = id;
        (FaceX[up], FaceY[up]) = (FaceX[i], FaceY[i]);
        BeginEscort(up, IdOf(i));
        Note(EventKind.Hatched, up, i);
    }

    /// <summary>A mother that another player leads now, or a boat: from here on they have nothing to do with each other.</summary>
    private void LeaveBrood(int i)
    {
        _mother[i] = 0;
        if (TypeOf(i).Broods >= 0) for (int other = 0; other < Count; other++) if (_mother[other] == IdOf(i) + 1) _mother[other] = 0;
    }

    /// <summary>What costs nothing never takes the last places on the map.</summary>
    private bool HasRoom => FreeSlots > Alive.Length / 8;

    // ---- A snare in the water ----

    /// <summary>Leaves what it lays behind its stern. False: there is no water for it.</summary>
    private bool LaySnare(int i, UnitType snare)
    {
        int far = TypeOf(i).Reach + snare.Reach + 1000, cell = Map.CellAt(X[i] - (int)((long)FaceX[i] * far / 1000), Y[i] - (int)((long)FaceY[i] * far / 1000));
        if (!HasRoom || !Map.InGrid(cell) || Map.IsClosed(snare.Mover, cell, Tick)) return false;
        for (int other = 0; other < Count; other++) if (Alive[other] && Type[other] == snare.Index && Team[other] == Team[i] && FarFrom(other, Map.CentreX(cell), Map.CentreY(cell), 14_000) < 14_000) return false; // one is here already
        int up = Add(snare.Index, Player[i], cell, quietly: true);
        if (up < 0) return false;
        Stances[up] = Stance.HoldGround;
        Note(EventKind.Raised, i, up);
        return true;
    }
}
