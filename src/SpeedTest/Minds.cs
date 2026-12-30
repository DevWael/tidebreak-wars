using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// The same army on both sides, one with new wits and one without them: does it fight better? Every fight is played twice with the
/// places changed, so the ground and the dice favour nobody.
/// </summary>
internal static class Minds
{
    private sealed class Tally
    {
        public long Fights, Won, Lost, Ticks;
        public double Time;
        public readonly long[] Helpless = new long[2], Lived = new long[2], Turns = new long[2], Near = new long[2], Busy = new long[2], Left = new long[2];
        public readonly List<double> Scores = [];
    }

    private static readonly bool _bridge = Environment.GetCommandLineArgs().Contains("bridge"), _narrow = Environment.GetCommandLineArgs().Contains("narrow"); // only places with such a way between them
    public static readonly string[] Kinds = ["meet", "hold", "attack"];

    public static int Show(int units, int fights, string[] maps, string[] kinds, Wit wits, Wit others, ulong from, int threads, bool sameTanks)
    {
        Console.WriteLine($"{units} units a side, {fights} places each played both ways round, on {string.Join(", ", maps)}");
        Console.WriteLine($"  new: {wits}; old: {others}");
        foreach (string kind in kinds)
        {
            var all = new Tally();
            Parallel.For(0, fights, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
            {
                double sum = 0;
                for (int way = 0; way < 2; way++)
                {
                    double score = Fight(maps[n % maps.Length], from + (ulong)n, units, kind, way, wits, others, all, sameTanks);
                    sum += score;
                    lock (all) { all.Fights++; if (score > 5) all.Won++; else if (score < -5) all.Lost++; }
                }
                lock (all) all.Scores.Add(sum / 2);
            });
            double mean = all.Scores.Average(), error = Math.Sqrt(all.Scores.Sum(s => (s - mean) * (s - mean)) / Math.Max(1, all.Scores.Count - 1) / all.Scores.Count);
            string Both(long[] what) => $"{100.0 * what[1] / Math.Max(1, all.Lived[1]):F1}/{100.0 * what[0] / Math.Max(1, all.Lived[0]):F1}";
            Console.WriteLine($"  {kind,-7} new wins {all.Won,3}, old wins {all.Lost,3}, even {all.Fights - all.Won - all.Lost,3}; left of the army, new minus old {mean,6:F1} (+-{error:F1}) points; new/old: hit and not answering {Both(all.Helpless)}%, turning back {Both(all.Turns)}%, near the enemy and shooting {100 * all.Busy[1] / Math.Max(1, all.Near[1])}/{100 * all.Busy[0] / Math.Max(1, all.Near[0])}%; left {all.Left[1] / all.Fights}/{all.Left[0] / all.Fights}%, {all.Ticks / all.Fights / 20} s; {all.Time / Math.Max(1, all.Ticks):F2} ms a tick");
        }
        return 0;
    }

