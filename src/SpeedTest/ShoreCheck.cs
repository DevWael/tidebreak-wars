using System.Globalization;
using TidebreakWars.Rules;

/// <summary>
/// "clever shore": tanks get an order to attack over the flats while the sea is there, and guns that reach further than they do stand on the other side.
/// How many are left when the way opens, how many come over, and what is left of the guns. With the wait out of the fire (new) and at the water (old).
/// </summary>
internal static class ShoreCheck
{
    private const int Second = Tide.TicksPerSecond;

    private static readonly bool Tells = Environment.GetEnvironmentVariable("SHORE_TELLS") != null;

    private sealed record Result(int Left, int Over, int Alive, int Guns, int First, int Spread);

    public static int Run(string map, int tanks, int matches, string gun, int threads)
    {
        foreach (bool known in new[] { true, false })
        {
            var olds = new Result?[matches]; var news = new Result?[matches];
            Parallel.For(0, matches * 2, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => (n % 2 == 0 ? olds : news)[n / 2] = One(map, n / 2, tanks, gun, known, n % 2 == 1));
            int[] fine = [.. Enumerable.Range(0, matches).Where(n => olds[n] != null && news[n] != null)];
            foreach ((string name, Result?[] all) in new[] { ("at the water", olds), ("in shelter", news) })
                Console.WriteLine($"{map}, {gun}{(known ? " known" : " not known")}, {name}: {fine.Length} places, of {fine.Length * tanks} tanks left when the way opens {fine.Sum(n => all[n]!.Left)}, at the goal four minutes later {fine.Sum(n => all[n]!.Over)}, alive then {fine.Sum(n => all[n]!.Alive)}; guns left {fine.Sum(n => all[n]!.Guns)} of {fine.Length * 3}; the first over after {(fine.Length == 0 ? 0 : fine.Average(n => all[n]!.First)):F0} s; from one of ten to nine of ten at the goal {all.Where((a, n) => fine.Contains(n) && a!.Spread >= 0).Select(a => (double)a!.Spread).DefaultIfEmpty(-1).Average():F1} s");
            int better = fine.Count(n => news[n]!.Over > olds[n]!.Over), worse = fine.Count(n => news[n]!.Over < olds[n]!.Over);
            Console.WriteLine($"   more arrive in {better} places, fewer in {worse}: {string.Join(" ", fine.Select(n => $"{olds[n]!.Over}>{news[n]!.Over}"))}");
        }
        return 0;
    }

