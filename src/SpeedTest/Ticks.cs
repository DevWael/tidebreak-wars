using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// The heaviest match we know, half minute by half minute: six rich Admirals, everybody for himself, on the map for eight. A tick has 50 ms, and
/// the pictures need some of them. ticks [minutes=15] [seed=5] [teams=1v1v1v1v1v1] [over=40] [nospies] [coast=NAME] [whole] [countries=...] [usual] [both]. usual: with the usual money.
/// both: computers too have the march that closes up and the money by turns, which only people have in the game (docs/arrive-together.md). Nothing else may run beside it.
/// pair=HABIT [minutes=6] [seed=5]: two of the same match in turns, tick by tick. From that minute on one of them is without the habit of the crews, and the next 300 ticks are compared: what it costs, whatever else the computer does.
/// Ticks of more than so many ms are named one by one, with their parts, what the collector of memory and the translator took, and the kinds of units that had just come.
/// </summary>
internal static class Ticks
{
    private static int Pair(Match with, Match without, string habit, int from)
    {
        long Time(Match match) { long start = Stopwatch.GetTimestamp(); match.Step(); long took = Stopwatch.GetTimestamp() - start; match.World.Events.Clear(); return took; }
        while (with.World.Tick < from) { Time(with); Time(without); }
        without.World.Unlearn(habit);
        var ms = new List<(double With, double Without)>();
        long[] cells = [0, 0];
        var parts = new Dictionary<(string, bool), double>();
        (string Part, long Since, bool With) at = ("", 0, true);
        Steps.Listen(next => { long now = Stopwatch.GetTimestamp(); if (at.Part != "") parts[(at.Part, at.With)] = parts.GetValueOrDefault((at.Part, at.With)) + (now - at.Since) * 1000.0 / Stopwatch.Frequency; at = (next, now, at.With); });
        long Part(Match match, bool with) { at = ("", 0, with); long took = Time(match); Steps.To(""); cells[with ? 0 : 1] += match.World.CellsSearched; return took; }
        for (int n = 0; n < 300; n++)
        {
            // Who goes first finds the memory cold. In turns would not do: computers think in even ticks.
            bool first = System.Numerics.BitOperations.PopCount((uint)n) % 2 == 0;
            long a = first ? Part(with, true) : 0, b = Part(without, false);
            if (!first) a = Part(with, true);
            ms.Add((a * 1000.0 / Stopwatch.Frequency, b * 1000.0 / Stopwatch.Frequency));
        }
        // A tick in which the collector of memory or another program came between says nothing.
        var calm = ms.OrderBy(m => Math.Abs(m.With - m.Without)).Take(270).ToList();
        double one = calm.Average(m => m.With), two = calm.Average(m => m.Without);
        Console.WriteLine($"minute {from / 1200.0:F1}, {Enumerable.Range(0, with.World.Count).Count(i => with.World.Alive[i])} and {Enumerable.Range(0, without.World.Count).Count(i => without.World.Alive[i])} units: with {habit} {one:F3} ms, without {two:F3} ms, {(one / two - 1) * 100:+0.0;-0.0} %, cells searched a tick {cells[0] / 300} and {cells[1] / 300}");
        foreach (string part in parts.Keys.Select(k => k.Item1).Distinct()) if ((parts.GetValueOrDefault((part, true)) / 300, parts.GetValueOrDefault((part, false)) / 300) is var (p, q) && Math.Abs(p - q) > 0.01) Console.WriteLine($"    {part}: {p:F3} and {q:F3} ms");
        return 0;
    }

