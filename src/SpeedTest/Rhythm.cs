using System.Diagnostics;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>
/// The longest single ticks of the owner's match, and whether they come in a rhythm: eight Admirals with money without end, on New Coast 1.81025.
/// rhythm [from=5] [to=20] [seed=3] [most=10] [poor: with ordinary money]. What a tick is made of comes from Steps. Nothing else may run beside it.
/// </summary>
internal static class Rhythm
{
    public static int Show(string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int from = int.Parse(Said("from") ?? "5") * 1200, to = int.Parse(Said("to") ?? "20") * 1200, most = int.Parse(Said("most") ?? "10");
        MatchSetup setup = MatchSetup.Teams(ulong.Parse(Said("seed") ?? "3"), "New Coast 1.81025", Said("teams") ?? "4v4", BotLevel.Admiral);
        var match = new Match(setup with { UnlimitedMoney = !words.Contains("poor"), Sea = SeaSpeed.LowWater, MapKnown = true, Weapons = MassWeapons.None, Landmarks = true, Boons = true, Giants = true });
        MatchState state = MatchState.Begin(match);
        state.MakeReady();
        var saves = new List<string>(); // the world stands still for a save by itself, every three minutes
        var parts = new List<string>();
        var sums = new List<double>();
        int now = -1;
        long since = 0;
        void Close(long at) { if (now >= 0) sums[now] += (at - since) * 1000.0 / Stopwatch.Frequency; since = at; }
        Steps.Listen(part =>
        {
            Close(Stopwatch.GetTimestamp());
            now = parts.IndexOf(part);
            if (now < 0) { now = parts.Count; parts.Add(part); sums.Add(0); }
        });
        var all = new List<(int Tick, double Took, double[] Of, int Units, int Searches, int Cells, double Paused)>();
        while (match.Winner < 0 && match.World.Tick < to)
        {
            for (int n = 0; n < sums.Count; n++) sums[n] = 0;
            now = -1;
            int tick = match.World.Tick;
            if (tick >= from && tick % 3600 == 0)
            {
                long start = Stopwatch.GetTimestamp();
                using MatchState.Held held = state.Hold();
                saves.Add($"{Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms at minute {tick / 1200} ({held.ToArray().Length >> 10} KB)");
            }
            double paused = GC.GetTotalPauseDuration().TotalMilliseconds;
            long began = Stopwatch.GetTimestamp();
            match.Step();
            long ended = Stopwatch.GetTimestamp();
            Close(ended);
            match.World.Events.Clear();
            if (tick >= from) all.Add((tick, (ended - began) * 1000.0 / Stopwatch.Frequency, [.. sums], Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i] && match.World.Kind[i] != Mover.Fixed), match.World.Searches, match.World.CellsSearched, GC.GetTotalPauseDuration().TotalMilliseconds - paused));
        }
        Steps.Listen(null);
        double[] order = [.. all.Select(t => t.Took).Order()];
        Console.WriteLine($"{all.Count} ticks to minute {match.World.Tick / 1200.0:F1}, {all.Min(t => t.Units)} to {all.Max(t => t.Units)} units: middle {order[order.Length / 2]:F1} ms, 99% {order[order.Length * 99 / 100]:F1}, most {order[^1]:F1}, over 25 ms {order.Count(t => t > 25)}, over 50 ms {order.Count(t => t > 50)}. Fingerprint {match.Fingerprint():X16}");
        foreach (var t in all.OrderByDescending(t => t.Took).Take(most))
            Console.WriteLine($"  {t.Took,6:F1} ms at tick {t.Tick} ({t.Tick / 1200}:{t.Tick / 20 % 60:00}), {t.Units} units, {t.Searches} searches, {t.Cells} cells{(t.Paused > 1 ? $", clean-up {t.Paused:F0}" : "")}: {string.Join(", ", t.Of.Select((ms, n) => (ms, n)).OrderByDescending(p => p.ms).Take(5).Select(p => $"{parts[p.n]} {p.ms:F1}"))}");
        Console.WriteLine($"  Saves: {string.Join(", ", saves)}");
        Console.WriteLine("  part: average ms, most ms, share of the time in the longest hundredth of the ticks");
        var worst = all.OrderByDescending(t => t.Took).Take(Math.Max(1, all.Count / 100)).ToArray();
        for (int n = 0; n < parts.Count; n++)
        {
            double Of((int, double, double[] Of, int, int, int, double) t) => n < t.Of.Length ? t.Of[n] : 0;
            Console.WriteLine($"  {parts[n],-50} {all.Average(t => Of(t)),6:F2} {all.Max(t => Of(t)),7:F1} {worst.Sum(t => Of(t)) / worst.Sum(t => t.Took),6:P0}");
        }
        // A rhythm: the average tick at each beat of a length, against the average of all.
        double mean = order.Average();
        Console.WriteLine($"  Average {mean:F2} ms. Rhythms, where the dearest beat is far above it:");
        foreach (int beat in new[] { 5, 10, 20, 24, 30, 40, 50, 60, 80, 100, 120, 200, 240, 400, 600, 1200 })
        {
            var beats = all.GroupBy(t => t.Tick % beat).Select(g => (g.Key, Mean: g.Average(t => t.Took))).OrderByDescending(g => g.Mean).Take(3).ToArray();
            Console.WriteLine($"  every {beat,4} ticks ({beat / 20.0:F1} s): {string.Join(", ", beats.Select(b => $"beat {b.Key} {b.Mean:F1} ms"))}");
        }
        return 0;
    }
}
