namespace TidebreakWars.Rules;

/// <summary>
/// What one side knows of a match: the ground it has seen, the enemies it sees now and where it last saw the others.
/// Everything that decides or shows something for a side asks this, never the world itself.
/// </summary>
public sealed class TeamView
{
    private Map Map => _world.Map;
    /// <summary>150 m on the large maps to come. On this small one that would show half of it at the start.</summary>
    public const int BaseSight = 95_000;
    /// <summary>How high above the ground, or above the water it floats on, a unit has its eyes.</summary>
    public const int EyeHeight = 2000;
    /// <summary>A height that sees over everything, for aircraft, sweeps and flares.</summary>
    public const int FromAbove = int.MaxValue;
    /// <summary>The height of what sees over all hills and stands there for good: a base, a vent, a place. It does not see into smoke; an aircraft, a photo and a flare do.</summary>
    public const int Tower = 900_000;
    /// <summary>An enemy at the edge of sight stays visible for half a second, so that it does not flicker.</summary>
    public const int Linger = Tide.TicksPerSecond / 2;
    /// <summary>Who shoots at a side shows himself to it for this long.</summary>
    public const int ShotShows = 3 * Tide.TicksPerSecond;
    private const int ShotReach = 8000;

    public readonly byte Team;
    public readonly Vision Vision;
    public readonly Sightlines Land;
    /// <summary>For each type: enemies that this side has seen fall, to a shell or to the sea.</summary>
    public readonly int[] Fallen;
    private readonly int[,] _fallen;            // the same for each side alone
    /// <summary>How many units of a type it has seen a side lose.</summary>
    public int FallenOf(int side, int type) => _fallen[side, type];
    private readonly World _world;
    private readonly int[] _generation, _seenAt, _lastX, _lastY, _lastHealth;
    private readonly bool[] _met, _gone, _fell;
    private readonly List<(int Source, int Until)> _lights = [];

    /// <param name="land">Shared by both sides, so that smoke blocks everybody.</param>
    /// <param name="mapKnown">The ground is known from the start. The enemy still shows only in sight.</param>
    public TeamView(World world, byte team, Sightlines land, bool mapKnown = false, bool light = true)
    {
        (_world, Team, Land, Vision) = (world, team, land, new Vision(land));
        int capacity = world.X.Length;
        (Fallen, _fallen) = (new int[world.Types.Count], new int[world.Sides, world.Types.Count]);
        (_generation, _seenAt, _lastX, _lastY, _lastHealth, _met, _gone, _fell) = (new int[capacity], new int[capacity], new int[capacity], new int[capacity], new int[capacity], new bool[capacity], new bool[capacity], new bool[capacity]);
        Array.Fill(_seenAt, int.MinValue / 2);
        _ruins = new bool[world.Houses.Length];
        (_foundBy, _overheadOf) = (new int[capacity], new int[capacity]);
        if (mapKnown) Vision.KnowAll();
        for (int start = 0; start < Map.Plan.Starts.Length && light; start++)
            if (Map.SideAt(start) == team && Map.Home(start, Mover.Tank) is var home) Light(-1, Map.CentreX(home), Map.CentreY(home), Tower, BaseSight, int.MaxValue);
        Look();
    }

    /// <summary>Own units, and enemies in sight.</summary>
    public bool CanSee(int unit) => _world.Alive[unit] && (_world.Team[unit] == Team || Witnessed(unit));

    /// <summary>Like CanSee, but also true for a unit that was in sight when it was lost.</summary>
    public bool Witnessed(int unit) => _world.Team[unit] == Team || _seenAt[unit] >= _world.Tick - Linger;

    /// <summary>An enemy this side has seen, does not see now, and has not found missing from that place.</summary>
    public bool Remembers(int unit) => _met[unit] && !_gone[unit] && !CanSee(unit);

    /// <summary>Whether this side has ever seen the unit, so that it knows what it is.</summary>
    public bool HasMet(int unit) => _world.Team[unit] == Team || _met[unit];

