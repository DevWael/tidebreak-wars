namespace TidebreakWars.Rules;

public enum OrderKind : byte { None, Move, AttackMove, Attack, Retreat, Reverse, ForceFire, Scatter, Ability, SetStance, SetAuto, AwaitTide, SetRally, Build, Cancel, Place, Sell, Repair, Strike, Steer, SetAtOnce, Patrol, Escort, CallWave, EndSurvival, Unfold, FoldUp, Harvest, SetCare, LayMines, Enter, Leave, AskAllies, Wall, SellWall, MendWall, Gate, ChooseBoon, UseBoon, TakeSide, GiveMoney, GiveUnits, Draw, GiveUp }

/// <summary>How a unit without orders reacts to enemies.</summary>
public enum Stance : byte { Guard, Aggressive, HoldGround, HoldFire }

/// <summary>An order from a player or a bot. A match is fully described by its set-up and its commands.</summary>
/// <param name="Player">Who gives it. Only the units of this player obey.</param>
/// <param name="Cell">A place on the map. For SetStance it is the stance, for SetAuto 1 or 0: whether units use their ability by themselves, for SetCare 1 or 0: whether they drive home for repairs by themselves, for AwaitTide the phase of the sea, for SetAtOnce how many jobs each building works on at the same time.</param>
/// <param name="Target">The unit to attack, as an id: see World.IdOf.</param>
/// <param name="Units">Who shall do it, as ids.</param>
/// <remarks>Patrol adds the point Cell to the patrol, and with a CellEnd no point: then the way becomes a circle. Escort goes with Target. See World.Patrol.cs and World.Escort.cs.</remarks>
/// <remarks>Unfold: a base vehicle drives to Cell and becomes a base there. FoldUp: a base becomes a vehicle again, or with Cell 0 it stays. See Match.BaseVehicle.cs.</remarks>
/// <remarks>Enter: soldiers go into the house at Cell, also to storm it, or with a Target anybody into that transport. Leave: whoever is in a house comes out, and a transport lets everybody out. See World.Houses.cs and World.Transports.cs.</remarks>
/// <remarks>Wall: a line of wall from Cell to CellEnd. SellWall, MendWall: the whole line that has a piece at Cell. Gate: the wall at Cell becomes a gate, or a gate a wall. See Match.Walls.cs.</remarks>
/// <remarks>Harvest: gold trucks work in the field at Cell, or go home when no gold is there.</remarks>
/// <remarks>LayMines: mines from Cell to CellEnd, on a line or, with Target 1, in the rectangle between them. See MineField.</remarks>
/// <remarks>AskAllies: Type is the ally who is asked, or -1 for all of them. See Match.Allies.cs.</remarks>
/// <remarks>Draw: a drawing for all of his side. Type is its PlanKind and Units are the cells of its line; without Units the drawing with the number Target is taken back. See Match.Plans.cs.</remarks>
/// <remarks>GiveUp: a person has lost against the others. See Match.GiveUp.cs.</remarks>
/// <remarks>Survival of several persons, see Match.Survival.Shared.cs. TakeSide: the part Cell of the wave Type is his, or with CellEnd 0 not any more. CallWave, EndSurvival: with Cell 0 he takes it back. GiveMoney: Cell brine-fire for the friend Type. GiveUnits: Units for the friend Type.</remarks>
/// <remarks>ChooseBoon, UseBoon: Type is the number of the power, Cell the place for it. See Match.Boons.cs.</remarks>
/// <param name="CellEnd">With a second place the units line up between the two and travel at one speed.</param>
/// <param name="Type">What to build, cancel or place, as a number in the catalogue.</param>
/// <param name="Queue">Do this after the orders the units already have.</param>
/// <param name="Legs">Place the building on sea legs, for a quarter of its price.</param>
/// <param name="Cautious">Refuse to go where the unit would be trapped. Bots use this; a player's order always wins.</param>
public sealed record Command(byte Player, OrderKind Kind, int Cell, int Target, int[] Units, bool Cautious = false, int CellEnd = -1, bool Queue = false, int Type = -1, bool Legs = false);

/// <summary>Something the drawing side shows or plays a sound for. Unit and Other are slots, or a vent and a side for VentTaken.</summary>
/// <remarks>
/// For bases. Ready, Refused: Unit is the player, Other the type that is ready to be placed, or that could not be placed
/// where it was ordered. NoMoney, LowPower, PowerBack: Unit is the player. Offline, Online: Unit is the building that the
/// sea stopped or let go. Salvaged: Unit is the player, Other the brine-fire he got.
/// Of shots. Shot, Miss: a volley leaves. Impact: Unit is the weapon, Other the slot it hit or -1, and X, Y is the place.
/// Capturing: Unit is the building, Other the engineer. Captured: Unit is the building as it was, Other the new owner.
/// WaveCame: Unit is the number of a wave of survival, Other how many come. WaveOver: Other is 1 when all of it is beaten, and
/// 0 when its time was up. Withdrew: a unit of a wave got nowhere and is gone.
/// Used: Unit has used its ability.
/// For weapons of mass destruction, which everybody hears. PowerBuilt, PowerReady, Launched, CalledOff: Unit is the player,
/// Other the type of its building. Struck: Unit is the number of the strike, and a strike can hit many times.
/// ShotAtStrike: Unit is who shoots, Other the number of the strike.
/// Hacking, Hacked: Unit is the building, Other the hacker who breaks in or has stopped it. HackOver: it works again.
/// Promoted: Unit has reached the level Other.
/// CommandLost: the player Unit has no command structure any more; Other is the type he should build anew, X how many of his
/// orders stopped with it, Y the brine-fire that came back for them.
/// Destroyed: Other is the player who did it, also when he hit his own unit, or -1 when nobody did.
/// SideOut: Unit is the side that has lost its last building, while others go on.
/// PlayerOut: Unit is a player who has lost his last building, and Other the ally who has what is left of him now. When nobody of the
/// side is left it is SideOut instead, or the end of the match.
/// Afflicted: Unit is in the condition Other now. Arced: a shot of the weapon X went on from Unit to Other. Swallowed: the dome Unit
/// has swallowed a shot of the weapon Other. DomeDown: it is empty. PaidBack: Unit gave a part of a hit back to Other. CameThrough:
/// the soldiers Unit have come out of the tunnel Other.
/// SetOff, Landed: Unit begins or ends a jump, a climb or a tunnel of its own, and Other says which (Crossing). Copied: Unit is a copy of Other.
/// CopyGone: it has faded. StormRaised: Unit has raised a sandstorm. Charming: Other works on Unit to take it over. Charmed: he leads it now.
/// Freed: Unit obeys its own player again.
/// Charging: Unit begins to charge a shot at Other. Hauled: the magnet Other pulls Unit. LetGo: it holds Unit no longer. ThrownBack: the mirror Unit
/// has thrown a shot of the weapon X back at Other. Raised: Unit has put up the building Other. FromAmbush: Unit stood there unseen and hits Other harder.
/// BrokeOff: Unit is a part of a ship that broke. Hatched: the mother Other has made the boat Unit.
/// FlareUp: Unit has sent a light over the place X, Y, and it burns for so many ticks as Other says.
/// Lifting: the aircraft Other hangs over Unit to carry it away. Lifted: it has it. Dropped: it has let it go.
/// PlaceTaken: Unit is the number of a place that can be captured, see Match.Landmarks, and Other the player who has it now.
/// Unfolds: the building Unit of the player Other stands where his vehicle was, and unfolds. Unfolded: it is ready. FoldedUp: Unit is the vehicle that a base has become.
/// GoldBrought: a truck has unloaded, Unit is its player, Other the brine-fire. TruckHit: Unit is the player of a gold truck that is shot at, Other the truck.
/// It comes once for a while. OilBurst: an oil refinery of the type Unit has fallen and burns at X, Y.
/// MineLaid: Unit has laid a mine. MineHit: Unit drove on a mine of the player Other. MineGone: a mine is gone without a hit, Unit says how
/// (MineEnd), and Other has the sides that knew of it, one bit each.
/// WentIn: the soldiers Unit are inside the house Other now. Stormed: they have thrown the others out of it. HouseBurns, HouseFell: Unit is the house, at X, Y.
/// WallUp: the piece Unit of a wall comes up or changes, WallDown: it is shot down, WallSold: it is gone without a shot. Other is its player. See World.Walls.
/// Boarded: Unit is inside the transport Other now. WentOut: it comes out of it.
/// BoonOpen: the player Unit can choose a power. BoonUsed, BoonWorks: the player Unit has used the power Other at X, Y, and it begins to work. See Match.Boons.cs.
/// GiantBegun: the player Unit builds a giant of the type Other at X, Y. GiantWakes: one of the type Other stands there and wakes. GiantStep: its foot Other comes down. GiantStrikes: its hammer
/// falls on Other. GiantPart: it has lost the part Other. GiantFalls: it has had its last hit, by the player Other. GiantDown: it hits the ground.
/// PlayerDown: the person Unit has no base any more, but plays on. PlayerUp: he has one again. Gift: Unit has given X brine-fire or Y units to Other.
/// PlaceShows: a radio mast, the place Unit, shows the side Other what is at X, Y.
/// IsleTurns: the walking island begins to do Unit (IsleState), or with -1 its act Other begins. IsleStep: its foot Unit comes down, or with -1 it stamps on a base. IsleShoots, IsleHits: its gun Unit,
/// or with -1 its burning line. IslePartGone: it has lost the part Unit. IsleFalls: its heart is out. All with a place: see Match.Isle.cs.
/// Unmasked: everybody sees now that Unit is a spy of the player Other. Robbed: a spy of the player Other has robbed the building Unit. UnitStolen: Unit, which a building has just made,
/// belongs to the player Other now.
/// GaveUp: the player Unit has given up. Other is 1 when a computer leads his army on.
/// LastShown: the side Other cannot make units any more, so its enemies see its building Unit from now on.
/// </remarks>
public readonly record struct Event(EventKind Kind, int Unit, int Other, int X, int Y);

