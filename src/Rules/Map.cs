namespace TidebreakWars.Rules;

/// <summary>A place where brine-fire comes out of the seabed: whoever holds it earns by it.</summary>
/// <param name="X">The middle in mm. The cell is the one where units are sent.</param>
/// <param name="Start">The start place it belongs to, on a map with more than two of them; -1 when it is nobody's.</param>
public sealed record Vent(string Name, int Cell, int X, int Y, int Start = -1);

/// <summary>
/// The ground of a match, from a file of data/maps: heights, kinds of ground, start places, vents and salvage. The grid is
/// as large as the map, but never smaller than 320 x 288 cells. A smaller map lies in its north-west corner, and the rest of
/// the grid is closed to everybody. So a match on one of the first maps still has the numbers for its cells that it always had.
/// </summary>
public sealed partial class Map
{
    public const int CellSize = 2000; // mm
    private const int LeastWidth = 320, LeastHeight = 288;
    /// <summary>The largest map: 2 km x 2 km.</summary>
    public const int MostWide = 1024, MostHigh = 1024;
    /// <summary>The size of the grid in cells. A cell is y * Width + x.</summary>
    public readonly int Width, Height, Cells;
    public const int WadeDepth = 1200, ShipDraft = 1100, MaxStep = 1400; // mm
    /// <summary>The first natural map, for both kinds of match.</summary>
    public const string WaddenSea = "Wadden Sea";
    /// <summary>Two plain maps for tests, the same when turned half around. Practice has three vents, PracticeBases has a harbour for each side.</summary>
    public const string Practice = "Practice", PracticeBases = "Practice with bases";
    /// <summary>A plain map of the largest size with eight start places, for tests.</summary>
    public const string PracticeEight = "Practice for eight";
    private const int Never = -1, Always = -2, Nowhere = -20_000;
    private static readonly int[] Pace = [325, 650, 400]; // mm per tick: the speed that the retreat times below count with, for each mover

    public readonly MapPlan Plan;
    /// <summary>The tide of the match on this map.</summary>
    public readonly SeaClock Clock;
    /// <summary>The size of this map in cells.</summary>
    public readonly int Wide, High;
    public readonly int[] Ground; // height in mm
    /// <summary>What land units stand on: the ground, or the ice above it. In mm.</summary>
    public readonly int[] Floor;
    /// <summary>Sea ice lies this high above the line of the Ebb.</summary>
    public const int IceTop = 200;
    /// <summary>The sea freezes when the Ebb begins. It breaks up this many ticks into the tide, when the rising water has lifted it by half a metre.</summary>
    public const int IceBreaks = Tide.RisingAt + 10 * Tide.TicksPerSecond;
    /// <summary>The kind of ground of each cell, a number in GroundKind.All.</summary>
    public readonly byte[] Kind;
    /// <summary>
    /// On a map with two start places in this order, and for the other side in the opposite order: vent n of one side is vent
    /// Length - 1 - n of the other. With more start places in the order of the file, and Vent.Start says whose it is.
    /// </summary>
    public readonly Vent[] Vents;
    /// <summary>Where the sea leaves salvage: on the flats, dry at Ebb. In the same mirrored order as the vents.</summary>
    public readonly int[] Salvage;
    public string Title => Plan.Title;

    // For each mover: the part of the tide cycle in which a cell is closed.
    private readonly int[][] _closedFrom;
    private readonly int[][] _closedTo;
    private readonly bool[] _blocked; // under a building
    private readonly byte[] _tight;   // how many buildings are less than a cell away: no room for a tank to pass
    private readonly bool[] _ramp;
    // The next three have one list for each lane, see Lane.
    private readonly int[][] _region = new int[Lanes][];
    // For each mover: the neighbours that can be entered from a cell, one bit each, row by row.
    private readonly byte[][] _steps = new byte[Lanes][];
    private readonly int[][] _retreat = new int[2 * Lanes][]; // for each side of a map with two start places; Map.Starts.cs has the others
    private readonly bool[][] _barred = new bool[Lanes][]; // ground that this lane cannot use at all, such as a wood for hovercraft

