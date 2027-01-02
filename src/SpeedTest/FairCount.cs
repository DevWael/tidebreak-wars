using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using TidebreakWars.Rules;

/// <summary>
/// fair [matches] [level,level] maps="Storm Coast,Salt Coast" out=FILE [from=1] [minutes=45] [threads=4] [only=egypt,iran] [bonuses=FILE] [units=FILE] [guns=FILE]: the usual match, one against one, on many coasts at once.
/// Each match is a row of the file as soon as it is over, and what stands there already is not played again: so a long count can be stopped and go on. tools/fair.py makes the tables: countries, coasts, start places,
/// how long, how often the lead changes, when it is decided, and the big weapons. docs/fair-countries.md.
/// </summary>
internal static class FairCount
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;

    private sealed class Tally { public int Built, Lost; public long Destroyed, LostWorth; }

    public static int Show(int matches, BotLevel[] levels, string[] maps, string file, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        ulong from = ulong.Parse(Said("from") ?? "1");
        int minutes = int.Parse(Said("minutes") ?? "45");
        string[]? only = Said("only")?.Split(',');
        IReadOnlyList<Country> all = Said("bonuses") is { } own ? Country.Read(File.ReadAllText(own)) : Country.All;
        Catalogue types = Said("units") == null && Said("guns") == null ? Catalogue.Standard
            : new Catalogue(Said("units") is { } units ? File.ReadAllText(units) : Catalogue.BuiltIn("units.csv"), Catalogue.BuiltIn("damage.csv"), Said("guns") is { } guns ? File.ReadAllText(guns) : null);
        HashSet<string> done = File.Exists(file) ? [.. File.ReadLines(file).Select(l => string.Join('\t', l.Split('\t').Take(3)))] : [];
        var work = new List<(BotLevel Level, string Map, ulong Seed)>();
        foreach (ulong seed in Enumerable.Range(0, int.MaxValue).Select(n => from + (ulong)n).Where(s => only == null || Armies.Draw(s, [1, 1]).Any(only.Contains)).Take(matches))
            foreach (string map in maps) foreach (BotLevel level in levels) if (!done.Contains($"{level}\t{map}\t{seed}")) work.Add((level, map, seed));
        var tallies = new ConditionalWeakTable<World, Tally[,]>();
        World.Harmed = (world, by, victim, harm) =>
        {
            if (world.IsYoung(victim)) return;
            if (world.MotherOf(by) is >= 0 and var mother) by = mother;
            if (world.Born[by] > 0 && tallies.TryGetValue(world, out Tally[,]? tally)) tally[world.Player[by], world.Type[by]].Destroyed += (long)world.TypeOf(victim).Cost * harm / (world.TypeOf(victim).Health * 100);
        };
        object gate = new();
        Parallel.ForEach(Partitioner.Create(work, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "4") }, one =>
        {
            string row = Play(one.Level, one.Map, one.Seed);
            lock (gate) File.AppendAllText(file, row + "\n");
        });
        World.Harmed = null;
        return 0;

        string Play(BotLevel level, string map, ulong seed)
        {
            string[] names = Armies.Draw(seed, [1, 1]);
            MatchSetup setup = Usual.Of(MatchSetup.Teams(seed, map, "1v1", level));
            var match = new Match(setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = names[n], Bonus = all.First(c => c.Id == names[n]).Bonus })] }, types: types);
            World world = match.World;
            var tally = new Tally[2, types.Count];
            for (int p = 0; p < 2; p++) for (int t = 0; t < types.Count; t++) tally[p, t] = new();
            tallies.Add(world, tally);
            world.KeepEvents = true;
            var course = new List<string>();
            var big = new SortedDictionary<(int Player, string Id), (int Built, int Ready, int Waits, int Fired, int First)>();
            var seen = new HashSet<Strike>();
            while (match.Winner < 0 && world.Tick < minutes * Minute)
            {
                match.Step();
                foreach (Event e in world.Events)
                    if (e.Kind is EventKind.Destroyed or EventKind.Drowned && !world.IsCopy(e.Unit)) { Tally lost = tally[world.Player[e.Unit], world.Type[e.Unit]]; lost.Lost++; lost.LostWorth += world.TypeOf(e.Unit).Cost; }
                world.Events.Clear();
                if (world.Tick % 10 == 0)
                    for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Born[i] > 0 && world.Born[i] >= world.Tick - 10 && world.Born[i] < world.Tick && !world.IsCopy(i)) tally[world.Player[i], world.Type[i]].Built++;
                foreach (Strike strike in match.Strikes)
                    if (seen.Add(strike)) { var b = big.GetValueOrDefault((strike.Player, strike.Power.Id)); big[(strike.Player, strike.Power.Id)] = b with { Fired = b.Fired + 1, First = b.First == 0 ? world.Tick / Second : b.First }; }
                if (world.Tick % Second == 0)
                    for (int p = 0; p < 2; p++)
                        foreach (int building in match.PowersOf(p))
                        {
                            var key = (p, types[world.Type[building]].Id);
                            var b = big.GetValueOrDefault(key);
                            bool ready = match.Countdown(p) == 0 && !match.IsHeld((byte)p);
                            big[key] = b with { Built = b.Built == 0 ? world.Tick / Second : b.Built, Ready = b.Ready == 0 && ready ? world.Tick / Second : b.Ready, Waits = b.Waits + (ready ? 1 : 0) };
                        }
                if (world.Tick % Minute == 0) course.Add(string.Join('/', Has(0), Has(1)));
            }
            string kinds = string.Join(' ', Enumerable.Range(0, 2).SelectMany(p => Enumerable.Range(0, types.Count).Where(t => tally[p, t].Built > 0 || tally[p, t].Lost > 0).Select(t => $"{p}:{types[t].Id}:{tally[p, t].Built}:{(long)tally[p, t].Built * types[t].Cost}:{tally[p, t].LostWorth}:{tally[p, t].Destroyed}")));
            tallies.Remove(world);
            return string.Join('\t', level, map, seed, world.StartOf(0) + 1, world.StartOf(1) + 1, names[0], names[1], match.Winner, world.Tick / Second, string.Join(';', course),
                string.Join(' ', big.Select(b => $"{b.Key.Player}:{b.Key.Id}:{b.Value.Built}:{b.Value.Ready}:{b.Value.Waits}:{b.Value.Fired}:{b.Value.First}")), kinds);

            // The army, the buildings, what comes in, the extractors.
            string Has(int p)
            {
                int vents = 0; long army = 0, homes = 0;
                for (int i = 0; i < world.Count; i++)
                    if (world.Alive[i] && world.Player[i] == p)
                        if (world.TypeOf(i) is { IsBuilding: true } house) (vents, homes) = (vents + (house.Role == Role.Extractor ? 1 : 0), homes + house.Cost);
                        else army += world.TypeOf(i).Cost;
                return $"{army}/{homes}/{match.Players[p].Income}/{vents}";
            }
        }
    }
}
