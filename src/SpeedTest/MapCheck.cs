using TidebreakWars.Rules;

/// <summary>Measures the rules of docs/maps.md for a map, in all four phases of the tide. Everything it does not like starts with "WRONG".</summary>
internal static class MapCheck
{
    private static readonly (string Name, int Tick)[] _phases = [("Ebb", 600), ("Rising", (Tide.RisingAt + Tide.FloodAt) / 2), ("Flood", Tide.FloodAt + 600), ("Falling", (Tide.FallingAt + Tide.Cycle) / 2)];

    /// <param name="matches">Matches of each kind to play on each map, or 0.</param>
    public static int All(string? only, int matches = 0, SeaSpeed sea = SeaSpeed.Normal)
    {
        int wrong = 0;
        if (only != null && !MapFile.Knows(only)) { Console.WriteLine($"There is no map '{only}'"); return 1; }
        foreach (MapPlan plan in only != null ? [MapFile.Plan(only)] : MapFile.All) if (!plan.Practice && (only == null || plan.Title == only)) wrong += (sea == SeaSpeed.Normal ? One(plan) : sea >= SeaSpeed.LowWater ? Still(plan, sea) : 0) + (matches > 0 ? Play(plan, matches, sea) : 0);
        Console.WriteLine(wrong == 0 ? "All maps keep the rules" : $"{wrong} rules broken");
        return wrong == 0 ? 0 : 1;
    }

