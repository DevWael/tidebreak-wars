using TidebreakWars.Rules;

/// <summary>Shows where the computers find narrow places for walls near each start place of a map.</summary>
internal static class WallCheck
{
    public static void Show(string? named)
    {
        foreach (string name in named != null ? [named] : MapFile.All.Where(p => !p.Practice).Select(p => p.Title))
        {
            var map = new Map(name);
            int starts = map.Plan.Starts.Length;
            var match = new Match(new MatchSetup(1, [.. Enumerable.Range(0, starts).Select(n => new PlayerSetup((byte)n, null))], Map: name, Mode: MatchMode.Bases));
            for (byte p = 0; p < starts; p++)
            {
                int start = match.World.StartOf(p), home = match.World.Map.Home(start, Mover.Land);
                var gaps = new Builder(match, p, BotLevel.Medium, 1).Gaps(home).ToList();
                Console.WriteLine($"{name,-22} start {start}: {gaps.Count} narrow places  " + string.Join("  ", gaps.Take(4).Select(g => $"{g.Pieces * 4} m, {Numbers.Sqrt(map.Between(g.From, home)) / 1000} m away")));
            }
        }
    }
}
