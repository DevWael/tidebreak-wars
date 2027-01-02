using System.Text;
using TidebreakWars.Rules;

/// <summary>
/// Whole matches of countries against each other, union against union, on any map and with teams of any size: who wins, and what
/// becomes of each type: in how many matches it could be built, in how many it was, and what it destroyed for what was lost of it.
/// </summary>
internal static class Armies
{
    private sealed record Row(ulong Seed, int Player, string Country, bool Won, bool Open, string Type, int Built, int Lost, long Spent, long LostWorth, long Destroyed, long Lived, int Minutes);

    /// <summary>What one player had of one type.</summary>
    private sealed class Tally
    {
        public int Built, Lost;
        public long LostWorth, Destroyed, Lived; // Lived: seconds, of those that fell
    }

    /// <summary>The countries of a match. One against one, all 25 pairs come in turn, each from both sides: 50 matches in a row are fair. In teams the dice decide.</summary>
    internal static string[] Draw(ulong seed, int[] sizes)
    {
        var names = new List<string>();
        ulong turn = seed / 2;
        for (int side = 0; side < sizes.Length; side++)
        {
            // Every second match has the unions on the other sides of the map.
            Union union = (side + (int)(seed % 2)) % 2 == 0 ? Union.Nato : Union.Soviet;
            Country[] all = [.. Country.All.Where(c => c.Union == union)];
            if (sizes.Length == 2 && sizes.All(s => s == 1)) { names.Add(all[(int)((union == Union.Nato ? turn : turn / 5) % 5)].Id); continue; }
            // Mixed well first: Random gives related rows for seeds that lie near each other, and then a country always meets the same two.
            Mix(turn * 2 + (ulong)union, all);
            int before = side / 2 * sizes[side]; // the second team of a union gets those that are left
            for (int n = 0; n < sizes[side]; n++) names.Add(all[(before + n) % all.Length].Id);
        }
        return [.. names];
    }

    private static void Mix(ulong seed, Country[] all)
    {
        for (int n = all.Length - 1; n > 0; n--)
        {
            seed += 0x9E3779B97F4A7C15;
            ulong z = (seed ^ seed >> 30) * 0xBF58476D1CE4E5B9;
            z = (z ^ z >> 27) * 0x94D049BB133111EB;
            int other = (int)((z ^ z >> 31) % (ulong)(n + 1));
            (all[n], all[other]) = (all[other], all[n]);
        }
    }

    private static int SideOf(int player, int[] sizes) { int side = 0; while (player >= sizes[side]) player -= sizes[side++]; return side; }