    private static int One(MapPlan plan)
    {
        int wrong = 0;
        var map = new Map(plan.Title);
        void Say(bool good, string what) { if (!good) wrong++; Console.WriteLine($"  {(good ? "ok   " : "WRONG")} {what}"); }
        Console.WriteLine($"{plan.Title}, {map.Wide * 2} x {map.High * 2} m");
        int[] cells = [.. Enumerable.Range(0, map.Cells).Where(map.Has)];
        double Share(Func<int, bool> like) => 100.0 * cells.Count(like) / cells.Length;

        double ebb = Share(c => map.Ground[c] > 0), flood = Share(c => map.Ground[c] > Tide.FloodLevel);
        Say(plan.Wet || ebb is >= 58 and <= 77 && flood is >= 24 and <= 41, $"dry at Ebb {ebb:F0}%, at Flood {flood:F0}%{(plan.Wet ? " (on purpose)" : "")}; ships always sail on {Share(c => map.NeverCloses(Mover.Ship, c)):F0}%");
        string[] kinds = [.. GroundKind.All.Select((k, n) => (k.Name, Part: Share(c => map.Kind[c] == n))).Where(k => k.Part >= 1).OrderByDescending(k => k.Part).Select(k => $"{k.Name.ToLowerInvariant()} {k.Part:F0}%")];
        Say(kinds.Length >= 4, "ground: " + string.Join(", ", kinds));

        var places = new Places(map, 1);
        Catalogue types = Catalogue.Standard;
        UnitType command = types[types.Find("harbour-command")], yard = types[types.Find("naval-yard")], extractor = types[types.Find("brine-extractor")];
        int starts = plan.Starts.Length;
        bool many = starts > 2;
        for (int side = 0; side < starts; side++)
        {
            string who = many ? $"start place {side + 1}" : side == 0 ? "first side" : "second side";
            // With more than two of them the nearest neighbour counts: he comes first.
            int near = Enumerable.Range(0, starts).Where(s => s != side).MinBy(s => places.TimeTo(side, false, map.Home(s, Mover.Land)));
            int home = map.Home(side, Mover.Land), enemy = map.Home(near, Mover.Land), harbour = map.Harbour(side);
            int seconds = places.TimeTo(side, false, enemy) / 16 / Tide.TicksPerSecond;
            Say(many ? seconds is >= 60 and <= 110 : seconds is >= 45 and <= 75, $"{who}: a tank needs {seconds} s to {(many ? $"its nearest neighbour, {near + 1}," : "the enemy's base")} at Ebb");
            int level = cells.Count(c => map.Between(c, home) < 130_000L * 130_000 && map.NeverCloses(Mover.Land, c) && map.Ground[c] > Tide.FloodLevel && map.CanPark(Mover.Land, c) && !map.IsRamp(c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, home)) * 4;
            Say(level >= 15_000 && map.SiteFor(command, home, false, 0) == Site.Fine, $"{who}: {level} m² of level ground that never floods within 130 m, the command stands on {map.FootingOf(command, home)}");
            // The computers look for a place around the harbour in steps of two cells. The distance counts from wall to wall and slantwise, see Match.InReach.
            int yards = 0;
            for (int dy = -12; dy <= 12; dy += 2)
                for (int dx = -12; dx <= 12; dx += 2)
                {
                    int at = harbour + dy * map.Width + dx;
                    long across = Math.Max(0, Math.Abs(at % map.Width - home % map.Width) * 2 - command.Wide - yard.Wide), along = Math.Max(0, Math.Abs(at / map.Width - home / map.Width) * 2 - command.Deep - yard.Deep);
                    if (map.SiteFor(yard, at, false, 0) == Site.Fine && across * across + along * along <= 88 * 88) yards++;
                }
            Say(yards >= 8 && map.Region(Mover.Ship, harbour) == map.Region(Mover.Ship, map.Home(side, Mover.Ship)), $"{who}: the yard has {yards} places in and around the harbour, near enough to the command");
            Say(map.CanPark(Mover.Land, map.Front(side)) && map.SiteFor(types[types.Find("sentinel-turret")], map.Front(side), false, 0) == Site.Fine, $"{who}: a turret at the front is {map.SiteFor(types[types.Find("sentinel-turret")], map.Front(side), false, 0)}");
            foreach ((string name, int tick) in _phases)
            {
                var ways = Ways(map, enemy, home, tick);
                Say(ways.Count >= 2, $"{who}, {name}: {ways.Count} ways into the base, {string.Join(" and ", ways.Select(w => $"{w.Metres} m{(w.Hidden > 50 ? $" ({w.Hidden}% out of sight)" : "")}"))}");
                int targets = Targets(map, side, tick);
                Say(targets >= 2, $"{who}, {name}: ships reach {targets} places worth it");
            }
        }

        foreach (Vent vent in map.Vents) if (map.SiteFor(extractor, vent.Cell, map.FootingOf(extractor, vent.Cell) is Footing.Deep or Footing.Floods, 0) is var site && site != Site.Fine) Say(false, $"no extractor can stand on {vent.Name}: {site}");
        Say(true, "vents: " + string.Join(", ", map.Vents.Take(many ? map.Vents.Length : map.Vents.Length / 2).Select(v => $"{v.Name} ({map.FootingOf(extractor, v.Cell)})")));
        for (int f = 0; f < map.Salvage.Length; f++) if (!map.CanPark(Mover.Land, map.Salvage[f]) || map.IsClosed(Mover.Land, map.Salvage[f], 0)) Say(false, $"salvage {f} cannot be collected at Ebb");
        for (ulong seed = 1; seed <= 12; seed++)
        {
            var chosen = new Map(plan.Title, seed);
            foreach (int field in chosen.Salvage)
                foreach (Vent vent in chosen.Vents)
                    if (map.Between(field, vent.Cell) < 16_000L * 16_000) Say(false, $"with seed {seed} salvage lies on top of {vent.Name}");
        }
        if (many) wrong += Race(plan, map, places);
        else
        {
            // The race for vents, with many seeds.
            int fewest = int.MaxValue, worst = 0;
            var where = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                Vent[] vents = new Places(map, seed).Vents();
                fewest = Math.Min(fewest, vents.Length);
                foreach (Vent v in vents) where.Add(v.Cell);
                for (int v = 0; v < vents.Length; v++) worst = Math.Max(worst, places.Difference(vents[v].Cell, vents[vents.Length - 1 - v].Cell));
            }
            Say(fewest >= 3 && worst <= 6 && where.Count > 40, $"race for vents: at least {fewest} of them at {where.Count} different places, ways differ by {worst}% at most");
        }
        double alike = Alike(map);
        Say(alike < 0.8, $"looks {100 * alike:F0}% like itself from the other side (ground kinds and heights)");
        return wrong;
    }