    /// <summary>Whether this side has seen the enemy fall.</summary>
    public bool SawFall(int unit) => _fell[unit];

    /// <summary>Whether this side sees or hears that something happened. Who takes a vent is told to everybody.</summary>
    public bool Notices(in Event happened) => happened.Kind switch
    {
        EventKind.VentTaken or EventKind.PowerBuilt or EventKind.PowerReady or EventKind.Launched or EventKind.Struck or EventKind.CalledOff or EventKind.BridgeDown or EventKind.BridgeUp or EventKind.LandStirs or EventKind.LandWakes or EventKind.RockFell or EventKind.LandSettles or EventKind.SideOut or EventKind.PlayerOut or EventKind.GaveUp or EventKind.PlaceTaken or EventKind.WaveCame or EventKind.WaveOver or EventKind.HarbourTaken or EventKind.HarbourMoves or EventKind.HarbourMoved or EventKind.GiantBegun or EventKind.GiantWakes or EventKind.GiantFalls or EventKind.GiantDown or EventKind.PlayerDown or EventKind.PlayerUp or EventKind.Gift or EventKind.IsleTurns or EventKind.IsleStep or EventKind.IsleShoots or EventKind.IsleHits or EventKind.IslePartGone or EventKind.IsleFalls => true,
        EventKind.PlaceShows => happened.Other == Team,
        EventKind.LastShown => happened.Other != Team,
        EventKind.Robbed => _world.Team[happened.Unit] == Team || _world.SideOf(happened.Other) == Team, // nobody else is told
        EventKind.MissionSaid or EventKind.GoalGiven or EventKind.GoalDone => Team == 0, // Unit is a number in the plan of the mission
        EventKind.Copied => _world.Team[happened.Unit] == Team, // the others are to be fooled
        EventKind.Charmed or EventKind.Freed => _world.Team[happened.Unit] == Team || _world.SideOf(_world.NativeOf(happened.Unit)) == Team || Witnessed(happened.Unit),
        EventKind.Ready or EventKind.Refused or EventKind.NoMoney or EventKind.LowPower or EventKind.PowerBack or EventKind.Salvaged or EventKind.CommandLost or EventKind.GoldBrought or EventKind.TruckHit or EventKind.Upgraded => _world.SideOf(happened.Unit) == Team,
        EventKind.BoonOpen => _world.SideOf(happened.Unit) == Team,
        EventKind.BoonUsed or EventKind.BoonWorks => _world.SideOf(happened.Unit) == Team || happened.Other == (int)BoonKind.Hold || Vision.Sees(happened.X, happened.Y),
        EventKind.MineLaid => _world.Team[happened.Unit] == Team,
        EventKind.MineHit => _world.Team[happened.Unit] == Team || _world.SideOf(happened.Other) == Team || Vision.Sees(happened.X, happened.Y),
        EventKind.MineGone => (happened.Other >> Team & 1) != 0,
        EventKind.OilBurst => Vision.Sees(happened.X, happened.Y),
        EventKind.HouseBurns or EventKind.HouseFell => SeesHouse(happened.Unit),
        EventKind.WallUp or EventKind.WallDown or EventKind.WallSold => _world.SideOf(happened.Other) == Team || Vision.Sees(happened.X, happened.Y), // Unit is a piece, no slot
        EventKind.ShotAtStrike or EventKind.Intercepted => Witnessed(happened.Unit),
        EventKind.Shot or EventKind.Miss => Witnessed(happened.Unit) && Witnessed(happened.Other),
        EventKind.Impact => happened.Other >= 0 && _world.Team[happened.Other] == Team || Vision.Sees(happened.X, happened.Y),
        EventKind.FromAmbush => _world.Team[happened.Other] == Team || Witnessed(happened.Unit), // whoever is hit learns by whom
        EventKind.FlareUp => Witnessed(happened.Unit) || Vision.Sees(happened.X, happened.Y),
        EventKind.Capturing or EventKind.Captured => _world.Team[happened.Unit] == Team || Witnessed(happened.Unit),
        _ => Witnessed(happened.Unit),
    };

