namespace TidebreakWars.Rules;

/// <summary>What came of one order. Failed: how many did not do what they were told, and why.</summary>
/// <param name="Blind">Seconds in which somebody could have hit an enemy whom he saw, and did not even aim.</param>
/// <param name="Suffers">Seconds in which somebody was hit and neither shot, nor drove, nor could be blamed on his stance.</param>
/// <param name="Astray">Metres that somebody went further away than his order allows.</param>
/// <param name="Wasted">Shots at what they cannot hurt.</param>
internal sealed record DutyResult(string Order, string Who, int Count, int Failed, string Why, double Blind, double Suffers, double Astray, double Wasted, int Lost, ulong Print)
{
    public double Silly => 100.0 * Failed / Count + Blind + Suffers + Astray / 5 + 5 * Wasted;
    public override string ToString() => $"{Order,-14} {Who,-13} {Count,3} | {Silly,6:F1} | {Failed,3} {Blind,5:F1} {Suffers,5:F1} {Astray,5:F0} {Wasted,5:F1} {Lost,4}  {Why}";
    public const string Head = "order          who           how many |  silly | failed blind hit  astray wasted lost  why";
}

/// <summary>Drills for what units do: each order for one of them and for a mixed group. docs/drills.md</summary>
internal sealed class OrderDrill
{
    private const int Second = Tide.TicksPerSecond, Wide = DrillGround.Wide, West = 34, Row = 48;
    /// <summary>A mixed army, as somebody has it who took a bit of everything.</summary>
    private static readonly (string Unit, int Count)[] Army = [("halberd", 12), ("riflemen", 10), ("missile-team", 6), ("skiff-lancer", 6), ("gun-truck", 3), ("lightkeeper", 3)];
    public static readonly string[] Units = ["army", "halberd", "riflemen", "missile-team", "skiff-lancer", "gun-truck", "thunderhead", "turtle", "colossus", "shrike", "kestrel", "lamplighter", "hammerhead", "longlight"];

    private sealed class One
    {
        public int First = -1, Unit, Id, Shots, Wasted, Blind, Suffers, PostX, PostY;
        public double Astray;
        public string? Failed;
        public readonly HashSet<int> At = [];
        public bool Turned;                         // it shot at the first one, and then at somebody else
    }

    public readonly World World;
    private Map Land => World.Map;
    private readonly string _name, _who;
    private readonly List<One> _all = [];
    private readonly List<(int Tick, Action Do)> _later = [];
    private readonly HashSet<int> _immortal = [];
    private Func<One, double>? _strays;             // metres that it is further away than it may
    private bool _mayStand;                         // nobody has to shoot: it is told not to, or is on its way
    private int _ends = 60 * Second, _begins = 5 * Tide.TicksPerSecond;
    public Action<World>? Watch;
    private int[] Us => [.. _all.Select(o => o.Unit)];
    private bool Sails => World.Types[World.Type[_all[0].Unit]].Mover == Mover.Ship;
    private int W => _sea ? 24 : West;
    private int R => _sea ? 240 : Row;
    private readonly bool _sea;

    private OrderDrill(string name, string who)
    {
        (_name, _who) = (name, who);
        World = new World(7, 300, WorldSettings.WithBases, map: DrillGround.New(name == "tide-guard" ? SeaSpeed.Normal : SeaSpeed.LowWater)) { KeepEvents = true };
        World.OpenEyes(mapKnown: true, light: false);
        _sea = who != "army" && World.Types[World.Types.Find(who)].Mover == Mover.Ship;
    }

    private static int At(int x, int y) => DrillGround.At(x, y);
    private int Mm(int cells) => cells * Map.CellSize + 1000;
    private void After(double seconds, Action what) => _later.Add((_begins + (int)(seconds * Second), what));
    private double Far(int i, int x, int y) => Math.Sqrt(Math.Pow(World.X[i] - Mm(x), 2) + Math.Pow(World.Y[i] - Mm(y), 2)) / 1000;
    private UnitType Kind(int i) => World.TypeOf(i);
    private bool Hurts(int i, int foe) => World.Types.Blow(World.Type[i], World.Type[foe]) > 0;

    private int Put(string unit, int x, int y, byte player, int faceX = 1000, int health = 100)
    {
        int i = World.Add(World.Types.Find(unit), player, At(x, y), quietly: true);
        (World.FaceX[i], World.FaceY[i]) = (faceX, 0);
        World.Health[i] = World.TypeOf(i).Health * health;
        World.Charge(i);
        return i;
    }

