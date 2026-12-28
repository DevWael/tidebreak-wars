using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Where the harbours of a match about them lie, and how far each player has it to them.</summary>
internal static class HarbourCheck
{
    public static int Show(string? only, int seeds, ulong from, bool story, SeaSpeed? one)
    {
        int missing = 0;
        int[] wanted = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("players="))?[8..].Split(',').Select(int.Parse).ToArray() ?? [2, 3, 4, 5, 6, 7, 8];
        foreach (MapPlan plan in only != null ? [MapFile.Plan(only)] : MapFile.All.Where(m => !m.Practice && m.Starts.Length > 2).ToArray())
            foreach (SeaSpeed sea in one is { } s ? [s] : new[] { SeaSpeed.Slow, SeaSpeed.LowWater, SeaSpeed.HighWater })
                foreach (int players in wanted.Where(n => n <= plan.Starts.Length))
                {
                    double worstDrive = 0, worstSail = 0, sumDrive = 0, sumSail = 0, slowest = 0;
                    var firsts = new HashSet<int>();
                    int none = 0;
                    for (int n = 0; n < seeds; n++)
                    {
                        MatchSetup setup = MatchSetup.Teams(from + (ulong)n, plan.Title, string.Join('v', Enumerable.Repeat(1, players)), BotLevel.Medium) with { Sea = sea, Landmarks = true };
                        var match = new Match(setup, replay: true);
                        int[] starts = [.. Enumerable.Range(0, players).Select(match.World.StartOf)];
                        var map = new Map(plan.Title, setup.Seed, MatchMode.Bases, sea);
                        long begun = Stopwatch.GetTimestamp();
                        int[] places = HarbourPlan.Lay(map, starts, [.. match.Landmarks.Select(l => l.Cell), .. match.Gold.Select(g => g.Cell)], setup.Seed);
                        slowest = Math.Max(slowest, Stopwatch.GetElapsedTime(begun).TotalMilliseconds);
                        if (places.Length == 0) { none++; continue; }
                        firsts.Add(places[0]);
                        (int[][] drive, int[][] sail) = HarbourPlan.Measure(map, starts, places);
                        double Unfair(int[][] ways) => ways.Any(w => w.Length == 0) ? 0 : ways.Max(w => w.Sum(t => (double)t)) / ways.Min(w => w.Sum(t => (double)t));
                        (double d, double w) = (Unfair(drive), Unfair(sail));
                        (worstDrive, worstSail, sumDrive, sumSail) = (Math.Max(worstDrive, d), Math.Max(worstSail, w), sumDrive + d, sumSail + w);
                        if (story) Console.WriteLine($"    seed {setup.Seed}: {string.Join(" then ", places.Select((p, k) => $"{map.CentreX(p) / 1000},{map.CentreY(p) / 1000} ground {map.Ground[p]} mm; starts {string.Join(" ", starts.Select((at, i) => $"{at + 1}: {(drive[i].Length > 0 ? drive[i][k] / 20 : -1)}s/{(sail[i].Length > 0 ? sail[i][k] / 20 : -1)}s"))}"))}");
                    }
                    missing += none;
                    int good = Math.Max(1, seeds - none);
                    Console.WriteLine($"{plan.Title}, {sea}, {players} players: {none} of {seeds} without, {firsts.Count} different first ones; the longest way of both together against the shortest: by land {sumDrive / good:F2} (worst {worstDrive:F2}), by sea {sumSail / good:F2} (worst {worstSail:F2}); {slowest:F0} ms");
                }
        return missing == 0 ? 0 : 1;
    }
}

/// <summary>What happens at the harbour in a match.</summary>
internal sealed class HarbourFight(Harbour harbour)
{
    private int _holder = -1, _changes, _moved, _contested, _held, _empty;
    private bool _ends;

    public void Look(Match match, bool story)
    {
        if (harbour.Contested) _contested++; else if (harbour.Holder >= 0) _held++; else _empty++;
        if (_moved == 0 && harbour.Now == 1) { _moved = match.World.Tick; if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min: the harbour moves"); }
        if (harbour.Holder != _holder)
        {
            if (harbour.Holder >= 0) _changes++;
            if (story) Console.WriteLine($"  {match.World.Tick / 1200.0:F1} min ({match.World.Map.Clock.Phase(match.World.Tick)}): the harbour goes from {_holder} to {harbour.Holder}; {Clocks()}");
            _holder = harbour.Holder;
        }
        _ends = match.Winner >= 0 && harbour.Held[match.Winner] >= Harbour.Goal;
        if (!story || match.World.Tick % 2400 != 0) return;
        var there = new int[match.World.Sides];
        for (int i = 0; i < match.World.Count; i++) if (match.CountsAtHarbour(i) && match.World.Map.Between(match.World.CellOf(i), harbour.Cell) < (long)Match.HarbourRadius * Match.HarbourRadius) there[match.World.Team[i]]++;
        Console.WriteLine($"  {match.World.Tick / 1200,3} min harbour: {match.World.Map.Clock.Phase(match.World.Tick)}, in the ring {string.Join(" ", there)}, clocks {Clocks()}");
    }

    private string Clocks() => string.Join(" ", harbour.Held.Select(h => $"{h / 1200}:{h / 20 % 60:D2}"));

    public void Tell(Match match) => Console.WriteLine($"seed {match.Setup.Seed} harbour: {(match.Winner < 0 ? "open" : _ends ? "won at the harbour" : "won by the bases")} after {match.World.Tick / 1200.0:F1} min, clocks {Clocks()}; changed hands {_changes} times, moved after {_moved / 1200.0:F1} min; held {100 * _held / match.World.Tick}%, contested {100 * _contested / match.World.Tick}%, nobody's {100 * _empty / match.World.Tick}%");
}