    /// <summary>Where and how an enemy was when it was last in sight.</summary>
    public (int X, int Y, int Health, int Tick) LastSeen(int unit) => (_lastX[unit], _lastY[unit], _lastHealth[unit], _seenAt[unit]);

    /// <summary>Whether this side has ever seen a place. Takes a cell of the Map.</summary>
    public bool Knows(int cell) => Vision.Knows(Map.CentreX(cell), Map.CentreY(cell));

    /// <summary>Whether this side sees a place now. Takes a cell of the Map.</summary>
    public bool Sees(int cell) => Vision.Sees(Map.CentreX(cell), Map.CentreY(cell));

    /// <summary>
    /// Shows a piece of the map for some time: a base, a sweep, a flare. Lights with the same source replace each other;
    /// a source below 0 is never replaced.
    /// </summary>
    public void Light(int source, int x, int y, int height, int reach, int until)
    {
        Vision.FindLamps();
        int free = source < 0 ? -1 : _lights.FindIndex(l => l.Source == source && l.Until > _world.Tick);
        if (free < 0) free = _lights.FindIndex(l => l.Until <= _world.Tick);
        if (free < 0) { free = _lights.Count; _lights.Add(default); }
        _lights[free] = (source, until);
        Vision.Look(_world.X.Length + free, x, y, height, reach, lamp: true);
    }

    /// <summary>An enemy fired at this side: the place he fired from shows for three seconds, even up on a cliff.</summary>
    public void ShotBy(int enemy)
    {
        if (!CanSee(enemy) || _lights.Exists(l => l.Source == enemy && l.Until > _world.Tick)) Light(enemy, _world.X[enemy], _world.Y[enemy], FromAbove, ShotReach, _world.Tick + ShotShows);
    }

    /// <summary>This side has to see somebody from now on, also when its own eyes there are gone in a moment.</summary>
    internal void Expose(int enemy) => Light(enemy, _world.X[enemy], _world.Y[enemy], FromAbove, ShotReach, _world.Tick + ShotShows);

    /// <summary>A building looks out from its roof.</summary>
    private const int RoofHeight = 6000;

    /// <summary>Height of a unit's eyes in mm. Ships and hovercraft rise with the sea; a tank stands on the ground.</summary>
    public static int EyeOf(World world, int unit)
    {
        if (world.Kind[unit] == Mover.Air || world.TypeOf(unit).IsGiant || world.OfIsle(unit)) return FromAbove;
        int cell = world.CellUnder(unit), ground = world.Map.Floor[cell];
        if (world.Kind[unit] == Mover.Foot && world.Map.KindAt(cell) is { IsRoof: true } roof && !(world.Map.HouseAt(cell) is >= 0 and var house && world.IsRuin(house))) return ground + roof.Tall + EyeHeight; // on the roof
        if (world.Kind[unit] == Mover.Fixed) return Math.Max(ground, world.Legs[unit] ? Tide.FloodLevel : world.TypeOf(unit).OnWater ? 0 : ground) + RoofHeight;
        return (world.Kind[unit] == Mover.Tank ? ground : Math.Max(ground, world.Map.Clock.Level(world.Tick))) + EyeHeight;
    }

    /// <summary>An own unit obeys an enemy from now on. It has no eyes for this side any more, and everybody saw it go.</summary>
    internal void Lose(int unit)
    {
        _hidersAreKnown = false;
        Vision.Close(unit);
        (_met[unit], _gone[unit], _fell[unit], _seenAt[unit]) = (true, false, false, _world.Tick);
        (_lastX[unit], _lastY[unit], _lastHealth[unit]) = (_world.X[unit], _world.Y[unit], _world.Health[unit]);
    }

    private readonly List<int> _hiders = [];
    private bool _hidersAreKnown, _hidersHaveGifts;