    private int[] Foes(string unit, int count, int x, int y, int health = 100, bool immortal = false, Stance stance = Stance.Guard)
    {
        int[] foes = [.. Enumerable.Range(0, count).Select(n => Put(unit, x + n / 5 * 5, y + (n % 5 - Math.Min(count - 1, 4) / 2) * 5, 1, -1000, health))];
        foreach (int f in foes) { World.Stances[f] = stance; if (immortal) _immortal.Add(f); }
        return foes;
    }

    /// <summary>One unit, or the army.</summary>
    private void Muster(int count)
    {
        var list = new List<int>();
        if (_who == "army") foreach ((string unit, int n) in Army) for (int k = 0; k < n; k++) list.Add(Put(unit, W, R, 0));
        else for (int k = 0; k < count; k++) list.Add(Put(_who, W, R, 0));
        foreach (int i in list) _all.Add(new One { Unit = i, Id = World.IdOf(i), PostX = World.X[i], PostY = World.Y[i] });
    }

    private void Tell(OrderKind kind, int x = -1, int y = -1, int target = -1, bool then = false, int endX = -1, int endY = -1, int[]? who = null) =>
        World.Give(new Command(0, kind, x < 0 ? -1 : At(x, y), target < 0 ? -1 : World.IdOf(target), [.. (who ?? Us).Select(World.IdOf)], CellEnd: endX < 0 ? -1 : At(endX, endY), Queue: then));
    /// <summary>He was seen a moment ago, as with somebody whom a player clicks on.</summary>
    private void Spot(int foe, double from = -1, double seconds = 4) => After(from, () => World.Views[0].Light(-1, World.X[foe], World.Y[foe], TeamView.FromAbove, 30_000, World.Tick + (int)(seconds * Second)));
    private void Set(Stance stance) => World.Give(new Command(0, OrderKind.SetStance, (int)stance, -1, [.. Us.Select(World.IdOf)]));

    private bool Alive(One o) => World.SlotOf(o.Id) >= 0;
    private void Fails(Func<One, bool> who, string why) { foreach (One o in _all) if (o.Failed == null && Alive(o) && who(o)) o.Failed = why; }
    /// <summary>Room that a whole group takes around a place, in metres.</summary>
    private double Block => 8 + 1.9 * Math.Max(3, _all.Average(o => Kind(o.Unit).Reach) / 1000.0) * Math.Sqrt(_all.Count);

    public static readonly (string Name, string What)[] All =
    [
        ("attack-move", "To the other end of the field, six hurt tanks in the middle: all of them shot, and everybody arrives"),
        ("attack", "One target that stands: everybody who can hurt it shoots at it and at nothing else"),
        ("attack-flies", "The target flies over them: only who reaches up there shoots"),
        ("force-fire", "At an empty place: everybody shoots there"),
        ("guard", "No order. An enemy comes within reach, is shot, and everybody goes back to his post"),
        ("guard-lure", "No order. An enemy shows himself and drives away: nobody follows him over the whole field"),
        ("aggressive", "The same, but they may go further"),
        ("hold-ground", "Hold Ground: they shoot, and nobody leaves his place"),
        ("hold-fire", "Hold Fire: nobody shoots, and nobody runs after anybody"),
        ("outranged", "Somebody shoots from further away than they reach: they go for him or out of his reach, and come back"),
        ("patrol", "Between two points, with an enemy on the way: he is shot, and they go on"),
        ("escort", "A slow truck crosses the field past enemies: they stay with it and shoot"),
        ("line", "In a line between two places: everybody stands on it"),
        ("waypoints", "Four points one after the other: nobody leaves one out"),
        ("way-attack", "A point, then a target, then another point"),
        ("reverse", "Backwards for 50 m, the front towards the enemy"),
        ("retreat", "Home while enemies shoot: nobody stays"),
        ("scatter", "Apart, and not across the map"),
        ("stop", "Stop on the way: everybody stands within two seconds and stays"),
        ("move-past", "Move, past an enemy: nobody stops for him, and they shoot on the way as far as they can"),
        ("changed-mind", "Attack-move, then a move somewhere else: everybody goes there"),
        ("attack-gone", "The target of an attack is gone: nobody stays in the middle of nowhere, they find something else near or stand"),
        ("behind-wall", "Attack-move with a wall across the field and the enemy behind it"),
        ("mend", "Hurt, with engineers near who have nothing to do: they repair it"),
        ("capture", "Three crews of engineers to a building that is half destroyed: it is taken, by one of them"),
        ("then-attack", "While on the way back: attack. Everybody turns round"),
    ];

