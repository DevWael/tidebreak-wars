namespace TidebreakWars.Rules;

public enum OrderKind : byte { None, Move, AttackMove, Attack, Retreat, Reverse, ForceFire, Scatter, Ability, SetStance, SetAuto }

/// <summary>How a unit without orders reacts to enemies.</summary>
public enum Stance : byte { Guard, Aggressive, HoldGround, HoldFire }

/// <summary>An order from a player or a bot. A match is fully described by its seed and its commands.</summary>
/// <param name="Cell">A place on the map. For SetStance it is the stance, for SetAuto 1 or 0: whether units use their ability by themselves.</param>
/// <param name="CellEnd">With a second place the units line up between the two and travel at one speed.</param>
/// <param name="Queue">Do this after the orders the units already have.</param>
/// <param name="Cautious">Refuse to go where the unit would be trapped. Bots use this; a player's order always wins.</param>
public sealed record Command(byte Team, OrderKind Kind, int Cell, int Target, int[] Units, bool Cautious = false, int CellEnd = -1, bool Queue = false);

/// <summary>Something the drawing side shows or plays a sound for.</summary>
public readonly record struct Event(EventKind Kind, int Unit, int Other, int X, int Y);

public enum EventKind : byte { Shot, Miss, Destroyed, Drowned, VentTaken, GroundShot }

/// <summary>How careful units are. The speed test is crowded, so it leaves more room than a normal match.</summary>
public sealed record WorldSettings(int RetreatPercent, int RetreatExtra, int Margin, bool Combat)
{
    public static readonly WorldSettings Match = new(130, 8 * Tide.TicksPerSecond, 100, true);
    public static readonly WorldSettings Crowd = new(200, 30 * Tide.TicksPerSecond, 400, false);
}

/// <summary>All units of a match and the rules that move them. The same seed and commands always give the same result.</summary>
public sealed partial class World
{
    private const int SearchBudget = 15_000;    // map cells searched per tick, over all units
    private const int BucketSize = 26_000;      // mm
    private const int BucketsX = Map.Width * Map.CellSize / BucketSize + 1;
    private const int BucketsY = Map.Height * Map.CellSize / BucketSize + 1;

    public readonly Map Map = new();
    public readonly WorldSettings Settings;
    public readonly Catalogue Types;
    public readonly int[] X, Y;             // mm
    public readonly int[] FaceX, FaceY;     // direction of the hull, 1000 long
    public readonly int[] Type;             // the number of the unit in the catalogue
    public readonly Mover[] Kind;           // how it moves: always the mover of its type
    public readonly byte[] Team;
    public readonly bool[] Alive;
    public readonly int[] Health;           // 1/100 of a hit point
    public readonly int[] Aim;              // the unit this one is shooting at, or -1
    public readonly OrderKind[] Order;
    public readonly Stance[] Stances;
    public readonly bool[] Locked;          // a tank in Lock Down: no movement, more range
    public readonly int[] AbilityReady;     // the tick from which the ability can be used again
    public int Count { get; private set; }
    public int Tick { get; private set; }

    /// <summary>Filled during a step when somebody watches the match.</summary>
    public readonly List<Event> Events = [];
    public bool KeepEvents { get; set; }

    // Measurements.
    public int Searches { get; private set; }
    public int CellsSearched { get; private set; }
    public int Waiting => _requests[0].Count + _requests[1].Count;
    public long UnitTicks { get; private set; }
    public long CaughtByWater => CaughtByKind.Sum(); // unit ticks spent on a closed cell
    public readonly long[] CaughtByKind = new long[3];
    public long Stuck { get; private set; }         // unit ticks spent wanting to move without getting anywhere
    public long Overlap { get; private set; }       // mm of hull overlap, added up over all unit ticks
    public int OrdersDone { get; private set; }

