using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Whole matches with more than two teams: who goes out when, who wins, how long a tick takes, and what each start place is worth.</summary>
internal static class Teams
{
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, MatchMode mode, bool story, ulong from, int threads, SeaSpeed sea, WeatherChoice weather = WeatherChoice.None, DayChoice day = DayChoice.Day, Func<MatchSetup, int, bool>? skyless = null)
    {
        string[] words = Environment.GetCommandLineArgs();
        bool person = words.Contains("person"), rich = words.Contains("rich"); // the first player does nothing; everybody has unlimited money
        BotLevel? first = words.FirstOrDefault(w => w.StartsWith("first=")) is { } word ? Enum.Parse<BotLevel>(word[6..], true) : null; // the level of the first team
        var results = new (Match Match, double[] Times, Attacks Attacks, int[] Fell)[matches];
        // countries: each computer is the commander of a country, with his character, another one in each match.
        MatchSetup Named(MatchSetup setup) => !words.Contains("countries") ? setup : setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = Country.All[(n + (int)(setup.Seed % 10)) % Country.All.Count].Id })] };
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(Named(MatchSetup.Teams(from + (ulong)n, map, teams, level, person, mode) is var plain && first is { } mine ? plain with { Sea = sea, SeaFrom = Middle.Begins, Weather = weather, Hour = day, Landmarks = words.Contains("places"), UnlimitedMoney = rich, Harbour = words.Contains("harbour"), Players = [.. plain.Players.Select(p => p.Side == 0 ? p with { Computer = mine } : p)] } : plain with { Sea = sea, SeaFrom = Middle.Begins, Weather = weather, Hour = day, Landmarks = words.Contains("places"), UnlimitedMoney = rich, Harbour = words.Contains("harbour") }), minutes, story && n == 0));
        int places = results[0].Match.World.Map.Plan.Starts.Length;
        int[] played = new int[places], won = new int[places], place = new int[places], sideWon = new int[results[0].Match.World.Sides];
        var lengths = new List<double>();
        long[] suffered = new long[results[0].Match.Players.Length], lived = new long[suffered.Length], waves = new long[suffered.Length];
        var between = new long[places, places]; // attacks from each start place on each other
        foreach ((Match match, double[] times, Attacks attacks, int[] fell) in results)
        {
            World world = match.World;
            double[] sorted = [.. times.Order()];
            Console.WriteLine($"seed {match.Setup.Seed}: {(match.Winner < 0 ? "open" : $"side {match.Winner} wins")} after {world.Tick / 1200.0:F1} min; ms a tick: average {times.Average():F2}, 99% {sorted[(int)(times.Length * 0.99)]:F2}, worst {sorted[^1]:F1}; units stuck {100.0 * world.Stuck / Math.Max(1, world.UnitTicks):F1}% of the time; starts {string.Join(" ", match.Players.Select((_, p) => world.StartOf(p)))}; out after {string.Join(" ", fell.Where(t => t < int.MaxValue).Order().Select(t => $"{t / 1200.0:F0}"))}; fingerprint {match.Fingerprint():X16}");
            if (match.Winner >= 0) { sideWon[match.Winner]++; lengths.Add(world.Tick / 1200.0); }
            for (int p = 0; p < suffered.Length; p++) { suffered[p] += attacks.On[p]; lived[p] += attacks.Lived[p]; waves[p] += attacks.Waves[p]; }
            for (int p = 0; p < suffered.Length; p++) for (int q = 0; q < suffered.Length; q++) between[world.StartOf(p), world.StartOf(q)] += attacks.Between[p, q];
            for (int p = 0; p < match.Players.Length; p++)
            {
                played[world.StartOf(p)]++;
                if (match.Winner == world.SideOf(p)) won[world.StartOf(p)]++;
                // Who is still there comes before who fell, then who has more points in a race, then the larger army.
                (int, int, int) Strength(int side) => (fell[side], match.HasBases ? 0 : match.Points[side], Enumerable.Range(0, match.Players.Length).Where(q => world.SideOf(q) == side).Sum(match.ArmySize));
                place[world.StartOf(p)] += 1 + Enumerable.Range(0, world.Sides).Count(side => side != world.SideOf(p) && Strength(side).CompareTo(Strength(world.SideOf(p))) > 0);
            }
        }
        Console.WriteLine($"wins of each side: {string.Join(" ", sideWon)}");
        if (skyless != null) Console.WriteLine($"who looks at the sky wins {results.Count(r => r.Match.Winner >= 0 && !skyless(r.Match.Setup, r.Match.Winner))}, who does not {results.Count(r => r.Match.Winner >= 0 && skyless(r.Match.Setup, r.Match.Winner))}");
        Console.WriteLine($"wins from each start place: {string.Join(" ", won.Select((w, n) => $"{w}/{played[n]}"))}");
        Console.WriteLine($"place at the end from each start place, on average: {string.Join(" ", place.Select((sum, n) => $"{(double)sum / Math.Max(1, played[n]):F1}"))}");
        Console.WriteLine($"finished: {lengths.Count} of {matches}, average {(lengths.Count == 0 ? 0 : lengths.Average()):F1} min, open {matches - lengths.Count}");
        if (results[0].Match.HasBases)
        {
            // When the first side fell, the second and so on: the middle one of all matches, and in how many it came to that.
            int[][] order = [.. results.Select(r => r.Fell.Where(t => t < int.MaxValue).Order().ToArray())];
            Console.WriteLine($"out, minute in the middle match: {string.Join("  ", Enumerable.Range(0, results[0].Match.World.Sides - 1).Select(k => order.Where(o => o.Length > k).Select(o => o[k] / 1200.0).Order().ToArray() is { Length: > 0 } when ? $"{when[when.Length / 2]:F0} ({when.Length}x)" : "-"))}; finished within 35 min {results.Count(r => r.Match.Winner >= 0 && r.Match.World.Tick <= 35 * 1200)}, within 40 min {results.Count(r => r.Match.Winner >= 0 && r.Match.World.Tick <= 40 * 1200)} of {matches}");
            double all = Math.Max(1, suffered.Sum()), minutesOfAll = Math.Max(1, lived.Sum());
            Console.WriteLine($"attacked, for each player: share of all enemies at his base {string.Join(" ", suffered.Select(s => $"{100 * s / all:F1}%"))}; that for each minute he was there, 1.0 is fair {string.Join(" ", suffered.Select((s, p) => $"{s / all / Math.Max(1e-9, lived[p] / minutesOfAll):F2}"))}; attacks {string.Join(" ", waves)}; minutes there {string.Join(" ", lived.Select(l => $"{l / 30.0 / matches:F0}"))}");
            if (places > 2) for (int to = 0; to < places; to++) Console.WriteLine($"attacks on start place {to + 1} in each match there: {Enumerable.Range(0, places).Sum(o => between[o, to]) / (double)Math.Max(1, played[to]):F1}, from {string.Join(", ", Enumerable.Range(0, places).Where(o => between[o, to] > 0).OrderByDescending(o => between[o, to]).Take(4).Select(o => $"{o + 1}: {between[o, to] / (double)Math.Max(1, played[to]):F1}"))}");
        }
        return 0;
    }

    /// <summary>Counts who presses whom: every two seconds the armed units of each player near the buildings of another side.</summary>
    private sealed class Attacks(Match match)
    {
        private readonly int _players = match.Players.Length;
        private readonly int[] _last = [.. Enumerable.Repeat(-9999, match.Players.Length * match.Players.Length)];
        public readonly long[] On = new long[match.Players.Length], Waves = new long[match.Players.Length], Lived = new long[match.Players.Length];
        public readonly long[,] Between = new long[match.Players.Length, match.Players.Length];

        public void Look()
        {
            World world = match.World;
            int[] buildings = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.TypeOf(i) is { IsBuilding: true, OnVent: false })];
            var there = new int[_players * _players];
            for (int i = 0; i < world.Count; i++)
            {
                if (!world.Alive[i] || world.TypeOf(i) is not { IsBuilding: false, Damage: > 0, Jet: false }) continue;
                int near = Array.FindIndex(buildings, b => world.Team[b] != world.Team[i] && world.DistanceBetween(b, i) < 90_000L * 90_000);
                if (near >= 0) there[world.Player[i] * _players + world.Player[buildings[near]]]++;
            }
            for (int p = 0; p < _players; p++) if (!match.Players[p].Out) Lived[p]++;
            for (int n = 0; n < there.Length; n++)
            {
                On[n % _players] += there[n];
                if (there[n] < 4) continue;
                if (world.Tick - _last[n] > 1200) { Waves[n % _players]++; Between[n / _players, n % _players]++; }
                _last[n] = world.Tick;
            }
        }
    }

    /// <summary>Every start place against every other, half of the matches with the two players changed: shows which place is too strong, and against whom.</summary>
    /// <param name="only">Just some of them, counted from 1, like "1-2,3-4".</param>
    public static int Pairs(string map, int each, BotLevel level, ulong from, bool known, string? only, SeaSpeed sea)
    {
        int starts = MapFile.Plan(map).Starts.Length, open = 0;
        var jobs = (from a in Enumerable.Range(0, starts) from b in Enumerable.Range(a + 1, starts - a - 1) where only == null || only.Split(',').Contains($"{a + 1}-{b + 1}") from n in Enumerable.Range(0, each) select (a, b, n)).ToArray();
        if (jobs.Length == 0) throw new ArgumentException($"no pair of the {starts} start places is in '{only}': write the smaller number first, like 1-2");
        bool why = Environment.GetCommandLineArgs().Contains("why");
        var seen = new List<(int A, int B, int Minute, int Start, double[] What)>();
        var won = new int[starts, starts];
        var ticks = new long[starts, starts]; // how long all matches of a pair took together
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
        {
            int[] seats = job.n % 2 == 0 ? [job.a, job.b] : [job.b, job.a];
            MatchSetup setup = MatchSetup.Teams(from + (ulong)job.n / 2, map, "1v1", level, mode: Environment.GetCommandLineArgs().Contains("vents") ? MatchMode.Vents : MatchMode.Bases) with { Sea = sea, SeaFrom = Middle.Begins, MapKnown = known, Landmarks = Environment.GetCommandLineArgs().Contains("places") };
            var match = new Match(setup with { Players = [.. setup.Players.Select((p, n) => p with { Start = seats[n] })] });
            while (match.Winner < 0 && match.World.Tick < 45 * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                if (why && match.World.Tick % (3 * 60 * Tide.TicksPerSecond) == 0 && match.World.Tick <= 15 * 60 * Tide.TicksPerSecond)
                    lock (seen) for (int p = 0; p < 2; p++) seen.Add((job.a, job.b, match.World.Tick / 1200, seats[p], [.. Enum.GetValues<Source>().Select(s => (double)match.Players[p].EarnedFrom(s)), match.ArmySize(p), match.World.LostInBattle[p], match.World.LostToWater[p]]));
            }
            Interlocked.Add(ref ticks[job.a, job.b], match.World.Tick);
            if (match.Winner < 0) Interlocked.Increment(ref open);
            else Interlocked.Increment(ref won[seats[match.Winner], seats[1 - match.Winner]]);
        });
        // How the two grow beside each other, to find out what one of them lacks.
        if (why) Console.WriteLine($"minute, start place: {string.Join(", ", Enum.GetNames<Source>())}, army, lost in battle, lost to the sea");
        foreach (var row in seen.GroupBy(r => (r.A, r.B, r.Minute, r.Start)).OrderBy(g => g.Key)) Console.WriteLine($"  {row.Key.A + 1}-{row.Key.B + 1} {row.Key.Minute,2} min, {row.Key.Start + 1}: {string.Join(" ", Enumerable.Range(0, row.First().What.Length).Select(k => $"{row.Average(r => r.What[k]),7:F0}"))}");
        foreach ((int a, int b) in jobs.Select(j => (j.a, j.b)).Distinct()) Console.WriteLine($"start place {a + 1} against {b + 1}: {won[a, b]}:{won[b, a]}, {ticks[a, b] / 1200.0 / each:F0} min on average");
        Console.WriteLine($"not finished: {open}");
        return 0;
    }

    /// <summary>Two against two on four start places in a row, from every start place on. Which side sits where changes after each match.</summary>
    public static int Rows(string map, int each, BotLevel level, ulong from, string? only, SeaSpeed sea)
    {
        int starts = MapFile.Plan(map).Starts.Length;
        var jobs = (from first in Enumerable.Range(0, starts) where only == null || only.Split(',').Contains($"{first + 1}") from n in Enumerable.Range(0, each) select (first, n)).ToArray();
        int[] low = new int[starts], high = new int[starts], open = new int[starts];
        var ticks = new long[starts];
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
        {
            int turned = job.n % 2; // 1: the second side has the first two places
            MatchSetup setup = MatchSetup.Teams(from + (ulong)job.n / 2, map, "2v2", level) with { Sea = sea, SeaFrom = Middle.Begins, Landmarks = Environment.GetCommandLineArgs().Contains("places") };
            var match = new Match(setup with { Players = [.. setup.Players.Select((p, n) => p with { Start = (job.first + (n + 2 * turned) % 4) % starts })] });
            while (match.Winner < 0 && match.World.Tick < 60 * 60 * Tide.TicksPerSecond) match.Step();
            Interlocked.Add(ref ticks[job.first], match.World.Tick);
            Interlocked.Increment(ref (match.Winner < 0 ? open : match.Winner == turned ? low : high)[job.first]);
        });
        foreach (int f in jobs.Select(j => j.first).Distinct())
            Console.WriteLine($"start places {f + 1},{(f + 1) % starts + 1} against {(f + 2) % starts + 1},{(f + 3) % starts + 1}: {low[f]}:{high[f]}, {open[f]} open, {ticks[f] / 1200.0 / each:F0} min on average");
        return 0;
    }

    private static (Match, double[], Attacks, int[]) Play(MatchSetup setup, int minutes, bool story)
    {
        var match = new Match(setup);
        var times = new List<double>();
        int[] fell = [.. Enumerable.Repeat(int.MaxValue, match.World.Sides)]; // when each side went out
        var attacks = new Attacks(match);
        int[] owners = [.. match.Landmarks.Select(l => l.Owner)];
        var held = new long[match.Players.Length];
        int taken = 0, retaken = 0;
        var fight = match.Harbour is { } about ? new HarbourFight(about) : null;
        if (story) match.World.KeepEvents = true;
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (match.HasBases && match.World.Tick % 40 == 0) attacks.Look();
            fight?.Look(match, story);
            for (int n = 0; n < owners.Length; n++)
            {
                if (match.Landmarks[n].Owner is >= 0 and var owner) held[owner]++;
                if (match.Landmarks[n].Owner == owners[n]) continue;
                if (match.Landmarks[n].Owner >= 0) { taken++; if (owners[n] >= 0) retaken++; }
                if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: {match.Landmarks[n].Name} goes from {owners[n]} to {match.Landmarks[n].Owner}");
                owners[n] = match.Landmarks[n].Owner;
            }
            for (int side = 0; side < match.World.Sides && match.HasBases; side++)
            {
                if (fell[side] < int.MaxValue || !match.IsOut(side)) continue;
                fell[side] = match.World.Tick;
                if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: side {side} is out");
            }
            if (!story) continue;
            match.World.Events.Clear();
            if (match.World.Tick % 2400 != 0) continue;
            int units = Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i]);
            Console.WriteLine($"  {match.World.Tick / 1200,3} min, {units,4} units and buildings, {times.TakeLast(2400).Average():F2} ms a tick, queue {match.World.Waiting}; " +
                (match.HasBases ? "army and income: " + string.Join("  ", match.Players.Select((p, n) => $"{match.ArmySize(n)}/{p.Income}>{match.RivalOf(n)}")) : "points: " + string.Join(" ", match.Points.Select(p => p / 20))));
        }
        if (owners.Length > 0) Console.WriteLine($"seed {setup.Seed}: {owners.Length} places, taken {taken} times, {retaken} of them from somebody else; held by each player on average {string.Join(" ", held.Select(h => $"{(double)h / match.World.Tick:F1}"))}, winner {match.Winner}");
        fight?.Tell(match);
        return (match, [.. times], attacks, fell);
    }
}
