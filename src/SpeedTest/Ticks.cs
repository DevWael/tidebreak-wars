using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// The heaviest match we know, half minute by half minute: six rich Admirals, everybody for himself, on the map for eight. A tick has 50 ms, and
/// the pictures need some of them. ticks [minutes=15] [seed=5] [teams=1v1v1v1v1v1] [nospies] [usual] [before]. usual: with the usual money.
/// before: without the march that closes up and with the money shared by all, as in 0.25 (docs/arrive-together.md). Nothing else may run beside it.
/// </summary>
internal static class Ticks
{
    public static int Show(string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        int until = int.Parse(Said("minutes") ?? "15") * 60 * Tide.TicksPerSecond;
        var match = new Match(MatchSetup.Teams(ulong.Parse(Said("seed") ?? "5"), Map.PracticeEight, Said("teams") ?? "1v1v1v1v1v1", BotLevel.Admiral) with { UnlimitedMoney = !words.Contains("usual") });
        if (words.Contains("nospies")) Builder.WithoutSpies = (_, _) => true;
        var thefts = new HashSet<(int, int)>();
        int spies = 0;
        // plans: the first player is a person who only draws, for the computers on his side. plans=0: he sits there and draws nothing.
        int plans = int.Parse(Said("plans") ?? "-1");
        if (plans >= 0) match = new Match(match.Setup with { Players = [.. match.Setup.Players.Select((p, n) => n == 0 ? p with { Computer = null } : p)] });
        if (words.Contains("before")) for (int p = 0; p < match.Players.Length; p++) (match.World.Wits[p], match.Players[p].Purse) = (Wit.All & ~Wit.Closes, Purse.Everybody);
        long searches = 0, cells = 0;
        const int half = 30 * Tide.TicksPerSecond;
        var took = new double[half];
        (double Mean, int Tick) worst = default;
        Console.WriteLine("  minute  mean ms  one in twenty  slowest  units  searches a second  cells a tick");
        while (match.Winner < 0 && match.World.Tick < until)
        {
            long from = Stopwatch.GetTimestamp();
            if (plans > 0 && match.World.Tick % 200 == 0) DrawOne(match, match.World.Tick / 200);
            match.Step();
            took[(match.World.Tick - 1) % half] = Stopwatch.GetElapsedTime(from).TotalMilliseconds;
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
