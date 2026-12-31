namespace TidebreakWars.Rules;

/// <summary>What somebody saw in a played match, each as a scene: docs/drills.md, seen in a match.</summary>
/// <param name="Bad">What the drill is about: seconds in danger for each vehicle, or how many stand wrong.</param>
/// <param name="Done">How many got to where they were sent.</param>
internal sealed record SeenResult(string Drill, int Count, double Bad, int Done, int Lost, string Says)
{
    public override string ToString() => $"{Drill,-10} {Count,3} | bad {Bad,6:F1} | done {Done,3} lost {Lost,2} | {Says}";
}

internal static class SeenDrill
{
    private const int Second = Tide.TicksPerSecond, Wide = 320, High = 288, Dry = 4500, Bed = 300;
    public static readonly string[] All = ["river-early", "river", "river-late", "river-twice", "wet-feet", "fort", "fort-near", "yard-fight", "yard-chase", "door", "mouth", "home", "hides", "bay"];
    private static readonly string[] _made = ["halberd", "gun-truck", "halberd", "mule", "skiff-lancer", "halberd"], _mixed = ["halberd", "gun-truck", "cuirassier", "halberd"];
    private static readonly Lazy<bool> _laid = new(() =>
    {
        var ground = new short[Wide * High];
        var kind = new byte[Wide * High];
        Array.Fill(kind, (byte)Array.FindIndex(GroundKind.All, g => g.Id == "grass"));
        for (int y = 0; y < High; y++) for (int x = 0; x < Wide; x++) ground[At(x, y)] = (short)HeightAt(x, y);
        static int[] Mm(int x, int y) => [x * Map.CellSize + 1000, y * Map.CellSize + 1000];
        StartPlace Start(int x, int y) => new(Mm(x, y), Mm(x, y), Mm(x, y), Mm(x + 1, y + 1), 4, 4);
        MapFile.Lay(new MapPlan("Seen", "", true, false, [Start(8, 150), Start(190, 150)], [], []), Wide, High, ground, kind);
        return true;
    });

    /// <summary>Deep water with a bar across it, over which no ship gets at ebb.</summary>
    private static readonly Lazy<bool> _sea = new(() =>
    {
        var ground = new short[Wide * High];
        var kind = new byte[Wide * High];
        Array.Fill(kind, (byte)Array.FindIndex(GroundKind.All, g => g.Id == "grass"));
        for (int y = 0; y < High; y++) for (int x = 0; x < Wide; x++) ground[At(x, y)] = (short)(IsAshore(x, y) || x is < 16 or > 303 ? Dry : x is >= 150 and < 170 ? -700 : x >= 240 ? -1300 - 30 * Math.Abs(y - 150) : -6000); // in the east it gets deeper to the north and the south
        static int[] Mm(int x, int y) => [x * Map.CellSize + 1000, y * Map.CellSize + 1000];
        StartPlace Start(int x, int y) => new(Mm(x, y), Mm(x, y), Mm(x, y), Mm(x + 1, y + 1), 4, 4);
        MapFile.Lay(new MapPlan("Bar", "", true, false, [Start(8, 150), Start(311, 150)], [], []), Wide, High, ground, kind);
        return true;
    });

    /// <summary>In the south a bay of 140 by 100 m with its mouth in the north west, right beside the place of the dock.</summary>
    private static bool IsAshore(int x, int y) => y >= 222 && !(x is >= 30 and < 100 && y is >= 234 and < 284) && !(x is >= 38 and < 62 && y < 234);

    private static int At(int x, int y) => y * Wide + x;

    /// <summary>How many ships lie with the bow towards the side of one within 8 m, or closer to one than 1.5 m.</summary>
    private static int InAHeap(World world, List<int> units) => units.Count(i => units.Any(o => o != i && ParkDrill.Gap(world, i, o) / 1000 is var gap
        && (gap < 1.5 || gap < 8 && Math.Abs((long)world.FaceX[i] * world.FaceX[o] + (long)world.FaceY[i] * world.FaceY[o]) < 906_000)));

