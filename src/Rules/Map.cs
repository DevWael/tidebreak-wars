namespace TidebreakWars.Rules;

/// <summary>A place where brine-fire comes out of the seabed: whoever holds it earns by it.</summary>
/// <param name="X">The middle in mm. The cell is the one where units are sent.</param>
public sealed record Vent(string Name, int Cell, int X, int Y);

/// <summary>
/// The ground of a match, from a file of data/maps: heights, kinds of ground, start places, vents and salvage. The grid is
/// as large as the largest map. A smaller one lies in its north-west corner, and the rest of the grid is closed to everybody.
/// </summary>
public sealed partial class Map
{
    public const int Width = 320, Height = 288, CellSize = 2000; // cells, cells, mm
    public const int Cells = Width * Height;
    public const int WadeDepth = 1200, ShipDraft = 1100, MaxStep = 1400; // mm
    /// <summary>The first natural map, for both kinds of match.</summary>
    public const string WaddenSea = "Wadden Sea";
    /// <summary>Two plain maps for tests, the same when turned half around. Practice has three vents, PracticeBases has a harbour for each side.</summary>
    public const string Practice = "Practice", PracticeBases = "Practice with bases";
    private const int Never = -1, Always = -2, Nowhere = -20_000;
    private static readonly int[] Pace = [325, 650, 400]; // mm per tick: the speed that the retreat times below count with, for each mover

    public readonly MapPlan Plan;
    /// <summary>The size of this map in cells.</summary>
    public readonly int Wide, High;
    public readonly int[] Ground = new int[Cells]; // height in mm
    /// <summary>What land units stand on: the ground, or the ice above it. In mm.</summary>
    public readonly int[] Floor = new int[Cells];
    /// <summary>Sea ice lies this high above the line of the Ebb.</summary>
    public const int IceTop = 200;
    /// <summary>The sea freezes when the Ebb begins. It breaks up this many ticks into the tide, when the rising water has lifted it by half a metre.</summary>
    public const int IceBreaks = Tide.RisingAt + 10 * Tide.TicksPerSecond;
    /// <summary>The kind of ground of each cell, a number in GroundKind.All.</summary>
    public readonly byte[] Kind = new byte[Cells];
    /// <summary>In this order, and for the other side in the opposite order: vent n of one side is vent Length - 1 - n of the other.</summary>
    public readonly Vent[] Vents;
    /// <summary>Where the sea leaves salvage: on the flats, dry at Ebb. In the same mirrored order as the vents.</summary>
    public readonly int[] Salvage;
    public string Title => Plan.Title;

    // For each mover: the part of the tide cycle in which a cell is closed.
    private readonly int[][] _closedFrom = [new int[Cells], new int[Cells], new int[Cells], new int[Cells]];
    private readonly int[][] _closedTo = [new int[Cells], new int[Cells], new int[Cells], new int[Cells]];
    private readonly bool[] _blocked = new bool[Cells]; // under a building
    private readonly byte[] _tight = new byte[Cells];   // how many buildings are less than a cell away: no room for a tank to pass
    private readonly bool[] _ramp = new bool[Cells];
    private readonly int[][] _region = [new int[Cells], new int[Cells], new int[Cells]];
    // For each mover: the neighbours that can be entered from a cell, one bit each, row by row.
    private readonly byte[][] _steps = [new byte[Cells], new byte[Cells], new byte[Cells]];
    private readonly int[][] _retreat = new int[6][]; // for each team and mover