public enum EventKind : byte { Shot, Miss, Destroyed, Drowned, VentTaken, GroundShot, Arrived, Sold, Ready, Refused, NoMoney, LowPower, PowerBack, Offline, Online, Salvaged, PowerBuilt, PowerReady, Launched, Struck, CalledOff, Impact, Capturing, Captured, Used, ShotAtStrike, BridgeDown, BridgeUp, Intercepted, Hacking, Hacked, HackOver, Promoted, CommandLost, SideOut, PlayerOut, PlaceTaken, PlaceShows, WaveCame, WaveOver, Withdrew, Afflicted, Arced, Swallowed, DomeDown, PaidBack, CameThrough, SetOff, Landed, Copied, CopyGone, StormRaised, Charming, Charmed, Freed, Unfolds, Unfolded, FoldedUp, Charging, Hauled, LetGo, ThrownBack, Raised, FromAmbush, GoldBrought, TruckHit, OilBurst, FlareUp, Lifting, Lifted, Dropped, BrokeOff, Hatched, MineLaid, MineHit, MineGone, WentIn, Stormed, HouseBurns, HouseFell, WallUp, WallDown, WallSold, Boarded, WentOut, BoonOpen, BoonUsed, BoonWorks, Upgraded, GiftWorks, HarbourTaken, HarbourMoves, HarbourMoved, MissionSaid, GoalGiven, GoalDone, GiantBegun, GiantWakes, GiantStep, GiantStrikes, GiantPart, GiantFalls, GiantDown, LandStirs, LandWakes, RockFell, LandSettles, PlayerDown, PlayerUp, Gift, LastShown, IsleTurns, IsleStep, IsleShoots, IsleHits, IslePartGone, IsleFalls, Unmasked, Robbed, UnitStolen, GaveUp }

/// <summary>How careful units are. The speed test is crowded, so it leaves more room than a normal match.</summary>
public sealed record WorldSettings(int RetreatPercent, int RetreatExtra, int Margin, bool Combat, bool Bases = false)
{
    public static readonly WorldSettings Match = new(130, 8 * Tide.TicksPerSecond, 100, true);
    /// <summary>A match with bases: units are repaired beside the buildings that make them, not all over the home ground.</summary>
    public static readonly WorldSettings WithBases = Match with { Bases = true };
    public static readonly WorldSettings Crowd = new(200, 30 * Tide.TicksPerSecond, 400, false);
}

/// <summary>All units of a match and the rules that move them. The same seed and commands always give the same result.</summary>
public sealed partial class World
{
    private const int SearchBudget = 15_000;    // map cells searched per tick in the crowd, over all units
    private const int SearchShare = 6_000;      // and in a match, for each side. What is not done by then goes on in the next tick
    private const int SearchAll = 30_000;       // for all sides together on a large map, where a cell costs three times as much
    public const int SlotFree = 10 * Tide.TicksPerSecond; // how long a slot rests after its unit is lost, so that wrecks and old shots end first
    public const int MostPlayers = 8;
    internal const int BucketSize = 26_000;      // mm
    private readonly int BucketsX, BucketsY;

    public readonly Map Map;
    public readonly WorldSettings Settings;
    public readonly Catalogue Types;
    public readonly int[] X, Y;             // mm
    public readonly int[] FaceX, FaceY;     // direction of the hull, 1000 long
    public readonly int[] Type;             // the number of the unit in the catalogue
    public readonly Mover[] Kind;           // how it moves: always the mover of its type
    public readonly byte[] Player;          // who commands it
    public readonly byte[] Team;            // the side of that player, 0 to 7: allies share it
    public readonly int[] Generation;       // how many units had this slot before
    public readonly bool[] Alive;
    public readonly int[] Health;           // 1/100 of a hit point
    public readonly int[] Aim;              // the unit this one is shooting at, or -1
    public readonly OrderKind[] Order;
    public readonly Stance[] Stances;
    public readonly bool[] Locked;          // a tank in Lock Down: no movement, more range
    public readonly int[] Rally;            // for a building: the cell where the units it makes go, or -1
    public readonly bool[] Legs;            // for a building: it stands on sea legs, above the Flood, or floats on deep water
    public readonly bool[] Offline;         // the sea stands around a building without legs: it does nothing
    public readonly bool[] NoPower;         // a weapon that has no power
    public readonly int[] Born;             // the tick in which it came
    /// <summary>Units that were lost in this step, for the wrecks they leave. Only in a match with bases.</summary>
    internal readonly List<(int Type, int X, int Y)> Lost = [];
    /// <summary>Oil refineries that fell in this step, and the player who did it: they burn.</summary>
    internal readonly List<(int Type, int X, int Y, int By)> Burst = [];
    public readonly bool[] Repairing;       // a building that is being repaired for money
    public readonly int[] AbilityReady;     // the tick from which the ability can be used again
    public int Count { get; private set; }
    public int Tick { get; private set; }

