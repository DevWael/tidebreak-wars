using System.Collections.Concurrent;
using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// Is every map fair at every speed of the sea? Equal computers play, and the table says how often the first side wins.
/// Each result goes into a file at once: a run that was broken off goes on where it was, and a larger one only plays what is missing.
/// </summary>
internal static class Fairness
{
    private sealed record Job(string Map, SeaSpeed Sea, MatchMode Mode, BotLevel Level, bool Turned, int Unions, int Seed)
    {
        public string Group => $"{Map};{Sea};{Mode};{Level};{(Turned ? "turned" : "")};{Unions}";
        public string Key => $"{Group};{Seed}";
        /// <summary>With unions=1 it is NATO against the Soviet Union: which side the Soviet Union has changes from match to match.</summary>
        public int Soviet => Seed / 2 % 2;
    }

    public static int Run(int count, string[] args)
    {
        string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        T[] Several<T>(string name, T[] normal) where T : struct, Enum => Option(name)?.Split(',').Select(v => Enum.Parse<T>(v, true)).ToArray() ?? normal;
        string[] real = [.. MapFile.All.Where(m => !m.Practice && m.Starts.Length == 2).Select(m => m.Title)];
        string[] maps = Option("maps")?.Split(',').Select(n => real.Single(m => m.StartsWith(n, StringComparison.OrdinalIgnoreCase))).ToArray() ?? real;
        int start = int.Parse(Option("from") ?? "0"), unions = args.Contains("unions") ? 1 : 0;
        string file = Option("file") ?? "fair.csv";
        Job[] jobs = [.. from n in Enumerable.Range(start + 1, count)
                         from map in maps
                         from sea in Several("seas", [SeaSpeed.Slow])
                         from mode in Several("kinds", [MatchMode.Vents, MatchMode.Bases])
                         from level in Several("levels", [BotLevel.Medium, BotLevel.Hard])
                         select new Job(map, sea, mode, level, args.Contains("turned"), mode == MatchMode.Bases ? unions : 0, n)];
        var results = new ConcurrentDictionary<string, string[]>(File.Exists(file) ? File.ReadLines(file).Select(l => l.Split(';')).Where(l => l.Length > 8).Select(l => KeyValuePair.Create(string.Join(';', l[..7]), l[7..])).DistinctBy(p => p.Key) : []);
        Job[] missing = [.. jobs.Where(j => !results.ContainsKey(j.Key))];
        var clock = Stopwatch.StartNew();
        using (var log = new StreamWriter(file, append: true) { AutoFlush = true })
            Parallel.ForEach(Partitioner.Create(missing, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
            {
                string[] result = Play(job);
                results[job.Key] = result;
                lock (log) log.WriteLine($"{job.Key};{string.Join(';', result)}");
            });
        Console.WriteLine($"{missing.Length} matches played in {clock.Elapsed.TotalMinutes:F1} minutes, {jobs.Length - missing.Length} were in {file}\n");
        Console.WriteLine("| Map | Sea | Kind | Level | First : second | Open | First side wins | Length |" + (unions == 1 ? " Soviet Union wins |" : ""));
        Console.WriteLine("| --- | --- | --- | --- | --- | --- | --- | --- |" + (unions == 1 ? " --- |" : ""));
        foreach (var group in jobs.GroupBy(j => j.Group))
        {
            Job job = group.First();
            (int Seed, int Winner, double Minutes)[] all = [.. group.Select(j => (j.Seed, int.Parse(results[j.Key][0]), int.Parse(results[j.Key][1]) / 1200.0))];
            int first = all.Count(a => a.Winner == 0), second = all.Count(a => a.Winner == 1), soviet = all.Count(a => a.Winner >= 0 && a.Winner == a.Seed / 2 % 2);
            Console.WriteLine($"| {job.Map}{(job.Turned ? " (turned)" : "")} | {job.Sea} | {job.Mode} | {job.Level} | {first} : {second} | {all.Length - first - second} | {Share(first, first + second)} | {all.Average(a => a.Minutes):F0} min |" + (job.Unions == 1 ? $" {Share(soviet, first + second)} |" : ""));
        }
        return 0;
    }

    /// <summary>The share of those matches that came to an end, and one standard error.</summary>
    private static string Share(int won, int of) => of == 0 ? "-" : $"{100.0 * won / of:F1}% ± {50 / Math.Sqrt(of):F1}";

    /// <summary>The winner, the length in ticks, and who leads after each two minutes: in points, or in what was earned.</summary>
    private static string[] Play(Job job)
    {
        MatchSetup setup = MatchSetup.Duel((ulong)job.Seed, job.Level, job.Level) with { Mode = job.Mode, Map = job.Map, Sea = job.Sea, Turned = job.Turned };
        if (job.Unions == 1) setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Army = n == job.Soviet ? Union.Soviet : Union.Nato })] };
        var match = new Match(setup);
        var leads = new List<int>();
        while (match.Winner < 0 && match.World.Tick < 45 * 60 * Tide.TicksPerSecond)
        {
            match.Step();
            if (match.World.Tick % 2400 == 0) leads.Add(job.Mode == MatchMode.Vents ? match.Score(0) - match.Score(1) : match.Players[0].Earned - match.Players[1].Earned);
        }
        return [$"{match.Winner}", $"{match.World.Tick}", string.Join(' ', leads)];
    }
}
