namespace TidebreakWars.Rules;

/// <summary>What one drill showed. All times in seconds, for one unit on average when it says nothing else.</summary>
/// <param name="Free">What the way takes one unit that has it for itself.</param>
/// <param name="Took">What it took.</param>
/// <param name="Extra">Metres driven too much, in percent of the way.</param>
/// <param name="Spins">Full turns on the spot, without those that it had to make.</param>
/// <param name="Swings">How often it went back where it came from.</param>
/// <param name="Stood">Seconds in which it wanted to go on and did not.</param>
/// <param name="Silent">Seconds with a target in range, loaded, and no shot.</param>
/// <param name="Wet">Seconds in water that is no good for it.</param>
/// <param name="Drowned">Units lost to the water.</param>
/// <param name="Missing">Units that never came to where they were sent.</param>
/// <param name="Apart">Seconds from the first tenth of them to the ninth.</param>
internal sealed record DrillResult(string Drill, string Unit, int Count, double Free, double Took, double Extra, double Spins, double Swings, double Stood, double Silent, double Wet, int Drowned, int Missing, double Apart, ulong Print, double Inside = 0)
{
    /// <summary>What a player would call silly, in points: 1 is about one second that somebody watches with a frown. Whoever is lost or never comes counts for a hundred.</summary>
    public double Silly => 100.0 * (Drowned + Missing) / Count + Math.Max(0, Took - Free * 1.1 - 2) * Math.Min(1, 20 / Math.Max(1, Free)) + Math.Max(0, Extra - 5) / 4 + 15 * Spins + 4 * Swings + 2 * Stood + 3 * Silent + 3 * Wet + 2 * Inside;
    public override string ToString() => $"{Drill,-12} {Unit,-14} {Count,3} | {Silly,6:F1} | {Free,5:F0} {Took,5:F0} {Extra,5:F0}% {Spins,5:F2} {Swings,5:F2} {Stood,5:F1} {Silent,5:F1} {Wet,5:F1} {Drowned,4} {Missing,4} {Apart,5:F0} {Inside,5:F1}";
    public const string Head = "drill        unit         how many |  silly |  free  took extra spins swing stood silent wet  drown miss apart inside";
}

/// <summary>Drills for every way of moving: short scenes on the drill ground, each with one question. docs/drills.md</summary>
internal sealed class Drill
{
    private const int Second = Tide.TicksPerSecond;
    private const int Wide = DrillGround.Wide;

    /// <summary>One unit for each way of moving.</summary>
    public static readonly string[] Units = ["halberd", "colossus", "gun-truck", "steppe-raider", "skiff-lancer", "turtle", "riflemen", "splinter", "lamplighter", "groundswell", "shrike", "kestrel", "longlight"];

    public readonly World World;
    private Map Land => World.Map;
    private readonly int _type;
    private UnitType Unit => World.Types[_type];
    private readonly string _name;
    private readonly List<One> _all = [];
    private readonly List<(int Tick, Action Do)> _later = [];
    private int _until, _begins;
    private bool _fights, _stays;                   // it is about shooting, or about nothing but staying alive
    /// <summary>For a film: called after each tick.</summary>
    public Action<World>? Watch;

    // Somebody who is looked at, and what he did.
    private readonly bool _real;

    private sealed class One
    {
        public int Unit, Id, From, FaceX, FaceY, LastX, LastY, WayX, WayY, HeadX, HeadY, There = -1, Settled, Shot = -1000;
        public readonly List<int> Goals = [];
        public double Driven, Turned, Needed;
        public bool Done;
        public int Swings, Stood, Silent, Wet, SwungAt = -100;
    }

    private Drill(string name, string unit, SeaSpeed sea = SeaSpeed.LowWater, int second = 0)
    {
        Map map = DrillGround.New(sea);
        if (second > 0) map.Clock.Begin(second);
        World = new World(1, 200, WorldSettings.WithBases, map: map) { KeepEvents = true };
        (_name, _type) = (name, World.Types.Find(unit));
    }

    // A long way on a map that people play on.
    private Drill(string map, string unit, ulong seed)
    {
        World = new World(seed, 400, WorldSettings.WithBases, map: new Map(map, seed)) { KeepEvents = true };
        (_name, _type, _real) = (map, World.Types.Find(unit), true);
    }