    /// <summary>Filled during a step when somebody watches the match.</summary>
    public readonly List<Event> Events = [];
    public bool KeepEvents { get; set; }

    // Measurements.
    public int Searches { get; private set; }
    public int CellsSearched { get; private set; }
    public int Waiting => _requests.Sum(r => r.Count);
    public long UnitTicks { get; private set; }
    public long CaughtByWater => CaughtByKind.Sum(); // unit ticks spent on a closed cell
    public readonly long[] CaughtByKind = new long[6];
    public long Stuck { get; private set; }         // unit ticks spent wanting to move without getting anywhere
    public long Overlap { get; private set; }       // mm of hull overlap, added up over all unit ticks
    public int OrdersDone { get; private set; }

    private readonly PathFinder _finder;            // for side 0, and for the crowd
    private readonly PathFinder[] _finders;         // one for each side, because a long search goes on in the next tick
    private readonly (int Unit, int Goal)[] _searching; // whose way each side is looking for, as an id
    private readonly List<PathFinder.Stop>[] _path;
    private readonly OrderKind[] _laterOrder;       // the order that waits with _later until the tide lets it go on
    private readonly int[] _next, _goal, _later, _pushX, _pushY, _slow, _checkX, _checkY, _idle, _spot, _bucketNext;
    private readonly int[] _reload, _lastHit, _target;
    private readonly int[][] _reservedBy; // for each side: it cannot know where a hidden enemy parks
    private readonly int[] _guard, _busyUntil, _boostUntil, _pace, _fireAt;
    private readonly List<(OrderKind Kind, int Cell, int Target, int Pace)>[] _plan; // Pace: the speed of a whole line, or 0
    private readonly int[] _until;          // the phase of the sea that the unit waits for
    private readonly int[] _firing;         // the tick of the first shot of a force attack, or 0
    private readonly int[] _wayX, _wayY;    // how far a unit moved in the last tick, in mm
    private readonly int[] _work;           // for a crew of engineers: ticks spent on a capture, or what it looks after
    /// <summary>Volleys that an aircraft has left.</summary>
    public readonly int[] Ammo;
    /// <summary>Where an aircraft is on its way: see AirState.</summary>
    public readonly AirState[] Air;
    /// <summary>The tick since which it is in this state.</summary>
    public readonly int[] AirSince;
    private readonly int[] _field;          // the id of the airfield it belongs to, or -1
    private readonly byte[] _pad;           // its place there
    private readonly int[] _stood;          // ticks that a unit has stood still on quicksand
    private readonly int[] _beat;           // when it thinks and looks around: every unit has a rhythm of its own
    private readonly int[] _dodged;         // the tick from which infantry can jump out of the way of a tank again
    private readonly bool[] _queued, _cautious, _moved;
    private readonly Edge[] _edge;                  // what each player does better, for each type
    private readonly byte[] _sides;                 // the side of each player
    private readonly int[] _starts;                 // his start place
    private readonly bool[] _turned;                // and whether that is turned half around, see Map.IsTurned
    /// <summary>How many sides there can be: one more than the highest number of a side, and at least 2.</summary>
    public readonly int Sides;
    private readonly int[] _joined = new int[MostPlayers]; // units each player ever had
    private readonly Queue<(int Slot, int From)> _free = new(); // slots of lost units, and the tick from which a new one may have them
    private readonly Queue<int>[] _requests; // units that wait for a route, for each side
    /// <summary>What each side sees and remembers. Empty in the crowd test, where nobody looks at anybody.</summary>
    public IReadOnlyList<TeamView> Views { get; private set; } = [];
    // For large maps: see LookAgain. Goal: where the unit went when it asked. Arrive: when it gets there on the way that it has, or int.MaxValue.
    private readonly Queue<(int Unit, int Goal, int Arrive)>[] _second;
    private readonly (int Unit, int Goal, int Arrive)[] _secondNow;
    private readonly PathFinder?[] _patient;
    private readonly int[] _waits;          // the goal of a unit that has no way yet and waits for the second look, plus 3, or 0
    private int _turn;                      // the side whose route is searched next
    private readonly List<Command> _commands = [];
    private readonly int[] _bucketHead;
    private Random64 _random;
    private readonly ulong _seed;