    public static DutyResult? Run(string name, string who, int count, Action<World>? watch = null, Wit without = Wit.None)
    {
        var duty = new OrderDrill(name, who) { Watch = watch };
        for (int p = 0; p < duty.World.Wits.Length; p++) duty.World.Wits[p] &= ~without;
        duty.Muster(count);
        return duty.Set() ? duty.Play() : null;
    }

    private bool Set()
    {
        UnitType first = Kind(_all[0].Unit);
        bool jet = first.Jet, giant = first.IsGiant, army = _who == "army", air = first.Mover == Mover.Air;
        if (giant) _begins = World.Wakes + 2;
        After(-0.1, () => { foreach (One o in _all) (o.PostX, o.PostY) = (World.X[o.Unit], World.Y[o.Unit]); });
        if (jet && _name is not ("attack" or "attack-move" or "attack-flies" or "force-fire" or "retreat" or "patrol")) return false;
        string tank = _sea ? "pike" : _who == "riflemen" ? "conscripts" : "bulwark";
        int[] foes = [];
        bool Can(string foe) => _all.Any(o => World.Types.Blow(World.Type[o.Unit], World.Types.Find(foe)) > 0);
        if (_name is "attack-flies" ? !Can("sparrow") : !Can(tank) && _name is not ("line" or "waypoints" or "scatter" or "stop" or "reverse" or "retreat" or "changed-mind")) return false;
        int far = _sea ? 80 : 125, middle = (W + far) / 2;
        switch (_name)
        {
            case "attack-move":
                foes = Foes(tank, army ? 10 : 1, middle, R, health: army ? 100 : tank == "conscripts" ? 40 : 8);
                if (army) foreach (One o in _all) _immortal.Add(o.Unit);
                After(0, () => Tell(OrderKind.AttackMove, far, R));
                _ends = (air ? 40 : 110) * Second;
                AtEnd(() =>
                {
                    int left = foes.Count(f => World.Alive[f]);
                    if (left > 0) Fails(o => foes.Any(f => World.Alive[f] && Hurts(o.Unit, f)), $"{left} enemies are left on their way");
                    if (!jet) Fails(o => Far(o.Unit, far, R) > Block + 12, "did not arrive");
                });
                break;
            case "attack":
                foes = Foes(_sea ? "oxcart" : "base-carrier", 1, middle, R, immortal: true, stance: Stance.HoldFire);
                foes = [.. foes, .. Foes(_sea ? "oxcart" : "gun-truck", 1, middle, R + 14, immortal: true, stance: Stance.HoldFire)];
                Spot(foes[0]);
                After(0, () => Tell(OrderKind.Attack, target: foes[0]));
                _ends = 45 * Second;
                AtEnd(() => { Fails(o => Hurts(o.Unit, foes[0]) && !o.At.Contains(foes[0]), "never shot at the target"); Fails(o => Hurts(o.Unit, foes[0]) && o.Turned && World.Alive[foes[0]] && o.First == foes[0], "turned to somebody else"); });
                break;
            case "attack-flies":
                foes = Foes("sparrow", 1, middle, R, immortal: true, stance: Stance.HoldFire);
                for (int n = 0; n < 6; n++) { int turn = n; After(n * 8, () => World.Give(new Command(1, OrderKind.Move, At(turn % 2 == 0 ? W + 8 : middle, R - 12 + turn * 4), -1, [World.IdOf(foes[0])]))); }
                Spot(foes[0], 0.8, 40);
                After(1, () => Tell(OrderKind.Attack, target: foes[0]));
                _ends = 45 * Second;
                AtEnd(() => { if (World.Alive[foes[0]]) Fails(o => Hurts(o.Unit, foes[0]) && o.Shots == 0, "never shot"); });
                break;
            case "force-fire":
                After(0, () => Tell(OrderKind.ForceFire, middle, R));
                _ends = 45 * Second;
                AtEnd(() => Fails(o => Kind(o.Unit).Damage > 0 && !Kind(o.Unit).OnlySinks && o.Shots == 0, "never shot"));
                break;
            case "guard" or "hold-ground" or "hold-fire":
                if (_name != "guard") After(-0.05, () => Set(_name == "hold-ground" ? Stance.HoldGround : Stance.HoldFire));
                int near = Math.Max(8, (int)(_all.Where(o => World.Types.Blow(World.Type[o.Unit], World.Types.Find(tank)) > 0).Min(o => World.RangeOf(0, World.Type[o.Unit])) / 2000 * 0.8));
                near = Math.Min(near, _all.Max(o => Kind(o.Unit).Sight) * 8 / 10 / Map.CellSize);
                After(2, () => { foes = Foes(tank, 1, W + near + (army ? 10 : 0), R, immortal: true, stance: Stance.HoldFire); });
                After(20, () => { _immortal.Clear(); World.Remove(foes[0], EventKind.Destroyed, 0); });
                _ends = 50 * Second;
                _mayStand = _name == "hold-fire";
                _strays = o => Home(o) - (_name == "guard" ? 40 : 3);
                AtEnd(() =>
                {
                    Fails(o => Home(o) > (_name == "guard" ? Near : 3), _name == "guard" ? "did not come back" : "left its place");
                    if (_name == "hold-fire") Fails(o => o.Shots > 0, "shot"); else if (!army) Fails(o => o.Shots == 0, "never shot");
                });
                break;
            case "guard-lure" or "aggressive":
                if (_name == "aggressive") After(-0.05, () => Set(Stance.Aggressive));
                After(2, () => { foes = Foes(_sea ? "oxcart" : "steppe-raider", 1, W + 28, R, immortal: true, stance: Stance.HoldFire); World.Give(new Command(1, OrderKind.Move, At(far + 20, R), -1, [World.IdOf(foes[0])])); });
                After(40, () => { _immortal.Clear(); World.Remove(foes[0], EventKind.Destroyed, 0); });
                _ends = 90 * Second;
                _mayStand = true;
                _strays = o => Home(o) - (_name == "aggressive" ? 115 : 65);
                AtEnd(() => Fails(o => Home(o) > Near, "did not come back"));
                break;
            case "outranged":
                if (_sea || air) return false;
                foes = Foes("siege-mortar", 1, W + 60, R, immortal: true);
                After(35, () => { _immortal.Clear(); World.Remove(foes[0], EventKind.Destroyed, 0); });
                _ends = 90 * Second;
                _strays = o => Home(o) - 65;
                AtEnd(() => Fails(o => Home(o) > Near, "did not come back"));
                break;
            case "patrol":
                After(0, () => Tell(OrderKind.Patrol, W + 45, R));
                After(12, () => foes = Foes(tank, 1, W + 24, R + 14, health: 25));
                _ends = 170 * Second;
                var been = new HashSet<(int, int)>();
                Each(() => { foreach (One o in _all) if (Alive(o)) { if (Far(o.Unit, W + 45, R) < Block + 6) been.Add((o.Id, 1)); else if (been.Contains((o.Id, 1)) && Home(o) < 20 + (jet ? 60 : 0)) been.Add((o.Id, 2)); } });
                AtEnd(() => { if (foes.Any(f => World.Alive[f])) Fails(o => Hurts(o.Unit, foes[0]), "left the enemy alive"); Fails(o => !been.Contains((o.Id, 1)), "never came to the second point"); Fails(o => !been.Contains((o.Id, 2)), "never came back"); });
                _strays = o => Math.Abs(World.Y[o.Unit] / 1000.0 - Mm(R) / 1000.0) - 60 - (jet ? 100 : 0);
                break;
            case "escort":
                int ward = Put(_sea ? "oxcart" : "base-carrier", W + 6, R, 0);
                _immortal.Add(ward);
                foes = Foes(tank, army ? 3 : 1, middle, R + 14, health: army ? 50 : 20);
                After(0, () => { Tell(OrderKind.Escort, target: ward); });
                After(1, () => World.Give(new Command(0, OrderKind.Move, At(far, R), -1, [World.IdOf(ward)])));
                _ends = 100 * Second;
                _strays = o => (Math.Sqrt(World.DistanceBetween(o.Unit, ward)) / 1000.0) - 75;
                AtEnd(() => { Fails(o => Math.Sqrt(World.DistanceBetween(o.Unit, ward)) / 1000 > Block + 50, "lost its friend"); });
                break;
            case "line":
                if (!army) return false;
                After(0, () => Tell(OrderKind.Move, 95, 8, endX: 95, endY: 88));
                _ends = 60 * Second;
                AtEnd(() => Fails(o => Math.Abs(World.X[o.Unit] - Mm(95)) > 9000, "does not stand in the line"));
                break;
            case "waypoints":
                (int X, int Y)[] points = _sea ? [(60, 215), (60, 262), (85, 262), (85, 225)] : [(80, 20), (80, 78), (120, 78), (120, 20)];
                After(0, () => { for (int n = 0; n < 4; n++) Tell(OrderKind.Move, points[n].X, points[n].Y, then: n > 0); });
                _ends = (air ? 60 : 160) * Second;
                var seen = new HashSet<(int, int)>();
                Each(() => { foreach (One o in _all) if (Alive(o)) for (int n = 0; n < 4; n++) if (Far(o.Unit, points[n].X, points[n].Y) < Block + 4) seen.Add((o.Id, n)); });
                AtEnd(() => { for (int n = 0; n < 4; n++) { int k = n; Fails(o => !seen.Contains((o.Id, k)), $"left out point {k + 1}"); } Fails(o => Far(o.Unit, points[3].X, points[3].Y) > Block + 4, "does not stand at the last point"); });
                break;
            case "way-attack":
                foes = Foes(tank, 1, middle, R + 20, health: army ? 100 : tank == "conscripts" ? 40 : 15);
                World.Stances[foes[0]] = Stance.HoldFire;
                Spot(foes[0]);
                After(0, () => { Tell(OrderKind.Move, W + 25, R - 25); Tell(OrderKind.Attack, target: foes[0], then: true); Tell(OrderKind.Move, far, R - 20, then: true); });
                _ends = 130 * Second;
                AtEnd(() => { if (World.Alive[foes[0]]) Fails(o => Hurts(o.Unit, foes[0]), "left the target alive"); Fails(o => Far(o.Unit, far, R - 20) > Block + 6, "does not stand at the last point"); });
                break;
            case "reverse":
                if (_sea || air || giant) return false;
                After(0, () => Tell(OrderKind.Reverse, W - 25, R));
                _ends = 40 * Second;
                Each(() => { foreach (One o in _all) if (World.IsMoving(o.Unit) && World.FaceX[o.Unit] < 0 && Kind(o.Unit).Mover != Mover.Foot && World.X[o.Unit] > Mm(W - 18)) o.Blind += 0; });
                AtEnd(() => { Fails(o => Far(o.Unit, W - 25, R) > Block + 6, "did not arrive"); Fails(o => Kind(o.Unit).Mover != Mover.Foot && World.FaceX[o.Unit] < 0, "turned its back to the enemy"); });
                break;
            case "retreat":
                foes = Foes(tank, 2, W + 35, R, immortal: true);
                int base0 = Land.Home(0, first.Mover == Mover.Ship ? Mover.Ship : Mover.Land);
                After(3, () => Tell(OrderKind.Retreat, base0 % Wide, base0 / Wide));
                _ends = (_sea ? 70 : 60) * Second;
                _mayStand = true;
                int home = Land.Home(0, first.Mover == Mover.Ship ? Mover.Ship : Mover.Land);
                foreach (One o in _all) _immortal.Add(o.Unit);
                AtEnd(() => { if (!jet) Fails(o => Far(o.Unit, home % Wide, home / Wide) > Block + 60, "did not come home"); });
                break;
            case "scatter":
                if (!army) return false;
                var before = new Dictionary<int, (int X, int Y)>();
                After(0, () => { foreach (One o in _all) before[o.Unit] = (World.X[o.Unit], World.Y[o.Unit]); Tell(OrderKind.Scatter); });
                _ends = 15 * Second;
                AtEnd(() => Fails(o => Math.Sqrt(Math.Pow(World.X[o.Unit] - before[o.Unit].X, 2) + Math.Pow(World.Y[o.Unit] - before[o.Unit].Y, 2)) is < 4000 or > 30_000, "stands where it stood, or far away"));
                break;
            case "stop":
                After(0, () => Tell(OrderKind.Move, far, R));
                After(6, () => Tell(OrderKind.None));
                var stood = new Dictionary<int, (int X, int Y)>();
                After(8, () => { foreach (One o in _all) stood[o.Unit] = (World.X[o.Unit], World.Y[o.Unit]); });
                _ends = 16 * Second;
                AtEnd(() => Fails(o => Math.Sqrt(Math.Pow(World.X[o.Unit] - stood[o.Unit].X, 2) + Math.Pow(World.Y[o.Unit] - stood[o.Unit].Y, 2)) > 5000, "drove on"));
                break;
            case "move-past":
                foes = Foes(tank, 2, middle, R + Math.Min(12, World.RangeOf(0, World.Type[_all[0].Unit]) / 3000), immortal: true, stance: Stance.HoldFire);
                After(0, () => Tell(OrderKind.Move, far, R));
                _ends = (air ? 40 : 75) * Second;
                AtEnd(() => { Fails(o => Far(o.Unit, far, R) > Block + 6, "did not arrive"); if (!army) Fails(o => Hurts(o.Unit, foes[0]) && o.Shots == 0 && !(World.Types.GunFor(World.Type[o.Unit], World.Type[foes[0]])!.Moving >= 100), "never shot on the way"); });
                break;
            case "changed-mind":
                foes = Foes(tank, 2, middle, R, immortal: true, stance: Stance.HoldFire);
                After(0, () => Tell(OrderKind.AttackMove, far, R));
                After(14, () => Tell(OrderKind.Move, W, R + (_sea ? 25 : 36)));
                _ends = 60 * Second;
                AtEnd(() => Fails(o => Far(o.Unit, W, R + (_sea ? 25 : 36)) > Block + 12, "did not go there"));
                break;
            case "then-attack":
                foes = Foes(tank, 1, middle, R, immortal: true, stance: Stance.HoldFire);
                Spot(foes[0], seconds: 6);
                After(0, () => Tell(OrderKind.Move, _sea ? 8 : 6, R));
                After(3, () => Tell(OrderKind.Attack, target: foes[0]));
                _ends = 50 * Second;
                AtEnd(() => Fails(o => Hurts(o.Unit, foes[0]) && o.Shots == 0, "never shot"));
                break;
            case "attack-gone":
                foes = Foes(tank, 1, far, R, immortal: true, stance: Stance.HoldFire);
                Spot(foes[0], seconds: 8);
                int[] others = Foes(tank, 1, middle, R + 8, immortal: true, stance: Stance.HoldFire);
                After(1, () => Tell(OrderKind.Attack, target: foes[0]));
                After(6, () => { _immortal.Remove(foes[0]); World.Remove(foes[0], EventKind.Destroyed, 0); });
                _ends = 60 * Second;
                AtEnd(() => { });
                break;
            case "behind-wall":
                if (_sea) return false;
                for (int n = 0; n < 46; n++) World.RaiseWall(At(middle - 12, 1 + 2 * n), 1, 1, false, 0);
                World.FinishWalls();
                foes = Foes(tank, 2, middle, R, health: army ? 60 : 10);
                After(0, () => Tell(OrderKind.AttackMove, far, R));
                _ends = 150 * Second;
                AtEnd(() => { if (foes.Any(f => World.Alive[f])) Fails(o => Hurts(o.Unit, foes[0]), "left the enemy alive"); Fails(o => Far(o.Unit, far, R) > Block + 12, "did not arrive"); });
                break;
            case "mend":
                if (_sea || air || giant || army || first.Mover == Mover.Foot) return false;
                int crew = Put("engineers", W + 12, R + 6, 0);
                After(0, () => World.Health[Us[0]] = first.Health * 50);
                _ends = 40 * Second;
                _mayStand = true;
                AtEnd(() => Fails(o => World.Health[o.Unit] < first.Health * 95, "was not repaired by the engineers beside it"));
                break;
            case "capture":
                if (_who != "riflemen") return false;
                _all.Clear();
                foreach (int i in new[] { Put("engineers", W, R, 0), Put("engineers", W, R, 0), Put("engineers", W, R, 0) }) _all.Add(new One { Unit = i, Id = World.IdOf(i), PostX = World.X[i], PostY = World.Y[i] });
                int plant = Put("heat-plant", W + 40, R, 1, health: 40);
                Spot(plant);
                After(0, () => Tell(OrderKind.Attack, target: plant));
                bool taken = false;
                Each(() =>
                {
                    if (taken || World.Handovers.Count == 0) return;
                    taken = true;               // the match hands it over now, and the others have nothing to do any more
                    Tell(OrderKind.None);
                });
                _ends = 60 * Second;
                AtEnd(() => { if (!taken || _all.All(Alive)) Fails(_ => true, "did not take it"); else if (_all.Count(Alive) < 2) { _all[1].Failed = "more than one crew was used up"; } });
                break;
            default: return Pair();
        }
        return true;
    }