    /// <summary>Three groups at once, each some 1.5 km through what is really there, with the sea coming and going. Their ways cross.</summary>
    /// <param name="metres">How far, in a straight line.</param>
    public static DrillResult? March(string map, string unit, int each, ulong seed, int metres = 1300, Wit without = Wit.None, Action<World>? watch = null)
    {
        var drill = new Drill(map, unit, seed) { Watch = watch };
        for (int p = 0; p < drill.World.Wits.Length; p++) drill.World.Wits[p] &= ~without;
        return drill.SetMarch(each, Math.Min(metres * 1000L, Math.Min(drill.Land.Wide, drill.Land.High) * 1300L), new Random64(seed * 7919 + 13)) ? drill.Play() : null;
    }

    private bool SetMarch(int each, long far, Random64 dice)
    {
        Map land = Land;
        Mover mover = Unit.Mover;
        World.OpenEyes(mapKnown: true, light: false);
        _begins = 2;
        int region = land.Region(mover, land.Home(0, mover));
        int side = Numbers.Sqrt(each) * Math.Max(2, Unit.Reach * 2 / Map.CellSize) / 2 + 2;
        // Room for a whole block, on ground that no sea reaches.
        bool Room(int cell)
        {
            int free = 0, all = 0;
            for (int y = -side; y <= side; y += 2) for (int x = -side; x <= side; x += 2, all++) if (land.InGrid(cell + y * land.Width + x) && cell % land.Width + x is var cx && cx >= 0 && cx < land.Wide && land.CanPark(mover, cell + y * land.Width + x) && land.NeverCloses(mover, cell + y * land.Width + x) && land.Region(mover, cell + y * land.Width + x) == region) free++;
            return free * 10 >= all * 9;
        }
        int Pick(Func<int, bool> good) { for (int n = 0; n < 20_000; n++) if (dice.Next(land.Cells) is var c && land.Has(c) && good(c) && Room(c)) return c; return -1; }
        var ways = new List<(int From, int To)>();
        for (int n = 0; n < 3; n++)
        {
            // The others begin and end beside the first one, so that all of them want through the same places.
            int from = Pick(c => ways.Count == 0 || land.Between(c, ways[0].From) is > 60_000L * 60_000 and < 200_000L * 200_000 && ways.All(w => land.Between(c, w.From) > 60_000L * 60_000));
            if (from < 0) return false;
            int to = Pick(c => ways.Count == 0 ? Math.Abs(Math.Sqrt(land.Between(c, from)) - far) < far / 12 : land.Between(c, ways[0].To) is > 60_000L * 60_000 and < 200_000L * 200_000 && ways.All(w => land.Between(c, w.To) > 60_000L * 60_000));
            if (to < 0) return false;
            if (ways.Count == 2) (from, to) = (to, from);   // the third comes the other way
            ways.Add((from, to));
            var us = new List<int>();
            for (int k = 0; k < each; k++) us.Add(World.Add(_type, 0, from, quietly: true));
            Look([.. us]);
            World.Give(new Command(0, OrderKind.Move, to, -1, [.. us.Select(World.IdOf)]));
            foreach (One one in _all) if (us.Contains(one.Unit)) one.Goals.Add(to);
        }
        return true;
    }

    private static int At(int x, int y) => DrillGround.At(x, y);

    // ---- Setting a scene ----

    /// <summary>So many of them around a place, all looking one way.</summary>
    private int[] Stand(int count, int x, int y, int faceX, int faceY, byte player = 0, int type = -1)
    {
        var made = new List<int>();
        for (int n = 0; n < count; n++)
        {
            int i = World.Add(type < 0 ? _type : type, player, At(x, y), quietly: true);
            if (World.Kind[i] == Mover.Air && count > 1) (World.X[i], World.Y[i]) = (World.X[i] + (n % 8 - 4) * 7000, World.Y[i] + (n / 8 - count / 16) * 7000); // nobody keeps a place for them
            (World.FaceX[i], World.FaceY[i]) = (faceX, faceY);
            made.Add(i);
        }
        return [.. made];
    }

    private void Look(int[] units) { foreach (int i in units) _all.Add(new One { Unit = i, Id = World.IdOf(i), From = World.CellOf(i), FaceX = World.FaceX[i], FaceY = World.FaceY[i], LastX = World.X[i], LastY = World.Y[i], HeadX = World.FaceX[i], HeadY = World.FaceY[i] }); }