    /// <param name="seed">Decides where vents and salvage lie. Without it they are always in the same places, for tests.</param>
    /// <param name="mode">In a race for vents all vents lie on the seabed. With bases each side has some at home.</param>
    /// <param name="sea">How fast the sea moves.</param>
    public Map(string name = Practice, ulong? seed = null, MatchMode mode = MatchMode.Bases, SeaSpeed sea = SeaSpeed.Normal) : this(Land(name, sea))
    {
        bool race = seed != null && mode == MatchMode.Vents;
        // The ways to the vents of a race are measured at moments of the normal tide. So they are the same, and as fair, at every speed of the sea.
        Vent[]? usual = race && sea != SeaSpeed.Normal ? new Map(name, seed, mode).Vents : null;
        if (Plan.Starts.Length > 2)
        {
            Salvage = [.. Chosen(Plan.Salvage, seed + 1).SelectMany(g => g).Select(Place)];
            Vents = usual ?? Some(ManyVents(seed, race: mode == MatchMode.Vents), mode);
            return;
        }
        Salvage = Pairs(Plan.Salvage, seed + 1).Select(p => Place(p)).ToArray();
        Vents = usual ?? Some(race ? new Places(this, seed!.Value).Vents() : PlannedVents(seed), mode);
    }

    /// <summary>The land without anything that a match puts on it: see Map.Land.cs.</summary>
    private Map(string name, SeaSpeed sea)
    {
        _known = _knownAtEverySpeed = new Known();
        (Vents, Salvage) = ([], []);
        Clock = new SeaClock(sea); // of its own: somebody can hold the sea of one match
        Plan = MapFile.Plan(name);
        (Wide, High, short[] ground, byte[] kind) = MapFile.Read(Plan.Id);
        MapFile.CheckPlaces(Plan, Wide, High);
        (Width, Height) = (Math.Max(LeastWidth, Wide), Math.Max(LeastHeight, High));
        Cells = Width * Height;
        _oneRow = (1L << 40) / Width + 1;
        (Ground, Floor, Kind) = (new int[Cells], new int[Cells], new byte[Cells]);
        (_closedFrom, _closedTo) = ([new int[Cells], new int[Cells], new int[Cells], new int[Cells]], [new int[Cells], new int[Cells], new int[Cells], new int[Cells]]);
        (_blocked, _tight, _ramp, _ice, _quick, _deck, _reached, _road, _wall) = (new bool[Cells], new byte[Cells], new bool[Cells], new bool[Cells], new bool[Cells], new byte[Cells], new int[Cells], new int[Cells], new int[Cells]);
        Array.Fill(Ground, Nowhere);
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++) (Ground[y * Width + x], Kind[y * Width + x]) = (ground[y * Wide + x], kind[y * Wide + x]);
        Bridges = [.. (Plan.Bridges ?? []).Select(b => Bridge.Lay(b, this))];
        for (int n = 0; n < Bridges.Length; n++) foreach (int cell in Bridges[n].Cells) _deck[cell] = (byte)(n + 1);
        int ice = Array.FindIndex(GroundKind.All, g => g.Id == "ice"), quick = Array.FindIndex(GroundKind.All, g => g.Id == "quicksand");
        for (int cell = 0; cell < Cells; cell++)
        {
            _ice[cell] = Has(cell) && Kind[cell] == ice;
            _quick[cell] = Has(cell) && Kind[cell] == quick;
            Floor[cell] = FloorOf(cell);
            HasIce |= _ice[cell];
            HasQuicksand |= _quick[cell];
        }
        for (int tread = 0; tread < 5; tread++) _speed[tread] = [.. GroundKind.All.Select(g => Math.Max(20, g.Speed[tread]))];
        foreach ((int lane, Tread tread) in (ReadOnlySpan<(int, Tread)>)[(0, Tread.Tracks), (1, Tread.Hover), (2, Tread.Keel), (3, Tread.Foot)])
        {
            _barred[lane] = new bool[Cells];
            for (int cell = 0; cell < Cells; cell++) _barred[lane][cell] = Has(cell) && GroundKind.All[Kind[cell]].Speed[(int)tread] == 0;
        }
        _home = [.. Plan.Starts.SelectMany(s => (int[])[Place(s.Land), Place(s.Sea)])];
        for (int m = 0; m < 4; m++) FindClosedTimes((Mover)m);
        bool[] even = FindEven();
        // Each of them writes only into lists of its own, so it does not matter which one is done first.
        Parallel.ForEach(_movers, m =>
        {
            _region[Lane(m)] = new int[Cells];
            _steps[Lane(m)] = new byte[Cells];
            FindRegions(m);
            FindSteps(m, even);
        });
        for (int cell = 0; cell < Cells; cell++) _ramp[cell] = _deck[cell] > 0 || IsSlope(cell);
        Houses = FindHouses(out _houseAt);
        _sideAt = [.. Enumerable.Range(0, Plan.Starts.Length)];
        FindRetreatTimes();
        if (Cells > LeastWidth * LeastHeight) Blocks = new Blocks(this);
    }

    /// <summary>The map in blocks, for ways over a long distance. Only for maps larger than the first ones: there every way is looked for cell by cell.</summary>
    internal readonly Blocks? Blocks;

    private readonly bool[] _ice, _quick;
    /// <summary>Quicksand: who stands still on it sinks.</summary>
    public bool IsQuicksand(int cell) => _quick[cell];
    /// <summary>Whether the sea freezes on this map.</summary>
    public bool HasIce { get; private set; }
    public bool HasQuicksand { get; private set; }
    /// <summary>Sea that freezes at every Ebb.</summary>
    public bool IsIce(int cell) => _ice[cell];
    /// <summary>The ice carries everybody now, and holds ships fast.</summary>
    public bool IsFrozen(int cell, int tick) => _ice[cell] && Clock.At(tick) < IceBreaks || HasRoads && _road[cell] > tick && Clock.Level(tick) > Ground[cell];
    /// <summary>Who stands here is only seen from near.</summary>
    public bool Hides(int cell) => GroundKind.All[Kind[cell]].Tall > 0;
    /// <summary>How much less soldiers suffer here, in percent.</summary>
    public int CoverAt(int cell) => GroundKind.All[Kind[cell]].Cover;
    /// <summary>What land units stand on: the ice, the road of a bridge or the ground.</summary>
    private int FloorOf(int cell) => _ice[cell] ? IceTop : IsDeck(cell) ? Bridges[_deck[cell] - 1].Plan.Deck : Ground[cell];

    private readonly int[] _home;               // for each side: the cell of its base and of its fleet
    private readonly int[][] _speed = new int[5][]; // for each tread and kind of ground, in percent

    private int Place(int[] mm) => CellAt(mm[0], mm[1]);

    /// <summary>The places the seed chooses, those of side 0 first and those of side 1 in the opposite order.</summary>
    private static List<int[]> Pairs(IEnumerable<int[][][]> groups, ulong? seed)
    {
        List<int[][]> chosen = Chosen(groups, seed);
        return [.. chosen.Select(p => p[0]), .. chosen.AsEnumerable().Reverse().Where(p => p.Length > 1).Select(p => p[1])];
    }

    /// <summary>One of the choices of each group.</summary>
    private static List<int[][]> Chosen(IEnumerable<int[][][]> groups, ulong? seed)
    {
        var dice = new Random64((seed ?? 0) * 0x9E3779B97F4A7C15UL + 1703);
        for (int n = 0; n < 8; n++) dice.Next(2);
        return [.. groups.Select(g => g[seed == null ? 0 : dice.Next(g.Length)])];
    }

    /// <summary>
    /// The vents of a map with more than two start places. In a race only those groups count that lie on the seabed, open to
    /// tanks at Ebb and to ships at Flood: everybody has to be able to take each of them, and none may be safe at home.
    /// </summary>
    private Vent[] ManyVents(ulong? seed, bool race)
    {
        List<int[][]> chosen = Chosen(Plan.Vents.Select(v => v.Places), seed);
        var vents = new List<Vent>();
        for (int g = 0; g < chosen.Count; g++)
        {
            bool theirs = chosen[g].Length == Plan.Starts.Length;
            if (race && theirs && !chosen[g].All(IsSeabed)) continue; // for each start place, or for none
            for (int n = 0; n < chosen[g].Length; n++) if (!race || IsSeabed(chosen[g][n])) vents.Add(new Vent(Plan.Vents[g].Names[n], Place(chosen[g][n]), chosen[g][n][0], chosen[g][n][1], theirs ? n : -1));
        }
        return [.. vents];

        bool IsSeabed(int[] p) => !IsClosedAt(Mover.Land, Place(p), 0) && IsClosedAt(Mover.Land, Place(p), Tide.FloodAt) && !IsClosedAt(Mover.Ship, Place(p), Tide.FloodAt);
    }

    private Vent[] PlannedVents(ulong? seed)
    {
        List<int[]> places = Pairs(Plan.Vents.Select(v => v.Places), seed);
        string[] names = [.. Plan.Vents.Select(v => v.Names[0]), .. Plan.Vents.Reverse().Where(v => v.Names.Length > 1).Select(v => v.Names[1])];
        return [.. places.Select((p, n) => new Vent(names[n], n < Plan.Vents.Length && Plan.Vents[n].Cell is { } cell ? cell[1] * Width + cell[0] : Place(p), p[0], p[1]))];
    }

    /// <summary>Whether a cell belongs to this map and not only to the grid.</summary>
    public bool Has(int cell) => cell % Width < Wide && cell / Width < High;

    /// <summary>
    /// The same place as the other side sees it: the map turned half around, or on a map that has the sea along one edge
    /// for both sides (Plan.Facing) with left and right exchanged. On natural land it is only about the same.
    /// </summary>
    public int Mirror(int cell) => (Plan.Facing ? cell / Width : High - 1 - cell / Width) * Width + Wide - 1 - cell % Width;

    /// <summary>
    /// The same for a cell of the whole grid, also beside a smaller map. Whatever looks for a place in an order (first the
    /// nearest, then from one corner on) must do it in this order for the second side, or one side gets the better places.
    /// </summary>
    internal int Opposite(int cell) => Plan.Facing ? cell - cell % Width + Width - 1 - cell % Width : Cells - 1 - cell;

    /// <summary>The direction across the map that a player sees who starts there, when the first one looks south: 1 or -1.</summary>
    internal int South(int start) => !IsTurned(start) || Plan.Facing ? 1 : -1;

    /// <summary>The cell a player who starts there sends his units to for a vent. When a vent lies between four cells each side aims for the one on its own side.</summary>
    public int VentCell(int start, int vent) => start == 0 || !Plan.Mirror ? Vents[vent].Cell : Mirror(Vents[Vents.Length - 1 - vent].Cell);

    /// <summary>How fast something drives on dry ground here, in percent of its best.</summary>
    public int SpeedAt(Tread tread, int cell) => _speed[(int)tread][Kind[cell]];
    /// <summary>Whether something that moves like this can go there at all, if the sea lets it.</summary>
    public bool IsBarred(Mover mover, int cell) => _barred[Lane(mover)][cell];

    public GroundKind KindAt(int cell) => GroundKind.All[Kind[cell]];

    /// <summary>Where new units and turrets go: the side of the base towards the enemy.</summary>
    public int Front(int start) => Place(Plan.Starts[start].Front);
    /// <summary>The middle of the water where a yard fits.</summary>
    public int Harbour(int start) => Place(Plan.Starts[start].Harbour);

    /// <summary>Whose closed times a mover reads. Infantry and aircraft go everywhere where a hovercraft does, as far as the sea is concerned.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static int Sea(Mover mover) => mover is Mover.Foot or Mover.Air ? (int)Mover.Hover : (int)mover;

    private const int Lanes = 4;
    private static readonly Mover[] _movers = [Mover.Land, Mover.Hover, Mover.Ship, Mover.Foot];
    /// <summary>Whose ways a mover takes: land, hover, ship or foot. Aircraft are asked about like soldiers, who get into every wood.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static int Lane(Mover mover) => mover switch { Mover.Land => 0, Mover.Hover => 1, Mover.Ship => 2, _ => 3 };

    /// <summary>The mover whose closed times say where a unit is in trouble: infantry swims, but it does not stay in the water.</summary>
    public static Mover Shore(Mover mover) => mover == Mover.Foot ? Mover.Land : mover;

    public int CellAt(int x, int y) =>
        Math.Clamp(y / CellSize, 0, Height - 1) * Width + Math.Clamp(x / CellSize, 0, Width - 1);

    public int CentreX(int cell) => (cell - RowOf(cell) * Width) * CellSize + CellSize / 2;
    public int CentreY(int cell) => RowOf(cell) * CellSize + CellSize / 2;

    // cell / Width without dividing: it is asked for some hundred thousand times in a tick, and a division takes as long as ten other steps.
    private readonly long _oneRow;
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private int RowOf(int cell) => cell >= 0 ? (int)(cell * _oneRow >> 40) : cell / Width;

    /// <summary>The square of the distance between two cells, in mm.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public long Between(int a, int b)
    {
        long dx = CentreX(a) - CentreX(b), dy = CentreY(a) - CentreY(b);
        return dx * dx + dy * dy;
    }

    /// <summary>Whether a number is a cell of the grid at all. Orders can hold any number.</summary>
    public bool InGrid(int cell) => (uint)cell < (uint)Cells;

    /// <summary>
    /// A building with an even number of cells reaches a cell further to the one side of its middle than to the other. So on
    /// the second side, where everything is turned round, it has to be put this much further to stand on the same ground.
    /// Where only left and right are exchanged (Plan.Facing), north and south stay as they are.
    /// </summary>
    public int ShiftFor(UnitType building, int start) => !IsTurned(start) ? 0 : (building.Wide % 2 == 0 ? 1 : 0) + (building.Deep % 2 == 0 && !Plan.Facing ? Width : 0);

    /// <summary>The middle of a building that is put at a cell, in mm. With an even number of cells it lies between two of them.</summary>
    public int MiddleX(UnitType building, int cell) => CentreX(cell) - (building.Wide % 2 == 0 ? CellSize / 2 : 0);
    public int MiddleY(UnitType building, int cell) => CentreY(cell) - (building.Deep % 2 == 0 ? CellSize / 2 : 0);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public bool IsClosed(Mover mover, int cell, int tick) => IsClosedAt(mover, cell, Clock.At(tick)) && !(HasRoads && mover == Mover.Land && _road[cell] > tick);

    /// <summary>The same at a moment of the normal tide, whatever the sea does in this match.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool IsClosedAt(Mover mover, int cell, int t)
    {
        int from = _closedFrom[Sea(mover)][cell];
        if (from < 0) return from == Always;
        int to = _closedTo[Sea(mover)][cell];
        return from < to ? t >= from && t < to : t >= from || t < to;
    }

    public bool NeverCloses(Mover mover, int cell) => _closedFrom[Sea(mover)][cell] == Never;
    /// <summary>Ground that is land at Ebb and sea at Flood, also when the sea of this match stands still.</summary>
    public bool IsTidal(int cell) => Clock.Still ? !IsDeck(cell) && Ground[cell] >= -WadeDepth && Ground[cell] <= Tide.FloodLevel - ShipDraft : EverOpen(Mover.Land, cell) && EverOpen(Mover.Ship, cell);
    public bool EverOpen(Mover mover, int cell) => _closedFrom[Sea(mover)][cell] != Always;

    /// <summary>Ticks until an open cell closes.</summary>
    public int UntilClosed(Mover mover, int cell, int tick)
    {
        if (HasRoads && mover == Mover.Land && _road[cell] is var melts && melts > tick && IsClosedAt(mover, cell, Clock.At(melts))) return melts - tick;
        int from = _closedFrom[Sea(mover)][cell];
        return from < 0 ? int.MaxValue : Clock.Until(from, tick);
    }

    /// <summary>Ticks until a closed cell opens.</summary>
    public int UntilOpen(Mover mover, int cell, int tick) =>
        Clock.Until(_closedTo[Sea(mover)][cell], tick);

    /// <summary>Cells with the same number can reach each other at some point in the cycle.</summary>
    public int Region(Mover mover, int cell) => _region[Lane(mover)][cell];

    private readonly List<int>[] _regionSize = [[], [], [], []]; // for each lane and region: how many cells it has

    /// <summary>Whether a step leads to a smaller piece of ground from which no way leads back, such as a ledge between two cliffs.</summary>
    public bool LeadsNowhere(Mover mover, int from, int to)
    {
        int here = Region(mover, from), there = Region(mover, to);
        return here != there && here != 0 && there != 0 && _regionSize[Lane(mover)][there] < _regionSize[Lane(mover)][here];
    }

    /// <summary>Level ground where units may stop. Ramps stay clear, so nobody blocks the way up.</summary>
    public bool CanPark(Mover mover, int cell)
    {
        if (_blocked[cell] || _wall[cell] != 0 || _barred[Lane(mover)][cell] || _deck[cell] > 0 && mover != Mover.Ship) return false; // bridges stay clear
        if (_quick[cell] && (mover is Mover.Land or Mover.Foot)) return false;
        return mover == Mover.Ship || IsLevel(cell);
    }

    private bool IsLevel(int cell)
    {
        int x = cell % Width, y = cell / Width;
        return x > 0 && x < Wide - 1 && y > 0 && y < High - 1 &&
            Math.Abs(Floor[cell + 1] - Floor[cell - 1]) < 450 && Math.Abs(Floor[cell + Width] - Floor[cell - Width]) < 450;
    }

    /// <summary>A place to sit out the whole tide cycle. The enemy's base does not count.</summary>
    public bool IsSafe(int team, Mover mover, int cell) => NeverCloses(Shore(mover), cell) && CanPark(mover, cell) && !InEnemyBase(team, cell, 14);

    /// <summary>The middle of the base at a start place, or of its harbour for ships.</summary>
    public int Home(int start, Mover mover) => _home[start * 2 + (mover == Mover.Ship ? 1 : 0)];

    private int Apart(int a, int b)
    {
        int x = a % Width - b % Width, y = a / Width - b / Width;
        return Numbers.Sqrt(x * x + y * y);
    }

    /// <summary>Ticks a unit with this speed needs from here to the nearest safe place, on open ground.</summary>
    public int RetreatTime(int team, Mover mover, int speed, int cell)
    {
        // Soldiers count like tanks, so that they leave in time. Where no tank ever comes ashore, they swim.
        Mover first = Shore(mover);
        int time = Time(first);
        if (time == int.MaxValue && first != mover) (time, first) = (Time(mover), mover);
        return time == int.MaxValue ? time : (int)((long)time * Pace[Sea(first)] / speed);

        int Time(Mover who) => Plan.Starts.Length > 2 ? RetreatAmongMany(team, who, cell) : _retreat[team * Lanes + Lane(who)][cell];
    }

    /// <summary>Whether the ground lets a mover step between two neighbouring cells. Ships ignore slope. Nobody drives into a building, but out of one.</summary>
    public bool CanStep(Mover mover, int a, int b) =>
        (!_blocked[b] || _blocked[a]) && IsGroundFor(mover, a, b);

    /// <summary>The same as if nobody had built anything: regions and retreat times are measured like this, also in the middle of a match when a bridge falls.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool IsGroundFor(Mover mover, int a, int b) =>
        (!_barred[Lane(mover)][b] || _barred[Lane(mover)][a]) && (mover == Mover.Ship || Math.Abs(Floor[a] - Floor[b]) <= MaxStep || HasIce && mover is not Mover.Land && Math.Abs(Math.Max(0, Floor[a]) - Math.Max(0, Floor[b])) <= MaxStep);

    public bool IsBlocked(int cell) => _blocked[cell];

    /// <summary>
    /// The cells under a building with its middle at a cell. A cell off the map is left out, so a building near the edge
    /// covers fewer than Wide x Deep.
    /// </summary>
    /// <param name="extra">Cells more on each side.</param>
    public IEnumerable<int> Under(UnitType building, int cell, int extra = 0)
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
        _changed = true;
        foreach (int under in Under(building, cell)) _blocked[under] = on;
        foreach (int near in Under(building, cell, 1)) _tight[near] += (byte)(on ? 1 : -1);
        // The steps of the cells around it change too.
        Span<bool> steps = stackalloc bool[4];
        int left = cell % Width - building.Wide / 2 - 1, top = cell / Width - building.Deep / 2 - 1;
        for (int y = Math.Max(0, top); y < Math.Min(Height, top + building.Deep + 2); y++)
            for (int x = Math.Max(0, left); x < Math.Min(Width, left + building.Wide + 2); x++)
                foreach (Mover mover in _movers)
                {
                    int here = y * Width + x, lane = Lane(mover), before = _steps[lane][here];
                    FindSteps(mover, here);
                    steps[lane] |= _steps[lane][here] != before;
                }
        Blocks?.Renew(left, top, left + building.Wide + 1, top + building.Deep + 1, steps);
    }
    private static readonly bool[] _allSteps = [true, true, true, true]; // for Blocks.Renew

    /// <summary>
    /// The neighbours a unit can drive to from a cell at some time in the tide cycle. Bit 0 is the one above on the left,
    /// bit 7 the one below on the right. Nobody cuts across the corner of a cliff.
    /// </summary>
    public int StepsFrom(Mover mover, int cell) => _steps[Lane(mover)][cell];

    /// <summary>All cells at once. Most of them lie in the open, where one can go everywhere.</summary>
    /// <summary>For each cell whether its slope and that of all around it stops nobody. The cells at the edge of the map are left out.</summary>
    private bool[] FindEven()
    {
        var even = new bool[Cells];
        for (int row = Width; row < Cells - Width; row += Width)
        {
            // Of three columns, one after the other.
            ReadOnlySpan<int> above = Floor.AsSpan(row - Width, Width), here = Floor.AsSpan(row, Width), below = Floor.AsSpan(row + Width, Width);
            (int least, int most, int low, int high) = (int.MaxValue, int.MinValue, int.MaxValue, int.MinValue);
            for (int x = 0; x < here.Length; x++)
            {
                int down = Math.Min(above[x], Math.Min(here[x], below[x])), up = Math.Max(above[x], Math.Max(here[x], below[x]));
                if (x > 1) even[row + x - 1] = Math.Max(up, Math.Max(high, most)) - Math.Min(down, Math.Min(low, least)) <= MaxStep;
                (least, most, low, high) = (low, high, down, up);
            }
        }
        return even;
    }

    private void FindSteps(Mover mover, bool[] even)
    {
        var plain = new bool[Cells];
        byte[] steps = _steps[Lane(mover)];
        for (int cell = 0; cell < Cells; cell++) plain[cell] = EverOpen(mover, cell) && !_barred[Lane(mover)][cell] && !_blocked[cell];
        for (int cell = 0; cell < Cells; cell++)
        {
            if (cell < Width || cell >= Cells - Width || cell % Width is var x && (x == 0 || x == Width - 1)) { FindSteps(mover, cell); continue; }
            bool open = mover == Mover.Ship || even[cell];
            for (int row = cell - Width - 1; open && row < cell + 2 * Width - 1; row += Width) open = plain[row] & plain[row + 1] & plain[row + 2];
            if (open) steps[cell] = 0xFF; else FindSteps(mover, cell);
        }
    }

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
        _steps[Lane(mover)][cell] = (byte)steps;
    }

    private readonly Dictionary<(Mover, int), (int From, int To)> _knownTimes = []; // for each height of the ground

    private void FindClosedTimes(Mover mover)
    {
        for (int cell = 0; cell < Cells; cell++) CloseTimes(mover, cell);
    }

    private void CloseTimes(Mover mover, int cell)
    {
        FindTimes(mover, cell);
        // A sea that stands still never opens what it closes. So everything that asks for "ever" and "never" knows it too.
        if (Clock.Still && _closedFrom[(int)mover][cell] >= 0) (_closedFrom[(int)mover][cell], _closedTo[(int)mover][cell]) = (IsClosed(mover, cell, 0) ? Always : Never, 0);
    }

    private void FindTimes(Mover mover, int cell)
    {
        ref int from = ref _closedFrom[(int)mover][cell];
        ref int to = ref _closedTo[(int)mover][cell];
        to = 0;
        if (!Has(cell)) { from = Always; return; }
        if (mover is Mover.Hover or Mover.Fixed) { from = Never; return; }
        if (IsDeck(cell)) { from = mover == Mover.Ship ? Always : Never; return; }
        if (_ice[cell] && mover == Mover.Land) { (from, to) = (IceBreaks, 0); return; }
        if (!_knownTimes.TryGetValue((mover, Ground[cell]), out var time)) _knownTimes[(mover, Ground[cell])] = time = ClosedTime(mover, Ground[cell]);
        if (_ice[cell] && time.From != Always) time = (time.From == Never ? 0 : time.From, Math.Max(time.From == Never ? 0 : time.To, IceBreaks)); // held fast until it breaks
        (from, to) = time;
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

    // Neighbours are joined in one sweep from the first cell to the last, and each piece is known by its first cell. So the pieces get
    // their numbers in the order of their first cells. It happens in the middle of a match too, when the ground changes.
    private void FindRegions(Mover mover)
    {
        int[] region = _region[Lane(mover)], first = System.Buffers.ArrayPool<int>.Shared.Rent(Cells);
        // The same as EverOpen, IsBarred and IsGroundFor, without looking for their lists at each cell.
        int[] closed = _closedFrom[Sea(mover)], floor = Floor;
        bool[] barred = _barred[Lane(mover)];
        bool ship = mover == Mover.Ship, ice = HasIce && mover != Mover.Land;
        for (int cell = 0, x = 0; cell < first.Length && cell < closed.Length && cell < barred.Length && cell < floor.Length; cell++, x = x + 1 == Width ? 0 : x + 1)
        {
            if (closed[cell] == Always || barred[cell]) { first[cell] = -1; continue; }
            int own = cell;
            if (cell >= Width && first[cell - Width] >= 0 && Joins(floor[cell - Width], floor[cell])) own = First(cell - Width);
            if (x != 0 && first[cell - 1] >= 0 && Joins(floor[cell - 1], floor[cell]) && First(cell - 1) is var left && left != own)
            {
                if (own != cell) first[Math.Max(left, own)] = Math.Min(left, own);
                own = Math.Min(left, own);
            }
            first[cell] = own;
        }
        List<int> sizes = _regionSize[Lane(mover)];
        sizes.Clear();
        sizes.Add(0); // no region
        for (int cell = 0; cell < region.Length; cell++)
        {
            if (first[cell] < 0) { region[cell] = 0; continue; }
            if (first[cell] == cell) { region[cell] = sizes.Count; sizes.Add(1); continue; }
            region[cell] = region[first[cell]]; // that one lies before it and has its number already
            sizes[region[cell]]++;
        }
        System.Buffers.ArrayPool<int>.Shared.Return(first);

        bool Joins(int one, int other) => ship || Math.Abs(one - other) <= MaxStep || ice && Math.Abs(Math.Max(0, one) - Math.Max(0, other)) <= MaxStep;
        int First(int cell)
        {
            while (first[cell] != cell) cell = first[cell] = first[first[cell]];
            return cell;
        }
    }

    /// <summary>The ways out of some cells and of all around them, for everybody. No cell may lie at the edge of the map.</summary>
    private void FindStepsAround(ReadOnlySpan<int> cells)
    {
        var near = new HashSet<int>(cells.Length * 2);
        foreach (int cell in cells) for (int n = 0; n < 9; n++) near.Add(cell + (n / 3 - 1) * Width + n % 3 - 1);
        int[] all = [.. near];
        Parallel.ForEach(_movers, mover => { foreach (int cell in all) FindSteps(mover, cell); });
    }

    private void FindRetreatTimes(int team, Mover mover)
    {
        int[] time = _retreat[team * Lanes + Lane(mover)] ??= new int[Cells];
        for (int cell = 0; cell < Cells; cell++) time[cell] = IsSafe(team, mover, cell) ? 0 : int.MaxValue;
        Spread(mover, time);
    }

    /// <summary>Works out the time to the nearest cell that has the time 0, for all cells.</summary>
    /// <param name="unless">Leaves out what these times beat already.</param>
    /// <param name="touched">Begins with the cells that have the time 0, and gets all that got a time.</param>
    private void Spread(Mover mover, int[] time, int[]? unless = null, List<int>? touched = null)
    {
        Tread tread = mover switch { Mover.Land => Tread.Tracks, Mover.Hover => Tread.Hover, Mover.Ship => Tread.Keel, _ => Tread.Foot };
        // One list for each time. No step takes longer than there are lists, so they can be used in turn.
        int slowest = Pace[Sea(mover)];
        foreach (int percent in _speed[(int)tread]) slowest = Math.Min(slowest, Pace[Sea(mover)] * percent / 100);
        var lists = new List<int>[2828 / Math.Max(1, slowest) + 2];
        for (int n = 0; n < lists.Length; n++) lists[n] = [];
        if (touched != null) lists[0].AddRange(touched);
        else
            for (int cell = 0; cell < Cells; cell++)
                if (time[cell] == 0 && !(cell > Width && cell < Cells - Width - 1 && (time[cell - 1] | time[cell + 1] | time[cell - Width] | time[cell + Width] | time[cell - Width - 1] | time[cell - Width + 1] | time[cell + Width - 1] | time[cell + Width + 1]) == 0)) lists[0].Add(cell);
        for (int now = 0, empty = 0; empty < lists.Length; now++)
        {
            List<int> list = lists[now % lists.Length];
            empty = list.Count == 0 ? empty + 1 : 0;
            foreach (int cell in list)
            {
                if (time[cell] != now) continue;
                int x = cell % Width, y = cell / Width, speed = Pace[Sea(mover)] * SpeedAt(tread, cell) / 100, straight = now + 2000 / speed + 1, across = now + 2828 / speed + 1;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if ((dx | dy) == 0 || (uint)nx >= Width || (uint)ny >= Height) continue;
                        int next = ny * Width + nx, arrive = dx != 0 && dy != 0 ? across : straight;
                        if (arrive >= time[next] || unless != null && arrive >= unless[next] || !EverOpen(mover, next) || !(unless == null ? IsGroundFor(mover, next, cell) : CanStep(mover, next, cell))) continue;
                        if (time[next] == int.MaxValue) touched?.Add(next);
                        time[next] = arrive;
                        lists[arrive % lists.Length].Add(next);
                    }
            }
            list.Clear();
        }
    }
}
