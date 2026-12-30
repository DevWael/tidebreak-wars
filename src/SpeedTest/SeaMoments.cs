using TidebreakWars.Rules;

/// <summary>Finds landings at high water in matches between computers: soldiers and tanks ashore in an enemy base while ships fire over them. For the pictures of docs/sea-power.md, with tools/look.sh and the same --seed, --map, --sea, --countries and --level.</summary>
internal static class SeaMoments
{
    private const int Every = 40, Wide = 100_000, High = 70_000;

    public static int Show(string[] maps, SeaSpeed[] seas, int matches, BotLevel level, int minutes, ulong first, int threads, string teams)
    {
        string[][] pairs = [["france", "russia"], ["usa", "russia"], ["germany", "egypt"], ["ukraine", "north-korea"], ["usa", "egypt"], ["pakistan", "iran"]];
        var jobs = (from map in maps from sea in seas from n in Enumerable.Range(0, matches) select (Map: map, Sea: sea, Seed: first + (ulong)n, Pair: pairs[n % pairs.Length])).ToArray();
        var best = new List<(int Worth, string Words)>();
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = threads }, job =>
        {
            var match = new Match(MatchSetup.Teams(job.Seed, job.Map, teams, level).With(job.Pair) with { Sea = job.Sea });
            World w = match.World;
            (int Worth, string Words) most = (0, "");
            while (match.Winner < 0 && w.Tick < minutes * 1200)
            {
                match.Step();
                if (w.Tick % Every != 0 || !w.IsHighWater) continue;
                for (int hit = 0; hit < w.Count; hit++)
                {
                    if (!w.Alive[hit] || !w.TypeOf(hit).IsCore) continue;
                    int ships = 0, ashore = 0, guards = 0, homes = 0;
                    for (int i = 0; i < w.Count; i++)
                    {
                        if (!w.Alive[i] || w.IsAboard(i) || Math.Abs(w.X[i] - w.X[hit]) > Wide || Math.Abs(w.Y[i] - w.Y[hit]) > High) continue;
                        bool own = w.Team[i] == w.Team[hit];
                        if (own) { if (w.Kind[i] == Mover.Fixed) homes++; else if (w.Aim[i] >= 0) guards++; continue; }
                        if (w.Kind[i] == Mover.Ship) { if (w.Aim[i] >= 0 && w.Kind[w.Aim[i]] != Mover.Ship) ships++; }
                        else if (w.Kind[i] is Mover.Land or Mover.Foot or Mover.Hover) ashore++;
                    }
                    int worth = Math.Min(ships, 6) * 3 * Math.Min(ashore, 8) + Math.Min(homes, 10) + Math.Min(guards, 8) * 2;
                    if (ships >= 2 && ashore >= 2 && worth > most.Worth) most = (worth, $"--map=\"{job.Map}\" --sea={job.Sea} --seed={job.Seed} --countries={string.Join(',', job.Pair)} --level={level} at {w.Tick},{w.X[hit] / 1000},{w.Y[hit] / 1000}: {ships} ships fire, {ashore} ashore, {guards} guards, {homes} buildings");
                }
            }
            lock (best) best.Add(most);
        });
        foreach ((int worth, string words) in best.Where(b => b.Worth > 0).OrderByDescending(b => b.Worth).Take(12)) Console.WriteLine($"{worth,4} {words}");
        return 0;
    }
}