    /// <summary>A player who gives no order at all, against a computer: how long do his units keep what he has?</summary>
    public static int Home(string map, int matches, BotLevel level, Wit wits, int minutes, bool story)
    {
        var results = new string[matches];
        long ended = 0, ticks = 0;
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = 3 }, n =>
        {
            var match = new Match(MatchSetup.Bases((ulong)n + 1, null, level) with { Map = map });
            World world = match.World;
            world.Wits[0] = wits;
            int first = -1, start = Buildings();
            for (int t = 0; t < minutes * 1200 && match.Winner < 0; t++)
            {
                match.Step();
                if (first < 0 && Buildings() < start) first = t;
                if (story && t % 200 == 0) Console.WriteLine($"{n} {t / 20,4} s: buildings {Buildings()} units {Army(0)} against {Army(1)}, {string.Join(" ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).IsBuilding).Select(i => $"{world.TypeOf(i).Id} {100L * world.Health[i] / (world.TypeOf(i).Health * 100)}%"))}");
            }
            results[n] = $"  seed {n + 1}: first building lost {(first < 0 ? "never" : $"after {first / 20} s")}, {(match.Winner < 0 ? "still there" : $"over after {world.Tick / 20} s")}, units {Army(0)} against {Army(1)}, money {match.Players[1].Money}";
            lock (results) { ticks += world.Tick; if (match.Winner >= 0) ended++; }
            int Buildings() => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).IsBuilding);
            int Army(int p) => Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == p && !world.TypeOf(i).IsBuilding);
        });
        foreach (string line in results) Console.WriteLine(line);
        Console.WriteLine($"{map}, {level}, {wits}: lost {ended} of {matches}, {ticks / matches / 20} s on average");
        return 0;
    }

    private static readonly List<double> _order = [];

    /// <summary>One army is sent to a place without an enemy: how far apart does it arrive, who comes first, how long does it stand in jams?</summary>
    public static int March(int units, int trips, string[] maps, Wit wits, OrderKind order, int threads)
    {
        bool air = Environment.GetCommandLineArgs().Contains("air");
        double onTheWay = 0, atTheGoal = 0;
        long drowned = 0;
        // Of a hundred, how many lie over somebody else as seen from above: nearer than two thirds of what both need from the middle to the bow.
        static double Tangled(World world, int count)
        {
            int all = 0, over = 0;
            for (int i = 0; i < count; i++)
            {
                if (!world.Alive[i] || world.Kind[i] == Mover.Foot) continue;
                all++;
                for (int j = 0; j < count; j++)
                    if (j != i && world.Alive[j] && world.Kind[j] != Mover.Foot && Math.Sqrt(world.DistanceBetween(i, j)) < (world.TypeOf(i).Reach + world.TypeOf(j).Reach) * 0.67) { over++; break; }
            }
            return 100.0 * over / Math.Max(1, all);
        }
        var rows = new List<(double First, double Middle, double Last, double Wide, double Stuck, double Turns, double Lead, double Missing)>();
        Parallel.For(0, trips, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
        {
            var dice = new Random64((ulong)n * 7919 + 17);
            var land = new Map(maps[n % maps.Length], (ulong)n + 1, MatchMode.Vents);
            var world = new World((ulong)n + 1, units + 20, WorldSettings.WithBases, map: land, starts: land.Plan.Starts.Length == 2 ? null : [0, 1]);
            world.Wits[0] = wits;
            int home = -1, goal = -1;
            for (int tries = 0; tries < 200_000 && goal < 0; tries++)
            {
                int a = dice.Next(land.High) * land.Width + dice.Next(land.Wide), b = dice.Next(land.High) * land.Width + dice.Next(land.Wide);
                long far = land.Between(a, b);
                if (far < 300_000L * 300_000 || far > 420_000L * 420_000 || !Good(a) || !Good(b) || land.Region(Mover.Land, a) != land.Region(Mover.Land, b)) continue;
                if ((_bridge || _narrow) && !Leads(land, a, b, _bridge)) continue;
                (home, goal) = (a, b);
            }
            if (goal < 0) return;
            int[] flyers = [.. world.Types.All.Where(t => t is { Mover: Mover.Air, Jet: false, IsGiant: false, Cost: > 0, Damage: > 0, Reach: < 8000, Id: not "fledgling" }).Select(t => t.Index)];
            foreach (int type in air ? [.. Enumerable.Range(0, units).Select(k => flyers[(k / 6 + n) % flyers.Length])] : Army(world.Types, "nato", units, dice, false)) world.Add(type, 0, home);
            world.OpenEyes(mapKnown: true, light: false);
            for (int t = 0; t < 60; t++) world.Step();
            int count = world.Count;
            world.Give(new Command(0, order, goal, -1, [.. Enumerable.Range(0, count).Select(world.IdOf)]));
            var arrived = new int[count];
            Array.Fill(arrived, -1);
            var face = new (int X, int Y)[count];
            double wide = 0, lead = 0;
            int looks = 0, leads = 0;
            long turns = 0, lived = 0, stuck = world.Stuck;
            double tangled = 0;
            int tangles = 0;
            for (int t = 0; t < 5 * 1200 && arrived.Any(a => a < 0); t++)
            {
                world.Step();
                for (int i = 0; i < count; i++)
                {
                    if (arrived[i] < 0) lived++;
                    if (arrived[i] < 0 && land.Between(world.CellOf(i), goal) < Square(22 + Math.Sqrt(units) * 4)) arrived[i] = t;
                    if (t % 20 == 0 && world.IsMoving(i)) { if ((long)world.FaceX[i] * face[i].X + (long)world.FaceY[i] * face[i].Y < -300_000) turns += 20; face[i] = (world.FaceX[i], world.FaceY[i]); }
                }
                if (t % 100 != 99 || arrived.Any(a => a >= 0)) continue;
                if (t > 200) { tangled += Tangled(world, count); tangles++; }
                double x = Enumerable.Range(0, count).Average(i => world.X[i]), y = Enumerable.Range(0, count).Average(i => world.Y[i]);
                wide += Enumerable.Range(0, count).Average(i => Math.Sqrt(Math.Pow(world.X[i] - x, 2) + Math.Pow(world.Y[i] - y, 2))) / 1000;
                looks++;
                int[] tanks = [.. Enumerable.Range(0, count).Where(i => world.TypeOf(i).Role == Role.Tank)], guns = [.. Enumerable.Range(0, count).Where(i => world.TypeOf(i).Role is Role.Artillery or Role.Engineer)];
                if (tanks.Length == 0 || guns.Length == 0) continue;
                lead += (guns.Average(i => Math.Sqrt(land.Between(world.CellOf(i), goal))) - tanks.Average(i => Math.Sqrt(land.Between(world.CellOf(i), goal)))) / 1000;
                leads++;
            }
            for (int t = 0; t < 400; t++) world.Step();
            var there = Tangled(world, count);
            {
                int[] tanks = [.. Enumerable.Range(0, count).Where(i => world.TypeOf(i).Role == Role.Tank)], guns = [.. Enumerable.Range(0, count).Where(i => world.TypeOf(i).Role is Role.Artillery or Role.Engineer)];
                double ux = land.CentreX(goal) - land.CentreX(home), uy = land.CentreY(goal) - land.CentreY(home), ul = Math.Sqrt(ux * ux + uy * uy);
                if (tanks.Length > 0 && guns.Length > 0) lock (_order) _order.Add((tanks.Average(i => world.X[i] * ux + world.Y[i] * uy) - guns.Average(i => world.X[i] * ux + world.Y[i] * uy)) / ul / 1000);
            }
            int[] times = [.. arrived.Select(a => a < 0 ? 6000 : a).Order()];
            lock (rows) { onTheWay += tangled / Math.Max(1, tangles); atTheGoal += there; drowned += world.LostToWater[0]; }
            lock (rows) rows.Add((times[count / 10] / 20.0, times[count / 2] / 20.0, times[count * 9 / 10] / 20.0, wide / Math.Max(1, looks), 100.0 * (world.Stuck - stuck) / Math.Max(1, lived), 100.0 * turns / Math.Max(1, lived), lead / Math.Max(1, leads), 100.0 * arrived.Count(a => a < 0) / count));

            bool Good(int cell) => land.NeverCloses(Mover.Land, cell) && land.CanPark(Mover.Land, cell);
            static long Square(double metres) => (long)(metres * metres * 1_000_000);
        });
        Console.WriteLine($"{units} units, {rows.Count} trips, {order}, {wits}: one of ten after {rows.Average(r => r.First):F0} s, half {rows.Average(r => r.Middle):F0} s, nine of ten {rows.Average(r => r.Last):F0} s, between them {rows.Average(r => r.Last - r.First):F0} s; "
            + $"apart on the way {rows.Average(r => r.Wide):F0} m, tanks before guns and engineers {rows.Average(r => r.Lead):F0} m, there {_order.DefaultIfEmpty(0).Average():F0} m, stuck {rows.Average(r => r.Stuck):F2}%, turning back {rows.Average(r => r.Turns):F2}%, not there after 5 min {rows.Average(r => r.Missing):F1}%");
        Console.WriteLine($"   over each other: on the way {onTheWay / rows.Count:F1}%, at the goal {atTheGoal / rows.Count:F1}%; drowned {drowned} of {units * rows.Count}");
        return 0;
    }

    /// <summary>Whole matches with bases between two computers of one level: the units of one have all wits, those of the other have none.</summary>
    public static int Whole(string map, int matches, BotLevel level, Wit wits, Wit others, ulong from)
    {
        // purse=Turns: how the money of the new one is dealt out when it is short, against purse.old=Everybody. Without it both have the way that computers have in the game.
        Purse Of(string name, Purse normal) => Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith(name + "=")) is { } said ? Enum.Parse<Purse>(said[(name.Length + 1)..]) : normal;
        Purse purse = Of("purse", Purse.Everybody), before = Of("purse.old", Purse.Everybody);
        int threads = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("threads=")) is { } so ? int.Parse(so[8..]) : 3;
        int won = 0, lost = 0;
        long ticks = 0;
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
        {
            var match = new Match(MatchSetup.Bases(from + (ulong)(n / 2), level, level) with { Map = map });
            match.World.Wits[n % 2] = wits;
            match.World.Wits[1 - n % 2] = others;
            (match.Players[n % 2].Purse, match.Players[1 - n % 2].Purse) = (purse, before);
            while (match.Winner < 0 && match.World.Tick < 60 * 1200) match.Step();
            lock (Kinds) { ticks += match.World.Tick; if (match.Winner == n % 2) won++; else if (match.Winner >= 0) lost++; }
        });
        Console.WriteLine($"{map}, {level} against {level}: with {wits} {purse} {won} won, with {others} {before} {lost} won, {matches - won - lost} open after an hour; {ticks / matches / 1200.0:F0} min on average");
        return 0;
    }

    /// <summary>Whether the way from one place to another goes over a bridge, or else through a place that is narrow: less than half of the ground around it can be driven on.</summary>
    private static bool Leads(Map land, int a, int b, bool bridge)
    {
        var finder = new PathFinder(land) { Margin = 100, ReservedUntil = [new int[land.Cells], new int[land.Cells]] };
        var path = new List<PathFinder.Stop>();
        if (!finder.Find(0, Tread.Tracks, 150, a, b, 0, path)) return false;
        if (bridge) return path.Any(s => land.IsDeck(s.Cell));
        return path.Skip(10).SkipLast(20).Any(s =>
        {
            int free = 0;
            for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) if (land.InGrid(s.Cell + y * land.Width + x) && !land.IsBlocked(s.Cell + y * land.Width + x) && land.CanPark(Mover.Land, s.Cell + y * land.Width + x)) free++;
            return free < 36;
        });
    }

    /// <summary>What an army is made of: everything of one union that goes on land, more of what is common.</summary>
    internal static int[] Army(Catalogue types, string army, int units, Random64 dice, bool sameTanks)
    {
        (Role Role, int Share)[] mix = [(Role.Tank, 26), (Role.Rifles, 16), (Role.Rockets, 14), (Role.Raider, 12), (Role.Artillery, 9), (Role.Missile, 5), (Role.Flak, 5), (Role.Warrior, 9), (Role.Engineer, 2), (Role.Drone, 2)];
        string[] countries = army == "nato" ? ["nato", "usa", "france", "germany", "ukraine", "pakistan"] : ["soviet", "russia", "china", "egypt", "north-korea", "iran"];
        string country = countries[1 + dice.Next(countries.Length - 1)];
        var list = new List<int>();
        while (list.Count < units)
        {
            int pick = dice.Next(100);
            Role role = sameTanks ? Role.Tank : mix.First(m => (pick -= m.Share) < 0).Role;
            UnitType[] fit = [.. types.All.Where(t => t.Role == role && (t.Army == army || t.Army == country) && !t.IsBuilding)];
            if (fit.Length > 0) list.Add(fit[dice.Next(fit.Length)].Index);
        }
        return [.. list];
    }

    private static double Fight(string map, ulong seed, int units, string kind, int way, Wit wits, Wit others, Tally all, bool sameTanks)
    {
        var dice = new Random64(seed * 7919 + 17);
        int players = 2;
        var land = new Map(map, seed, MatchMode.Vents);
        int[]? starts = land.Plan.Starts.Length == 2 ? null : [0, land.Plan.Starts.Length / 2];
        var world = new World(seed, units * 4 + 40, WorldSettings.WithBases, map: land, starts: starts);
        int[] army = Army(world.Types, dice.Next(2) == 0 ? "nato" : "soviet", units, dice, sameTanks);
        // Two dry places with a way between them.
        int a = -1, b = -1, distance = 150_000 + units * 300;
        for (int tries = 0; tries < 200_000 && b < 0; tries++)
        {
            int x = dice.Next(land.Wide), y = dice.Next(land.High), turn = dice.Next(16);
            (int dx, int dy) = ((int)(Math.Cos(turn * Math.PI / 8) * distance / Map.CellSize), (int)(Math.Sin(turn * Math.PI / 8) * distance / Map.CellSize));
            if (x + dx < 4 || y + dy < 4 || x + dx >= land.Wide - 4 || y + dy >= land.High - 4) continue;
            int one = y * land.Width + x, two = (y + dy) * land.Width + x + dx;
            if (!Good(one) || !Good(two) || land.Region(Mover.Land, one) != land.Region(Mover.Land, two) || land.Region(Mover.Foot, one) != land.Region(Mover.Foot, two)) continue;
            if ((_bridge || _narrow) && !Leads(land, one, two, _bridge)) continue;
            (a, b) = (one, two);
        }
        if (b < 0) return 0;
        // The player with new wits is number "way", and always has the other place in the second round.
        int fresh = way;
        world.Wits[fresh] = wits;
        world.Wits[1 - fresh] = others;
        int[] place = [a, b];
        // fort: the old ones hold a place with half of the army and with turrets, and the new ones come.
        bool fort = kind == "fort";
        for (int n = 0; n < army.Length; n++) for (byte p = 0; p < players; p++) if (!fort || p == fresh || n % 2 == 0) world.Add(army[n], p, place[p]);
        if (fort)
        {
            int[] turrets = [world.Types.Find("sentinel-turret"), world.Types.Find("pillbox")];
            for (int n = 0, tries = 0; n < Math.Max(2, units / 10) && tries < 2000; tries++)
            {
                int cell = place[1 - fresh] + dice.Next(41) - 20 + (dice.Next(41) - 20) * land.Width;
                if (!land.InGrid(cell) || !world.CanPlace(turrets[n % 2], cell)) continue;
                world.Add(turrets[n++ % 2], (byte)(1 - fresh), cell);
            }
        }
        for (int i = 0; i < world.Count; i++) world.Auto[i] = true;
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 40; t++) world.Step(); // they make room for each other
        double[] start = [Worth(0), Worth(1)];
        // hold: the new ones stand and the old ones come. attack: the other way round.
        bool[] goes = [true, true];
        if (kind == "hold") goes[fresh] = false;
        if (kind is "attack" or "fort") goes[1 - fresh] = false;
        var health = new int[world.X.Length];
        var hitAt = new int[world.X.Length];
        var step = new (int X, int Y)[world.X.Length];
        Array.Fill(hitAt, -1000);
        long began = Stopwatch.GetTimestamp();
        long[] helpless = new long[2], lived = new long[2], turns = new long[2], near = new long[2], busy = new long[2];
        int minutes = kind == "meet" ? 3 : 4, ticks = 0;
        for (int t = 0; t < minutes * 1200; t++, ticks++)
        {
            if (t % 400 == 0)
            {
                if (Worth(0) < start[0] / 20 || Worth(1) < start[1] / 20) break;
                for (byte p = 0; p < players; p++)
                {
                    if (!goes[p]) continue;
                    int[] own = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p)], foes = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] != p)];
                    if (own.Length == 0 || foes.Length == 0) continue;
                    int there = t < 1200 ? place[1 - p] : Nearest(own, foes);
                    // Like a person: everybody once, and later only who has nothing to do.
                    int[] idle = t == 0 ? own : [.. own.Where(i => world.Order[i] == OrderKind.None)];
                    if (idle.Length > 0) world.Give(new Command(p, OrderKind.AttackMove, there, -1, [.. idle.Select(world.IdOf)]));
                }
            }
            for (int i = 0; i < world.Count; i++) health[i] = world.Alive[i] ? world.Health[i] : 0;
            world.Step();
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.IsCopy(i)) continue;
                int side = world.Player[i] == fresh ? 1 : 0;
                lived[side]++;
                if (world.Health[i] < health[i]) hitAt[i] = t;
                if (t - hitAt[i] < 60 && world.Aim[i] < 0 && !world.IsMoving(i) && world.TypeOf(i).Damage > 0) helpless[side]++;
                if (t % 20 != 0) continue;
                if (world.TypeOf(i).Damage > 0 && Enumerable.Range(0, world.Count).Any(e => world.Alive[e] && world.Team[e] != world.Team[i] && world.DistanceBetween(i, e) < 90_000L * 90_000)) { near[side]++; if (world.Aim[i] >= 0) busy[side]++; }
                (int x, int y) = (world.FaceX[i], world.FaceY[i]);
                if (world.IsMoving(i)) { if ((long)x * step[i].X + (long)y * step[i].Y < -300_000) turns[side] += 20; step[i] = (x, y); }
            }
        }
        double left = 100 * Worth(fresh) / start[fresh] - 100 * Worth(1 - fresh) / start[1 - fresh];
        lock (all)
        {
            all.Time += Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            all.Ticks += ticks;
            all.Left[1] += (long)(100 * Worth(fresh) / start[fresh]);
            all.Left[0] += (long)(100 * Worth(1 - fresh) / start[1 - fresh]);
            for (int s = 0; s < 2; s++) { all.Helpless[s] += helpless[s]; all.Lived[s] += lived[s]; all.Turns[s] += turns[s]; all.Near[s] += near[s]; all.Busy[s] += busy[s]; }
        }
        return left;

        bool Good(int cell) => land.NeverCloses(Mover.Land, cell) && land.CanPark(Mover.Land, cell);
        double Worth(int player)
        {
            double sum = 0;
            for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.NativeOf(i) == player && !world.IsCopy(i)) sum += (double)world.TypeOf(i).Cost * world.Health[i] / (world.TypeOf(i).Health * 100.0);
            return sum;
        }
        int Nearest(int[] own, int[] foes)
        {
            long x = (long)own.Average(i => world.X[i]), y = (long)own.Average(i => world.Y[i]);
            int foe = foes.MinBy(f => (world.X[f] - x) * (world.X[f] - x) + (world.Y[f] - y) * (world.Y[f] - y));
            return world.CellOf(foe);
        }
    }
}