    public static readonly string[] Firsts = ["move", "attack-move", "attack", "force-fire", "patrol", "escort", "reverse", "scatter", "retreat", "ability"], Seconds = ["move", "attack-move", "attack", "force-fire", "stop"];

    /// <summary>An order while another one runs: the new one counts, and nothing of the old one is left.</summary>
    private bool Pair()
    {
        if (_name.Split('>') is not [var first, var second] || _sea || _who is not ("army" or "halberd" or "riflemen" or "skiff-lancer" or "thunderhead" or "gun-truck" or "missile-team" or "longlight" or "turtle")) return false;
        if (first == "ability" && (Kind(Us[0]).Ability.Use == AbilityUse.None || second is "attack" or "force-fire" && (_who == "army" || Kind(Us[0]).Ability.Holds))) return false; // who is told to dig in waits until the enemy comes to him
        int old = Foes("base-carrier", 1, W + 34, R - 24, immortal: true, stance: Stance.HoldFire)[0], target = Foes("base-carrier", 1, W + 34, R + 24, immortal: true, stance: Stance.HoldFire)[0], ward = Put("base-carrier", W - 8, R - 10, 0);
        Spot(old, seconds: 60); Spot(target, seconds: 60);
        After(0, () => Give(first, W + 40, R - 24, old));
        After(6, () => { foreach (One o in _all) { o.At.Clear(); o.Shots = 0; } Give(second, W + 25, R + 28, target); });
        var stood = new Dictionary<int, (int X, int Y)>();
        After(8.5, () => { foreach (One o in _all) stood[o.Unit] = (World.X[o.Unit], World.Y[o.Unit]); });
        _ends = 60 * Second;
        _mayStand = true;
        AtEnd(() =>
        {
            switch (second)
            {
                case "move" or "attack-move": Fails(o => Far(o.Unit, W + 25, R + 28) > Block + (second == "move" ? 10 : 14), "did not go there"); break;
                case "attack": Fails(o => Hurts(o.Unit, target) && !o.At.Contains(target), "never shot at the new target"); break;
                case "force-fire": Fails(o => o.Shots == 0, "never shot there"); break;
                case "stop": Fails(o => World.Order[o.Unit] != OrderKind.None || Math.Abs(World.X[o.Unit] - stood[o.Unit].X) + Math.Abs(World.Y[o.Unit] - stood[o.Unit].Y) > 60_000, "went on"); break;
            }
        });
        return true;

        void Give(string what, int x, int y, int foe)
        {
            switch (what)
            {
                case "move": Tell(OrderKind.Move, x, y); break;
                case "attack-move": Tell(OrderKind.AttackMove, x, y); break;
                case "attack": Tell(OrderKind.Attack, target: foe); break;
                case "force-fire": Tell(OrderKind.ForceFire, x, y); break;
                case "patrol": Tell(OrderKind.Patrol, x, y); break;
                case "escort": Tell(OrderKind.Escort, target: ward); break;
                case "reverse": Tell(OrderKind.Reverse, W - 20, R); break;
                case "scatter": Tell(OrderKind.Scatter); break;
                case "retreat": Tell(OrderKind.Retreat, Land.Home(0, Mover.Land) % Wide, Land.Home(0, Mover.Land) / Wide); break;
                case "ability": Tell(OrderKind.Ability); break;
                case "stop": Tell(OrderKind.None); break;
            }
        }
    }

