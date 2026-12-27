using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>What houses are worth to the computer: in each match the sides with an even number use them and the others do not, and in the next match it is the other way round.</summary>
internal static class HouseCheck
{
    public static int Show(string map, int matches, BotLevel level, string[] args)
    {
        string Said(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Said("from", "1"));
        int minutes = int.Parse(Said("minutes", "40"));
        string teams = Said("teams", "1v1");
        Builder.Homeless = (match, player) => args.Contains("nobody") || !args.Contains("all") && match.Setup.Players[player].Side % 2 != (int)(match.Setup.Seed % 2);
        var results = new (Match Match, int[] Seen, double[] Times)[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads", "3")) }, n =>
        {
            results[n] = Play(MatchSetup.Teams(from + (ulong)n, map, teams, level) with { Landmarks = !args.Contains("bare") });
            if (args.Contains("story")) Tell(results[n].Match, results[n].Seen, results[n].Times);
        });
        int with = 0, without = 0, open = 0;
        long armyWith = 0, armyWithout = 0;
        foreach ((Match match, _, _) in results)
        {
            int users = (int)(match.Setup.Seed % 2);
            if (match.Winner < 0) open++; else if (match.Winner % 2 == users) with++; else without++;
            for (int p = 0; p < match.Players.Length; p++) if (match.Setup.Players[p].Side % 2 == users) armyWith += match.ArmySize(p); else armyWithout += match.ArmySize(p);
        }
        double Of(int what) => results.Average(r => (double)r.Seen[what]);
        Console.WriteLine($"{map}, {teams}, {level}: with houses {with}, without {without}, open {open}; army at the end {armyWith} to {armyWithout}");
        Console.WriteLine($"in each match: went in {Of(0):F1}, stormed {Of(1):F1}, burnt {Of(2):F1}, fell {Of(3):F1}; ms a tick {results.Average(r => r.Times.Average()):F2}");
        return 0;

        void Tell(Match match, int[] seen, double[] times)
        {
            int users = (int)(match.Setup.Seed % 2);
            double[] sorted = [.. times.Order()];
            Console.WriteLine($"seed {match.Setup.Seed}: {(match.Winner < 0 ? "open" : match.Winner % 2 == users ? "with" : "without")} after {match.World.Tick / 1200.0:F1} min; went in {seen[0]}, stormed {seen[1]}, burnt {seen[2]}, fell {seen[3]}, squads inside on average {seen[4] / Math.Max(1.0, match.World.Tick / 20.0):F1}; ms a tick {times.Average():F2}, 99% {sorted[(int)(sorted.Length * 0.99)]:F2}; {match.Fingerprint():X16}");
        }

        (Match, int[], double[]) Play(MatchSetup setup)
        {
            var match = new Match(setup);
            var seen = new int[5];
            var times = new List<double>();
            match.World.KeepEvents = true;
            while (match.Winner < 0 && match.World.Tick < minutes * 1200)
            {
                long start = Stopwatch.GetTimestamp();
                match.World.Events.Clear();
                match.Step();
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                foreach (Event e in match.World.Events) if (e.Kind is EventKind.WentIn or EventKind.Stormed or EventKind.HouseBurns or EventKind.HouseFell) seen[e.Kind - EventKind.WentIn]++;
                if (match.World.Tick % 20 == 0) for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.IsInside(i)) seen[4]++;
            }
            return (match, seen, [.. times]);
        }
    }
}
