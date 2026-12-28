using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Where the places to capture lie on the large maps, and whether every start place has as many of them as near as the others.</summary>
internal static class PlaceCheck
{
    public static int Show(string? only, int seeds, ulong from, bool story, SeaSpeed sea)
    {
        int wrong = 0;
        // starts=3-4 looks at a match of two from these start places: the set-up gives one against one two neighbours.
        int[]? wanted = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("starts="))?[7..].Split('-').Select(s => int.Parse(s) - 1).ToArray();
        foreach (MapPlan plan in only != null ? [MapFile.Plan(only)] : MapFile.All.Where(m => !m.Practice && m.Starts.Length > 2).ToArray())
            foreach (int players in (wanted != null ? [wanted.Length] : new[] { 2, 3, 4, 8 }).Where(n => n <= plan.Starts.Length))
            {
                var results = new (string Text, int Lacks, double Rigs, double Once)[seeds];
                Parallel.For(0, seeds, new ParallelOptions { MaxDegreeOfParallelism = 2 }, n =>
                {
                    MatchSetup setup = MatchSetup.Teams(from + (ulong)n, plan.Title, string.Join('v', Enumerable.Repeat(1, players)), BotLevel.Medium) with { Sea = sea };
                    var map = new Map(plan.Title, setup.Seed, MatchMode.Bases, sea);
                    int[] starts = wanted ?? Seating.Deal(setup, plan) ?? [.. Enumerable.Range(0, players)];
                    long begun = Stopwatch.GetTimestamp();
                    Landmark[] laid = LandmarkPlan.Lay(map, Catalogue.Standard, starts, setup.Seed);
                    double ms = Stopwatch.GetElapsedTime(begun).TotalMilliseconds;
                    int[][] ways = LandmarkPlan.Ways(new Map(plan.Title, setup.Seed, MatchMode.Bases, sea), starts, [.. laid.Select(l => l.Cell)]);
                    int rigs = players % 2 == 1 ? players : Math.Max(2, players / 2), forts = plan.Forts?.Length ?? 0;
                    double Seconds(int start, Landmark l) => ways[Array.IndexOf(starts, start)][Array.IndexOf(laid, l)] / 20.0;
                    double[] rig = [.. starts.Select(s => laid.Where(l => l.Kind == LandmarkKind.OilRig).Select(l => Seconds(s, l)).DefaultIfEmpty(9999).Min())];
                    double[] once = [.. starts.Select(s => laid.Where(l => l.Kind is LandmarkKind.Lighthouse or LandmarkKind.Hospital or LandmarkKind.RadioMast).Sum(l => Seconds(s, l)) / 3)];
                    var text = new System.Text.StringBuilder($"  seed {setup.Seed}: {laid.Length} places in {ms:F0} ms; seconds on foot to the nearest rig {string.Join(" ", rig.Select(m => $"{m:F0}"))}; the three on average {string.Join(" ", once.Select(m => $"{m:F0}"))}\n");
                    foreach (Landmark l in laid) text.Append($"    {l.Kind,-10} {l.Name,-24} {map.CentreX(l.Cell) / 1000,5} {map.CentreY(l.Cell) / 1000,5}  {map.KindAt(l.Cell).Id,-8} {(map.NeverCloses(Mover.Land, l.Cell) ? "dry  " : "flats")} guns {string.Join(" ", l.Posts.Select(p => $"{map.CentreX(p) / 1000},{map.CentreY(p) / 1000}"))}  from each start {string.Join(" ", starts.Select(s => $"{Seconds(s, l):F0}"))}\n");
                    int lacks = Math.Max(0, rigs + 3 + forts - laid.Length) + laid.Count(l => l.IsFort && l.Posts.Length < (l.Kind == LandmarkKind.Fortress ? 4 : 1));
                    results[n] = (text.ToString(), lacks, rig.Max() / rig.Min(), once.Max() / once.Min());
                });
                wrong += results.Sum(r => r.Lacks);
                Console.WriteLine($"{plan.Title}, {players} players, {seeds} seeds: {results.Sum(r => r.Lacks)} places or guns missing; the furthest nearest rig is {results.Average(r => r.Rigs):F2} times as far as the nearest one (worst {results.Max(r => r.Rigs):F2}), the three single places {results.Average(r => r.Once):F2} (worst {results.Max(r => r.Once):F2})");
                if (story) Console.Write(results[0].Text);
            }
        return wrong == 0 ? 0 : 1;
    }
}
