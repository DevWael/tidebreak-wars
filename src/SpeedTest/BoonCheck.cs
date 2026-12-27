using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Computers who choose and use powers against computers who do not, each match twice with the sides changed.</summary>
internal static class BoonCheck
{
    public static int Show(string map, string teams, int pairs, BotLevel level, SeaSpeed sea, string[] args)
    {
        string Word(string name, string normal) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? normal;
        ulong from = ulong.Parse(Word("from", "1"));
        int minutes = int.Parse(Word("minutes", "40"));
        bool both = args.Contains("both"), nobody = args.Contains("nobody"), off = args.Contains("off");
        BoonKind[]? only = Word("only", "") is { Length: > 0 } words ? [.. words.Split(',').Select(w => Enum.Parse<BoonKind>(w, true))] : null;
        // The side that uses them is told by one brine-fire more at the start.
        BoonMind.Only = (match, player) => nobody || !both && match.Setup.Players[player].Side != match.Setup.StartMoney - 6000 ? [] : only;
        // The seed gives countries and places, and those alone decide most matches: then every power comes out as 50%. So both can have the
        // same country, and what counts is not only who wins but by how many points the side with powers is ahead. Two matches are one pair.
        string same = Word("same", "");
        var ahead = new double[pairs * 2];
        int won = 0, lost = 0, open = 0;
        var used = new int[Boon.All.Length];
        var at = new List<int>[] { [], [] };        // the tick in which each choice opened
        var earned = new List<int>();
        var minute = new List<double>();
        Parallel.For(0, pairs * 2, new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Word("threads", "3")) }, n =>
        {
            int side = n % 2;
            var match = new Match(MatchSetup.Teams(from + (ulong)(n / 2), map, teams, level) with { StartMoney = 6000 + side, Sea = sea, Boons = !off });
            if (same != "") match = new Match(match.Setup.With(same, same));
            var opened = new int[match.Players.Length];
            var times = new List<double>();
            var mine = new int[Boon.All.Length];
            match.World.KeepEvents = true;
            while (match.Winner < 0 && match.World.Tick < minutes * 1200)
            {
                match.World.Events.Clear();
                long start = Stopwatch.GetTimestamp();
                match.Step();
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                // Which powers were just used when a tick took long.
                if (args.Contains("slow") && times[^1] > 25) Console.WriteLine($"  {match.Setup.Seed}/{side} tick {match.World.Tick}: {times[^1]:F0} ms, smokes {match.World.Smokes.Count}, {string.Join(" ", match.World.Events.Where(e => e.Kind is EventKind.BoonUsed or EventKind.BoonWorks).Select(e => $"{e.Kind} {(BoonKind)e.Other}"))} | {string.Join(" ", match.UsedBoons.Select(u => $"{u.Kind} {match.World.Tick - u.Works}"))}");
                foreach (Event e in match.World.Events)
                {
                    if (e.Kind == EventKind.BoonOpen) lock (at) at[e.Other].Add(match.World.Tick);
                    if (e.Kind != EventKind.BoonUsed) continue;
                    mine[e.Other]++;
                    if (args.Contains("story")) Console.WriteLine($"  {match.Setup.Seed}/{side} {match.World.Tick / 1200.0,5:F1} min  player {e.Unit} {(BoonKind)e.Other} at {e.X / 1000},{e.Y / 1000}");
                }
            }
            times.Sort();
            lock (used)
            {
                if (match.Winner == side) won++; else if (match.Winner >= 0) lost++; else open++;
                for (int k = 0; k < used.Length; k++) used[k] += mine[k];
                if (match.HasBoons) for (int p = 0; p < match.Players.Length; p++) earned.Add(match.BoonsOf(p)!.Earned * 1200 / Math.Max(1, match.World.Tick));
                if (match.HasBoons) for (int p = 0; p < match.Players.Length; p++) ahead[n] += (match.Setup.Players[p].Side == side ? 1 : -1) * match.BoonsOf(p)!.Earned;
                minute.Add(match.World.Tick / 1200.0);
                Console.WriteLine($"seed {match.Setup.Seed} side {side}: {(match.Winner == side ? "won" : match.Winner >= 0 ? "LOST" : "open")} after {match.World.Tick / 1200.0:F0} min, {times.Average():F2} ms a tick, 99% {times[times.Count * 99 / 100]:F1}, worst {times[^1]:F0}, used {string.Join(" ", mine.Select((c, k) => (c, k)).Where(u => u.c > 0).Select(u => $"{(BoonKind)u.k} {u.c}"))}, {match.Fingerprint():X16}");
            }
        });
        Console.WriteLine($"{map} {teams} {level} {sea}{(only == null ? "" : " only " + string.Join(",", only))}: with powers {won}, without {lost}, open {open}, {minute.Average():F0} minutes");
        foreach (int step in (int[])[0, 1]) if (at[step].Count > 0) { at[step].Sort(); Console.WriteLine($"choice {step + 1}: opened for {at[step].Count} players, the middle one at minute {at[step][at[step].Count / 2] / 1200.0:F1}, the first at {at[step][0] / 1200.0:F1}, the last at {at[step][^1] / 1200.0:F1}"); }
        if (!off && !both)
        {
            double[] pair = [.. Enumerable.Range(0, pairs).Select(n => (ahead[2 * n] + ahead[2 * n + 1]) / 2)];
            double mean = pair.Average(), error = Math.Sqrt(pair.Sum(d => (d - mean) * (d - mean)) / Math.Max(1, pairs - 1) / pairs);
            Console.WriteLine($"ahead with powers by {mean:F0} points, error {error:F0}");
        }
        if (earned.Count > 0) Console.WriteLine($"points a minute: {earned.Average():F1}; uses in a match: {string.Join(", ", used.Select((c, k) => $"{(BoonKind)k} {c / (pairs * 2.0):F1}"))}");
        return 0;
    }
}