    /// <param name="sides">The side of each player, 0 to 7. Without it player 0 plays against player 1.</param>
    /// <param name="starts">The start place of each player. Left out: the number of his side on a map with two of them, and his own number on a larger one.</param>
    /// <param name="bonuses">What each player does better. Left out: nobody anything.</param>
    /// <param name="map">Left out: the test map, with the vents always in the same places.</param>
    public World(ulong seed, int capacity, WorldSettings settings, Catalogue? types = null, byte[]? sides = null, Map? map = null, Bonus[]? bonuses = null, int[]? starts = null)
    {
        Map = map ?? new Map();
        (BucketsX, BucketsY) = (Map.Width * Map.CellSize / BucketSize + 1, Map.Height * Map.CellSize / BucketSize + 1);
        _bucketHead = new int[BucketsX * BucketsY];
        (_crowdFrom, _crowdTo) = (new int[_bucketHead.Length], new int[_bucketHead.Length]);
        Types = types ?? Catalogue.Standard;
        Settings = settings;
        _seed = seed;
        _sides = sides ?? [0, 1];
        if (_sides.Length is < 1 or > MostPlayers || _sides.Any(s => s >= MostPlayers)) throw new ArgumentException($"There are 1 to {MostPlayers} players on sides 0 to {MostPlayers - 1}", nameof(sides));
        bool shared = Map.Plan.Starts.Length == 2;
        _starts = starts ?? [.. _sides.Select((side, n) => shared ? side : n)];
        if (_starts.Length != _sides.Length || _starts.Any(s => (uint)s >= Map.Plan.Starts.Length) || (shared ? !_starts.SequenceEqual(_sides.Select(s => (int)s)) : _starts.Distinct().Count() < _starts.Length))
            throw new ArgumentException($"{Map.Title} has {Map.Plan.Starts.Length} start places: with two, each side has its own, and with more, each player", nameof(starts));
        _turned = [.. _starts.Select(Map.IsTurned)];
        Sides = Math.Max(2, _sides.Max() + 1);
        Map.Seat(_sides, _starts);
        (LostInBattle, LostToWater) = (new int[Sides], new int[Sides]);
        _reservedBy = [.. Enumerable.Range(0, Sides).Select(_ => new int[Map.Cells])];
        _searching = [.. Enumerable.Repeat((-1, 0), Sides)];
        _leftFire = new int[capacity];
        (_second, _secondNow, _patient, _waits) = ([.. Enumerable.Range(0, Sides).Select(_ => new Queue<(int, int, int)>())], [.. Enumerable.Repeat((-1, 0, 0), Sides)], new PathFinder?[Sides], new int[capacity]);
        _requests = [.. Enumerable.Range(0, Sides).Select(_ => new Queue<int>())];
        _jammers = [.. Enumerable.Range(0, Sides).Select(_ => new List<int>())];
        _edge = [.. _sides.Select((_, n) => new Edge(Types, bonuses?[n] ?? Bonus.None))];
        _finder = new PathFinder(Map) { Margin = settings.Margin, Hasty = true, ReservedUntil = [.. Enumerable.Range(0, Sides).Select(_ => new int[Map.Cells])] };
        _finders = [_finder, .. Enumerable.Range(1, Sides - 1).Select(_ => new PathFinder(Map) { Margin = settings.Margin, Hasty = true, ReservedUntil = _finder.ReservedUntil })];
        _random = new Random64(seed);
        X = Each<int>(); Y = Each<int>(); FaceX = Each<int>(); FaceY = Each<int>();
        Type = Each<int>(); Kind = Each<Mover>(); Player = Each<byte>(); Team = Each<byte>(); Alive = Each<bool>();
        Health = Each<int>(); Aim = Each<int>(); Order = Each<OrderKind>();
        Stances = Each<Stance>(); Locked = Each<bool>(); AbilityReady = Each<int>(); Rally = Each<int>();
        Legs = Each<bool>(); Offline = Each<bool>(); NoPower = Each<bool>(); Repairing = Each<bool>(); Born = Each<int>();
        _guard = Each<int>(); _busyUntil = Each<int>(); _boostUntil = Each<int>(); _pace = Each<int>(); _fireAt = Each<int>();
        _next = Each<int>(); _goal = Each<int>(); _later = Each<int>(); _pushX = Each<int>(); _pushY = Each<int>(); _gate = Each<int>(); _gateAt = Each<int>(); _queues = Each<int>(); _behind = new bool[X.Length]; _yields = Each<int>(); _mouth = Each<int>(); (_headX, _headY, _rank) = (Each<int>(), Each<int>(), Each<int>()); _crosses = Each<int>(); _neckSeen = Each<int>(); (_neckFrom, _neckTo, _queuesUp) = (Each<int>(), Each<int>(), Each<bool>()); _roomX = new int[X.Length]; _roomY = new int[X.Length];
        _slow = Each<int>(); _checkX = Each<int>(); _checkY = Each<int>(); _idle = Each<int>(); _spot = Each<int>(); _berth = Each<int>(); _berthAt = Each<int>(); _nudges = Each<int>(); _yard = Each<int>(); _banks = Each<int>(); _dares = Each<int>();
        foreach (PathFinder finder in _finders) (finder.ReservedBy, finder.Spots) = (_reservedBy, _spot);
        _bucketNext = Each<int>(); _reload = Each<int>(); _lastHit = Each<int>(); _target = Each<int>();
        _cautious = Each<bool>(); _moved = Each<bool>();
        _wayX = Fights<int>(); _wayY = Fights<int>(); _work = Fights<int>(); (_wallX, _wallY, _wallWayX, _wallWayY) = (Fights<int>(), Fights<int>(), Fights<int>(), Fights<int>()); _dodged = Fights<int>(); _beat = Fights<int>(); _stood = Fights<int>();
        _upUntil = Fights<int>(); _hackedUntil = Fights<int>(); _hackedBy = Fights<int>(); _passwords = Fights<int>(); Rank = Fights<int>(); _deeds = Fights<int>(); Ammo = Fights<int>(); Air = Fights<AirState>(); AirSince = Fights<int>(); _field = Fights<int>(); _pad = Fights<byte>();
        Auto = Each<bool>(); Nerve = Each<int>(); _character = Each<int>(); _ownLock = Each<bool>();
        _march = Each<int>(); _step = Each<int>(); _contact = Each<int>(); _lastSeen = Each<int>();
        _fought = Each<int>(); _noLock = Each<int>(); _laterOrder = Each<OrderKind>();
        _attacker = Each<int>(); _pending = Each<int>(); _landing = Each<int>(); _inReach = Each<int>(); _firing = Each<int>(); _until = Each<int>(); _host = Each<int>(); _calm = Each<int>(); _lane = Each<int>(); _laneAt = Each<int>(); _slip = Each<int>(); Cares = Each<bool>(); _mendFrom = Each<int>(); _sally = Each<int>(); _away = Each<int>(); _aside = Each<int>(); _asksAgain = Each<int>(); _onSally = Each<bool>(); (_inSight, _inSightAt) = ([.. Enumerable.Range(0, Sides).Select(_ => new List<int>())], new int[Sides]); _alarms = [.. Enumerable.Range(0, Sides).Select(_ => new List<int>())]; _blindUntil = new int[capacity]; _shieldFrom = new int[capacity]; (_flashAt, _dark) = (new int[capacity], new bool[_sides.Length]);
        (_drag, _brittle, _stunned) = (new int[capacity], new int[capacity], new bool[capacity]);
        (_store, _empty, _heat, _heatOn, _bondDamage, _bondRange, _fed) = (new int[capacity], new bool[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new bool[capacity]);
        (_haste, _rapid, _slack) = (new int[capacity], new int[capacity], new int[capacity]);
        (_landsAt, _setOffAt, _overX, _overY, _downAt, _crossFrom) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity]);
        _copyLeast = Each<int>();
        (_copyOf, _copyUntil, _charmedBy, _native, _charmFrom, _lure, _lured) = (new int[capacity], new int[capacity], new int[capacity], new byte[capacity], new int[capacity], new int[capacity], new int[capacity]);
        (_movedAt, _watch) = (new int[capacity], new int[capacity]);
        (Upgrades, _gifts, _giver) = (new int[_sides.Length], new int[_sides.Length * Types.Count], new int[_sides.Length * GiftKinds]);
        (_worn, _giftAt) = (new int[capacity], new int[capacity]);
        (_shelter, _ring, _charge, _chargeOn, _chargedAt, _holdsUntil, _hauled) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new bool[capacity]);
        _folds = new int[capacity];
        (_bareUntil, _loiters, _looks, _wetAt, _locksUntil) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity]);
        (_keeper, _boatAt) = (new int[capacity], new int[capacity]);
        _within = new int[capacity]; _housed = new int[capacity]; _housedAt = new int[capacity];
        (Houses, _burns, _holder, _sidesIn) = ([.. Map.Houses.Select(h => h.Health * 100)], new int[Map.Houses.Length], new int[Map.Houses.Length], new int[Map.Houses.Length]);
        _brick = Houses.Length > 0 ? Enumerable.Range(0, Types.Count).FirstOrDefault(t => Types[t].Role == Role.Command) : -1;
        (_risen, _sits, _mother, _hatch) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity]);
        (_load, _hook, _lifter, _liftFrom, _heldSince, _delivers) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new bool[capacity]);
        (_calledAt, _boards, _boardsSince, _letsOut, _doorAt) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity]);
        Bridges = [.. Map.Bridges.Select(_ => BridgeHealth * 100)];
        (_aloft, _hookFree) = (new int[capacity], new int[2 * Map.Bridges.Length]);
        _wall = Enumerable.Range(0, Types.Count).First(t => Types[t].Role == Role.Command);
        (_breach, _siege) = (new int[capacity], new int[capacity]);
        // These three outlive a unit.
        Generation = new int[capacity];
        _queued = new bool[capacity];
        _plan = new List<(OrderKind, int, int, int)>[capacity];
        _path = new List<PathFinder.Stop>[capacity];
        _rounds = new List<int>[capacity];
        (_circle, _leg, _missed, _band, _reached, _left, _restUntil, _ward) = (new bool[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity]);
        if (!settings.Combat) (_reservedBy[1], _finder.ReservedUntil[1]) = (_reservedBy[0], _finder.ReservedUntil[0]); // the crowd is one army
        foreach (int[] places in _reservedBy) Array.Fill(places, -1);

        // Only of use in a fight, so the crowd test does not count it.
        T[] Fights<T>() where T : unmanaged => settings.Combat ? Each<T>() : new T[capacity];

        T[] Each<T>() where T : unmanaged
        {
            var list = new T[capacity];
            _lists.Add((list, i => list[i] = default, count => System.Runtime.InteropServices.MemoryMarshal.AsBytes(list.AsSpan(0, count))));
            return list;
        }
    }

    /// <summary>From now on each side only knows what its units have seen. Call it when the first units are in place.</summary>
    /// <param name="light">The home ground is always in sight. With bases the buildings do that, as long as they stand.</param>
    public void OpenEyes(bool mapKnown = false, bool light = true)
    {
        var land = new Sightlines(Map);
        Views = [.. Enumerable.Range(0, Sides).Select(side => new TeamView(this, (byte)side, land, mapKnown, light))];
    }

    private delegate ReadOnlySpan<byte> Bytes(int count);
    // Everything that is kept for each unit. A list made with Each is emptied for a new unit in an old slot, and counts
    // in the fingerprint, so nobody has to remember to add it there.
    private readonly List<(Array List, Action<int> Clear, Bytes Read)> _lists = [];

    public int Random(int limit) => _random.Next(limit);

    /// <summary>
    /// Adds a unit at the free place nearest to a cell, or a building with its middle right there: ask CanPlace first.
    /// Returns its slot, or -1 when the match is full.
    /// </summary>
    /// <param name="legs">For a building: it stands on sea legs.</param>
    /// <param name="quietly">Without an event: it was there before.</param>
    public int Add(int type, byte player, int cell, bool legs = false, bool quietly = false)
    {
        _hasRigs |= Types[type].Carries > 0;
        _hasDivers |= Types[type].Dives > 0;
        _hasHackers |= Types[type].Hacks > 0;
        _hasSpies |= Types[type].Robs;
        _hasCharmers |= Types[type].Charms > 0;
        Meet(Types[type]);
        if (!TakeSlot(out int i)) return -1;
        UnitType unit = Types[type];
        Mover kind = unit.Mover;
        byte team = _sides[player];
        if (!unit.IsBuilding && kind != Mover.Air && !unit.IsGiant && !unit.IsOfIsle) cell = FreePlace(i, player, kind, cell, Map.Region(kind, cell));
        (Type[i], Kind[i], Player[i], Team[i], Alive[i]) = (type, kind, player, team, true);
        _hoverersAt = -1;
        Health[i] = unit.Health * 100;
        Legs[i] = legs;
        Born[i] = Tick;
        X[i] = _checkX[i] = unit.IsBuilding ? Map.MiddleX(unit, cell) : Map.CentreX(cell);
        Y[i] = _checkY[i] = unit.IsBuilding ? Map.MiddleY(unit, cell) : Map.CentreY(cell);
        FaceY[i] = 1000 * Map.South(_starts[player]);
        _guard[i] = _fireAt[i] = _march[i] = _step[i] = _attacker[i] = -1;
        _lastSeen[i] = _fought[i] = -10_000;
        Nerve[i] = _character[i] = CalmNerve - 120 + _joined[player]++ * 73 % 241;
        Auto[i] = unit.Ability.Auto; // a boost never holds a unit back. Lock Down does, so tanks wait for permission.
        _empty[i] = unit.Dome > 0;           // it has to charge first
        _leftFire[i] = 0;
        _goal[i] = _later[i] = _spot[i] = Aim[i] = _target[i] = Rally[i] = -1;
        _lastHit[i] = -10_000;
        (Ammo[i], _field[i], AirSince[i]) = (unit.Ammo, -1, Tick);
        if (unit.Dives > 0) _upUntil[i] = Tick + DiveTicks;
        // Two equal units that meet head-on: whoever thinks first wins. So that is drawn anew for every unit and match. If it
        // followed from the slot, the side that is set up first would lose the first fight of nearly every match.
        _beat[i] = Settings.Combat ? (int)(((_seed + 1) * 0x9E3779B97F4A7C15UL ^ (ulong)(IdOf(i) + 1) * 0xC2B2AE3D27D4EB4FUL) * 0xD6E8FEB86659FD93UL >> 40) % 4000 : i;
        if (kind != Mover.Air && !unit.IsOfIsle) Reserve(i, cell, unit.IsBuilding ? int.MaxValue / 2 : 60 * Tide.TicksPerSecond); // nobody parks right at its walls
        if (unit.IsBuilding)
        {
            Map.Block(unit, cell, true);
            for (int other = 0; other < Count; other++) if (Alive[other] && Kind[other] is not (Mover.Fixed or Mover.Air) && Map.IsBlocked(CellOf(other))) MakeRoom(other);
        }
        if (unit.IsGiant) BeginGiant(i);
        if (!quietly) Note(EventKind.Arrived, i, player);
        return i;
    }

    /// <summary>Whether the ground, the sea and what stands there allow a building with its middle at a cell. Units on it do not count: they drive out.</summary>
    public bool CanPlace(int type, int cell, bool legs = false) => Map.SiteFor(Types[type], cell, legs, Tick) == Site.Fine;

    /// <summary>Puts a new unit into the building that made it. It drives out by itself, or to where it is sent.</summary>
    internal int AddInside(int type, int building)
    {
        int cell = CellOf(building), i = Add(type, Player[building], cell);
        if (i < 0) return i;
        // The middle of a building can lie on the edge between two cells. Both sides start in the one nearer to the enemy.
        int aside = IsTurned(i) ? -500 : 500;
        X[i] = _checkX[i] = X[building] + aside;
        Y[i] = _checkY[i] = Y[building] + 500 * Map.South(StartOf(Player[i]));
        return i;
    }

    /// <summary>Takes a unit out of the match that was not lost, such as a building that is sold.</summary>
    internal void Remove(int i, EventKind how = EventKind.Sold, int other = -1) => Destroy(i, how, other);

    /// <summary>The same without a word to anybody, for the guns of a fort that change sides.</summary>
    internal void TakeAway(int i) => Vanish(i, EventKind.Used, -1);

    /// <summary>How many more units and buildings the match has room for. Some of the places may have to wait a little: see TakeSlot.</summary>
    public int FreeSlots => X.Length - Count + _free.Count;

    /// <summary>The slot of a unit that was lost some time ago, or a new one.</summary>
    private bool TakeSlot(out int i)
    {
        i = Count;
        // A side that still remembers the lost unit goes on believing in it, so its slot has to wait. Otherwise an attack
        // that suddenly ends would tell that he is gone.
        int free = -1;
        for (int tries = _free.Count; tries > 0 && free < 0 && _free.Peek().From <= Tick; tries--)
        {
            var next = _free.Dequeue();
            bool wanted = Views.Any(v => v.Remembers(next.Slot));
            for (int other = 0; other < Count && !wanted; other++) wanted = Alive[other] && _target[other] == next.Slot;
            if (wanted) _free.Enqueue(next); else free = next.Slot;
        }
        if (free >= 0)
        {
            i = free;
            Generation[i]++;
            foreach (TeamView view in Views) view.Forget(i);
            foreach (var list in _lists) list.Clear(i);
            _blindUntil[i] = _shieldFrom[i] = _folds[i] = _within[i] = _housed[i] = _housedAt[i] = 0;
            (_drag[i], _brittle[i], _stunned[i]) = (0, 0, false);
            (_store[i], _empty[i], _heat[i], _heatOn[i], _bondDamage[i], _bondRange[i], _fed[i]) = (0, false, 0, 0, 0, 0, false);
            (_haste[i], _rapid[i], _slack[i]) = (0, 0, 0);
            (_keeper[i], _boatAt[i]) = (0, 0);
            (_bareUntil[i], _loiters[i], _looks[i], _wetAt[i], _locksUntil[i]) = (0, 0, 0, 0, 0);
            (_landsAt[i], _setOffAt[i], _overX[i], _overY[i], _downAt[i], _crossFrom[i]) = (0, 0, 0, 0, 0, 0);
            (_copyOf[i], _copyUntil[i], _charmedBy[i], _native[i], _charmFrom[i], _lure[i], _lured[i]) = (0, 0, 0, 0, 0, 0, 0);
            (_movedAt[i], _watch[i], _breach[i], _siege[i]) = (0, 0, 0, 0);
            (_worn[i], _giftAt[i]) = (0, 0);
            (_shelter[i], _ring[i], _charge[i], _chargeOn[i], _chargedAt[i], _holdsUntil[i], _hauled[i], _aloft[i]) = (0, 0, 0, 0, 0, 0, false, 0);
            (_risen[i], _sits[i], _mother[i], _hatch[i]) = (0, 0, 0, 0);
            (_load[i], _hook[i], _lifter[i], _liftFrom[i], _heldSince[i], _delivers[i]) = (0, 0, 0, 0, 0, false);
            (_calledAt[i], _boards[i], _boardsSince[i], _letsOut[i], _doorAt[i]) = (0, 0, 0, 0, 0);
            for (int other = 0; other < Count; other++)
            {
                if (Aim[other] == i) Aim[other] = -1;
                if (_target[other] == i) _target[other] = -1;
                if (_attacker[other] == i) _attacker[other] = -1;
            }
        }
        else if (Count == X.Length) return false;
        else Count++;
        _path[i] = [];
        _plan[i] = [];
        _rounds[i] = [];
        EndStanding(i);
        return true;
    }

    /// <summary>
    /// The number of a unit that no other unit of this match ever has: its slot and its generation. Orders carry ids, so
    /// an order that comes late never reaches the unit that has the slot now. Until a slot is used again both are equal.
    /// </summary>
    public int IdOf(int slot) => Generation[slot] << 16 | slot;

    /// <summary>The slot of a living unit, or -1 when it is gone.</summary>
    public int SlotOf(int id)
    {
        int slot = id & 0xFFFF;
        return id >= 0 && slot < Count && Alive[slot] && Generation[slot] == id >> 16 ? slot : -1;
    }

    /// <summary>Gives an order. It takes effect at the start of the next step.</summary>
    public void Give(Command command) => _commands.Add(command);

    public void Step()
    {
        Searches = CellsSearched = 0;
        Steps.To("orders"); // no text
        FeelWeather();
        FeelNight();
        foreach (Command command in _commands) Obey(command);
        _commands.Clear();
        FillBuckets();
        Steps.To("walls and marches"); // no text
        if (Map.HasWalls) RunWalls();
        March();
        Steps.To("fields, houses and transports"); // no text
        if (Settings.Combat) { FadeCopies(); RunStorms(); RunFields(); Suffer(); if (Houses.Length > 0) RunHouses(); RunDefences(); RunCharms(); RunBroods(); RunLandings(); RunLifts(); RunTransports(); if (Smokes.Count > 0) RunSmokes(); if (Giants.Count > 0) RunGiants(); FindJammers(); CountPending(); FindAlarms(); }
        Steps.To("aiming and shooting"); // no text
        for (int n = 0; n < Count; n++)
        {
            int i = Tick % 2 == 0 ? n : Count - 1 - n; // nobody is always first
            if (!Alive[i]) continue;
            bool part = OfIsle(i), moves = Kind[i] != Mover.Fixed && !part;
            if (part && IsShut(i)) { Aim[i] = -1; continue; }
            bool jet = TypeOf(i).Jet, giant = TypeOf(i).IsGiant;
            if (_stunned[i]) { Aim[i] = -1; if (!jet) continue; }
            if (_landsAt[i] != 0) { Aim[i] = -1; continue; } // it is on a jump, on a cliff or under the ground
            if (giant && IsHelpless(i)) { Aim[i] = -1; continue; }
            if (moves && !jet && !giant && (Tick + _beat[i]) % 40 == 0) Think(i);
            if (Order[i] is OrderKind.Ability or OrderKind.AwaitTide) TakeUp(i);
            else if (Order[i] == OrderKind.LayMines) LayMine(i);
            if (_ward[i] != 0 && (Tick + _beat[i]) % EscortEvery == 0) Attend(i);
            if (!Settings.Combat) continue;
            if (TypeOf(i).Life > 0 && Tick - Born[i] >= TypeOf(i).Life) { Destroy(i, EventKind.Used); continue; }
            if (jet && TypeOf(i).Circles > 0) PilotRound(i);
            else if (jet) { Pilot(i); if (!Alive[i]) continue; }
            else if (moves && !giant && (Tick + _beat[i]) % MindEvery == 0) Mind(i);
            if (IsStopped(i) || NoPower[i] || Tick < _blindUntil[i] || _housed[i] != 0 || _within[i] != 0 && IsStormed(_within[i] - 1)) Aim[i] = -1; else Fight(i);
        }
        Steps.To("mines, abilities and hits"); // no text
        if (Settings.Combat) { RunMines(); Land(); RunAbilities(); if (_hasWalls) RunFireWalls(); Resolve(); SpendDrones(); SinkDrones(); HoldLinks(); RunSpies(); }
        Steps.To("searching ways"); // no text
        FindPaths();
        Steps.To("moving"); // no text
        Move();
        if (Settings.Combat) Crush();
        if (Settings.Combat) { Weather(); Surface(); }
        _knownGuns.Clear();
        Tick++;
        Steps.To("sight"); // no text
        foreach (TeamView view in Views) view.Look();
    }

    /// <summary>A fingerprint of everything that can differ. Two computers in step always show the same one.</summary>
    public ulong Fingerprint()
    {
        var hash = new Hash();
        hash.Add(Tick);
        hash.Add((long)_random.State);
        hash.Add(Count);
        foreach (var list in _lists) hash.Add(list.Read(Count));
        for (int i = 0; i < Count; i++)
        {
            hash.Add(IdOf(i));
            if (_shieldFrom[i] != 0) hash.Add(_shieldFrom[i]);
            if (_folds[i] != 0) hash.Add(_folds[i]);
            if ((_keeper[i] | _boatAt[i]) != 0) hash.Add((long)_keeper[i] << 32 | (uint)_boatAt[i]);
            if (_within[i] != 0) hash.Add(_within[i]);
            AddHoused(ref hash, i);
            if (_store[i] != 0 || _empty[i]) hash.Add((long)_store[i] << 1 | (_empty[i] ? 1L : 0));
            if (_heatOn[i] != 0 || _heat[i] != 0) { hash.Add(_heat[i]); hash.Add(_heatOn[i]); }
            if (_drag[i] != 0 || _brittle[i] != 0 || _stunned[i]) hash.Add((long)_drag[i] << 32 | (uint)(_brittle[i] << 1) | (_stunned[i] ? 1u : 0));
            if (_bondDamage[i] != 0 || _bondRange[i] != 0 || _fed[i]) hash.Add((long)_bondDamage[i] << 32 | (uint)(_bondRange[i] << 1) | (_fed[i] ? 1u : 0));
            if (_blindUntil[i] != 0) hash.Add(_blindUntil[i]); // only where a storm of ash was, so that other matches keep their number
            if ((_landsAt[i] | _setOffAt[i] | _crossFrom[i] | _overX[i] | _overY[i] | _downAt[i]) != 0) { hash.Add((long)_landsAt[i] << 32 | (uint)_setOffAt[i]); hash.Add((long)_overX[i] << 32 | (uint)_overY[i]); hash.Add((long)_downAt[i] << 32 | (uint)_crossFrom[i]); }
            if ((_copyOf[i] | _copyUntil[i]) != 0) { hash.Add(_copyOf[i]); hash.Add(_copyUntil[i]); }
            if ((_charmedBy[i] | _charmFrom[i] | _lure[i] | _lured[i] | _native[i]) != 0) { hash.Add((long)_charmedBy[i] << 32 | (uint)_charmFrom[i]); hash.Add((long)_lure[i] << 32 | (uint)(_lured[i] << 8 | _native[i])); }
            if ((_breach[i] | _siege[i]) != 0) hash.Add((long)_breach[i] << 32 | (uint)_siege[i]);
            if (_flashAt[i] != 0) hash.Add(_flashAt[i]); // only in a match with a night
            if (_slack[i] != 0) hash.Add(_slack[i]);
            if (_haste[i] != 0 || _rapid[i] != 0) hash.Add((long)_haste[i] << 32 | (uint)_rapid[i]);
            if (_movedAt[i] != 0 || _watch[i] != 0) hash.Add((long)_movedAt[i] << 32 | (uint)_watch[i]);
            if ((_shelter[i] | _ring[i] | _charge[i] | _chargeOn[i] | _chargedAt[i] | _holdsUntil[i]) != 0 || _hauled[i]) { hash.Add((long)_shelter[i] << 32 | (uint)(_ring[i] << 1) | (_hauled[i] ? 1u : 0)); hash.Add((long)_charge[i] << 32 | (uint)_chargeOn[i]); hash.Add((long)_chargedAt[i] << 32 | (uint)_holdsUntil[i]); }
            if ((_risen[i] | _sits[i] | _mother[i] | _hatch[i]) != 0) { hash.Add((long)_risen[i] << 32 | (uint)_sits[i]); hash.Add((long)_mother[i] << 32 | (uint)_hatch[i]); }
            if ((_load[i] | _hook[i] | _lifter[i] | _liftFrom[i] | _heldSince[i]) != 0 || _delivers[i]) { hash.Add((long)_load[i] << 32 | (uint)_hook[i]); hash.Add((long)_lifter[i] << 32 | (uint)_liftFrom[i]); hash.Add((long)_heldSince[i] << 1 | (_delivers[i] ? 1L : 0)); }
            if ((_worn[i] | _giftAt[i]) != 0) hash.Add((long)_worn[i] << 32 | (uint)_giftAt[i]);
            if (_leftFire[i] > Tick) hash.Add(_leftFire[i]); // only who waits for the sea under fire
            if (_waits[i] != 0) hash.Add(_waits[i]); // the same: only on large maps
            hash.Add(_queued[i] ? 1 : 0);
            hash.Add(_path[i].Count);
            foreach (PathFinder.Stop stop in _path[i]) hash.Add((long)stop.Cell << 32 | (uint)stop.NotBefore);
            foreach ((OrderKind kind, int cell, int target, int pace) in _plan[i]) { hash.Add((int)kind); hash.Add(cell); hash.Add(target); hash.Add(pace); }
            AddStanding(ref hash, i);
        }
        for (int p = 0; p < Math.Max(6, _sides.Length); p++) hash.Add(_joined[p]); // once there were at most six players, and old matches keep their number
        foreach (int[] numbers in (ReadOnlySpan<int[]>)[LostInBattle, LostToWater]) foreach (int number in numbers) hash.Add(number);
        foreach ((int slot, int from) in _free) hash.Add((long)slot << 32 | (uint)from);
        foreach (Queue<int> queue in _requests) { hash.Add(queue.Count); foreach (int unit in queue) hash.Add(unit); }
        hash.Add(_turn);
        hash.Add(_hosts);
        if (_gifted) foreach (int bought in Upgrades) hash.Add(bought);
        foreach (Suffering one in Sufferings) { hash.Add((long)one.Unit << 32 | (uint)one.What); hash.Add((long)one.Until << 32 | (uint)one.Step); }
        foreach (Breakup ship in Breakups) { hash.Add((long)ship.X << 32 | (uint)ship.Y); hash.Add((long)ship.FaceX << 32 | (uint)ship.FaceY); hash.Add((long)ship.Type << 32 | (uint)(ship.Player << 8 | ship.Rank)); }
        foreach (Storm storm in Storms) { hash.Add((long)storm.X << 32 | (uint)storm.Y); hash.Add((long)storm.Until << 32 | (uint)(storm.Radius << 1)); hash.Add(storm.Player); }
        foreach (Hold hold in Holdings) { hash.Add((long)hold.Unit << 32 | (uint)hold.By); hash.Add(hold.What); }
        foreach (Ember fire in Embers) { hash.Add((long)fire.X << 32 | (uint)fire.Y); hash.Add((long)fire.Until << 32 | (uint)(fire.Gun << 8 | fire.Team)); hash.Add(fire.Shooter); }
        AddMines(ref hash);
        foreach ((int x, int y, int until) in _flares) { hash.Add((long)x << 32 | (uint)y); hash.Add(until); }
        foreach (int cell in Map.Roads) hash.Add((long)cell << 32 | (uint)Map.RoadLeft(cell, 0));
        foreach (Field field in Fields) { hash.Add((long)field.X << 32 | (uint)field.Y); hash.Add((long)field.Until << 32 | (uint)field.Radius); hash.Add(field.What << 9 | field.Player << 1 | (field.Helps ? 1 : 0)); }
        foreach (int left in Bridges) hash.Add(left);
        AddHouses(ref hash);
        AddTransports(ref hash);
        AddSpies(ref hash);
        AddBoons(ref hash);
        AddGiants(ref hash);
        AddIsle(ref hash);
        foreach (Bridge bridge in Map.Bridges) { hash.Add(bridge.Stands ? 1 : 0); if (bridge.Plan.Crane) hash.Add(bridge.Holder); }
        if (Map.HasCranes) AddCranes(ref hash);
        if (Walls.Count > 0) AddWalls(ref hash);
        if (SearchesGoOn) for (int side = 0; side < Sides; side++) { hash.Add(_searching[side].Unit); hash.Add(_searching[side].Unit < 0 ? 0 : _finders[side].Opened); }
        if (Map.Blocks != null) for (int side = 0; side < Sides; side++)
        {
            hash.Add(_finders[side].Memory);
            hash.Add(_secondNow[side].Unit);
            if (_secondNow[side].Unit >= 0) hash.Add((long)_secondNow[side].Goal << 32 | (uint)_secondNow[side].Arrive);
            hash.Add(_secondNow[side].Unit < 0 ? 0 : _patient[side]!.Opened);
            foreach ((int unit, int goal, int arrive) in _second[side]) { hash.Add((long)unit << 32 | (uint)goal); hash.Add(arrive); }
        }
        for (int side = 0; side < (Settings.Combat ? Sides : 1); side++)
        {
            // Few cells are taken, and a large map has 920,000 for each side: so eight or more are looked at at once.
            ReadOnlySpan<int> until = _finder.ReservedUntil[side];
            for (int cell = 0; until[cell..].IndexOfAnyExceptInRange(int.MinValue, Tick) is >= 0 and var next; cell++)
            {
                cell += next;
                hash.Add(cell);
                hash.Add((long)until[cell] << 32 | (uint)_reservedBy[side][cell]);
            }
        }
        foreach (Shot shot in Shots) { hash.Add(shot.Shooter); hash.Add((long)shot.Target << 32 | (uint)shot.Land); hash.Add((long)shot.ToX << 32 | (uint)shot.ToY); hash.Add(shot.Gun << 8 | shot.Power << 1 | (shot.Hits ? 1 : 0)); }
        foreach (TeamView view in Views) hash.Add((long)view.Fingerprint());
        return hash.Value;
    }

    /// <summary>The side of a player.</summary>
    public int SideOf(int player) => _sides[player];
    /// <summary>The start place of a player on the map.</summary>
    public int StartOf(int player) => _starts[player];
    /// <summary>Whether the player of a unit starts at a place that is turned half around: see Map.IsTurned.</summary>
    public bool IsTurned(int unit) => _turned[Player[unit]];
    /// <summary>Whether any enemy of a unit has it in sight.</summary>
    public bool IsSeenByEnemy(int unit)
    {
        foreach (TeamView view in Views) if (view.Team != Team[unit] && view.CanSee(unit)) return true;
        return false;
    }
    public UnitType TypeOf(int i) => Types[Type[i]];
    /// <summary>What a player does better, worked out for each type. The speed, range and sight of a unit are SpeedOf, RangeOf and SightOf.</summary>
    internal Edge EdgeOf(int player) => _edge[player];
    /// <summary>mm per tick on hard ground, with what its country adds and what the weather takes.</summary>
    public int SpeedOf(int i) => OnGround(Kind[i], _edge[Player[i]].Speed[Type[i]]);
    /// <summary>The same for a type that a player has.</summary>
    public int SpeedOf(int player, int type) => OnGround(Types[type].Mover, _edge[player].Speed[type]);
    public int SightOf(int i) => _edge[Player[i]].Sight[Type[i]];
    public int SightOf(int player, int type) => _edge[player].Sight[type];
    /// <summary>The cell where a unit stands, or for one that jumps, climbs or digs the one where it comes down.</summary>
    public int CellOf(int i) => _landsAt[i] == 0 ? Map.CellAt(X[i], Y[i]) : _downAt[i];
    /// <summary>The slot of a target as far as a unit's side knows: also of one that was lost where nobody saw it.</summary>
    private int KnownSlot(int i, int id)
    {
        int slot = id & 0xFFFF;
        return id >= 0 && slot < Count && Generation[slot] == id >> 16 && Knows(i, slot) ? slot : -1;
    }

    /// <summary>The place a unit was ordered to, or -1. A step it takes by itself does not count.</summary>
    public int GoalOf(int i) => _later[i] >= 0 ? _later[i] : Order[i] switch
    {
        OrderKind.None or OrderKind.Retreat or OrderKind.Attack => -1,
        OrderKind.AttackMove => _march[i],
        OrderKind.ForceFire => _fireAt[i],
        _ => _goal[i],
    };

    /// <summary>The slot of the unit it was ordered to attack, or -1.</summary>
    public int TargetOf(int i) => Order[i] == OrderKind.Attack ? _target[i] : -1;

    /// <summary>True when the order has to wait until the sea allows it.</summary>
    public bool WaitsForTide(int i) => _later[i] >= 0 || HoldsBack(i);

    /// <summary>The orders that wait behind the present one. The target is a slot, or -1 when it is gone.</summary>
    public (OrderKind Kind, int Cell, int Target)[] PlanOf(int i) => _plan[i].Count == 0 ? [] : FullPlanOf(i);
    private (OrderKind Kind, int Cell, int Target)[] FullPlanOf(int i) => [.. _plan[i].Select(p => (p.Kind, p.Cell, KnownSlot(i, p.Target)))];

    public bool IsMoving(int i) => _next[i] < _path[i].Count;
    internal IReadOnlyList<PathFinder.Stop> WholeWayOf(int i) => _path[i];

    /// <summary>Where the unit is going, or -1.</summary>
    public int Destination(int i) => IsMoving(i) ? _path[i][^1].Cell : -1;

    public bool IsCaught(int i) => Map.IsClosed(Kind[i], CellOf(i), Tick) && !IsCarried(i);

    /// <summary>Whether a land vehicle stands on what a floating rig of its side has laid on the water.</summary>
    public bool IsCarried(int i)
    {
        if (!_hasRigs || Kind[i] != Mover.Land) return false;
        for (int rig = 0; rig < Count; rig++)
            if (Alive[rig] && TypeOf(rig).Carries is > 0 and var reach && Team[rig] == Team[i] && LaysFloats(rig) && DistanceBetween(rig, i) < (long)reach * reach) return true;
        return false;
    }

    /// <summary>All that can lay floats, for whoever asks about everybody at once.</summary>
    public void ListRigs(List<int> into)
    {
        into.Clear();
        if (!_hasRigs) return;
        for (int rig = 0; rig < Count; rig++) if (Alive[rig] && TypeOf(rig).Carries > 0) into.Add(rig);
    }

    /// <summary>The same as IsCarried, with the list from ListRigs.</summary>
    public bool IsCarried(int i, List<int> rigs)
    {
        if (rigs.Count == 0 || Kind[i] != Mover.Land) return false;
        foreach (int rig in rigs) if (Team[rig] == Team[i] && TypeOf(rig).Carries is var reach && LaysFloats(rig) && DistanceBetween(rig, i) < (long)reach * reach) return true;
        return false;
    }

    /// <summary>A rig carries until it is ordered away. A step aside while it has nothing to do does not count.</summary>
    public bool LaysFloats(int rig) => TypeOf(rig).Carries > 0 && !IsLifted(rig) && (!IsMoving(rig) || Order[rig] == OrderKind.None);

    private bool _hasRigs; // most matches have none, and then nobody has to look for one

    /// <summary>Infantry in deep water: it is slow and cannot do anything, but it does not drown.</summary>
    public bool IsSwimming(int i) => Kind[i] == Mover.Foot && _within[i] == 0 && Map.IsClosed(Mover.Land, CellOf(i), Tick) && !Floats(i);

    /// <summary>True when a unit that is at a cell at this tick could no longer leave it before the water comes (or, for a ship, goes).</summary>
    public bool IsTrap(int team, int type, int cell, int tick)
    {
        Mover kind = Map.Shore(Types[type].Mover);
        if (Map.NeverCloses(kind, cell) || Types[type].Skates || Types[type].Settles > 0 || Types[type].IsSnare) return false;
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
