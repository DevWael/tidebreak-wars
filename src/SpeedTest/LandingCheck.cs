using TidebreakWars.Rules;

/// <summary>Where landing ships reach the bases of others, on each map.</summary>
internal static class LandingCheck
{
    public static int Shores()
    {
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Title.Contains("ractice")))
        {
            var map = new Map(plan.Title, 1, MatchMode.Bases);
            var world = new World(1, 10, WorldSettings.WithBases, map: map, sides: [.. plan.Starts.Select((_, n) => (byte)n)]);
            var rows = new List<string>();
            for (int to = 0; to < plan.Starts.Length; to++)
            {
                int home = map.Home(to, Mover.Land), from = (to + 1) % plan.Starts.Length;
                long t = System.Diagnostics.Stopwatch.GetTimestamp();
                (int water, int shore) = world.LandingAt(home, map.Harbour(from), Mover.Land, 300_000);
                double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                (_, int side) = world.LandingAt(home, map.Harbour(from), Mover.Land, 300_000, 110_000);
                double Metres(int cell) => cell < 0 ? -1 : Math.Sqrt(map.Between(home, cell)) / 1000;
                rows.Add($"{Metres(shore):F0}/{Metres(side):F0} m, harbour {Metres(map.Harbour(to)):F0}, front {Metres(map.Front(to)):F0} ({ms:F0} ms)");
            }
            Console.WriteLine($"{plan.Title,-18} {map.Wide}x{map.High}  {string.Join(" | ", rows)}");
        }
        return 0;
    }
}
