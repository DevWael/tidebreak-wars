namespace TidebreakWars.Rules;

// Who starts where. A side is who wins together; a start place is a piece of the map. With two start places they are the
// same: side 0 starts at place 0, and allies share it. With more of them every player has a place of his own.
public sealed partial class Map
{
    private readonly int[] _sideAt;             // the side that has each start place in this match, or -1: nobody does
    // For maps with more than two start places. The ground outside all bases is safe for everybody and is measured once
    // for each lane. A base adds safe ground for its own side only, which matters near it and nowhere else.
    private readonly int[][] _open = new int[Lanes][];
    private readonly Box?[] _own = new Box?[8 * Lanes];

    /// <summary>Times in a part of the map, row by row.</summary>
    private sealed record Box(int Left, int Top, int Wide, int High, int[] Times);

    /// <summary>Says which sides sit at the start places. The world does it before the first unit comes.</summary>
    /// <param name="sides">The side of each player.</param>
    /// <param name="starts">The start place of each player.</param>
    internal void Seat(byte[] sides, int[] starts)
    {
        if (Plan.Starts.Length == 2) return;
        Array.Fill(_sideAt, -1);
        for (int p = 0; p < sides.Length; p++) _sideAt[starts[p]] = sides[p];
    }

    /// <summary>The side that has a start place in this match, or -1.</summary>
    public int SideAt(int start) => _sideAt[start];

    /// <summary>
    /// Whether everything of a start place is turned half around: its base lies in the south and looks north. Whatever has an
    /// order (places around a middle, a block of units, the two halves of a building) begins at its other end then.
    /// </summary>
    public bool IsTurned(int start) => Plan.Starts.Length == 2 ? start == 1 : Plan.Starts[start].Front[1] < Plan.Starts[start].Land[1];

    /// <summary>Whether a cell belongs to the base or the harbour of a start place, with some extra cells around them.</summary>
    public bool IsAtStart(int start, int cell, int extra = 0)
    {
        StartPlace place = Plan.Starts[start];
        return Apart(cell, _home[start * 2]) <= place.LandReach + extra || Apart(cell, _home[start * 2 + 1]) <= place.SeaReach + extra;
    }

    /// <summary>Whether a cell belongs to a base or a harbour of a side, with some extra cells around them.</summary>
    public bool InBase(int team, int cell, int extra = 0)
    {
        for (int start = 0; start < _sideAt.Length; start++) if (_sideAt[start] == team && IsAtStart(start, cell, extra)) return true;
        return false;
    }

    /// <summary>The same for a base of any other side.</summary>
    public bool InEnemyBase(int team, int cell, int extra = 0)
    {
        for (int start = 0; start < _sideAt.Length; start++) if (_sideAt[start] >= 0 && _sideAt[start] != team && IsAtStart(start, cell, extra)) return true;
        return false;
    }

    private void FindRetreatTimes() => Parallel.ForEach(_movers, mover => FindRetreatTimes(mover));