    /// <summary>All that this side has met, has not seen fall, and that could be hiding somewhere, in the order of their slots. Whether they do has to be asked.</summary>
    internal List<int> Hiders()
    {
        bool gifts = _world.HasGifts; // with nets everybody can lie still
        if (_hidersAreKnown && _hidersHaveGifts == gifts) return _hiders;
        _hidersAreKnown = true;
        _hidersHaveGifts = gifts;
        _hiders.Clear();
        for (int i = 0; i < _world.Count; i++) if (_met[i] && !_fell[i] && _world.TypeOf(i) is var type && (gifts || type.Robs || type.Dives + type.Stealth + type.Still > 0)) _hiders.Add(i);
        return _hiders;
    }

    /// <summary>A new unit has the slot of an old one.</summary>
    /// <summary>This side is out of the match. It will not look any more, so nothing waits for it to find out what has fallen.</summary>
    internal void Leave() { for (int i = 0; i < _met.Length; i++) _gone[i] = true; }

    internal void Forget(int slot)
    {
        _hidersAreKnown = false;
        _generation[slot] = _world.Generation[slot];
        (_seenAt[slot], _met[slot], _gone[slot], _fell[slot]) = (int.MinValue / 2, false, false, false);
        Vision.Close(slot);
    }

    /// <summary>A fingerprint of everything this side knows, and of nothing else.</summary>
    public ulong Fingerprint()
    {
        ulong hash = 14695981039346656037UL;
        void Add(ulong value) { hash = (hash ^ value) * 1099511628211UL; hash ^= hash >> 29; }
        foreach (ulong part in Vision.Seen) Add(part);
        foreach (ulong part in Vision.Found) Add(part);
        for (int i = 0; i < _world.Count; i++)
        {
            if (_world.Team[i] == Team || !_met[i]) continue;
            Add((ulong)i << 2 | (_gone[i] ? 2UL : 0) | (CanSee(i) ? 1UL : 0));
            Add((uint)_lastX[i]); Add((uint)_lastY[i]); Add((uint)_lastHealth[i]); Add((ulong)_seenAt[i]);
        }
        for (int n = 0; n < _ruins.Length; n++) if (_ruins[n]) Add((ulong)n);
        for (int type = 0; type < Fallen.Length; type++) if (Fallen[type] != 0 || !_world.Types[type].IsOfPlace && !_world.Types[type].OfGiants && !_world.Types[type].IsOfIsle) Add((ulong)Fallen[type]); // only where there are places or giants, so that other matches keep their number
        return hash;
    }

    /// <summary>A unit shows when its middle is in sight. A building is large: one of its corners is enough.</summary>
    private bool Shows(int unit)
    {
        int x = _world.X[unit], y = _world.Y[unit];
        if (_world.OfIsle(unit)) return !_world.IsShut(unit); // nothing so large can hide, and whoever knows where it is knows where its guns are
        if (Vision.Sees(x, y)) return FoundWithin(unit) is var near && (near == int.MaxValue || IsNear(unit, near));
        if (_world.Kind[unit] == Mover.Air && !_world.HugsGround(unit) || _world.TypeOf(unit).IsGiant) return IsOverhead(unit) && (FoundWithin(unit) is var least && (least == int.MaxValue || IsNear(unit, least)));
        if (_world.Kind[unit] != Mover.Fixed) return false;
        UnitType type = _world.TypeOf(unit);
        int wide = (type.Wide - 1) * Map.CellSize / 2, deep = (type.Deep - 1) * Map.CellSize / 2;
        return Vision.Sees(x - wide, y - deep) || Vision.Sees(x + wide, y - deep) || Vision.Sees(x - wide, y + deep) || Vision.Sees(x + wide, y + deep);
    }

    private readonly bool[] _ruins;             // houses that this side has seen fallen
    /// <summary>Whether this side knows that a house has fallen.</summary>
    public bool KnowsRuin(int house) => _ruins[house];

