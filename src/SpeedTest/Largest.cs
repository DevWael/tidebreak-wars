using TidebreakWars.Rules;

/// <summary>"largest MATCHES LEVEL [teams=4v4] [map=...] [story]": the minute of the first giant and of the first strike, how many matches have none, and how many end by one. docs/giants-two.md.</summary>
internal static class Largest
{
    private const int Minute = 1200;

    private static readonly string[] Countries = [.. Country.All.Select(c => c.Id)];
    private sealed record Played(ulong Seed, double Ends, double Dock, double Giant, double Silo, double Order, double Blow, int Giants, int Strikes, bool ByGiant, bool ByStrike);

    public static int Show(string map, int matches, BotLevel level, string teams, ulong from, bool story, ParallelOptions parallel)
    {
        var played = new Played[matches];
        Parallel.For(0, matches, parallel, n => played[n] = Play(from + (ulong)n));
        Console.WriteLine($"{matches} matches {teams} on {map}, {level}: {played.Average(p => p.Ends):F0} minutes");
        foreach ((string what, Func<Played, double> when) in new (string, Func<Played, double>)[] { ("dock", p => p.Dock), ("giant awake", p => p.Giant), ("big weapon built", p => p.Silo), ("strike ordered", p => p.Order), ("first blow", p => p.Blow) })
        {
            double[] at = [.. played.Select(when).Where(m => m > 0).Order()];
            Console.WriteLine($"  {what,-17} {(at.Length == 0 ? "never" : $"middle {at[at.Length / 2],3:F0}, from {at[0]:F0} to {at[^1]:F0} min")}, none in {matches - at.Length}; by minute 30 in {at.Count(m => m <= 30)}");
        }
        Console.WriteLine($"  matches with neither {played.Count(p => p.Giant == 0 && p.Blow == 0)}, longer than 30 min with neither by then {played.Count(p => p.Ends >= 30 && !(p.Giant is > 0 and <= 30) && !(p.Blow is > 0 and <= 30))} of {played.Count(p => p.Ends >= 30)}; giants {played.Sum(p => p.Giants)}, strikes {played.Sum(p => p.Strikes)}; won within 2 min of a own strike {played.Count(p => p.ByStrike)}, with an own giant among the last buildings {played.Count(p => p.ByGiant)}");
        // What was of another side within 170 m when the weapon was called, and is gone one second after its last hit: what the strike was worth, and what a base lost meanwhile to others.
        foreach (var kind in _broken.GroupBy(b => b.Weapon).OrderByDescending(g => g.Average(b => (double)b.Worth)))
            Console.WriteLine($"  {kind.Key,-17} {kind.Count(),3} strikes, broke {kind.Average(b => (double)b.Worth),6:F0} of {kind.Average(b => (double)b.Aimed),6:F0} on average, {kind.Count(b => b.Worth < 1000)} nearly nothing");
        if (story) foreach (Played p in played) Console.WriteLine($"  seed {p.Seed}: {p.Ends:F0} min, dock {p.Dock:F0}, giant {p.Giant:F0}, silo {p.Silo:F0}, order {p.Order:F0}, blow {p.Blow:F0}, {p.Giants} giants, {p.Strikes} strikes");
        return 0;

        Played Play(ulong seed)
        {
            // The usual match of the menu, and each player has another country.
            MatchSetup setup = Usual.Of(MatchSetup.Teams(seed, map, teams, level));
            setup = setup.With([.. setup.Players.Select((_, n) => Countries[(int)((seed * 5 + (ulong)n * 7) % (ulong)Countries.Length)])]);
            var match = new Match(setup);
            World world = match.World;
            world.KeepEvents = true;
            double dock = 0, giant = 0, silo = 0, order = 0, blow = 0;
            int giants = 0, strikes = 0, last = -1, lastSide = -1;
            var aimed = new Dictionary<int, (string Weapon, int Ends, List<(int Id, long Cost)> Ids)>();
            while (match.Winner < 0 && world.Tick < 60 * Minute)
            {
                match.Step();
                double now = world.Tick / (double)Minute;
                foreach (Event e in world.Events) if (e.Kind == EventKind.GiantWakes) { giants++; if (giant == 0) giant = now; }
                world.Events.Clear();
                foreach (Strike s in match.Strikes)
                {
                    if (s.Number > last)
                    {
                        last = s.Number; strikes++; if (order == 0) order = now;
                        (long x, long y) = s.Places[0];
                        aimed[s.Number] = (s.Power.Id, s.Ends + 20, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] != setup.Players[s.Player].Side && (world.X[i] - x) * (world.X[i] - x) + (world.Y[i] - y) * (world.Y[i] - y) < 170_000L * 170_000).Select(i => (world.IdOf(i), (long)world.TypeOf(i).Cost))]);
                    }
                    if (s.Done == 0) continue;
                    if (blow == 0) blow = now;
                    _lastBlow[(seed, setup.Players[s.Player].Side)] = world.Tick;
                }
                foreach ((int number, (string weapon, int ends, List<(int Id, long Cost)> ids)) in aimed.Where(a => world.Tick >= a.Value.Ends).ToList())
                {
                    aimed.Remove(number);
                    _broken.Add((weapon, ids.Where(t => world.SlotOf(t.Id) < 0).Sum(t => t.Cost), ids.Sum(t => t.Cost)));
                }
                if (world.Tick % 20 != 0 || (dock > 0 && silo > 0)) continue;
                for (int i = 0; i < world.Count; i++)
                {
                    if (!world.Alive[i]) continue;
                    if (dock == 0 && world.TypeOf(i).Role == Role.GiantDock) dock = now;
                    if (silo == 0 && Power.Of(world.TypeOf(i)) != null) silo = now;
                }
            }
            lastSide = match.Winner;
            bool byStrike = lastSide >= 0 && _lastBlow.TryGetValue((seed, lastSide), out int struck) && world.Tick - struck < 2 * Minute;
            bool byGiant = lastSide >= 0 && Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.TypeOf(i).IsGiant && world.Team[i] == lastSide && world.DeedsOf(i) > 7000);
            return new Played(seed, world.Tick / (double)Minute, dock, giant, silo, order, blow, giants, strikes, byGiant, byStrike);
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentBag<(string Weapon, long Worth, long Aimed)> _broken = [];
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(ulong, int), int> _lastBlow = [];
}