    /// <summary>
    /// The race for vents on a map with more than two start places: everybody has a vent of each group, and tanks need equally long to their own one.
    /// Ships have to get there too. How soon depends on the coast, which cannot be the same for eight, so that is only told.
    /// </summary>
    private static int Race(MapPlan plan, Map map, Places places)
    {
        int starts = plan.Starts.Length, fewest = int.MaxValue;
        double worst = 0, ships = 1, later = 0;
        bool all = true;
        string which = "";
        var asked = new HashSet<int>();
        for (ulong seed = 1; seed <= 20; seed++)
        {
            Vent[] vents = new Map(plan.Title, seed, MatchMode.Vents).Vents;
            fewest = Math.Min(fewest, vents.Length);
            // The vents of a group come one after the other, one for each start place.
            for (int first = 0; first < vents.Length; first++)
            {
                if (vents[first].Start != 0) continue;
                bool known = true;
                for (int s = 0; s < starts; s++) known &= !asked.Add(s * map.Cells + vents[first + s].Cell);
                if (known) continue;
                foreach (Places.Way way in new[] { Places.Way.TankAtEbb, Places.Way.TankAtRising, Places.Way.TankAtFalling, Places.Way.ShipAtFlood })
                {
                    double[] times = [.. Enumerable.Range(0, starts).Select(s => places.TimeTo(s, way, vents[first + s].Cell) is var time && time == int.MaxValue ? double.PositiveInfinity : Math.Max(1, time))];
                    if (times.Max() == double.PositiveInfinity) { (all, which) = (false, $", no way to {vents[first + Array.IndexOf(times, times.Max())].Name}"); continue; }
                    double apart = times.Max() / times.Min();
                    if (way == Places.Way.TankAtFalling) later = Math.Max(later, (times.Max() - times.Min()) / 16 / Tide.TicksPerSecond); // all wait for the sea, so only seconds count
                    else if (way == Places.Way.ShipAtFlood) ships = Math.Max(ships, apart);
                    else if (all && 100 * (apart - 1) > worst) (worst, which) = (100 * (apart - 1), $", {vents[first + Array.IndexOf(times, times.Max())].Name}");
                }
            }
        }
        bool good = all && fewest >= starts && worst <= 15;
        Console.WriteLine($"  {(good ? "ok   " : "WRONG")} race for vents: at least {fewest} of them, own ways of tanks differ by {worst:F0}% at most{which}; after the Flood the last tanks are back {later:F0} s after the first; the slowest ships need {ships:F1} times as long as the fastest");
        return good ? 0 : 1;
    }

    /// <summary>What a sea that never moves leaves of a map: who gets to the enemy, and who to which vents. Hovercraft and swimmers must always get everywhere.</summary>
    private static int Still(MapPlan plan, SeaSpeed sea)
    {
        int wrong = 0;
        void Say(bool good, string what) { if (!good) wrong++; Console.WriteLine($"  {(good ? "ok   " : "WRONG")} {what}"); }
        Console.WriteLine($"{plan.Title}, {sea}");
        var map = new Map(plan.Title, 1, MatchMode.Bases, sea);
        UnitType extractor = Catalogue.Standard[Catalogue.Standard.Find("brine-extractor")];
        foreach (Mover mover in (ReadOnlySpan<Mover>)[Mover.Land, Mover.Hover, Mover.Ship, Mover.Foot])
        {
            bool Goes(int side, int cell) => map.Region(mover, map.Home(side, mover)) == map.Region(mover, cell);
            bool over = Enumerable.Range(1, plan.Starts.Length - 1).All(s => Goes(0, map.Home(s, mover)));
            string vents = string.Join(" and ", Enumerable.Range(0, plan.Starts.Length).Select(side => map.Vents.Count(v => Goes(side, v.Cell))));
            Say(over || mover is Mover.Land or Mover.Ship, $"{mover}: {(over ? "gets to the enemy" : "stays on its side")}, reaches {vents} of {map.Vents.Length} vents");
        }
        foreach (Vent vent in map.Vents)
            if (map.SiteFor(extractor, vent.Cell, map.FootingOf(extractor, vent.Cell) is Footing.Deep or Footing.Floods, 0) is var site && site != Site.Fine) Say(false, $"no extractor can stand on {vent.Name}: {site}");
        Say(true, "vents under water: " + map.Vents.Count(v => map.IsClosed(Mover.Land, v.Cell, 0)));
        return wrong;
    }