    public static int Show(string[] words)
    {
        // The game tidies up its memory in small pieces (its project says so). A program can only be told when it begins, and the other tests, with many matches side by side, would be slow with it.
        const string pieces = "DOTNET_GCGen0MaxBudget";
        if (Environment.GetEnvironmentVariable(pieces) == null)
        {
            var again = new ProcessStartInfo(Environment.ProcessPath!) { Environment = { [pieces] = "400000" } };
            if (Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet") again.ArgumentList.Add(typeof(Ticks).Assembly.Location);
            foreach (string word in words.Prepend("ticks")) again.ArgumentList.Add(word);
            using Process child = Process.Start(again)!;
            child.WaitForExit();
            return child.ExitCode;
        }
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int until = int.Parse(Said("minutes") ?? "15") * 60 * Tide.TicksPerSecond;
        var match = new Match(MatchSetup.Teams(ulong.Parse(Said("seed") ?? "5"), Said("coast") ?? Map.PracticeEight, Said("teams") ?? "1v1v1v1v1v1", BotLevel.Admiral) with { UnlimitedMoney = !words.Contains("usual") });
        // whole: with all that a map has, as --firsts=whole of the game plays it. With countries=NAME,NAME,... in the order of the players it is the same match, tick for tick.
        if (words.Contains("whole")) match = new Match(match.Setup with { PointsToWin = 1_000_000, Landmarks = true, Boons = true, Giants = true });
        if (Said("countries")?.Split(',') is { } countries) match = new Match(match.Setup.With([.. match.Setup.Players.Select((_, n) => countries[n % countries.Length])]));
        if (Said("pair") is { } habit) return Pair(match, new Match(match.Setup), habit, until);
        if (words.Contains("nospies")) Builder.WithoutSpies = (_, _) => true;
        var thefts = new HashSet<(int, int)>();
        int spies = 0;
        // plans: the first player is a person who only draws, for the computers on his side. plans=0: he sits there and draws nothing.
        int plans = int.Parse(Said("plans") ?? "-1");
        if (plans >= 0) match = new Match(match.Setup with { Players = [.. match.Setup.Players.Select((p, n) => n == 0 ? p with { Computer = null } : p)] });
        if (words.Contains("both")) for (int p = 0; p < match.Players.Length; p++) (match.World.Wits[p], match.Players[p].Purse) = (Wit.All, Purse.Turns); // both: as if eight people played, with the march and the money of people
        // The game has translated the program beside its menu (Rehearsal.cs). Without this the first tick and the first thought of the computers take 150 and 300 ms.
        var first = new Match(match.Setup with { Seed = 1 });
        while (first.World.Tick < 61) { first.Step(); first.World.Events.Clear(); }
        if (words.Contains("whole")) Console.WriteLine($"PRINT {match.Setup} PLAYERS {string.Join("; ", match.Setup.Players)}; 0 {match.Fingerprint():X16}");
        long searches = 0, cells = 0;
        const int half = 30 * Tide.TicksPerSecond;
        var took = new double[half];
        (double Mean, int Tick) worst = default;
        double over = double.Parse(Said("over") ?? "40");
        var parts = new Dictionary<string, double>();
        string part = "";
        long since = 0;
        Steps.Listen(next => { long now = Stopwatch.GetTimestamp(); if (part != "") parts[part] = parts.GetValueOrDefault(part) + (now - since) * 1000.0 / Stopwatch.Frequency; (part, since) = (next, now); });
        var slow = new List<string>();
        var known = new HashSet<int>();
        Console.WriteLine("  minute  mean ms  one in twenty  slowest  units  searches a second  cells a tick");
        while (match.Winner < 0 && match.World.Tick < until)
        {
            parts.Clear();
            part = "";
            double paused = GC.GetTotalPauseDuration().TotalMilliseconds, translated = System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds;
            long asked = GC.GetAllocatedBytesForCurrentThread();
            long from = Stopwatch.GetTimestamp();
            if (plans > 0 && match.World.Tick % 200 == 0) DrawOne(match, match.World.Tick / 200);
            match.Step();
            took[(match.World.Tick - 1) % half] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            double ms = took[(match.World.Tick - 1) % half];
            string fresh = string.Join(", ", Enumerable.Range(0, match.World.Count).Where(i => match.World.Alive[i] && known.Add(match.World.Type[i])).Select(i => match.World.TypeOf(i).Id));
            if (ms > over)
            {
                Steps.To("");
                slow.Add($"  {ms,6:F1} ms at tick {match.World.Tick - 1} ({(match.World.Tick - 1) / 1200}:{(match.World.Tick - 1) / 20 % 60:00}): collector {GC.GetTotalPauseDuration().TotalMilliseconds - paused:F1}, translator {System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds - translated:F1}, {(GC.GetAllocatedBytesForCurrentThread() - asked) >> 10} KB, {match.World.Searches} searches, {match.World.CellsSearched} cells; "
                    + string.Join(", ", parts.Where(p => p.Value > 2).OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value:F1}")) + (fresh == "" ? "" : $"; new: {fresh}"));
            }
            if (words.Contains("whole") && match.World.Tick is 1 or 20 or 60) Console.WriteLine($"PRINT {match.World.Tick} {match.Fingerprint():X16}");
            match.World.Events.Clear();
            foreach (Theft theft in match.Thefts) thefts.Add((theft.Building, theft.Since));
            if (match.World.Tick % 200 == 0) spies = Math.Max(spies, Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i] && match.World.TypeOf(i).Robs));
            searches += match.World.Searches;
            cells += match.World.CellsSearched;
            if (match.World.Tick % half != 0) continue;
            double mean = took.Average();
            Array.Sort(took);
            if (mean > worst.Mean) worst = (mean, match.World.Tick);
            Console.WriteLine($"{match.World.Tick / (2.0 * half),8:F1} {mean,8:F1} {took[half * 19 / 20],14:F1} {took[^1],8:F1} {Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i]),6} {searches / 30.0,18:F0} {cells / half,13}");
            searches = cells = 0;
        }
        Steps.Listen(null);
        Console.WriteLine($"{slow.Count} ticks of more than {over} ms:");
        slow.ForEach(Console.WriteLine);
        Console.WriteLine($"At most {spies} spies at once, {thefts.Count} thefts.");
        Console.WriteLine($"The worst half minute ends at {worst.Tick / (2.0 * half):F1} min: {worst.Mean:F1} ms a tick. Fingerprint {match.Fingerprint():X16}");
        return 0;
    }

    private static void DrawOne(Match match, int n)
    {
        Map map = match.World.Map;
        int home = map.Home(match.World.StartOf(0), Mover.Land), vent = map.Vents[n * 7 % map.Vents.Length].Cell;
        int[] ring = [.. new (int, int)[] { (20, 0), (0, 20), (-20, 0), (0, -20) }.Select(d => Math.Clamp(vent % map.Width + d.Item1, 0, map.Width - 1) + Math.Clamp(vent / map.Width + d.Item2, 0, map.Height - 1) * map.Width)];
        match.Give(n % 3 == 1 ? Match.Draw(0, PlanKind.Hold, ring) : n % 3 == 2 ? Match.Draw(0, PlanKind.Avoid, ring) : Match.Draw(0, PlanKind.Go, [home, vent]));
    }
}