    private readonly PathFinder _finder;
    private readonly List<PathFinder.Stop>[] _path;
    private readonly OrderKind[] _laterOrder;       // the order that waits with _later until the tide lets it go on
    private readonly int[] _next, _goal, _later, _pushX, _pushY, _slow, _checkX, _checkY, _idle, _spot, _bucketNext;
    private readonly int[] _reload, _lastHit, _target;
    private readonly int[][] _reservedBy = [new int[Map.Cells], new int[Map.Cells]]; // for each side: it cannot know where a hidden enemy parks
    private readonly int[] _guard, _busyUntil, _boostUntil, _pace, _fireAt;
    private readonly List<(OrderKind Kind, int Cell, int Target)>[] _plan;
    private readonly bool[] _queued, _cautious, _moved;
    private readonly Queue<int>[] _requests = [new(), new()]; // units that wait for a route, for each side
    /// <summary>What each side sees and remembers. Empty in the crowd test, where nobody looks at anybody.</summary>
    public IReadOnlyList<TeamView> Views { get; private set; } = [];
    private int _turn;                      // the side whose route is searched next
    private readonly List<Command> _commands = [];
    private readonly int[] _bucketHead = new int[BucketsX * BucketsY];
    private Random64 _random;

    public World(ulong seed, int capacity, WorldSettings settings, Catalogue? types = null)
    {
        Types = types ?? Catalogue.Standard;
        Settings = settings;
        _finder = new PathFinder(Map) { Margin = settings.Margin };
        _random = new Random64(seed);
        X = new int[capacity]; Y = new int[capacity]; FaceX = new int[capacity]; FaceY = new int[capacity];
        Type = new int[capacity]; Kind = new Mover[capacity]; Team = new byte[capacity]; Alive = new bool[capacity];
        Health = new int[capacity]; Aim = new int[capacity]; Order = new OrderKind[capacity];
        Stances = new Stance[capacity]; Locked = new bool[capacity]; AbilityReady = new int[capacity];
        _guard = new int[capacity]; _busyUntil = new int[capacity]; _boostUntil = new int[capacity]; _pace = new int[capacity]; _fireAt = new int[capacity];
        _plan = new List<(OrderKind, int, int)>[capacity];
        _path = new List<PathFinder.Stop>[capacity];
        _next = new int[capacity]; _goal = new int[capacity]; _later = new int[capacity]; _pushX = new int[capacity]; _pushY = new int[capacity];
        _slow = new int[capacity]; _checkX = new int[capacity]; _checkY = new int[capacity]; _idle = new int[capacity]; _spot = new int[capacity];
        _bucketNext = new int[capacity]; _reload = new int[capacity]; _lastHit = new int[capacity]; _target = new int[capacity];
        _queued = new bool[capacity]; _cautious = new bool[capacity]; _moved = new bool[capacity];
        Auto = new bool[capacity]; Nerve = new int[capacity]; _ownLock = new bool[capacity];
        _march = new int[capacity]; _step = new int[capacity]; _contact = new int[capacity]; _lastSeen = new int[capacity];
        _fought = new int[capacity]; _noLock = new int[capacity]; _laterOrder = new OrderKind[capacity];
        _attacker = new int[capacity]; _pending = new int[capacity]; _landing = new int[capacity]; _inReach = new int[capacity];
        if (!settings.Combat) (_reservedBy[1], _finder.ReservedUntil[1]) = (_reservedBy[0], _finder.ReservedUntil[0]); // the crowd is one army
        foreach (int[] places in _reservedBy) Array.Fill(places, -1);
    }

    /// <summary>From now on each side only knows what its units have seen. Call it when the first units are in place.</summary>
    public void OpenEyes(MapRule rule)
    {
        var land = new Sightlines(Map);
        Views = [new TeamView(this, 0, land, rule), new TeamView(this, 1, land, rule)];
    }

    public int Random(int limit) => _random.Next(limit);

    /// <summary>Adds a unit at the free place nearest to a cell. Returns -1 when the match is full.</summary>
    public int Add(int type, byte team, int cell)
    {
        if (Count == X.Length) return -1;
        int i = Count++;
        UnitType unit = Types[type];
        Mover kind = unit.Mover;
        cell = FreePlace(i, team, kind, cell, Map.Region(kind, cell));
        Type[i] = type;
        Kind[i] = kind;
        Team[i] = team;
        Alive[i] = true;
        Health[i] = unit.Health * 100;
        X[i] = _checkX[i] = Map.CentreX(cell);
        Y[i] = _checkY[i] = Map.CentreY(cell);
        FaceY[i] = team == 0 ? 1000 : -1000;
        _path[i] = [];
        _plan[i] = [];
        _guard[i] = _fireAt[i] = _march[i] = _step[i] = _attacker[i] = -1;
        _lastSeen[i] = _fought[i] = -10_000;
        Nerve[i] = Character(i);
        Auto[i] = unit.Ability == Ability.SurgeBoost; // it never holds a unit back. Lock Down does, so tanks wait for permission.
        _goal[i] = _later[i] = _spot[i] = Aim[i] = _target[i] = -1;
        _lastHit[i] = -10_000;
        Reserve(i, cell, 60 * Tide.TicksPerSecond);
        return i;
    }