    public static int Show(string map, string teams, int matches, BotLevel level, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        Console.WriteLine(Usual.Say(map, level, teams));
        int minutes = int.Parse(Said("minutes") ?? "60");
        ulong from = ulong.Parse(Said("from") ?? "1");
        int[] sizes = [.. teams.Split('v').Select(int.Parse)];
        IReadOnlyList<Country> all = Said("bonuses") is { } file ? Country.Read(File.ReadAllText(file)) : Country.All;
        Catalogue types = Said("units") == null && Said("guns") == null ? Catalogue.Standard
            : new Catalogue(Said("units") is { } units ? File.ReadAllText(units) : Catalogue.BuiltIn("units.csv"), Catalogue.BuiltIn("damage.csv"), Said("guns") is { } guns ? File.ReadAllText(guns) : null);
        var rows = new List<Row>[matches];
        var tallies = new System.Runtime.CompilerServices.ConditionalWeakTable<World, Tally[,]>();
        // half=mines, walls or houses: one side of each match uses them and the other does not, by turns, whatever its union is.
        string? half = Said("half");
        List<(int Minute, string Country, int Vents, long Army, long Homes, long Money)>? trace = args.Contains("trace") ? [] : null;
        // course=FILE writes what each player has every five minutes: who is ahead in a match that does not end.
        // each=1 writes it every minute. kinds: what it has just then of all that moves or shoots.
        List<string>? course = Said("course") != null ? ["seed,minute,player,country,open,won,vents,income,army,homes,money,start,kinds"] : null;
        int each = int.Parse(Said("each") ?? "5");
        // only=ukraine: only matches with this country, in the same order as without.
        ulong[] seeds = [.. Enumerable.Range(0, int.MaxValue).Select(n => from + (ulong)n).Where(s => Said("only") is not { } one || Draw(s, sizes).Contains(one)).Take(matches)];
        // vents=FILE writes each extractor that fell: what hit it most, and what stood within 120 m of it on both sides.
        List<string>? falls = Said("vents") != null ? ["seed,second,player,country,how,age,by,share,own,ally,enemy,turrets,x,y"] : null;
        var hits = new System.Runtime.CompilerServices.ConditionalWeakTable<World, Dictionary<(int Victim, int Type), long>>();
        bool Without(Match match, byte player) => match.Setup.Players[player].Side % 2 == (int)(match.Setup.Seed / 2 % 2);
        if (half == "mines") Builder.WithoutMines = Without; else if (half == "walls") Builder.WithoutWalls = Without; else if (half == "houses") Builder.Homeless = Without; else if (half == "spies") Builder.WithoutSpies = (match, player) => Without(match, (byte)player);
        if (args.Contains("nospies")) Builder.WithoutSpies = (_, _) => true;
        bool unlifted = args.Contains("nolift"); // without the sea rules of docs/sea-power.md
        if (unlifted) Builder.Tideless = Builder.Adrift = Builder.Yardless = (_, _) => true;
        if (half is not (null or "mines" or "walls" or "houses" or "spies")) throw new ArgumentException($"half={half} is none of mines, walls, houses, spies");
        // What everybody has at the start was not paid for, so what it destroys does not count.
        // beats=FILE writes for each type what took how much of it, in money. What a carrier lets out counts for the carrier.
        var beats = new System.Collections.Concurrent.ConcurrentDictionary<(int Victim, int By), long>();
        // judge=FILE writes for each minute and type how often it was looked at, and the averages of its worth and what becomes of it. docs/main-tanks.md.
        var judged = new System.Collections.Concurrent.ConcurrentDictionary<(int Minute, string Country, string Type), (int Times, long Worth, long Arrives, long Few, long Score, long Liking)>();
        if (Said("judge") != null)
            Builder.Weighed = (match, player, unit, worth, arrives, few, score, liking) => judged.AddOrUpdate((match.World.Tick / (60 * Tide.TicksPerSecond), match.Setup.Players[player].Country ?? "", unit.Id),
                (1, worth, arrives, few, score, liking), (_, old) => (old.Times + 1, old.Worth + worth, old.Arrives + arrives, old.Few + few, old.Score + score, old.Liking + liking));
        World.Harmed = (world, by, victim, harm) =>
        {
            if (world.IsYoung(victim)) return;
            if (world.MotherOf(by) is >= 0 and var mother) by = mother;
            if (Said("beats") != null) beats.AddOrUpdate((world.Type[victim], world.Type[by]), harm, (_, old) => old + harm);
            if (world.Born[by] > 0 && tallies.TryGetValue(world, out Tally[,]? tally)) tally[world.Player[by], world.Type[by]].Destroyed += (long)world.TypeOf(victim).Cost * harm / (world.TypeOf(victim).Health * 100);
            if (world.TypeOf(victim).Role == Role.Extractor && hits.TryGetValue(world, out var hit)) hit[(victim, world.Type[by])] = hit.GetValueOrDefault((victim, world.Type[by])) + harm;
        };
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "4") }, n => rows[n] = Play(seeds[n]));
        World.Harmed = null;
        Builder.Weighed = null;
        if (Said("judge") is { } judge)
            File.WriteAllLines(judge, judged.OrderBy(j => j.Key).Select(j => $"{j.Key.Minute},{j.Key.Country},{j.Key.Type},{j.Value.Times},{j.Value.Worth / j.Value.Times},{j.Value.Arrives / j.Value.Times},{j.Value.Few / j.Value.Times},{j.Value.Score / j.Value.Times},{j.Value.Liking / j.Value.Times}").Prepend("minute,country,type,times,worth,arrives,few,score,liking"));
        if (Said("beats") is { } beaten)
            File.WriteAllLines(beaten, beats.OrderBy(b => b.Key).Select(b => $"{types[b.Key.Victim].Id},{types[b.Key.By].Id},{b.Value / 100 * types[b.Key.Victim].Cost / types[b.Key.Victim].Health}").Prepend("type,by,worth"));
        if (Said("table") is { } table)
            File.WriteAllLines(table, rows.SelectMany(r => r).Select(r => $"{r.Seed},{r.Player},{r.Country},{(r.Won ? 1 : 0)},{(r.Open ? 1 : 0)},{r.Type},{r.Built},{r.Lost},{r.Spent},{r.LostWorth},{r.Destroyed},{r.Lived},{r.Minutes}").Prepend("seed,player,country,won,open,type,built,lost,spent,lost_worth,destroyed,lived,minutes"));
        if (course != null) File.WriteAllLines(Said("course")!, course);
        if (falls != null) File.WriteAllLines(Said("vents")!, falls);
        Row[] every = [.. rows.SelectMany(r => r)];
        if (half != null)
        {
            var ended = rows.Select(r => r.FirstOrDefault(x => x.Won)).OfType<Row>().ToArray();
            int with = ended.Count(r => SideOf(r.Player, sizes) % 2 != (int)(r.Seed / 2 % 2));
            Console.WriteLine($"those with {half} won {with} of {ended.Length}");
        }
        if (trace != null)
            foreach (var at in trace.GroupBy(t => (t.Minute, Country.All.First(c => c.Id == t.Country).Union)).OrderBy(g => g.Key.Minute).ThenBy(g => g.Key.Union))
                Console.WriteLine($"  {at.Key.Minute,3} min {at.Key.Union,-6} players {at.Count(),4}  extractors {at.Average(t => t.Vents),5:F1}  army {at.Average(t => t.Army),7:F0}  buildings {at.Average(t => t.Homes),7:F0}  money {at.Average(t => t.Money),6:F0}");
        Console.WriteLine($"{matches} matches {teams} on {map}, {level}; not finished {rows.Count(r => r[0].Open)}");
        foreach (Union union in new[] { Union.Nato, Union.Soviet })
            foreach (var country in every.Where(r => all.First(c => c.Id == r.Country).Union == union).GroupBy(r => r.Country).OrderBy(g => g.Key))
            {
                var played = country.Select(r => (r.Seed, r.Player, r.Won, r.Open)).Distinct().ToArray();
                Console.WriteLine($"  {country.Key,-12} wins {100.0 * played.Count(p => p.Won) / Math.Max(1, played.Count(p => !p.Open)),3:F0}% of {played.Count(p => !p.Open)}");
            }
        var unions = every.Select(r => (r.Seed, r.Player, r.Won, all.First(c => c.Id == r.Country).Union)).Distinct().Where(r => r.Won).Select(r => (r.Seed, r.Union)).Distinct().ToArray();
        Console.WriteLine($"  NATO wins {unions.Count(u => u.Union == Union.Nato)}, the Soviet Union {unions.Count(u => u.Union == Union.Soviet)}");
        // docs/main-tanks.md: who has the main tank of his side in the matches that last, and how many kinds make up most of an army.
        foreach (Union union in new[] { Union.Nato, Union.Soviet })
        {
            var armies = every.Where(r => r.Minutes >= 12 && all.First(c => c.Id == r.Country).Union == union && types[types.Find(r.Type)] is { IsBuilding: false, Damage: > 0 }).GroupBy(r => (r.Seed, r.Player)).ToArray();
            int[] tanks = [.. armies.Select(a => a.Where(r => types[types.Find(r.Type)].Role == Role.Tank).Sum(r => r.Built))];
            double kinds = armies.Select(a => a.Sum(r => (double)r.Spent) is > 0 and var spent ? 1 / a.Sum(r => r.Spent / spent * (r.Spent / spent)) : 0).DefaultIfEmpty().Average();
            Console.WriteLine($"  main tanks, {union,-6} in {tanks.Count(t => t > 0)} of {armies.Length} that reached minute 12, each {tanks.Where(t => t > 0).DefaultIfEmpty().Average():F1}, three or more in {tanks.Count(t => t > 2)}; evenly used types {kinds:F1}");
        }
        Console.WriteLine("  type              could  built    each  of money   destroyed for each 100 lost, and for each 100 paid");
        double money = every.Sum(r => (double)r.Spent);
        foreach (var kind in every.GroupBy(r => r.Type).OrderBy(g => (double)g.Count(r => r.Built > 0) / g.Count()))
        {
            int built = kind.Count(r => r.Built > 0);
            long lost = kind.Sum(r => r.LostWorth);
            Console.WriteLine($"  {kind.Key,-16} {kind.Count(),6} {100.0 * built / kind.Count(),5:F0}% {kind.Sum(r => r.Built) / (double)Math.Max(1, built),7:F1} {100 * kind.Sum(r => (double)r.Spent) / money,8:F2}% {(lost == 0 ? "-" : $"{100.0 * kind.Sum(r => r.Destroyed) / lost:F0}"),8} {(kind.Sum(r => r.Spent) is > 0 and var paid ? $"{100.0 * kind.Sum(r => r.Destroyed) / paid:F0}" : "-"),8}");
        }
        return 0;

        List<Row> Play(ulong seed)
        {
            string[] names = Draw(seed, sizes);
            MatchSetup setup = Usual.Of(MatchSetup.Teams(seed, map, teams, level));
            setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = names[n], Bonus = all.First(c => c.Id == names[n]).Bonus })] };
            // with=NUMBER: everybody has these thoughts. docs/clever.md.
            if (Said("with") is { } has) Builder.ThinksOf = (_, _) => (Thought)int.Parse(has);
            var match = new Match(setup, types: types);
            if (unlifted) match.World.Unlifted = ~0;
            World world = match.World;
            int players = match.Players.Length;
            var tally = new Tally[players, types.Count];
            var could = new bool[players, types.Count];
            for (int p = 0; p < players; p++) for (int t = 0; t < types.Count; t++) tally[p, t] = new();
            tallies.Add(world, tally);
            if (falls != null) hits.Add(world, []);
            world.KeepEvents = true;
            var seen = new List<(int Minute, int Player, string Has)>();
            while (match.Winner < 0 && world.Tick < minutes * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                foreach (Event e in world.Events)
                {
                    if (falls != null && e.Kind is EventKind.Destroyed && world.TypeOf(e.Unit).Role == Role.Extractor) Fell(e);
                    if (e.Kind is not (EventKind.Destroyed or EventKind.Drowned) || world.IsCopy(e.Unit)) continue;
                    Tally lost = tally[world.Player[e.Unit], world.Type[e.Unit]];
                    lost.Lost++;
                    lost.LostWorth += world.TypeOf(e.Unit).Cost;
                    lost.Lived += (world.Tick - world.Born[e.Unit]) / Tide.TicksPerSecond;
                }
                world.Events.Clear();
                if (world.Tick % 10 == 0)
                    for (int i = 0; i < world.Count; i++)
                        if (world.Alive[i] && world.Born[i] > 0 && world.Born[i] >= world.Tick - 10 && world.Born[i] < world.Tick && !world.IsCopy(i)) tally[world.Player[i], world.Type[i]].Built++;
                if (trace != null && world.Tick % (2 * 60 * Tide.TicksPerSecond) == 0) Look();
                if (course != null && world.Tick % (each * 60 * Tide.TicksPerSecond) == 0) for (int p = 0; p < players; p++) seen.Add((world.Tick / (60 * Tide.TicksPerSecond), p, Has(p)));
                if (world.Tick % 200 != 0) continue;
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || !world.TypeOf(i).IsBuilding || world.TypeOf(i).Makes.Length == 0) continue;
                    int p = world.Player[i];
                    foreach (int type in match.Offers(p, world.Type[i])) if (!could[p, type]) could[p, type] = match.Missing(p, type) < 0;
                }
            }
            if (course != null) lock (course) foreach (var at in seen) course.Add($"{seed},{at.Minute},{at.Player},{names[at.Player]},{(match.Winner < 0 ? 1 : 0)},{(match.Winner == world.SideOf(at.Player) ? 1 : 0)},{at.Has}");
            void Fell(Event e)
            {
                const long near = 120_000;
                hits.TryGetValue(world, out var hit);
                var by = hit!.Where(h => h.Key.Victim == e.Unit).OrderByDescending(h => h.Value).ThenBy(h => h.Key.Type).ToArray();
                foreach (var h in by) hit!.Remove(h.Key);
                long own = 0, ally = 0, enemy = 0; int turrets = 0, owner = world.Player[e.Unit];
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || i == e.Unit || world.TypeOf(i).Guns.Length == 0) continue;
                    long dx = world.X[i] - e.X, dy = world.Y[i] - e.Y;
                    if (dx * dx + dy * dy > near * near) continue;
                    if (world.Team[i] != world.Team[e.Unit]) enemy += world.TypeOf(i).Cost;
                    else if (world.TypeOf(i).IsBuilding) turrets++;
                    else if (world.Player[i] == owner) own += world.TypeOf(i).Cost;
                    else ally += world.TypeOf(i).Cost;
                }
                string row = $"{seed},{world.Tick / Tide.TicksPerSecond},{owner},{names[owner]},{e.Kind},{(world.Tick - world.Born[e.Unit]) / Tide.TicksPerSecond},{(by.Length == 0 ? "-" : types[by[0].Key.Type].Id)},{(by.Length == 0 ? 0 : 100 * by[0].Value / Math.Max(1, by.Sum(h => h.Value)))},{own},{ally},{enemy},{turrets},{e.X / 1000},{e.Y / 1000}";
                lock (falls!) falls.Add(row);
            }
            void Look()
            {
                for (int p = 0; p < players; p++)
                {
                    (int vents, long army, long homes) = Count(p);
                    lock (trace!) trace.Add((world.Tick / (60 * Tide.TicksPerSecond), names[p], vents, army, homes, match.Players[p].Money));
                }
            }
            string Has(int p)
            {
                (int vents, long army, long homes) = Count(p);
                return $"{vents},{match.Players[p].Income},{army},{homes},{match.Players[p].Money},{world.StartOf(p) + 1},{string.Join(' ', Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == p && !world.IsCopy(i) && (world.TypeOf(i).Mover != Mover.Fixed || world.TypeOf(i).Damage > 0)).GroupBy(i => world.TypeOf(i).Id).OrderByDescending(g => g.Count()).Select(g => $"{g.Key}:{g.Count()}"))}";
            }
            (int Vents, long Army, long Homes) Count(int p)
            {
                int vents = 0; long army = 0, homes = 0;
                for (int i = 0; i < world.Count; i++)
                    if (world.Alive[i] && world.Player[i] == p)
                        if (world.TypeOf(i) is { IsBuilding: true } house) (vents, homes) = (vents + (house.Role == Role.Extractor ? 1 : 0), homes + house.Cost);
                        else army += world.TypeOf(i).Cost;
                return (vents, army, homes);
            }
            var list = new List<Row>();
            for (int p = 0; p < players; p++)
                for (int t = 0; t < types.Count; t++)
                    if (could[p, t] || tally[p, t].Built > 0)
                        list.Add(new(seed, p, names[p], match.Winner == world.SideOf(p), match.Winner < 0, types[t].Id, tally[p, t].Built, tally[p, t].Lost, (long)tally[p, t].Built * types[t].Cost, tally[p, t].LostWorth, tally[p, t].Destroyed, tally[p, t].Lived, world.Tick / (60 * Tide.TicksPerSecond)));
            tallies.Remove(world);
            hits.Remove(world);
            return list;
        }
    }
}
