namespace TidebreakWars.Rules;

/// <summary>A place where brine-fire comes out of the seabed: whoever holds it earns by it.</summary>
/// <param name="X">The middle in mm. The cell is the one where units are sent.</param>
public sealed record Vent(string Name, int Cell, int X, int Y);

/// <summary>
/// A test map in the style of Saltmarsh Crossing: two plateaus, flats and a sandbar
/// between them, and a deep basin for each side. It is the same when turned 180 degrees.
/// </summary>
public sealed class Map
{
    public const int Width = 224, Height = 200, CellSize = 2000; // cells, cells, mm
    public const int Cells = Width * Height;
    public const int WadeDepth = 1200, ShipDraft = 1100, MaxStep = 1400; // mm
    public const string Name = "Saltmarsh Crossing";
    private const int Never = -1, Always = -2;
    private static readonly int[] Pace = [325, 650, 400]; // mm per tick: the speed that the retreat times below count with, for each mover

    public readonly int[] Ground = new int[Cells]; // height in mm
    /// <summary>In this order, and turned round in the opposite order, so vent n of one side is vent Length - 1 - n of the other.</summary>
    public readonly Vent[] Vents;
    // Where they lie when nobody gives a seed: in the crowd test and in most rule tests.
    private static readonly Vent[] _fixed = [At("West Vent", 42, 96), new("Middle Vent", 99 * Width + 111, Width * CellSize / 2, Height * CellSize / 2), At("East Vent", Width - 1 - 42, Height - 1 - 96)];

    // For each mover: the part of the tide cycle in which a cell is closed.
    private readonly int[][] _closedFrom = [new int[Cells], new int[Cells], new int[Cells], new int[Cells]];
    private readonly int[][] _closedTo = [new int[Cells], new int[Cells], new int[Cells], new int[Cells]];
    private readonly bool[] _blocked = new bool[Cells]; // under a building
    private readonly int[][] _region = [new int[Cells], new int[Cells], new int[Cells]];
    // For each mover: the neighbours that can be entered from a cell, one bit each, row by row.
    private readonly byte[][] _steps = [new byte[Cells], new byte[Cells], new byte[Cells]];
    private readonly int[][] _retreat = new int[6][]; // for each team and mover