    private static Result? One(string title, int number, int tanks, string gun, bool known, bool shelters)
    {
        MatchSetup setup = new((ulong)(number + 1), [.. Enumerable.Range(0, 2).Select(p => new PlayerSetup((byte)p, null))], Map: title, Mode: MatchMode.Bases, MapKnown: true);
        var match = new Match(setup);
        World world = match.World;
        Map map = world.Map;
        if (Environment.GetEnvironmentVariable("SHORE_ONLY") is { } only && int.Parse(only, CultureInfo.InvariantCulture) != number) return null;
        if (!shelters) world.Wits[0] &= ~(Wit.Shelters | Wit.LeavesFire); else if (Environment.GetEnvironmentVariable("SHORE_STAYS") != null) world.Wits[0] &= ~Wit.LeavesFire;
        if (Environment.GetEnvironmentVariable("SHORE_ALONE") != null) world.Wits[0] &= ~Wit.Closes; // the first ones do not slow down on the last part
        int home = map.Home(world.StartOf(0), Mover.Land), foe = map.Home(world.StartOf(1), Mover.Land), tank = match.Own(0, Role.Tank), house = world.Types.Find(gun);
        // Without power guns are silent.
        int plant = world.Types.Find("fusion-plant");
        int[] near = [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Between(c, foe) < 120_000L * 120_000).OrderBy(c => map.Between(c, foe))];
        for (int n = 0; n < 2; n++) if (near.FirstOrDefault(c => world.CanPlace(plant, c), -1) is >= 0 and var ground) world.Add(plant, 1, ground);
        // The sea comes, and it is a while until it falls. Every second one is ordered later.
        while (map.Clock.Phase(world.Tick) != TidePhase.Rising) match.Step();
        for (int t = 0; t < (20 + number % 4 * 40) * Second; t++) match.Step();
        // A goal on the other side, another one for each number, to which the way is closed now.
        var forecast = new RouteForecast(world, 0);
        int[] dry = [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.NeverCloses(Mover.Land, c) && map.CanPark(Mover.Land, c) && map.Between(c, foe) > 120_000L * 120_000 && map.Between(c, home) > 60_000L * 60_000)];
        var dice = new Random(number + 1);
        for (int tries = 0; tries < 400; tries++)
        {
            int goal = dry[dice.Next(dry.Length)], start = dry[dice.Next(dry.Length)];
            if (map.Between(goal, start) is < 200_000L * 200_000 or > 500_000L * 500_000 || !world.CanPlace(tank, goal)) continue;
            world.Wits[0] &= ~Wit.Shelters;
            RouteLeg leg = forecast.Plan(world.Team[0] == 0 ? 0 : world.SideOf(0), world.Types[tank], start, world.Tick, [(OrderKind.AttackMove, goal)])[0];
            if (shelters) world.Wits[0] |= Wit.Shelters;
            if (Tells) Console.WriteLine($"  {number} try {tries}: possible {leg.Found}, points {leg.Points.Count}, wait {leg.Wait / Second} s at {leg.WaitAt}");
            if (leg.WaitAt < 1 || leg.Wait < 90 * Second) continue;
            // The guns stand where the way comes out of the sea again, and reach the place where one waits.
            int gate = leg.Points[leg.WaitAt - 1].Cell, reach = world.RangeOf(1, house);
            int[] beyond = [.. leg.Points.Skip(leg.WaitAt).Select(p => p.Cell).SkipWhile(c => map.NeverCloses(Mover.Land, c)).SkipWhile(c => !map.NeverCloses(Mover.Land, c))];
            if (beyond.Length < 5) continue;
            long hits = (long)(reach - 8000) * (reach - 8000), far = 65_000L * 65_000;
            int[] stand = [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Between(c, gate) < hits && map.Between(c, gate) > far && map.Between(c, beyond[0]) < map.Between(c, gate) && map.NeverCloses(Mover.Land, c)).OrderBy(c => map.Between(c, beyond[0]))];
            var guns = new List<int>();
            foreach (int c in stand) { if (guns.Count == 3) break; if (guns.All(g => map.Between(world.CellOf(g), c) > 14_000L * 14_000) && world.CanPlace(house, c)) guns.Add(world.Add(house, 1, c)); }
            if (Tells) Console.WriteLine($"     reach {reach / 1000} m, {stand.Length} places, guns {guns.Count}, over the water {Numbers.Sqrt(map.Between(gate, beyond[0])) / 1000} m");
            if (guns.Count < 3) { foreach (int g in guns) world.Remove(g); continue; }
            int[] places = [.. Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.NeverCloses(Mover.Land, c) && map.CanPark(Mover.Land, c) && c % map.Width % 3 == 0 && c / map.Width % 3 == 0).OrderBy(c => map.Between(c, start))];
            var army = new List<int>();
            foreach (int c in places) { if (army.Count == tanks) break; if (world.CanPlace(tank, c)) army.Add(world.Add(tank, 0, c)); }
            foreach (int g in guns) world.Stances[g] = Stance.HoldGround;
            // Somebody on the other side sees who waits there: nobody of them can hit him.
            int watcher = world.Add(world.Types.Find("sparrow"), 1, gate);
            world.Stances[watcher] = Stance.HoldGround;
            // Known: somebody has looked at them once.
            if (known) { int[] eyes = [.. guns.Select(g => world.Add(world.Types.Find("gull"), 0, world.CellOf(g)))]; for (int t = 0; t < 10; t++) match.Step(); foreach (int e in eyes) if (world.Alive[e]) world.Remove(e); }
            int opens = world.Tick + leg.Wait;
            match.Give(new Command(0, OrderKind.AttackMove, goal, -1, [.. army.Select(world.IdOf)], true));
            int left = -1, first = -1, begun = world.Tick;
            var over = new HashSet<int>();
            var came = new Dictionary<int, int>(); // when each one was at the goal
            while (world.Tick < opens + 240 * Second)
            {
                world.Health[watcher] = world.Types[world.Type[watcher]].Health * 100;
                match.Step();
                if (Tells && (world.Tick - begun) % (15 * Second) == 0)
                {
                    int[] live = [.. army.Where(i => world.Alive[i])];
                    Console.WriteLine($"     {(shelters ? "new" : "old")} {(world.Tick - begun) / Second} s: {live.Length} tanks, {live.Count(world.IsMoving)} on the way, {live.Count(i => guns.Any(g => world.Alive[g] && world.DistanceBetween(i, g) < (long)reach * reach))} in reach, {live.Count(i => world.Views[world.Team[i]].CanSee(guns[0]) || world.Views[world.Team[i]].HasMet(guns[1]))} know them, {(live.Length == 0 ? 0 : live.Average(i => Numbers.Sqrt(map.Between(world.CellOf(i), gate)) / 1000)):F0} m from the gate, nearest to a gun {(live.Length == 0 ? 0 : live.Min(i => guns.Min(g => Numbers.Sqrt(world.DistanceBetween(i, g)) / 1000)))} m; guns {string.Join(" ", guns.Select(g => $"{(world.Alive[g] ? world.Health[g] / 100 : 0)}{(world.NoPower[g] ? " dark" : "")}{(world.Aim[g] >= 0 ? " aims" : "")}"))}");
                }
                if (Tells && world.Tick == opens + 120 * Second)
                    foreach (int i in army.Where(i => world.Alive[i] && !over.Contains(i)).Take(8)) Console.WriteLine($"        {(shelters ? "new" : "old")} still here: {world.MindOf(i)}");
                if (world.Tick == opens) left = army.Count(i => world.Alive[i]);
                foreach (int i in army) if (world.Alive[i] && map.Between(world.CellOf(i), goal) < 60_000L * 60_000) came.TryAdd(i, world.Tick);
                foreach (int i in army) if (world.Alive[i] && map.NeverCloses(Mover.Land, world.CellOf(i)) && map.Between(world.CellOf(i), beyond[0]) < map.Between(world.CellOf(i), gate) && over.Add(i) && first < 0) first = (world.Tick - begun) / Second;
            }
            int[] times = [.. came.Values.Order()];
            return new Result(left, army.Count(i => world.Alive[i] && map.Between(world.CellOf(i), goal) < 60_000L * 60_000), army.Count(i => world.Alive[i]), guns.Count(i => world.Alive[i]), first, times.Length < 5 ? -1 : (times[times.Length * 9 / 10] - times[times.Length / 10]) / Second);
        }
        return null;
    }
}