    /// <summary>Gives an order. It takes effect at the start of the next step.</summary>
    public void Give(Command command) => _commands.Add(command);

    public void Step()
    {
        Searches = CellsSearched = 0;
        foreach (Command command in _commands) Obey(command);
        _commands.Clear();
        FillBuckets();
        if (Settings.Combat) CountPending();
        for (int n = 0; n < Count; n++)
        {
            int i = Tick % 2 == 0 ? n : Count - 1 - n; // nobody is always first
            if (!Alive[i]) continue;
            if ((Tick + i) % 40 == 0) Think(i);
            if (!Settings.Combat) continue;
            if ((Tick + i / 2) % MindEvery == 0) Mind(i);
            Fight(i);
        }
        if (Settings.Combat) Resolve();
        FindPaths();
        Move();
        if (Settings.Combat) Weather();
        Tick++;
        foreach (TeamView view in Views) view.Look();
    }

    /// <summary>A fingerprint of the whole match state. Two computers in step always show the same one.</summary>
    public ulong Fingerprint()
    {
        ulong hash = 14695981039346656037UL;
        void Add(ulong value) { hash = (hash ^ value) * 1099511628211UL; hash ^= hash >> 29; }
        Add((ulong)Tick);
        Add(_random.State);
        for (int i = 0; i < Count; i++)
        {
            Add((uint)X[i]); Add((uint)Y[i]); Add((uint)FaceX[i]); Add((uint)Health[i]);
            Add((ulong)Stances[i] << 1 | (Locked[i] ? 1UL : 0UL)); Add((uint)_goal[i]); Add((uint)_next[i]); Add(Alive[i] ? 1UL : 0UL);
        }
        return hash;
    }

    public UnitType TypeOf(int i) => Types[Type[i]];
    public int CellOf(int i) => Map.CellAt(X[i], Y[i]);
    /// <summary>The places a unit still has to visit after the one it is going to now.</summary>
    public IEnumerable<int> Waypoints(int i) => _plan[i].Select(p => p.Kind == OrderKind.Attack ? KnownPlace(i, p.Target) : p.Cell);

    public bool IsMoving(int i) => _next[i] < _path[i].Count;

    /// <summary>Where the unit is going, or -1.</summary>
    public int Destination(int i) => IsMoving(i) ? _path[i][^1].Cell : -1;

    public bool IsCaught(int i) => Map.IsClosed(Kind[i], CellOf(i), Tick);

    /// <summary>True when a unit that is at a cell at this tick could no longer leave it before the water comes (or, for a ship, goes).</summary>
    public bool IsTrap(int team, int type, int cell, int tick)
    {
        Mover kind = Types[type].Mover;
        if (Map.NeverCloses(kind, cell)) return false;
        int retreat = Map.RetreatTime(team, kind, Types[type].Speed, cell);
        // Ships are slow to turn, so they start a little earlier.
        int extra = kind == Mover.Ship ? Settings.RetreatExtra + 8 * Tide.TicksPerSecond : Settings.RetreatExtra;
        return retreat == int.MaxValue || Map.UntilClosed(kind, cell, tick) < (long)retreat * Settings.RetreatPercent / 100 + extra;
    }

    private void Note(EventKind kind, int unit, int other)
    {
        if (KeepEvents) Events.Add(new Event(kind, unit, other, X[unit], Y[unit]));
    }

    private long Distance(int i, int cell)
    {
        long dx = Map.CentreX(cell) - X[i], dy = Map.CentreY(cell) - Y[i];
        return dx * dx + dy * dy;
    }

    public long DistanceBetween(int a, int b)
    {
        long dx = X[a] - X[b], dy = Y[a] - Y[b];
        return dx * dx + dy * dy;
    }

    private bool Near(int i, int cell, long distance) => Distance(i, cell) < distance * distance;
}