    /// <param name="seed">Decides where the vents lie.</param>
    public Map(ulong? seed = null)
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                Ground[y * Width + x] = Shape(x, y);
        for (int m = 0; m < 4; m++) FindClosedTimes((Mover)m);
        for (int m = 0; m < 3; m++) FindRegions((Mover)m);
        for (int m = 0; m < 3; m++) for (int cell = 0; cell < Cells; cell++) FindSteps((Mover)m, cell);
        for (int team = 0; team < 2; team++)
            for (int m = 0; m < 3; m++) FindRetreatTimes(team, (Mover)m);
        Vents = seed is { } match ? new Places(this, match).Vents() : _fixed;
    }

    // The middle vent lies exactly between the bases, on the corner of four cells. The others lie in the middle of one.
    private static Vent At(string name, int x, int y) => new(name, y * Width + x, CentreX(y * Width + x), CentreY(y * Width + x));

    public static int CellAt(int x, int y) =>
        Math.Clamp(y / CellSize, 0, Height - 1) * Width + Math.Clamp(x / CellSize, 0, Width - 1);

    public static int CentreX(int cell) => cell % Width * CellSize + CellSize / 2;
    public static int CentreY(int cell) => cell / Width * CellSize + CellSize / 2;

    public bool IsClosed(Mover mover, int cell, int tick)
    {
        int from = _closedFrom[(int)mover][cell];
        if (from < 0) return from == Always;
        int to = _closedTo[(int)mover][cell], t = tick % Tide.Cycle;
        return from < to ? t >= from && t < to : t >= from || t < to;
    }

    public bool NeverCloses(Mover mover, int cell) => _closedFrom[(int)mover][cell] == Never;
    public bool EverOpen(Mover mover, int cell) => _closedFrom[(int)mover][cell] != Always;

    /// <summary>Ticks until an open cell closes.</summary>
    public int UntilClosed(Mover mover, int cell, int tick)
    {
        int from = _closedFrom[(int)mover][cell];
        return from < 0 ? int.MaxValue : (from - tick % Tide.Cycle + Tide.Cycle) % Tide.Cycle;
    }

    /// <summary>Ticks until a closed cell opens.</summary>
    public int UntilOpen(Mover mover, int cell, int tick) =>
        (_closedTo[(int)mover][cell] - tick % Tide.Cycle + Tide.Cycle) % Tide.Cycle;

    /// <summary>Cells with the same number can reach each other at some point in the cycle.</summary>
    public int Region(Mover mover, int cell) => _region[(int)mover][cell];

    /// <summary>Level ground where units may stop. Ramps stay clear, so nobody blocks the way up.</summary>
    public bool CanPark(Mover mover, int cell)
    {
        if (_blocked[cell]) return false;
        if (mover == Mover.Ship) return true;
        int x = cell % Width, y = cell / Width;
        return x > 0 && x < Width - 1 && y > 0 && y < Height - 1 &&
            Math.Abs(Ground[cell + 1] - Ground[cell - 1]) < 450 && Math.Abs(Ground[cell + Width] - Ground[cell - Width]) < 450;
    }

    /// <summary>A place to sit out the whole tide cycle. The enemy's base does not count.</summary>
    public bool IsSafe(int team, Mover mover, int cell) =>
        NeverCloses(mover, cell) && CanPark(mover, cell) && !InBase(1 - team, cell, 14);

    /// <summary>The middle of a team's plateau, or of its basin for ships.</summary>
    public static int Home(int team, Mover mover)
    {
        int cell = mover == Mover.Ship ? 44 * Width + 172 : 45 * Width + 50;
        return team == 0 ? cell : Cells - 1 - cell;
    }

    /// <summary>Whether a cell lies on a team's plateau or in its basin, with some extra cells around them.</summary>
    public static bool InBase(int team, int cell, int extra = 0)
    {
        if (team == 1) cell = Cells - 1 - cell;
        int x = cell % Width, y = cell / Width;
        return Distance(x, y, 50, 45) <= 40 + extra || Distance(x, y, 172, 44) <= 40 + extra;
    }

    /// <summary>Ticks a unit with this speed needs from here to the nearest safe place, on open ground.</summary>
    public int RetreatTime(int team, Mover mover, int speed, int cell)
    {
        int time = _retreat[team * 3 + (int)mover][cell];
        return time == int.MaxValue ? time : (int)((long)time * Pace[(int)mover] / speed);
    }

    /// <summary>Whether the ground lets a mover step between two neighbouring cells. Ships ignore slope. Nobody drives into a building, but out of one.</summary>
    public bool CanStep(Mover mover, int a, int b) =>
        (!_blocked[b] || _blocked[a]) && (mover == Mover.Ship || Math.Abs(Ground[a] - Ground[b]) <= MaxStep);

    public bool IsBlocked(int cell) => _blocked[cell];

    /// <summary>
    /// The cells under a building with its middle at a cell. A cell off the map is left out, so a building near the edge
    /// covers fewer than Wide x Deep.
    /// </summary>
    public static IEnumerable<int> Under(UnitType building, int cell)
    {
        int left = cell % Width - building.Wide / 2, top = cell / Width - building.Deep / 2;
        for (int y = Math.Max(0, top); y < Math.Min(Height, top + building.Deep); y++)
            for (int x = Math.Max(0, left); x < Math.Min(Width, left + building.Wide); x++) yield return y * Width + x;
    }

    /// <summary>
    /// Closes the cells under a building for everything that drives or sails, or opens them again. Regions and retreat
    /// times stay as they are: they were measured without buildings.
    /// </summary>
    internal void Block(UnitType building, int cell, bool on)
    {
        foreach (int under in Under(building, cell)) _blocked[under] = on;
        // The steps of the cells around it change too.
        int left = cell % Width - building.Wide / 2 - 1, top = cell / Width - building.Deep / 2 - 1;
        for (int y = Math.Max(0, top); y < Math.Min(Height, top + building.Deep + 2); y++)
            for (int x = Math.Max(0, left); x < Math.Min(Width, left + building.Wide + 2); x++)
                for (int mover = 0; mover < 3; mover++) FindSteps((Mover)mover, y * Width + x);
    }

    /// <summary>
    /// The neighbours a unit can drive to from a cell at some time in the tide cycle. Bit 0 is the one above on the left,
    /// bit 7 the one below on the right. Nobody cuts across the corner of a cliff.
    /// </summary>
    public int StepsFrom(Mover mover, int cell) => _steps[(int)mover][cell];

    private void FindSteps(Mover mover, int cell)
    {
        int x = cell % Width, y = cell / Width, steps = 0, bit = 1;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx | dy) == 0) continue;
                int nx = x + dx, ny = y + dy, next = ny * Width + nx, sideA = y * Width + nx, sideB = ny * Width + x;
                if ((uint)nx < Width && (uint)ny < Height && EverOpen(mover, next) && CanStep(mover, cell, next) &&
                    (dx == 0 || dy == 0 || CanStep(mover, cell, sideA) && CanStep(mover, cell, sideB) && CanStep(mover, sideA, next) && CanStep(mover, sideB, next))) steps |= bit;
                bit <<= 1;
            }
        _steps[(int)mover][cell] = (byte)steps;
    }

    private static int Shape(int x, int y)
    {
        // Use the half of the map that holds the south-west base, so both sides are equal.
        if (y > Height - 1 - y || (y == Height - 1 - y && x > Width / 2)) { x = Width - 1 - x; y = Height - 1 - y; }
        int bump = (x * 7919 + y * 104729 + x * y * 31) % 200;
        int flats = 400 + bump;

        int baseDistance = Distance(x, y, 50, 45);
        if (baseDistance <= 40) return 7000 + bump;
        // Two ramps, 34 m wide, one towards each front.
        int east = Math.Abs(y - 45) <= 8 && x > 50 ? x - 90 : -1, south = Math.Abs(x - 50) <= 8 && y > 45 ? y - 85 : -1;
        int down = Math.Max(east, south);
        if (down is >= 0 and <= 14) return 7000 - down * 5400 / 14 + bump / 4;
        if (baseDistance <= 57) return 1600 + bump / 2;

        int basinDistance = Distance(x, y, 172, 44);
        if (basinDistance <= 38) return -4500 + bump;
        if (basinDistance <= 50) return -4500 + (basinDistance - 38) * 400 + bump;

        // The sandbar: a higher ridge through the middle.
        int ridge = Math.Abs((x - Width / 2) * 3 - (y - Height / 2) * 4) / 5;
        return ridge < 9 ? flats + 400 - ridge * 40 : flats;
    }

    private static int Distance(int x, int y, int cx, int cy) =>
        Numbers.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));

    private void FindClosedTimes(Mover mover)
    {
        var known = new Dictionary<int, (int From, int To)>();
        for (int cell = 0; cell < Cells; cell++)
        {
            if (mover is Mover.Hover or Mover.Fixed) { _closedFrom[(int)mover][cell] = Never; continue; }
            if (!known.TryGetValue(Ground[cell], out var time))
            {
                time = ClosedTime(mover, Ground[cell]);
                known[Ground[cell]] = time;
            }
            _closedFrom[(int)mover][cell] = time.From;
            _closedTo[(int)mover][cell] = time.To;
        }
    }

    private static (int, int) ClosedTime(Mover mover, int ground)
    {
        bool Closed(int tick) => mover == Mover.Ship
            ? Tide.Level(tick) - ground < ShipDraft
            : Tide.Level(tick) - ground > WadeDepth;
        int from = -1, to = -1;
        for (int t = 0; t < Tide.Cycle; t++)
        {
            bool now = Closed(t), before = Closed((t + Tide.Cycle - 1) % Tide.Cycle);
            if (now && !before) from = t;
            if (!now && before) to = t;
        }
        return from >= 0 ? (from, to) : (Closed(0) ? Always : Never, 0);
    }

    private void FindRegions(Mover mover)
    {
        int[] region = _region[(int)mover];
        var queue = new Queue<int>();
        int next = 0;
        for (int start = 0; start < Cells; start++)
        {
            if (region[start] != 0 || !EverOpen(mover, start)) continue;
            region[start] = ++next;
            queue.Enqueue(start);
            while (queue.TryDequeue(out int cell))
            {
                int x = cell % Width, y = cell / Width;
                if (x > 0) Visit(cell, cell - 1);
                if (x < Width - 1) Visit(cell, cell + 1);
                if (y > 0) Visit(cell, cell - Width);
                if (y < Height - 1) Visit(cell, cell + Width);
            }
            void Visit(int from, int to)
            {
                if (region[to] != 0 || !EverOpen(mover, to) || !CanStep(mover, from, to)) return;
                region[to] = next;
                queue.Enqueue(to);
            }
        }
    }

    private void FindRetreatTimes(int team, Mover mover)
    {
        int[] time = _retreat[team * 3 + (int)mover] = new int[Cells];
        int speed = Pace[(int)mover] * (mover == Mover.Land ? 9 : 10) / 10;
        var queue = new PriorityQueue<int, (int, int)>();
        for (int cell = 0; cell < Cells; cell++)
        {
            time[cell] = IsSafe(team, mover, cell) ? 0 : int.MaxValue;
            if (time[cell] == 0) queue.Enqueue(cell, (0, cell));
        }
        while (queue.TryDequeue(out int cell, out var cost))
        {
            if (cost.Item1 != time[cell]) continue;
            int x = cell % Width, y = cell / Width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx | dy) == 0 || (uint)nx >= Width || (uint)ny >= Height) continue;
                    int next = ny * Width + nx, arrive = time[cell] + (dx != 0 && dy != 0 ? 2828 : 2000) / speed + 1;
                    if (arrive >= time[next] || !EverOpen(mover, next) || !CanStep(mover, next, cell)) continue;
                    time[next] = arrive;
                    queue.Enqueue(next, (arrive, next));
                }
        }
    }
}