    /// <summary>How many more squads this side thinks fit into a house. It does not know what happened there out of its sight.</summary>
    /// <param name="but">Somebody who does not count.</param>
    public int RoomIn(int house, int but = -1) => _ruins[house] ? 0 : _world.IsRuin(house) || _world.Burns(house) && !SeesHouse(house) ? Map.Houses[house].Room : _world.RoomFor(Team, house, but);

    /// <summary>Whether one of its doors is in sight.</summary>
    public bool SeesHouse(int house)
    {
        foreach (int door in Map.Houses[house].Doors) if (Sees(door)) return true;
        return false;
    }

    /// <summary>How far somebody in the middle of smoke sees.</summary>
    public const int SmokeSight = 12_000;

    /// <summary>How near one has to be to see who stands in a wood.</summary>
    public const int WoodSight = 16_000;

    /// <summary>
    /// How near somebody has to be to see a unit that is in sight, in mm. int.MaxValue: it does not hide. This is the one
    /// place that knows who is hard to see. Sonar and a sweep find it from further away: World.FindsWithin.
    /// </summary>
    public int FoundWithin(int unit)
    {
        World world = _world;
        UnitType type = world.TypeOf(unit);
        if (world.IsUnder(unit)) return InNight(world.IsSilent(unit) ? type.Dives / 2 : type.Dives);
        if (world.IsBelow(unit)) return world.UpIn(unit) <= World.Shakes ? int.MaxValue : World.ShakesWithin;
        if (world.IsSunk(unit)) return InNight(type.Sinks);
        if (world.IsMasked(unit)) return 1; // nobody finds him out from any distance: World.Spies.cs says when his mask falls
        // Of all that hides it, the best counts.
        int near = type.Stealth > 0 ? type.Stealth : int.MaxValue;
        if (world.Kind[unit] == Mover.Fixed) return near == int.MaxValue ? near : InNight(near);
        if (type.Glides > 0 && world.IsGliding(unit)) near = Math.Min(near, type.Glides);
        if (world.StillOf(unit) is > 0 and var still && world.IsLying(unit)) near = Math.Min(near, still);
        if (world.Storms.Count > 0 && world.IsVeiled(unit)) near = Math.Min(near, World.StormSight);
        if (near > WoodSight && !type.IsGiant /* it looks over every tree */ && world.Kind[unit] != Mover.Air && world.CellUnder(unit) is var cell && world.Map.Hides(cell) && !world.Map.IsDeck(cell)) near = WoodSight;
        return near == int.MaxValue ? near : InNight(near);
    }

    /// <summary>At night one has to be nearer. Sonar, radar and a sweep do not care.</summary>
    private int InNight(int near) => near * _world.Gloom.Finds / 100;

    /// <summary>Whether a unit that hides is seen: somebody is close to it, or it has just fired.</summary>
    private bool IsNear(int unit, int near)
    {
        if (!_world.IsSilent(unit)) foreach ((int source, int until) in _lights) if (source == unit && until > _world.Tick) return true;
        if (Watches(_foundBy[unit]) && Finds(_foundBy[unit])) return true;
        foreach (int i in _watch) if (Finds(i)) { _foundBy[unit] = i; return true; }
        return false;

        bool Finds(int i) => _world.FindsWithin(i, unit, near) is var reach && _world.DistanceBetween(i, unit) < (long)reach * reach;
    }

    private readonly List<int> _watch = []; // who of this side has his eyes open in this tick: Look finds them once and not anew for each aircraft of the others

    /// <summary>Aircraft show to everybody who is near enough. No hill or cliff hides them.</summary>
    private bool IsOverhead(int unit)
    {
        int x = _world.X[unit], y = _world.Y[unit];
        if (Watches(_overheadOf[unit]) && Sees(_overheadOf[unit])) return true;
        if (_eyes.Length < _watch.Count) _eyes = new (int, int, long, int)[_world.X.Length];
        if (!_eyesAreThere) for (int n = 0; n < _watch.Count; n++) { int i = _watch[n]; long most = _world.TypeOf(i).Sight; _eyes[n] = (_world.X[i], _world.Y[i], most * most, i); }
        _eyesAreThere = true;
        foreach ((int atX, int atY, long square, int i) in _eyes.AsSpan(0, _watch.Count))
        {
            long dx = atX - x, dy = atY - y;
            if (dx * dx + dy * dy < square && Sees(i)) { _overheadOf[unit] = i; return true; }
        }
        return false;

        bool Sees(int i)
        {
            long dx = _world.X[i] - x, dy = _world.Y[i] - y, sight = _world.TypeOf(i).Sight;
            // Weather and night only make it shorter.
            if (dx * dx + dy * dy < sight * sight && _world.InWeather(i, (int)sight) is var now && dx * dx + dy * dy < (long)now * now) return true;
            return false;
        }
    }

