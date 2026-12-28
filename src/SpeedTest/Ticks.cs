using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// The heaviest match we know, half minute by half minute: six rich Admirals, everybody for himself, on the map for eight. A tick has 50 ms, and
/// the pictures need some of them. ticks [minutes=15] [seed=5] [teams=1v1v1v1v1v1]. Nothing else may run beside it.
/// </summary>
internal static class Ticks
{
    public static int Show(string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int until = int.Parse(Said("minutes") ?? "15") * 60 * Tide.TicksPerSecond;
        var match = new Match(MatchSetup.Teams(ulong.Parse(Said("seed") ?? "5"), Map.PracticeEight, Said("teams") ?? "1v1v1v1v1v1", BotLevel.Admiral) with { UnlimitedMoney = true });
        const int half = 30 * Tide.TicksPerSecond;
        var took = new double[half];
        (double Mean, int Tick) worst = default;
        Console.WriteLine("  minute  mean ms  one in twenty  slowest  units");
        while (match.Winner < 0 && match.World.Tick < until)
        {
            long from = Stopwatch.GetTimestamp();
            match.Step();
            took[(match.World.Tick - 1) % half] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
            match.World.Events.Clear();
            if (match.World.Tick % half != 0) continue;
            double mean = took.Average();
            Array.Sort(took);
            if (mean > worst.Mean) worst = (mean, match.World.Tick);
            Console.WriteLine($"{match.World.Tick / (2.0 * half),8:F1} {mean,8:F1} {took[half * 19 / 20],14:F1} {took[^1],8:F1} {Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i]),6}");
        }
        Console.WriteLine($"The worst half minute ends at {worst.Tick / (2.0 * half):F1} min: {worst.Mean:F1} ms a tick. Fingerprint {match.Fingerprint():X16}");
        return 0;
    }
}