    /// <summary>In the north a river bed that the sea takes, a narrow bank and behind it a wall with a gap of two cells. In the south a fort with one gate, that looks north.</summary>
    private static int HeightAt(int x, int y)
    {
        if (y is >= 74 and < 77) return 14_000;
        if (y < 74) return x is >= 56 and < 74 ? Math.Max(Bed, Dry - 1050 * Math.Min(x - 55, 74 - x)) : x is >= 77 and < 80 && y is < 35 or > 36 ? 14_000 : Dry;
        bool wall = x is >= 80 and < 130 && y is >= 95 and < 140 && !(x is >= 82 and < 128 && y is >= 97 and < 138), gate = y < 97 && x is >= 118 and < 123;
        return wall && !gate ? 14_000 : Dry;
    }

    public static List<SeenResult> RunAll(Func<string, bool>? only = null, Wit without = Wit.None)
    {
        string[] names = [.. All.Where(n => only == null || only(n))];
        var results = new SeenResult[names.Length];
        Parallel.For(0, names.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => results[n] = Run(names[n], without));
        return [.. results];
    }

    public static SeenResult Run(string name, Wit without = Wit.None, Action<World, IReadOnlyList<int>>? watch = null)
    {
        bool sea = name is "mouth" or "home" or "hides" or "bay", river = name.StartsWith("river") || name == "wet-feet", fort = name.StartsWith("fort");
        var world = new World(3, 300, WorldSettings.WithBases, map: sea ? _sea.Value ? new Map("Bar", null, MatchMode.Bases, SeaSpeed.Normal) : null! : river || fort ? _laid.Value ? new Map("Seen", null, MatchMode.Bases, river ? SeaSpeed.Normal : SeaSpeed.LowWater) : null! : DrillGround.New());
        world.OpenEyes(mapKnown: true, light: true);
        for (int p = 0; p < world.Wits.Length; p++) world.Wits[p] &= ~without;
        var units = new List<int>();
        void Go(int ticks, Action? each = null) { for (int n = 0; n < ticks; n++) { world.Step(); each?.Invoke(); watch?.Invoke(world, units); } }
        int Add(string id, int cell, int player = 0) => world.Add(world.Types.Find(id), (byte)player, cell, quietly: true);
        void Send(OrderKind order, int cell) => world.Give(new Command(0, order, cell, -1, [.. units.Select(world.IdOf)]));
        if (name == "bay")
        {
            // Twelve new ships, no gathering point. How many lie in the mouth, or in the half of the bay with the dock when the other is empty?
            string[] fleet = ["lamplighter", "moray", "coxswain", "lamplighter"];
            int dock = Add("naval-yard", At(41, 246));
            Go(2);
            for (int n = 0; n < 12; n++)
            {
                int i = world.AddInside(world.Types.Find(fleet[n % fleet.Length]), dock);
                units.Add(i);
                world.ComesOutOf(i, dock);
                world.Give(new Command(0, OrderKind.Move, world.FrontOf(dock, i), -1, [world.IdOf(i)]));
                Go(8 * Second);
            }
            Go(60 * Second);
            int mouth = units.Count(i => world.CellOf(i) / Wide < 238), west = units.Count(i => world.CellOf(i) / Wide >= 238 && world.CellOf(i) % Wide < 65), east = units.Count - mouth - west;
            return new SeenResult(name, units.Count, mouth + Math.Max(0, west - east), units.Count(i => !world.IsMoving(i)), units.Count(i => !world.Alive[i]), $"too many on one side: {mouth} in the mouth, {west} in the half with the dock, {east} in the other");
        }
        if (name == "hides")
        {
            // Submarines come to rest at high water, where it is too shallow to hide at ebb.
            for (int n = 0; n < 4; n++) units.Add(Add("moray", At(256 + n * 8, 100 + n % 2 * 20)));
            Go(Tide.FloodAt + 2 * Second - world.Tick);
            for (int n = 0; n < 4; n++) world.Give(new Command(0, OrderKind.Move, At(256 + n * 14, 120), -1, [world.IdOf(units[n])]));
            Go(40 * Second);
            (int X, int Y)[] lay = [.. units.Select(i => (world.X[i], world.Y[i]))];
            Go(220 * Second);
            int moved = Enumerable.Range(0, 4).Count(n => Math.Abs(world.X[units[n]] - lay[n].X) + Math.Abs(world.Y[units[n]] - lay[n].Y) > 5000);
            return new SeenResult(name, units.Count, moved, units.Count(i => !world.IsMoving(i)), units.Count(i => !world.Alive[i]), $"left their place without an order; they lay {Enumerable.Range(0, 4).Average(n => Math.Sqrt(Math.Pow(lay[n].X / 2000.0 - 256 - n * 14, 2) + Math.Pow(lay[n].Y / 2000.0 - 120, 2)) * 2):F0} m from where they were sent");
        }
        if (sea)
        {
            // From three sides to one place: over the bar, where they have to wait for the water, or to where an enemy was.
            string[] fleet = ["lamplighter", "groundswell", "coxswain", "lamplighter"];
            for (int n = 0; n < 9; n++) units.Add(Add(fleet[n % fleet.Length], n % 3 == 0 ? At(60, 130 + n * 5) : n % 3 == 1 ? At(110 + n * 3, 90) : At(110 + n * 3, 210)));
            Go(Second);
            Send(OrderKind.AttackMove, name == "mouth" ? At(210, 150) : At(120, 150));
            Go(name == "mouth" ? 60 * Second : 80 * Second);
            return new SeenResult(name, units.Count, InAHeap(world, units), units.Count(i => !world.IsMoving(i)), units.Count(i => !world.Alive[i]), name == "mouth" ? "lie in a heap while they wait for the water" : "lie in a heap after an attack");
        }
        if (name == "wet-feet")
        {
            for (int n = 0; n < 6; n++) units.Add(Add(_mixed[n % _mixed.Length], At(60 + n % 2 * 10, 16 + n * 8)));
            int wet = 0;
            Go(Tide.FloodAt + 10 * Second - world.Tick, () => { foreach (int i in units) if (world.Alive[i] && world.Map.Clock.Level(world.Tick) > world.Map.Ground[world.CellOf(i)] + 300 && !world.Map.NeverCloses(Mover.Land, world.CellOf(i))) wet++; });
            return new SeenResult(name, units.Count, (double)wet / Second / units.Count, units.Count(i => world.Alive[i] && world.Map.NeverCloses(Mover.Land, world.CellOf(i))), units.Count(i => !world.Alive[i]), "seconds for each in the water of a river bed that it could have left");
        }
        if (river)
        {
            for (int n = 0; n < 48; n++) units.Add(Add(_mixed[n % _mixed.Length], At(12 + n % 6 * 5, 12 + n / 6 * 6)));
            var still = new int[units.Count];
            int leave = Tide.RisingAt + (name == "river-early" ? -20 : name == "river" ? 0 : 12) * Second, risk = 0;
            Go(leave - world.Tick);
            Send(OrderKind.Move, At(110, 36));
            if (name == "river-twice") { Go(10 * Second); Send(OrderKind.Move, At(111, 37)); } // the player sees them stop, and says it again
            Go(150 * Second, () =>
            {
                foreach (int i in units)
                    if (world.Alive[i] && world.CellOf(i) is var cell && !world.Map.NeverCloses(Map.Shore(world.Kind[i]), cell) && (world.Map.IsClosed(Mover.Land, cell, world.Tick) || world.Map.UntilClosed(Mover.Land, cell, world.Tick) < 25 * Second) && !world.HasMoved(i)) { risk++; still[units.IndexOf(i)]++; }
            });
            int lost = units.Count(i => !world.Alive[i]), over = units.Count(i => world.Alive[i] && world.CellOf(i) % Wide > 81);
            return new SeenResult(name, units.Count, (double)risk / Second / units.Count, over, lost, $"seconds for each that it stood still where the sea comes within 25 s, the worst {still.Max() / Second}");
        }
        if (fort)
        {
            for (int n = 0; n < 24; n++) units.Add(Add(_mixed[n % _mixed.Length], At(150 + n % 4 * 5, 90 + n / 4 * 6)));
            Go(2 * Second);
            Send(OrderKind.Move, name == "fort" ? At(105, 118) : At(86, 128)); // the middle, and near a corner
            Go(150 * Second);
            int outside = units.Count(i => world.Alive[i] && !(world.CellOf(i) % Wide is >= 82 and < 128 && world.CellOf(i) / Wide is >= 97 and < 138));
            return new SeenResult(name, units.Count, outside, units.Count - outside, units.Count(i => !world.Alive[i]), "stand outside the walls");
        }
        // The yard of a factory, filled; then an enemy comes near, is shot, and all is quiet again.
        int factory = Add("war-hangar", DrillGround.At(45, 24)), door = world.TypeOf(factory).Deep / 2 + 24, goal = DrillGround.At(45, door + 6);
        Go(2);
        if (name == "door")
        {
            for (int n = 0; n < 4; n++) units.Add(Add(_made[n], DrillGround.At(44 + n % 2 * 2, door + 1 + n / 2 * 3)));
            Go(30 * Second);
            int stay = units.Count(i => Math.Abs(world.X[i] - world.X[factory]) < 3500 && world.Y[i] > world.Y[factory] && world.Y[i] < world.Y[factory] + world.TypeOf(factory).Deep * 1000 + 12_000);
            return new SeenResult(name, units.Count, stay, units.Count - stay, 0, "stand before the door with nothing to do");
        }
        for (int n = 0; n < 30; n++)
        {
            int i = world.AddInside(world.Types.Find(_made[n % _made.Length]), factory);
            units.Add(i);
            world.ComesOutOf(i, factory);
            world.Give(new Command(0, OrderKind.Move, goal, -1, [world.IdOf(i)]));
            Go(3 * Second);
        }
        Go(20 * Second);
        (int X, int Y)[] was = [.. units.Select(i => (world.X[i], world.Y[i]))];
        // They come one after the other, stay at the edge of the reach, and one runs away.
        for (int wave = 0; wave < 3; wave++)
        {
            int[] foes = [.. Enumerable.Range(0, 3).Select(n => Add("gun-truck", DrillGround.At(wave == 1 ? 118 : 96, 40 + n * 6), 1))];
            Go(6 * Second);
            if (name == "yard-chase") world.Give(new Command(1, OrderKind.Move, DrillGround.At(148, 45), -1, [.. foes.Where(f => world.Alive[f]).Select(world.IdOf)]));
            Go(14 * Second);
            foreach (int f in foes) if (world.Alive[f]) world.Remove(f);
        }
        Go(45 * Second);
        int away = 0, before = 0;
        for (int n = 0; n < units.Count; n++)
        {
            int i = units[n];
            if (!world.Alive[i]) continue;
            long dx = world.X[i] - was[n].X, dy = world.Y[i] - was[n].Y;
            if (dx * dx + dy * dy > 4000L * 4000) away++;
            if (Math.Abs(world.X[i] - world.X[factory]) < 3500 && world.Y[i] > world.Y[factory] && world.Y[i] < world.Y[factory] + world.TypeOf(factory).Deep * 1000 + 12_000) before++;
        }
        return new SeenResult(name, units.Count, away + before, units.Count - away, units.Count(i => !world.Alive[i]), $"are not back at their place, {before} of them before the door");
    }
}