    private void Send(int[] units, int x, int y, OrderKind how = OrderKind.Move, bool then = false, bool counts = true)
    {
        World.Give(new Command(World.Player[units[0]], how, At(x, y), -1, [.. units.Select(World.IdOf)], Queue: then));
        if (counts) foreach (One one in _all) if (units.Contains(one.Unit)) { if (!then) one.Goals.Clear(); one.Goals.Add(At(x, y)); }
    }

    private void After(double seconds, Action what) => _later.Add((_begins + (int)(seconds * Second), what));

    private void Building(string id, int x, int y) => World.Add(World.Types.Find(id), 0, At(x, y), quietly: true);

    // ---- The drills ----

    private bool Flies => Unit.Mover == Mover.Air || Unit.IsGiant;
    private bool Sails => Unit.Mover == Mover.Ship;
    private bool Large => Unit.Reach > 11_000;

    /// <summary>All drills by name, with how many units each is made. For a unit that has no use for it: nothing.</summary>
    public static readonly (string Name, int[] Counts, string What)[] All =
    [
        ("start", [1], "Turns round, goes 70 m, then across, and stops right there"),
        ("crowd", [1, 12, 60], "All to one point"),
        ("slope", [1, 12], "Along the side of a hill"),
        ("over", [1, 12], "Over the hill"),
        ("bridge", [12, 60], "Over a bridge, half of them in each direction"),
        ("bridge-one", [12, 60], "Over a bridge, and nobody comes the other way"),
        ("gate", [12, 60], "Through a gate in a wall of their own"),
        ("gap", [1, 12, 60], "Through a gap of two cells, for ships a strait"),
        ("gap-both", [12], "The same, half of them in each direction"),
        ("through", [12, 60], "Two groups through each other"),
        ("built", [12], "Three buildings come up right in their way"),
        ("built-on", [12], "Somebody builds where they stand, then they go to the other side of it"),
        ("harbour", [2, 8], "Half of them out of the harbour and half into it"),
        ("tide", [1, 12], "Stands on the flats while the water rises, or a ship while it falls"),
        ("tide-go", [1, 12], "Is sent along the flats just before the water comes"),
        ("ashore", [1, 12, 60], "From the field into the sea, and on to another place on land"),
        ("ferry", [4, 12], "Into landing craft, along the shore, out again and up to the field"),
        ("sortie", [1, 12], "From their airfields to one target and back"),
        ("edge", [1, 12], "An enemy who stands just within the range"),
        ("beyond", [1, 12], "Is told to attack one who stands a little out of range"),
        ("wall", [1, 12], "A wall between shooter and target"),
        ("behind", [1, 12], "A target that goes behind a hill"),
        ("flyer", [1, 12], "A target that flies past"),
        ("diver", [1, 6], "A target that dives"),
        ("hurry", [1, 12], "Twelve orders in four seconds, to places near each other"),
        ("changes", [1, 12], "Is sent there and back again, six times, and then there"),
    ];

    /// <summary>How many cells each fleet of the harbour lies aside of its place at the start. One ship that lies elsewhere changes much there, so its test takes the mean of them all.</summary>
    private static readonly (int X, int Y)[] _asides = [(0, 0), (-3, 2), (3, -2), (-2, -4), (4, 3)];
    public static int Starts => _asides.Length;
    private int _start;

    /// <summary>Plays one drill. Nothing when it means nothing for this unit.</summary>
    /// <param name="start">Only for the harbour: from which of its starts.</param>
    public static DrillResult? Run(string name, string unit, int count, Action<World>? watch = null, Wit without = Wit.None, int start = 0)
    {
        Drill drill = name switch { "tide" or "tide-go" => new Drill(name, unit, SeaSpeed.Normal, Catalogue.Standard[Catalogue.Standard.Find(unit)].Mover == Mover.Ship ? 370 : 140), _ => new Drill(name, unit) };
        drill._start = start;
        if (watch != null) drill.Watch = watch;
        if (without != Wit.None) for (int p = 0; p < drill.World.Wits.Length; p++) drill.World.Wits[p] &= ~without;
        if (drill.Unit.IsGiant || drill.Unit.Single) count = Math.Min(count, 2);
        if (drill.Unit.Mover == Mover.Ship) count = Math.Min(count, drill.Large ? 12 : 24);
        return drill.Set(count) ? drill.Play() : null;
    }