    // Who has seen somebody will most likely see him in the next tick too, so he is asked first. It only saves time: the answer is whether anybody sees him.
    private readonly int[] _foundBy, _overheadOf;
    private (int X, int Y, long Square, int Slot)[] _eyes = []; // where those of _watch are and how far they see at most, one behind the other
    private bool _eyesAreThere;
    private bool Watches(int i) => _world.Team[i] == Team && _world.Alive[i] && !_world.IsAboard(i);

    /// <summary>Looks through all eyes of this side. Call it once a tick.</summary>
    public void Look()
    {
        _hidersAreKnown = false;
        Vision.FindLamps();
        World world = _world;
        int tick = world.Tick;
        _watch.Clear();
        _eyesAreThere = false;
        for (int i = 0; i < world.Count; i++)
        {
            if (_generation[i] != world.Generation[i]) Forget(i);
            if (world.Team[i] != Team) continue;
            if (world.Alive[i] && !world.IsAboard(i)) { _watch.Add(i); Vision.Look(i, world.X[i], world.Y[i], EyeOf(world, i), world.EyesOf(i)); }
            else Vision.Close(i);
        }
        for (int n = 0; n < _lights.Count; n++) if (_lights[n].Until <= tick) Vision.Close(world.X.Length + n);
        Vision.Combine(tick);
        for (int n = 0; n < _ruins.Length; n++) if (!_ruins[n] && world.IsRuin(n) && SeesHouse(n)) _ruins[n] = true;
        // Whoever jams shines on every radar.
        bool radar = false;
        for (int i = 0; i < world.Count && !radar; i++) radar = world.Alive[i] && world.Team[i] == Team && world.TypeOf(i).Role == Role.Tech && !world.IsStopped(i);
        for (int i = 0; i < world.Count; i++)
        {
            if (world.Team[i] == Team) continue;
            if (world.Alive[i] && !world.IsAboard(i) && (Shows(i) || radar && world.TypeOf(i).Jams > 0)) _seenAt[i] = tick;
            if (CanSee(i))
            {
                (_met[i], _gone[i]) = (true, false);
                (_lastX[i], _lastY[i], _lastHealth[i]) = (world.X[i], world.Y[i], world.Health[i]);
            }
            // It was seen to fall, or somebody looked at the place where it was and it is not there any more.
            else if (_met[i] && !_gone[i])
            {
                _fell[i] = Witnessed(i);
                _gone[i] = _fell[i] || Vision.Sees(_lastX[i], _lastY[i]);
                if (_fell[i] && !world.IsCopy(i)) { Fallen[world.Type[i]]++; _fallen[world.Team[i], world.Type[i]]++; }
            }
        }
    }

    /// <summary>Whether the middle or the rim of a circle is in sight. Nobody sees into smoke, so its rim tells of it.</summary>
    public bool SeesRim(int x, int y, int radius)
    {
        if (Vision.Sees(x, y)) return true;
        int rim = radius + 5000, slant = rim * 7 / 10;
        foreach ((int dx, int dy) in (ReadOnlySpan<(int, int)>)[(rim, 0), (-rim, 0), (0, rim), (0, -rim), (slant, slant), (-slant, slant), (slant, -slant), (-slant, -slant)])
            if (Vision.Sees(x + dx, y + dy)) return true;
        return false;
    }
}
