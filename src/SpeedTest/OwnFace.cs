using TidebreakWars.Rules;

/// <summary>
/// What a friend at the table can see of a country, and when: which of its own things its army has after some minutes, in how many of the matches, and the
/// first of them. Computers play, each country against the other union. docs/ten-countries.md
/// </summary>
internal static class OwnFace
{
    public static int Show(string map, BotLevel level, int matches, SeaSpeed sea)
    {
        int[] at = [5, 8, 12];
        Country[] all = [.. Country.All];
        var seen = new HashSet<string>[all.Length, matches, at.Length];
        var first = new (int Minute, string Id)[all.Length, matches];
        Parallel.For(0, all.Length * matches, new ParallelOptions { MaxDegreeOfParallelism = 3 }, n =>
        {
            (int c, int m) = (n / matches, n % matches);
            Country[] others = [.. all.Where(o => o.Union != all[c].Union)];
            var match = new Match(new MatchSetup((ulong)m + 1, [new(0, level, Country: all[c].Id), new(1, level, Country: others[m % others.Length].Id)], Map: map, Mode: MatchMode.Bases, Sea: sea));
            var own = new HashSet<string>();
            for (int t = 0, next = 0; next < at.Length && match.Winner < 0; t++)
            {
                match.Step();
                if (t % 20 != 0) continue;
                World world = match.World;
                for (int i = 0; i < world.Count; i++)
                    if (world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i) is { } type && type.Army == all[c].Id && own.Add(type.Id) && first[c, m].Id == null) first[c, m] = (t / Tide.TicksPerSecond / 60, type.Id);
                if (t >= at[next] * 60 * Tide.TicksPerSecond) seen[c, m, next++] = [.. own];
            }
        });
        for (int c = 0; c < all.Length; c++)
        {
            Console.WriteLine(all[c].Id);
            for (int a = 0; a < at.Length; a++)
            {
                HashSet<string>[] some = [.. Enumerable.Range(0, matches).Select(m => seen[c, m, a]).Where(s => s != null)];
                Console.WriteLine($"  {at[a],2} min  {string.Join("  ", some.SelectMany(s => s).GroupBy(i => i).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}/{some.Length}"))}");
            }
            Console.WriteLine($"  first   {string.Join(" ", Enumerable.Range(0, matches).Select(m => first[c, m].Id == null ? "-" : $"{first[c, m].Minute}:{first[c, m].Id}"))}");
        }
        return 0;
    }
}