    /// <summary>
    /// Equal computers play each other. A map where both sides live well from safe vents never comes to an end, and only
    /// playing shows that.
    /// </summary>
    private static int Play(MapPlan plan, int count, SeaSpeed sea)
    {
        int wrong = 0, starts = plan.Starts.Length;
        string each = string.Join("v", Enumerable.Repeat(1, starts));
        void Say(bool good, string what) { if (!good) wrong++; Console.WriteLine($"  {(good ? "ok   " : "WRONG")} {what}"); }
        foreach (MatchMode mode in (ReadOnlySpan<MatchMode>)[MatchMode.Bases, MatchMode.Vents])
        {
            bool bases = mode == MatchMode.Bases;
            var played = new Match[count];
            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, n =>
            {
                ulong seed = (ulong)n + 1;
                Match match = played[n] = new Match((starts > 2 ? MatchSetup.Teams(seed, plan.Title, each, bases ? BotLevel.Medium : BotLevel.Hard, mode: mode) : bases ? MatchSetup.Bases(seed, BotLevel.Medium, BotLevel.Medium) : MatchSetup.Duel(seed, BotLevel.Hard, BotLevel.Hard)) with { Map = plan.Title, Sea = sea });
                while (match.Winner < 0 && match.World.Tick < 45 * 60 * Tide.TicksPerSecond) match.Step();
            });
            double length = played.Average(m => m.World.Tick / 60.0 / Tide.TicksPerSecond), stuck = played.Average(m => 100.0 * m.World.Stuck / m.World.UnitTicks), drowned = played.Average(m => m.World.LostToWater.Sum());
            int open = played.Count(m => m.Winner < 0), first = played.Count(m => m.Winner == 0), done = count - open;
            if (starts > 2)
            {
                int[] won = new int[starts];
                foreach (Match m in played) if (m.Winner >= 0) won[m.World.StartOf(Array.FindIndex(m.Setup.Players, p => p.Side == m.Winner))]++;
                Say(length <= 45 && open <= Math.Max(1, count / 20), $"{(bases ? "matches with bases" : "races for vents")}: {length:F0} minutes on average, {open} of {count} without an end");
                Say(won.Max() <= (double)done / starts + 2 * Math.Sqrt(done * (starts - 1.0)) / starts, $"  wins from each start place: {string.Join(" ", won)}");
                Say(stuck < 4 && drowned < 3 * starts, $"  units are stuck {stuck:F1}% of the time, {drowned:F1} drown in each match");
                continue;
            }
            // So many more wins than half are still chance in 19 of 20 cases.
            double most = done / 2.0 + Math.Sqrt(done);
            Say((bases ? length is >= 15 and <= 25 : length is >= 6 and <= 14) && open <= Math.Max(1, count / 20), $"{(bases ? "matches with bases" : "races for vents")}: {length:F0} minutes on average, {open} of {count} without an end");
            Say(Math.Max(first, done - first) <= most, $"  first side wins {first}, second side {done - first}");
            Say(stuck < 4 && drowned < 3, $"  units are stuck {stuck:F1}% of the time, {drowned:F1} drown in each match");
        }
        return wrong;
    }

    /// <summary>Ways for land units into a base that no single defence covers: after each one the 60 m around the place where it comes in are closed.</summary>
    private static List<(int Metres, int Hidden)> Ways(Map map, int from, int home, int tick)
    {
        var land = new Vision(new Sightlines(map));
        land.Look(0, map.CentreX(home), map.CentreY(home), map.Ground[home] + 6000, 150_000);
        land.Combine(0);
        const long near = 74_000, guard = 60_000;
        var closed = new List<int>();
        var ways = new List<(int, int)>();
        while (ways.Count < 5)
        {
            // Hovercraft: they go wherever the ground lets anybody go, at every tide. At Ebb tanks go there too.
            var before = new int[map.Cells];
            Array.Fill(before, -1);
            var queue = new PriorityQueue<(int Cell, int From), (int, int)>();
            var far = new int[map.Cells];
            queue.Enqueue((from, from), (0, from));
            while (before[home] < 0 && queue.TryDequeue(out var next, out var so))
            {
                if (before[next.Cell] >= 0) continue;
                before[next.Cell] = next.From;
                far[next.Cell] = so.Item1;
                int steps = map.StepsFrom(Mover.Hover, next.Cell);
                for (int n = 0; n < 8; n++)
                {
                    int way = n < 4 ? n : n + 1, to = next.Cell + (way / 3 - 1) * map.Width + way % 3 - 1;
                    if ((steps >> n & 1) == 0 || before[to] >= 0 || closed.Exists(c => map.Between(c, to) < guard * guard && map.Between(to, home) > 40_000L * 40_000)) continue;
                    queue.Enqueue((to, next.Cell), (so.Item1 + (way % 2 == 0 ? 28 : 20), to));
                }
            }
            if (before[home] < 0) break;
            int gate = -1, seen = 0, all = 0;
            for (int cell = home; cell != from; cell = before[cell])
            {
                long distance = map.Between(cell, home);
                if (gate < 0 && distance > near * near) gate = cell;
                if (distance < 60_000L * 60_000 || distance > 150_000L * 150_000) continue;
                all++;
                if (land.Sees(map.CentreX(cell), map.CentreY(cell))) seen++;
            }
            if (far[home] / 10 > 1400) break; // nobody goes that far round
            ways.Add((far[home] / 10, all == 0 ? 0 : 100 - 100 * seen / all));
            closed.Add(gate);
        }
        return ways;
    }

    /// <summary>What a side's ships can hit without leaving the water at a phase: vents, salvage and the enemy's base.</summary>
    private static int Targets(Map map, int side, int tick)
    {
        const long range = 70_000;
        var reached = new bool[map.Cells];
        var queue = new Queue<int>();
        int start = map.Home(side, Mover.Ship);
        reached[start] = true;
        queue.Enqueue(start);
        while (queue.TryDequeue(out int cell))
            for (int n = 0; n < 8; n++)
            {
                int way = n < 4 ? n : n + 1, to = cell + (way / 3 - 1) * map.Width + way % 3 - 1;
                if ((map.StepsFrom(Mover.Ship, cell) >> n & 1) == 0 || reached[to] || map.IsClosed(Mover.Ship, to, tick)) continue;
                reached[to] = true;
                queue.Enqueue(to);
            }
        int[] targets = [.. map.Vents.Where((_, v) => map.Plan.Starts.Length > 2 ? map.Vents[v].Start != side : side == 0 ? v >= map.Vents.Length / 2 : v < map.Vents.Length / 2).Select(v => v.Cell), .. map.Salvage,
            .. Enumerable.Range(0, map.Plan.Starts.Length).Where(s => s != side).SelectMany(s => (int[])[map.Home(s, Mover.Land), map.Front(s)])];
        int[] water = [.. Enumerable.Range(0, map.Cells).Where(c => reached[c] && c % 3 == 0)];
        return targets.Count(t => water.Any(c => map.Between(c, t) < range * range));
    }

    /// <summary>How much of the land is the same when turned, from 0 to 1. A map of circles has 1.</summary>
    private static double Alike(Map map)
    {
        int same = 0, all = 0;
        for (int cell = 0; cell < map.Cells; cell++)
        {
            if (!map.Has(cell)) continue;
            int other = map.Mirror(cell);
            all++;
            if (map.Kind[cell] == map.Kind[other] && Math.Abs(map.Ground[cell] - map.Ground[other]) < 500) same++;
        }
        return (double)same / all;
    }
}
