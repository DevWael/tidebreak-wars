using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Whole matches with more than two teams: who goes out when, who wins, how long a tick takes, and what each start place is worth.</summary>
internal static class Teams
{
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, MatchMode mode, bool story, ulong from, int threads, SeaSpeed sea)
    {
        bool person = Environment.GetCommandLineArgs().Contains("person"); // the first player does nothing
        var results = new (Match Match, double[] Times, Attacks Attacks)[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(MatchSetup.Teams(from + (ulong)n, map, teams, level, person, mode) with { Sea = sea }, minutes, story && n == 0));
        int places = results[0].Match.World.Map.Plan.Starts.Length;
        int[] played = new int[places], won = new int[places], sideWon = new int[results[0].Match.World.Sides];
        var lengths = new List<double>();
        long[] suffered = new long[results[0].Match.Players.Length], lived = new long[suffered.Length], waves = new long[suffered.Length];
        foreach ((Match match, double[] times, Attacks attacks) in results)
        {
            World world = match.World;
            double[] sorted = [.. times.Order()];
            Console.WriteLine($"seed {match.Setup.Seed}: {(match.Winner < 0 ? "open" : $"side {match.Winner} wins")} after {world.Tick / 1200.0:F1} min; ms a tick: average {times.Average():F2}, 99% {sorted[(int)(times.Length * 0.99)]:F2}, worst {sorted[^1]:F1}; starts {string.Join(" ", match.Players.Select((_, p) => world.StartOf(p)))}; fingerprint {match.Fingerprint():X16}");
            if (match.Winner >= 0) { sideWon[match.Winner]++; lengths.Add(world.Tick / 1200.0); }
            for (int p = 0; p < suffered.Length; p++) { suffered[p] += attacks.On[p]; lived[p] += attacks.Lived[p]; waves[p] += attacks.Waves[p]; }
            for (int p = 0; p < match.Players.Length; p++)
            {
                played[world.StartOf(p)]++;
                if (match.Winner == world.SideOf(p)) won[world.StartOf(p)]++;
            }
        }
        Console.WriteLine($"wins of each side: {string.Join(" ", sideWon)}");
        Console.WriteLine($"wins from each start place: {string.Join(" ", won.Select((w, n) => $"{w}/{played[n]}"))}");
        Console.WriteLine($"finished: {lengths.Count} of {matches}, average {(lengths.Count == 0 ? 0 : lengths.Average()):F1} min, open {matches - lengths.Count}");
        if (results[0].Match.HasBases)
        {
            double all = Math.Max(1, suffered.Sum()), minutesOfAll = Math.Max(1, lived.Sum());
            Console.WriteLine($"attacked, for each player: share of all enemies at his base {string.Join(" ", suffered.Select(s => $"{100 * s / all:F1}%"))}; that for each minute he was there, 1.0 is fair {string.Join(" ", suffered.Select((s, p) => $"{s / all / Math.Max(1e-9, lived[p] / minutesOfAll):F2}"))}; attacks {string.Join(" ", waves)}; minutes there {string.Join(" ", lived.Select(l => $"{l / 30.0 / matches:F0}"))}");
        }
        return 0;
    }

    /// <summary>Counts who presses whom: every two seconds the armed units of each player near the buildings of another side.</summary>
    private sealed class Attacks(Match match)
    {
        private readonly int _players = match.Players.Length;
        private readonly int[] _last = [.. Enumerable.Repeat(-9999, match.Players.Length * match.Players.Length)];
        public readonly long[] On = new long[match.Players.Length], Waves = new long[match.Players.Length], Lived = new long[match.Players.Length];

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
                if (world.Tick - _last[n] > 1200) Waves[n % _players]++;
                _last[n] = world.Tick;
            }
        }
    }

    private static (Match, double[], Attacks) Play(MatchSetup setup, int minutes, bool story)
    {
        var match = new Match(setup);
        var times = new List<double>();
        var outs = new HashSet<int>();
        var attacks = new Attacks(match);
        if (story) match.World.KeepEvents = true;
        while (match.Winner < 0 && match.World.Tick < minutes * 1200)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (match.HasBases && match.World.Tick % 40 == 0) attacks.Look();
            if (!story) continue;
            for (int side = 0; side < match.World.Sides; side++) if (match.HasBases && match.IsOut(side) && outs.Add(side)) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: side {side} is out");
            match.World.Events.Clear();
            if (match.World.Tick % 2400 != 0) continue;
            int units = Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i]);
            Console.WriteLine($"  {match.World.Tick / 1200,3} min, {units,4} units and buildings, {times.TakeLast(2400).Average():F2} ms a tick, queue {match.World.Waiting}; " +
                (match.HasBases ? "army and income: " + string.Join("  ", match.Players.Select((p, n) => $"{match.ArmySize(n)}/{p.Income}>{match.RivalOf(n)}")) : "points: " + string.Join(" ", match.Points.Select(p => p / 20))));
        }
        return (match, [.. times], attacks);
    }
}