    private double Near => _all.Count > 1 ? 14 : 8;   // in a crowd somebody else may stand there now
    private double Home(One o) => Math.Sqrt(Math.Pow(World.X[o.Unit] - o.PostX, 2) + Math.Pow(World.Y[o.Unit] - o.PostY, 2)) / 1000;
    private Action? _atEnd;
    private readonly List<Action> _each = [];
    private void AtEnd(Action what) => _atEnd = what;
    private void Each(Action what) => _each.Add(what);

    private DutyResult Play()
    {
        _ends += _begins;
        for (int tick = 0; tick < _ends; tick++)
        {
            foreach ((int at, Action what) in _later) if (Math.Max(0, at) == tick) what();
            foreach (int i in _immortal) if (World.Alive[i]) World.Health[i] = World.TypeOf(i).Health * 100;
            World.Events.Clear();
            World.Step();
            Watch?.Invoke(World);
            foreach (Event e in World.Events)
            {
                if (e.Kind is not (EventKind.Shot or EventKind.GroundShot or EventKind.Miss) || _all.Find(o => o.Unit == e.Unit) is not { } who) continue;
                if (tick < _begins) continue;       // before the order
                who.Shots++;
                if (e.Kind == EventKind.GroundShot || e.Other < 0) continue;
                if (who.At.Count == 0) who.First = e.Other;
                if (who.At.Count > 0 && who.At.Add(e.Other)) who.Turned = true; else who.At.Add(e.Other);
                if (!Hurts(who.Unit, e.Other)) who.Wasted++;
            }
            if (tick < _begins + Second) continue;
            if (Environment.GetEnvironmentVariable("TRACE") is { } tr && tick % 20 == 0) foreach (int u in tr.Split(',').Select(int.Parse)) if (World.Alive[u]) Console.WriteLine($"TR {_who} {tick/20} #{u} {World.Types[World.Type[u]].Id} hp {World.Health[u]/100} ammo {World.Ammo[u]} {World.Air[u]} {World.MindOf(u)}"); //DBG
            foreach (One o in _all) if (Alive(o)) See(o);
            foreach (Action what in _each) what();
        }
        _atEnd?.Invoke();
        if (Environment.GetEnvironmentVariable("TELL") != null) foreach (One o in _all.Where(o => o.Failed != null).Take(6)) Console.WriteLine($"   {_name} {World.Types[World.Type[o.Unit]].Id} {o.Failed}: {Home(o):F0} m from its post, shots {o.Shots}, {World.MindOf(o.Unit)}"); //DBG
        double each = _all.Count;
        return new DutyResult(_name, _who, _all.Count, _all.Count(o => o.Failed != null), string.Join("; ", _all.Where(o => o.Failed != null).GroupBy(o => (o.Failed, World.Types[World.Type[o.Unit]].Id)).OrderByDescending(g => g.Count()).Take(4).Select(g => $"{g.Count()} {g.Key.Id} {g.Key.Failed}")),
            _all.Sum(o => o.Blind) / each / Second, _all.Sum(o => o.Suffers) / each / Second, _all.Sum(o => o.Astray) / each, _all.Sum(o => o.Wasted) / each, _all.Count(o => !Alive(o)), World.Fingerprint());
    }