    private bool Set(int count)
    {
        World.OpenEyes(mapKnown: true, light: false);
        _begins = 2;
        if (Unit.IsGiant) _begins = World.Wakes + 2;
        int half = Math.Max(1, count / 2);
        if (_name is "tide" or "tide-go" && Flies || _name is "slope" or "over" or "bridge" or "bridge-one" or "gate" or "built" or "built-on" && (Sails || Unit.Mover == Mover.Air) || _name is "gap" or "gap-both" && Flies || _name == "harbour" != Sails && _name == "harbour") return false;
        // Ships do on the open sea what others do on the field.
        int west = Sails ? 22 : 35, east = Sails ? 78 : 115, row = Sails ? 240 : 48;
        switch (_name)
        {
            case "start":
                Look(Stand(1, west, row, -1000, 0));
                Later(() => { Send(Us, west + 35, row); Send(Us, west + 35, row - 20, then: true); });
                break;
            case "crowd":
                Look(Stand(count, west, row, 1000, 0));
                Later(() => Send(Us, east, row));
                break;
            case "slope":
                Look(Stand(count, 180, 20, 1000, 0));
                Later(() => { Send(Us, 190, 41); Send(Us, 280, 41, then: true); Send(Us, 295, 20, then: true); });
                if (Unit.IsGiant) return false;
                break;
            case "over":
                Look(Stand(count, 210, 16, 0, 1000));
                Later(() => Send(Us, 250, 84));
                break;
            case "bridge" or "gap-both" when !Sails:
                int middle = _name == "bridge" ? 54 : 158;
                Look(Stand(half, middle, 120, 0, 1000));
                Look(Stand(half, middle, 172, 0, -1000));
                Later(() => { Send(Us[..half], middle, 172); Send(Us[half..], middle, 120); });
                break;
            case "bridge-one":
                Look(Stand(count, 54, 116, 0, 1000));
                Later(() => Send(Us, 54, 172));
                break;
            case "gap-both":
                Look(Stand(half, 70, 240, 1000, 0));
                Look(Stand(half, 128, 240, -1000, 0));
                Later(() => { Send(Us[..half], 128, 240); Send(Us[half..], 70, 240); });
                break;
            case "gap":
                Look(Sails ? Stand(count, 70, 225, 1000, 0) : Stand(count, 140, 120, 0, 1000));
                Later(() => { if (Sails) Send(Us, 135, 240); else Send(Us, 158, 172); });
                break;
            case "gate":
                for (int n = 0; n < 77; n++) World.RaiseWall(At(2 + 2 * n, 48), 0, 1, n >= 38 && n < 38 + Wall.GateWide, 0);
                World.FinishWalls();
                Look(Stand(count, 70, 24, 0, 1000));
                Later(() => Send(Us, 80, 74));
                break;
            case "through":
                Look(Stand(half, west, row, 1000, 0));
                Look(Stand(half, east, row, -1000, 0));
                Later(() => { Send(Us[..half], east, row); Send(Us[half..], west, row); });
                break;
            case "built":
                Look(Stand(count, west, row, 1000, 0));
                Later(() => Send(Us, east, row));
                After(3, () => { Building("foundry", 75, 34); Building("foundry", 75, 48); Building("foundry", 75, 62); });
                break;
            case "built-on":
                Look(Stand(count, 60, row, 1000, 0));
                After(0, () => { Building("foundry", 60, row); });
                After(4, () => { foreach (One one in _all) one.From = World.CellOf(one.Unit); });
                After(4, () => Send(Us, 88, row));
                break;
            case "harbour":
                (int asideX, int asideY) = _asides[_start];
                Look(Stand(half, 230 + asideX, 240 + asideY, 1000, 0));
                Look(Stand(half, 290 - asideX, 240 + asideY, -1000, 0));
                Later(() => { Send(Us[..half], 290, 240); Send(Us[half..], 230, 240); });
                break;
            case "ashore":
                if (Unit.Mover != Mover.Hover) return false;
                Look(Stand(count, 235, 112, 0, 1000));
                Later(() => { Send(Us, 255, 178); Send(Us, 290, 112, then: true); });
                break;
            case "ferry": return Ferry(count);
            case "sortie":
                if (Unit.Ammo == 0 || !Unit.NeedsPad || Unit.Mover != Mover.Air) return false;
                for (int n = 0; n * 3 < count; n++) Building("airfield", 24 + n % 2 * 26, 24 + n / 2 * 30);
                Look(Stand(count, 35, 40, 1000, 0));
                foreach (One one in _all) World.ParkAtHome(one.Unit);
                _foe = Stand(1, 135, 48, 1000, 0, player: 1, World.Types.Find("base-carrier"))[0];
                World.Stances[_foe] = Stance.HoldFire;
                (_fights, _until) = (true, 60 * Second);
                Later(() => World.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(_foe), [.. Us.Select(World.IdOf)])));
                break;
            case "tide":
                _stays = true;
                Look(Stand(count, 260, 154, 0, 1000));
                _until = 150 * Second;
                break;
            case "tide-go":
                Look(Stand(count, 230, 154, 1000, 0));
                Later(() => Send(Us, 295, 154));
                _stays = true;
                _until = 200 * Second;
                break;
            case "hurry":
                Look(Stand(count, west, row, 1000, 0));
                for (int n = 0; n < 12; n++) { int turn = n; After(n / 3.0, () => Send(Us, east - 6 + turn * 7 % 12, row - 6 + turn * 5 % 12)); }
                After(4, () => Send(Us, east, row));
                break;
            case "changes":
                Look(Stand(count, (west + east) / 2, row, 1000, 0));
                for (int n = 0; n < 6; n++) { int turn = n; After(n, () => Send(Us, turn % 2 == 0 ? east : west, row)); }
                After(6, () => { foreach (One one in _all) (one.From, one.Driven) = (World.CellOf(one.Unit), 0); Send(Us, east, row); }); // what it was sent before does not count
                break;
            default: return Fight(count, west, row);
        }
        return true;

        void Later(Action what) => After(0, what);
    }

    /// <summary>All of them board, four to a ship. When the last one is in, the ships go to the other end of the shore and let them out, and there they drive up to the field.</summary>
    private bool Ferry(int count)
    {
        const string craft = "drawbridge";
        if (World.SeatsFor(World.Types[World.Types.Find(craft)], Unit) == 0) return false;
        Look(Stand(count, 230, 122, 0, 1000));
        int[] us = Us, ships = [.. Enumerable.Range(0, (count + 3) / 4).Select(n => Stand(1, 226 + n * 14, 172, 0, -1000, type: World.Types.Find(craft))[0])];
        foreach (One one in _all) one.Goals.Add(At(295, 112));
        _ferry = ships;
        After(0, () => { for (int n = 0; n < ships.Length; n++) World.Give(new Command(0, OrderKind.Enter, -1, World.IdOf(ships[n]), [.. us.Skip(4 * n).Take(4).Select(World.IdOf)])); });
        return true;
    }

    private const int AtSea = 12;                   // seconds for the way of the ship, and for its doors
    private int[] _ferry = [];
    private int _leg;
    private void RunFerry(int tick)
    {
        int[] us = Us;
        if (_leg == 0 && us.All(World.IsAboard))
        {
            _leg = tick;
            for (int n = 0; n < _ferry.Length; n++)
            {
                World.Give(new Command(0, OrderKind.Move, At(276 + n * 14, 168), -1, [World.IdOf(_ferry[n])]));
                World.Give(new Command(0, OrderKind.Leave, -1, -1, [World.IdOf(_ferry[n])], Queue: true));
            }
        }
        foreach (One one in _all)
            if (_leg > 0 && one.Shot < 0 && !World.IsAboard(one.Unit))
            {
                one.Shot = tick;
                World.Give(new Command(0, OrderKind.Move, At(295, 112), -1, [World.IdOf(one.Unit)]));
            }
    }

    private int[] Us => [.. _all.Select(o => o.Unit)];

    // ---- With an enemy ----

    /// <summary>The target. It never shoots, and it is whole again in each tick.</summary>
    private int _foe = -1;

    private bool Fight(int count, int west, int row)
    {
        bool onWater = Sails || _name == "diver";
        int type = World.Types.Find(_name == "flyer" ? "gull" : _name == "diver" ? "moray" : onWater ? "oxcart" : "base-carrier");
        if (World.Types.GunFor(_type, type) is not { } gun || Unit.Role == Role.Isle) return false;
        if (_name is "wall" or "behind" && Sails) return false;
        if (_name == "diver" && !Sails && Unit.Mover != Mover.Air) return false;
        _fights = true;
        if (onWater) (west, row) = (22, 240);
        if (_name == "behind") (west, row) = (230, 16);
        int range = World.RangeOf(0, _type);
        int reach = gun.Range / Map.CellSize;
        // The front row has him in range, the others may have to drive up.
        int[] us = Stand(count, west, row, 1000, 0);
        int front = us.Max(i => World.X[i]), far = _name switch { "beyond" => gun.Range + 12_000, "wall" => gun.Range * 7 / 10, "edge" => gun.Range - 2500, _ => gun.Range * 6 / 10 };
        int foeCell = _name == "behind" ? At(west, row + Math.Min(12, reach * 6 / 10)) : Land.CellAt(front + far, Land.CentreY(At(west, row)));
        if (_name is "flyer") foeCell = At(west + 10, row - 40 + 4);
        _foe = Stand(1, foeCell % Wide, foeCell / Wide, 1000, 0, player: 1, type)[0];
        if (_name is "edge" or "beyond") (World.X[_foe], World.Y[_foe]) = (front + far, Land.CentreY(At(west, row)));
        World.Stances[_foe] = Stance.HoldFire;
        World.Auto[_foe] = false;
        Look(us);
        void Attack() => World.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(_foe), [.. us.Select(World.IdOf)]));
        void Lead(int x, int y) => World.Give(new Command(1, OrderKind.Move, At(x, y), -1, [World.IdOf(_foe)]));
        switch (_name)
        {
            case "edge": break;                     // nobody has to tell them
            case "beyond": After(0.5, Attack); break;
            case "wall":
                int wall = (front + far / 2) / Map.CellSize / 2 * 2;
                for (int n = 0; n < 24; n++) World.RaiseWall(At(wall, row - 24 + 2 * n), 1, 1, false, 0);
                World.FinishWalls();
                After(0.5, Attack);
                break;
            case "behind": After(0.5, Attack); After(3, () => Lead(west, 86)); break;
            case "flyer": After(0.5, () => { Lead(west + 10, row + 40); }); After(1, Attack); break;
            case "diver": After(0.5, Attack); After(4, () => Lead(west + 60, row)); break;
        }
        _until = (_name == "behind" ? 75 : 25) * Second;
        return true;
    }

    // ---- Playing it, and looking at everybody in each tick ----

    private DrillResult Play()
    {
        int longest = _until > 0 ? _until : 20_000, quiet = 0, tick = 0;
        int firstShot = -1;
        double free = 0;
        for (; tick < longest && quiet < 3 * Second; tick++)
        {
            foreach ((int at, Action what) in _later) if (at == tick) what();
            if (_foe >= 0 && World.Alive[_foe]) World.Health[_foe] = World.TypeOf(_foe).Health * 100;
            if (_ferry.Length > 0) RunFerry(tick);
            World.Events.Clear();
            World.Step();
            Watch?.Invoke(World);
            foreach (Event e in World.Events) if (e.Kind is EventKind.Shot or EventKind.GroundShot && _all.Find(o => o.Unit == e.Unit) is { } who) { who.Shot = tick; if (firstShot < 0) firstShot = tick; }
            bool busy = false;
            foreach (One one in _all) busy |= See(one, tick);
            if (Unit.Jet) SeeInside();
            if (tick <= _later.Select(l => l.Tick).DefaultIfEmpty(0).Max()) busy = true;
            if (_ferry.Length > 0) busy |= tick < 2 * Second || Us.Any(i => World.Alive[i] && World.IsAboard(i));
            quiet = busy ? 0 : quiet + 1;
            if (_until > 0) { quiet = 0; continue; }
            // Nobody waits for ever: six times the free way and a minute.
            if (tick == _begins + 5 * Second) longest = tick + (int)(6 * Second * _all.Max(Free)) + 60 * Second;
        }
        var live = _all.Where(o => World.SlotOf(o.Id) >= 0).ToList();
        var finder = live.ToDictionary(o => o, Free);
        free = live.Count == 0 ? 0 : live.Average(o => finder[o]);
        int missing = _fights || _stays ? 0 : live.Count(o => !IsThere(o));
        List<double> times = [.. live.Where(o => _fights || _stays || IsThere(o)).Select(o => Math.Max(0, (Unit.Jet ? o.There : o.Settled) - _begins) / (double)Second).Order()];
        double way = live.Sum(Metres), each = _all.Count;
        double apart = _fights || times.Count < 2 ? 0 : times[times.Count * 9 / 10 is var last && last < times.Count ? last : ^1] - times[times.Count / 10];
        bool plain = !_fights && !_stays;
        var result = new DrillResult(_name, World.Types[_type].Id, _all.Count, plain ? free : 0, plain ? times.DefaultIfEmpty(0).Average() : 0, plain && !Unit.Jet && way > 0 ? Math.Max(0, live.Sum(o => o.Driven) / way * 100 - 100) : 0,
            Unit.Jet ? 0 : _all.Sum(o => Math.Max(0, o.Turned - o.Needed)) / 2 / Math.PI / each, Unit.Jet ? 0 : _all.Sum(o => o.Swings) / each, Unit.Jet ? 0 : _all.Sum(o => o.Stood) / each / Second,
            _all.Sum(o => o.Silent) / each / Second, _all.Sum(o => o.Wet) / each / Second, World.LostToWater[0], missing, apart, World.Fingerprint(), _inside / each / Second);
        return result;
    }

    private bool IsThere(One one)
    {
        if (one.Goals.Count == 0) return true;
        if (Unit.Jet) return one.There >= 0;
        if (one.Done) return true;
        double room = 6000 + 1.7 * Math.Max(Unit.Reach, 2500) * Math.Sqrt(_all.Count);
        return Math.Sqrt(Land.Between(one.Goals[^1], Land.CellAt(World.X[one.Unit], World.Y[one.Unit]))) < room;
    }

    /// <summary>Seconds that its way takes when nobody else is there: from where it stood over all points to where it stands in the end.</summary>
    private double Free(One one)
    {
        if (one.Goals.Count == 0) return 0;
        double turn = Math.Acos(Math.Clamp(Along(one.FaceX, one.FaceY, Land.CentreX(one.Goals[0]) - Land.CentreX(one.From), Land.CentreY(one.Goals[0]) - Land.CentreY(one.From)), -1, 1)) * 1000 / Math.Max(1, Unit.Turn) / Second;
        return (_ferry.Length > 0 ? AtSea : 0) + turn * 0.7 + Legs(one, ticks: true) / Second;
    }

    private double Metres(One one) => Legs(one, ticks: false);

    private double Legs(One one, bool ticks)
    {
        double sum = 0;
        int from = one.From;
        for (int n = 0; n < one.Goals.Count; n++)
        {
            int to = n == one.Goals.Count - 1 && IsThere(one) && !Unit.Jet && World.Tick > _begins + 6 * Second ? World.CellOf(one.Unit) : one.Goals[n];
            if (Flies) sum += Math.Sqrt(Land.Between(from, to)) / (ticks ? World.SpeedOf(0, _type) : 1000);
            else
            {
                var path = new List<PathFinder.Stop>();
                var finder = new PathFinder(Land) { Margin = 0 };
                if (finder.Find(0, Unit.Tread, World.SpeedOf(0, _type), from, to, 0, path)) sum += ticks ? finder.Duration : Length(from, path);
            }
            from = to;
        }
        return sum;
        double Length(int at, List<PathFinder.Stop> path) { double all = 0; foreach (PathFinder.Stop stop in path) { all += Math.Sqrt(Land.Between(at, stop.Cell)) / 1000; at = stop.Cell; } return all; }
    }

    // Jets have no body for each other: so it counts how long two of them are one inside the other.
    private double _inside;
    private void SeeInside()
    {
        for (int n = 1; n < _all.Count; n++)
            for (int m = 0; m < n; m++)
                if (_all[n].Unit is var a && _all[m].Unit is var b && World.Alive[a] && World.Alive[b] && World.Air[a] == AirState.Flying && World.Air[b] == AirState.Flying && World.DistanceBetween(a, b) < (long)Unit.Radius * Unit.Radius) { _inside += 2; break; }
    }

    private static double Along(double ax, double ay, double bx, double by) => (ax * bx + ay * by) / Math.Max(1e-9, Math.Sqrt(ax * ax + ay * ay) * Math.Sqrt(bx * bx + by * by));

    /// <summary>Looks at one of them after a tick. True while it has something to do.</summary>
    private bool See(One one, int tick)
    {
        int i = one.Unit;
        if (World.SlotOf(one.Id) < 0 || one.Done) return false;
        // On a real map the tide may drive it away again once it has arrived: that is no fault of its way.
        if (_real && tick > _begins + 2 * Second && !World.IsMoving(i) && World.Order[i] == OrderKind.None && IsThere(one)) return !(one.Done = true);
        double dx = World.X[i] - one.LastX, dy = World.Y[i] - one.LastY, went = Math.Sqrt(dx * dx + dy * dy), speed = World.SpeedOf(i);
        double turned = Math.Acos(Math.Clamp(Along(one.HeadX, one.HeadY, World.FaceX[i], World.FaceY[i]), -1, 1));
        (one.LastX, one.LastY, one.HeadX, one.HeadY) = (World.X[i], World.Y[i], World.FaceX[i], World.FaceY[i]);
        bool moves = World.IsMoving(i), waits = World.WaitsForTide(i) || _real && World.WaitsAtTheShore(i) || _stays && moves && World.IsMoving(i) && _name == "tide-go";
        if (!World.IsAboard(i)) one.Driven += went / 1000;
        if (tick < _begins) return true;
        // A turn on the spot: it looks elsewhere and does not get on. What a new goal asks for is taken off once for each goal.
        if (went < speed * 0.35 && turned > 0.002) one.Turned += turned;
        if (one.Needed == 0 && one.Goals.Count > 0) one.Needed = Math.PI * (_name is "changes" ? 6 : _name is "start" or "slope" ? 2 : 1);
        if (_fights || _stays) one.Needed = Math.PI;
        // Back where it came from, both times at a good speed, within half a second.
        if (went > speed * 0.3)
        {
            if (tick - one.SwungAt > Second && (one.WayX | one.WayY) != 0 && Along(one.WayX, one.WayY, dx, dy) < -0.6 && _name != "changes") { one.Swings++; one.SwungAt = tick; }
            if (tick % 10 == 0) (one.WayX, one.WayY) = ((int)dx, (int)dy);
        }
        else if (tick % 10 == 0) (one.WayX, one.WayY) = (0, 0);
        if (moves && !waits && went < speed * 0.12 && turned < 0.005 && !(World.Aim[i] >= 0)) one.Stood++;
        if (World.IsCaught(i) && !World.IsAboard(i) && !World.TypeOf(i).IsGiant) one.Wet++;
        if (moves || World.Order[i] != OrderKind.None && !_fights || went > 60) one.Settled = tick;
        if (one.There < 0 && one.Goals.Count > 0 && Land.Between(one.Goals[^1], Land.CellAt(World.X[i], World.Y[i])) < 45_000L * 45_000) one.There = tick;
        if (_fights && _foe >= 0 && World.Alive[_foe] && World.Types.GunFor(_type, World.Type[_foe]) is { } gun && World.Views[0].CanSee(_foe) && tick > _begins + 2 * Second)
        {
            double far = Math.Sqrt(World.DistanceBetween(i, _foe));
            bool ready = tick - one.Shot > gun.Reload * 1.15 + 15 + gun.Charge && (Unit.Ammo == 0 || World.Ammo[i] > 0);
            if (far <= World.ReachOf(i, _foe) && far >= gun.Least && ready && !Unit.Jet) one.Silent++;
        }
        return moves || World.Order[i] is not (OrderKind.None or OrderKind.Attack);
    }

    // ---- All of them ----

    /// <summary>Every drill with every unit, worst first.</summary>
    public static List<DrillResult> RunAll(Func<string, string, int, bool>? only = null, Wit without = Wit.None, int threads = 4, int start = 0)
    {
        var jobs = (from d in All from u in Units from n in d.Counts where only == null || only(d.Name, u, n) select (d.Name, u, n)).ToList();
        var results = new DrillResult?[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Run(jobs[n].Name, jobs[n].u, jobs[n].n, without: without, start: start));
        return [.. results.Where(r => r != null).Select(r => r!).DistinctBy(r => (r.Drill, r.Unit, r.Count)).OrderByDescending(r => r.Silly)];
    }
}
