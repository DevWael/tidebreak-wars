using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Whole matches between computers of both unions, and what they do at sea: yards, which ships, how many, and what those have destroyed.</summary>
internal static class FleetCheck
{
    private sealed class Seen { public int Most, Made; public long Deeds; }

    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, ulong from, SeaSpeed sea, string[] countries, int threads)
    {
        var results = new (Match Match, Dictionary<string, Seen>[] Had, int[] Yard, double[] Fleet, double Time)[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(n));
        int players = results.Sum(r => r.Match.Players.Length);
        Console.WriteLine($"{matches} matches {teams} on {map}, {level}, {sea}: finished {results.Count(r => r.Match.Winner >= 0)}, {results.Average(r => r.Match.World.Tick / 1200.0):F1} min on average, {results.Average(r => r.Time):F2} ms a tick");
        foreach (Union union in Enum.GetValues<Union>())
        {
            var those = (from r in results from p in Enumerable.Range(0, r.Match.Players.Length) where r.Match.Setup.Players[p].Union == union select (r.Had, r.Yard, r.Fleet, r.Match, Player: p)).ToArray();
            if (those.Length == 0) continue;
            int[] yards = [.. those.Where(t => t.Yard[t.Player] > 0).Select(t => t.Yard[t.Player]).Order()];
            Console.WriteLine($"  {union}: wins {those.Count(t => t.Match.Winner >= 0 && t.Match.Setup.Players[t.Player].Side == t.Match.Winner)} of {those.Length}; a yard in {100 * yards.Length / those.Length}%{(yards.Length > 0 ? $", first after {yards[yards.Length / 2] / 1200.0:F1} min" : "")}; ships are {those.Average(t => t.Fleet[t.Player]):F0}% of what it spent on units");
            foreach (string id in those.SelectMany(t => t.Had[t.Player].Keys).Distinct().Order())
            {
                Seen[] have = [.. those.Where(t => t.Had[t.Player].ContainsKey(id)).Select(t => t.Had[t.Player][id])];
                int cost = Catalogue.Standard[Catalogue.Standard.Find(id)].Cost;
                Console.WriteLine($"    {id,-18} in {100 * have.Length / those.Length,3}%, made {have.Average(h => h.Made),5:F1}, at once {have.Average(h => h.Most),4:F1}, each destroyed {100.0 * have.Sum(h => h.Deeds) / Math.Max(1, have.Sum(h => h.Made)) / cost,4:F0}% of its price");
            }
        }
        return 0;

        (Match, Dictionary<string, Seen>[], int[], double[], double) Play(int n)
        {
            MatchSetup plain = MatchSetup.Teams(from + (ulong)n, map, teams, level);
            PlayerSetup Dressed(PlayerSetup p, int at) => countries.Length > 0 && Country.Find(countries[(at + n) % countries.Length]) is { } own ? p with { Bonus = own.Bonus, Country = own.Id } : p with { Army = (at + n) % 2 == 0 ? Union.Nato : Union.Soviet };
            var match = new Match(plain with { Sea = sea, Players = [.. plain.Players.Select(Dressed)] });
            World world = match.World;
            int count = match.Players.Length;
            var had = new Dictionary<string, Seen>[count];
            for (int p = 0; p < count; p++) had[p] = [];
            var known = new Dictionary<int, long>(); // what each unit has destroyed so far, by its id
            var yard = new int[count];
            var spent = new long[count, 2];
            long time = 0;
            while (match.Winner < 0 && world.Tick < minutes * 1200)
            {
                long start = Stopwatch.GetTimestamp();
                match.Step();
                time += Stopwatch.GetTimestamp() - start;
                if (world.Tick % 20 != 0) continue;
                var now = new Dictionary<(int, string), int>();
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i] || world.IsCopy(i)) continue;
                    UnitType type = world.TypeOf(i);
                    int p = world.Player[i], id = world.IdOf(i);
                    if (type.Role == Role.Yard && yard[p] == 0) yard[p] = world.Tick;
                    bool fresh = !known.TryGetValue(id, out long before), sails = type.Tab == Tab.Ships || type.Id == "harpoon-pier";
                    if (fresh && !type.IsBuilding) { spent[p, 0] += type.Cost; if (type.Tab == Tab.Ships) spent[p, 1] += type.Cost; }
                    known[id] = world.DeedsOf(i);
                    if (!sails) continue;
                    Seen seen = had[p].TryGetValue(type.Id, out Seen? old) ? old : had[p][type.Id] = new();
                    if (fresh) seen.Made++;
                    seen.Deeds += world.DeedsOf(i) - before;
                    now[(p, type.Id)] = now.GetValueOrDefault((p, type.Id)) + 1;
                }
                foreach (((int p, string id), int many) in now) had[p][id].Most = Math.Max(had[p][id].Most, many);
            }
            return (match, had, yard, [.. Enumerable.Range(0, count).Select(p => 100.0 * spent[p, 1] / Math.Max(1, spent[p, 0]))], (double)time / Stopwatch.Frequency * 1000 / world.Tick);
        }
    }
}