    private void See(One o)
    {
        int i = o.Unit;
        if (_strays != null) o.Astray = Math.Max(o.Astray, _strays(o));
        bool still = !World.IsMoving(i) && World.Aim[i] < 0;
        if (World.Quiet(i) < 2 * Second && still && World.Stances[i] is Stance.Guard or Stance.Aggressive && !_mayStand && !Kind(i).Jet) o.Suffers++;
        if (_mayStand || Kind(i).Jet || Kind(i).Damage == 0 || World.Aim[i] >= 0 || World.Order[i] == OrderKind.ForceFire) return;
        // Its gun is ready, it sees somebody whom it can hurt, and it does nothing about it.
        for (int foe = 0; foe < World.Count; foe++)
            if (World.Alive[foe] && World.Player[foe] != 0 && World.Views[0].CanSee(foe) && World.Types.GunFor(World.Type[i], World.Type[foe]) is { } gun && Hurts(i, foe) && Math.Sqrt(World.DistanceBetween(i, foe)) is var far && far < World.ReachOf(i, foe) - 1000 && far > gun.Least && !(gun.Moving >= 100 && World.IsMoving(i))) { o.Blind++; return; }
    }

    public static List<DutyResult> RunAll(Func<string, string, bool>? only = null, Wit without = Wit.None, int threads = 4)
    {
        var jobs = (from d in All.Select(a => a.Name).Concat(from a in Firsts from b in Seconds select $"{a}>{b}") from u in Units where only == null || only(d, u) select (Name: d, u)).ToList();
        var results = new DutyResult?[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Run(jobs[n].Name, jobs[n].u, 1, without: without));
        return [.. results.OfType<DutyResult>().OrderByDescending(r => r.Silly)];
    }
}