    /// <param name="ring">After a change: the cells whose ground changed, and all around them. Nothing: the first time, everything is measured.</param>
    private void FindRetreatTimes(Mover mover, List<int>? ring = null)
    {
        if (Plan.Starts.Length == 2)
        {
            for (int team = 0; team < 2; team++) FindRetreatTimes(team, mover, ring);
            return;
        }
        int[] open = _open[Lane(mover)] ??= new int[Cells];
        bool[] safe = System.Buffers.ArrayPool<bool>.Shared.Rent(Cells);
        for (int cell = 0; cell < Cells; cell++) safe[cell] = IsSafeGround(mover, cell);
        if (mover != Mover.Foot) for (int start = 0; start < _sideAt.Length; start++) foreach (int cell in Around(start)) safe[cell] = false;
        List<int>? changed = ring == null ? null : [];
        Measure(mover, open, safe, ring, changed);
        System.Buffers.ArrayPool<bool>.Shared.Return(safe);
        if (mover == Mover.Foot) return; // soldiers in trouble are asked about like tanks, see Shore, and this is only for those who swim where no tank gets
        int[]? own = null;
        List<int> touched = []; // cells that got a time while a base was measured
        for (int start = 0; start < _sideAt.Length; start++)
        {
            ref Box? now = ref _own[start * Lanes + Lane(mover)];
            if (changed != null && !_basesAreOld && !Concerns(changed, now, start)) continue;
            if (own == null) Array.Fill(own = System.Buffers.ArrayPool<int>.Shared.Rent(Cells), int.MaxValue);
            touched.Clear();
            foreach (int cell in Around(start)) if (IsSafeGround(mover, cell)) { own[cell] = 0; touched.Add(cell); }
            Spread(mover, own, open, touched);
            int left = Width, top = Height, right = -1, bottom = -1;
            foreach (int cell in touched)
            {
                (left, right) = (Math.Min(left, cell % Width), Math.Max(right, cell % Width));
                (top, bottom) = (Math.Min(top, cell / Width), Math.Max(bottom, cell / Width));
            }
            now = null;
            if (right < 0) continue;
            var box = new Box(left, top, right - left + 1, bottom - top + 1, new int[(right - left + 1) * (bottom - top + 1)]);
            for (int y = 0; y < box.High; y++) Array.Copy(own, (top + y) * Width + left, box.Times, y * box.Wide, box.Wide);
            now = box;
            foreach (int cell in touched) own[cell] = int.MaxValue;
        }
        if (own != null) System.Buffers.ArrayPool<int>.Shared.Return(own);

        // Whether something changed on the ground from which this base is near, or beside it, or a place in the base itself is safe now or not any more.
        bool Concerns(List<int> changed, Box? box, int start)
        {
            foreach (int cell in Around(start)) if (IsSafeGround(mover, cell) != (TimeIn(box, cell) == 0)) return true;
            if (box != null) foreach (int cell in changed) if ((uint)(cell % Width - box.Left + 1) < (uint)box.Wide + 2 && (uint)(cell / Width - box.Top + 1) < (uint)box.High + 2) return true;
            return false;
        }

        int TimeIn(Box? box, int cell) => box != null && (uint)(cell % Width - box.Left) < (uint)box.Wide && (uint)(cell / Width - box.Top) < (uint)box.High ? box.Times[(cell / Width - box.Top) * box.Wide + cell % Width - box.Left] : int.MaxValue;

        // All cells that belong to a start place.
        IEnumerable<int> Around(int start)
        {
            StartPlace place = Plan.Starts[start];
            for (int part = 0; part < 2; part++)
            {
                const int near = 14;
                int middle = _home[start * 2 + part], reach = (part == 0 ? place.LandReach : place.SeaReach) + near + 1;
                for (int y = Math.Max(0, middle / Width - reach); y <= Math.Min(Height - 1, middle / Width + reach); y++)
                    for (int x = Math.Max(0, middle % Width - reach); x <= Math.Min(Width - 1, middle % Width + reach); x++)
                        if (Apart(y * Width + x, middle) < reach) yield return y * Width + x;
            }
        }
    }

    private bool IsSafeGround(Mover mover, int cell) => NeverCloses(Shore(mover), cell) && CanPark(mover, cell);

    private int RetreatAmongMany(int team, Mover mover, int cell)
    {
        int lane = mover == Mover.Air ? 1 : Lane(mover), time = _open[lane][cell], x = cell % Width, y = cell / Width;
        for (int start = 0; start < _sideAt.Length; start++)
            if ((_sideAt[start] == team || _sideAt[start] < 0) && _own[start * Lanes + lane] is { } box && (uint)(x - box.Left) < (uint)box.Wide && (uint)(y - box.Top) < (uint)box.High)
                time = Math.Min(time, box.Times[(y - box.Top) * box.Wide + x - box.Left]);
        return time;
    }
}
