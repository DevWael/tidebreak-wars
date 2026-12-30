using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>
/// How long a match takes to begin, on a land that is ready: begins [teams=1v1v1v1v1v1v1v1] [level=Hard] [map=Storm Coast] [times=5] [seafrom=300] [hold]. With hold the first one
/// stays alive, so what it has worked out on the land is there for the next.
/// </summary>
internal static class Begins
{
    public static int Show(string[] words)
    {
        string? Said(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        string map = Said("map") ?? "Storm Coast";
        MatchSetup setup = MatchSetup.Teams(1, map, Said("teams") ?? "1v1v1v1v1v1v1v1", Enum.Parse<BotLevel>(Said("level") ?? "Hard"), true) with { Sea = SeaSpeed.Slow, SeaFrom = Middle.Begins, Landmarks = true, Boons = true, Giants = true, Wild = true };
        setup = setup.With([.. setup.Players.Select((_, n) => Country.All[n % Country.All.Count].Id)]);
        long from = Stopwatch.GetTimestamp();
        Map.GetReady(map, setup.Sea);
        Console.WriteLine($"the land {Stopwatch.GetElapsedTime(from).TotalMilliseconds:F0} ms");
        Match? held = null;
        for (int n = 0; n < int.Parse(Said("times") ?? "5"); n++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            from = Stopwatch.GetTimestamp();
            var match = new Match(setup with { Seed = (ulong)n + 1 });
            Console.WriteLine($"match {n + 1}: {Stopwatch.GetElapsedTime(from).TotalMilliseconds:F0} ms, {match.Fingerprint():X16}");
            if (words.Contains("hold")) held ??= match;
        }
        GC.KeepAlive(held);
        return 0;
    }
}