    /// <param name="seed">Decides where vents and salvage lie. Without it they are always in the same places, for tests.</param>
    /// <param name="mode">In a race for vents all vents lie on the seabed. With bases each side has some at home.</param>
    public Map(string name = Practice, ulong? seed = null, MatchMode mode = MatchMode.Bases)
    {
        Plan = MapFile.Plan(name);
        (Wide, High, short[] ground, byte[] kind) = MapFile.Read(Plan.Id);
        Array.Fill(Ground, Nowhere);
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++) (Ground[y * Width + x], Kind[y * Width + x]) = (ground[y * Wide + x], kind[y * Wide + x]);
        int ice = Array.FindIndex(GroundKind.All, g => g.Id == "ice");
        for (int cell = 0; cell < Cells; cell++)
        {
            _ice[cell] = Has(cell) && Kind[cell] == ice;
            Floor[cell] = _ice[cell] ? IceTop : Ground[cell];
            HasIce |= _ice[cell];
        }
        for (int tread = 0; tread < 4; tread++) _speed[tread] = [.. GroundKind.All.Select(g => g.Speed[tread])];
        _home = [.. Plan.Starts.SelectMany(s => (int[])[Place(s.Land), Place(s.Sea)])];
        for (int m = 0; m < 4; m++) FindClosedTimes((Mover)m);
        for (int m = 0; m < 3; m++) FindRegions((Mover)m);
        for (int m = 0; m < 3; m++) for (int cell = 0; cell < Cells; cell++) FindSteps((Mover)m, cell);
        for (int cell = 0; cell < Cells; cell++) _ramp[cell] = IsSlope(cell);
        for (int team = 0; team < 2; team++)
            for (int m = 0; m < 3; m++) FindRetreatTimes(team, (Mover)m);
        Salvage = Pairs(Plan.Salvage, seed + 1).Select(p => Place(p)).ToArray();
        Vents = seed is { } match && mode == MatchMode.Vents ? new Places(this, match).Vents() : PlannedVents(seed);
    }

    private readonly bool[] _ice = new bool[Cells];
    /// <summary>Whether the sea freezes on this map.</summary>
    public bool HasIce { get; private set; }
    /// <summary>Sea that freezes at every Ebb.</summary>
    public bool IsIce(int cell) => _ice[cell];
    /// <summary>The ice carries everybody now, and holds ships fast.</summary>
    public bool IsFrozen(int cell, int tick) => _ice[cell] && tick % Tide.Cycle < IceBreaks;
    /// <summary>Who stands here is only seen from near.</summary>
    public bool Hides(int cell) => GroundKind.All[Kind[cell]].Tall > 0;

    private readonly int[] _home;               // for each side: the cell of its base and of its fleet
    private readonly int[][] _speed = new int[4][]; // for each tread and kind of ground, in percent

    private static int Place(int[] mm) => CellAt(mm[0], mm[1]);

    /// <summary>The places the seed chooses, those of side 0 first and those of side 1 in the opposite order.</summary>
    private static List<int[]> Pairs(IEnumerable<int[][][]> groups, ulong? seed)
    {
        var dice = new Random64((seed ?? 0) * 0x9E3779B97F4A7C15UL + 1703);
        for (int n = 0; n < 8; n++) dice.Next(2);
        var chosen = groups.Select(g => g[seed == null ? 0 : dice.Next(g.Length)]).ToList();
        return [.. chosen.Select(p => p[0]), .. chosen.AsEnumerable().Reverse().Where(p => p.Length > 1).Select(p => p[1])];
    }

    private Vent[] PlannedVents(ulong? seed)
    {
        List<int[]> places = Pairs(Plan.Vents.Select(v => v.Places), seed);
        string[] names = [.. Plan.Vents.Select(v => v.Names[0]), .. Plan.Vents.Reverse().Where(v => v.Names.Length > 1).Select(v => v.Names[1])];
        return [.. places.Select((p, n) => new Vent(names[n], n < Plan.Vents.Length && Plan.Vents[n].Cell is { } cell ? cell[1] * Width + cell[0] : Place(p), p[0], p[1]))];
    }

    /// <summary>Whether a cell belongs to this map and not only to the grid.</summary>
    public bool Has(int cell) => cell % Width < Wide && cell / Width < High;

    /// <summary>The same place as the other side sees it: the map turned half around. On natural land it is only about the same.</summary>
    public int Mirror(int cell) => (High - 1 - cell / Width) * Width + Wide - 1 - cell % Width;

    /// <summary>The cell a side sends its units to for a vent. When a vent lies between four cells each side aims for the one on its own side.</summary>
    public int VentCell(int side, int vent) => side == 0 || !Plan.Mirror ? Vents[vent].Cell : Mirror(Vents[Vents.Length - 1 - vent].Cell);

    /// <summary>How fast something drives on dry ground here, in percent of its best.</summary>
    public int SpeedAt(Tread tread, int cell) => tread < Tread.Keel ? _speed[(int)tread][Kind[cell]] : 100;

    public GroundKind KindAt(int cell) => GroundKind.All[Kind[cell]];

    /// <summary>Where new units and turrets go: the side of the base towards the enemy.</summary>
    public int Front(int team) => Place(Plan.Starts[team].Front);
    /// <summary>The middle of the water where a yard fits.</summary>
    public int Harbour(int team) => Place(Plan.Starts[team].Harbour);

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
        return mover == Mover.Ship || IsLevel(cell);
    }

    private bool IsLevel(int cell)
    {
        int x = cell % Width, y = cell / Width;
        return x > 0 && x < Wide - 1 && y > 0 && y < High - 1 &&
            Math.Abs(Floor[cell + 1] - Floor[cell - 1]) < 450 && Math.Abs(Floor[cell + Width] - Floor[cell - Width]) < 450;
    }

    /// <summary>A place to sit out the whole tide cycle. The enemy's base does not count.</summary>
    public bool IsSafe(int team, Mover mover, int cell) => NeverCloses(mover, cell) && CanPark(mover, cell) && !InBase(1 - team, cell, 14);

    /// <summary>The middle of a side's base, or of its harbour for ships.</summary>
    public int Home(int team, Mover mover) => _home[team * 2 + (mover == Mover.Ship ? 1 : 0)];

    /// <summary>Whether a cell belongs to a side's base or harbour, with some extra cells around them.</summary>
    public bool InBase(int team, int cell, int extra = 0)
    {
        StartPlace start = Plan.Starts[team];
        return Apart(cell, _home[team * 2]) <= start.LandReach + extra || Apart(cell, _home[team * 2 + 1]) <= start.SeaReach + extra;
    }

    private static int Apart(int a, int b)
    {
        int x = a % Width - b % Width, y = a / Width - b / Width;
        return Numbers.Sqrt(x * x + y * y);
    }

    /// <summary>Ticks a unit with this speed needs from here to the nearest safe place, on open ground.</summary>
    public int RetreatTime(int team, Mover mover, int speed, int cell)
    {
        int time = _retreat[team * 3 + (int)mover][cell];
        return time == int.MaxValue ? time : (int)((long)time * Pace[(int)mover] / speed);
    }

    /// <summary>Whether the ground lets a mover step between two neighbouring cells. Ships ignore slope. Nobody drives into a building, but out of one.</summary>
    public bool CanStep(Mover mover, int a, int b) =>
        (!_blocked[b] || _blocked[a]) && (mover == Mover.Ship || Math.Abs(Floor[a] - Floor[b]) <= MaxStep || HasIce && mover == Mover.Hover && Math.Abs(Math.Max(0, Floor[a]) - Math.Max(0, Floor[b])) <= MaxStep);

    public bool IsBlocked(int cell) => _blocked[cell];

    /// <summary>
    /// The cells under a building with its middle at a cell. A cell off the map is left out, so a building near the edge
    /// covers fewer than Wide x Deep.
    /// </summary>
    /// <param name="extra">Cells more on each side.</param>
    public static IEnumerable<int> Under(UnitType building, int cell, int extra = 0)
    {
        int left = cell % Width - building.Wide / 2 - extra, top = cell / Width - building.Deep / 2 - extra;
        for (int y = Math.Max(0, top); y < Math.Min(Height, top + building.Deep + 2 * extra); y++)
            for (int x = Math.Max(0, left); x < Math.Min(Width, left + building.Wide + 2 * extra); x++) yield return y * Width + x;
    }

    /// <summary>
    /// Closes the cells under a building for everything that drives or sails, or opens them again. Regions and retreat
    /// times stay as they are: they were measured without buildings.
    /// </summary>
    internal void Block(UnitType building, int cell, bool on)
    {
        foreach (int under in Under(building, cell)) _blocked[under] = on;
        foreach (int near in Under(building, cell, 1)) _tight[near] += (byte)(on ? 1 : -1);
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

    private void FindClosedTimes(Mover mover)
    {
        var known = new Dictionary<int, (int From, int To)>();
        for (int cell = 0; cell < Cells; cell++)
        {
            if (!Has(cell)) { _closedFrom[(int)mover][cell] = Always; continue; }
            // Ground that a kind of vehicle cannot use at all, such as a wood for hovercraft.
            if (mover is Mover.Hover && SpeedAt(Tread.Hover, cell) == 0 || mover == Mover.Land && SpeedAt(Tread.Tracks, cell) == 0) { _closedFrom[(int)mover][cell] = Always; continue; }
            if (mover is Mover.Hover or Mover.Fixed) { _closedFrom[(int)mover][cell] = Never; continue; }
            if (_ice[cell] && mover == Mover.Land) { (_closedFrom[(int)mover][cell], _closedTo[(int)mover][cell]) = (IceBreaks, 0); continue; }
            if (!known.TryGetValue(Ground[cell], out var time))
            {
                time = ClosedTime(mover, Ground[cell]);
                known[Ground[cell]] = time;
            }
            if (_ice[cell] && time.From != Always) time = (time.From == Never ? 0 : time.From, Math.Max(time.From == Never ? 0 : time.To, IceBreaks)); // held fast until it breaks
            _closedFrom[(int)mover][cell] = time.From;
            _closedTo[(int)mover][cell] = time.To;
        }
    }

    /// <summary>The part of the cycle in which the water is too deep to drive, or too low to sail. The sea rises once and falls once.</summary>
    private static (int, int) ClosedTime(Mover mover, int ground)
    {
        bool ship = mover == Mover.Ship;
        // The highest water at which the ground is still open to land units, or closed to ships.
        int edge = ground + (ship ? ShipDraft - 1 : WadeDepth);
        if (edge >= Tide.FloodLevel) return (ship ? Always : Never, 0);
        if (edge < 0) return (ship ? Never : Always, 0);
        int over = First(Tide.RisingAt, Tide.FloodAt, t => Tide.Level(t) > edge), under = First(Tide.FallingAt, Tide.Cycle, t => Tide.Level(t) <= edge) % Tide.Cycle;
        return ship ? (under, over) : (over, under);

        static int First(int from, int to, Func<int, bool> reached)
        {
            while (from < to) { int middle = (from + to) / 2; if (reached(middle)) to = middle; else from = middle + 1; }
            return from;
        }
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
        Tread tread = mover == Mover.Land ? Tread.Tracks : mover == Mover.Hover ? Tread.Hover : Tread.Keel;
        var queue = new PriorityQueue<int, (int, int)>();
        for (int cell = 0; cell < Cells; cell++)
        {
            time[cell] = IsSafe(team, mover, cell) ? 0 : int.MaxValue;
            if (time[cell] == 0) queue.Enqueue(cell, (0, cell));
        }
        while (queue.TryDequeue(out int cell, out var cost))
        {
            if (cost.Item1 != time[cell]) continue;
            int x = cell % Width, y = cell / Width, speed = Pace[(int)mover] * SpeedAt(tread, cell) / 100;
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
