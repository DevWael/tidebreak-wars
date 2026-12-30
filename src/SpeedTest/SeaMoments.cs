using TidebreakWars.Rules;

/// <summary>Finds landings at high water in matches between computers: ships fire over the shore into an enemy base, best with soldiers and tanks ashore. For the pictures of docs/sea-power.md, with tools/look.sh and the same --seed, --map, --sea, --countries and --level.</summary>
internal static class SeaMoments
{
    private const int Every = 4, Wide = 150_000, High = 110_000;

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
                    int ships = 0, ashore = 0, guards = 0, homes = 0, over = 0;
                    long x = 0, y = 0;
                    for (int i = 0; i < w.Count; i++)
                    {
                        if (!w.Alive[i] || w.IsAboard(i) || Math.Abs(w.X[i] - w.X[hit]) > Wide || Math.Abs(w.Y[i] - w.Y[hit]) > High) continue;
                        bool own = w.Team[i] == w.Team[hit];
                        if (own) { if (w.Kind[i] == Mover.Fixed) homes++; else if (w.Aim[i] >= 0) guards++; continue; }
                        if (w.Kind[i] == Mover.Ship) { if (w.Aim[i] >= 0 && w.Kind[w.Aim[i]] == Mover.Fixed) { ships++; x += w.X[i]; y += w.Y[i]; } }
                        else if (w.Kind[i] is Mover.Land or Mover.Foot or Mover.Hover) ashore++;
                    }
                    if (ships < 3) continue;
                    // Shells of ships in the air towards a building, from further off than the same gun reaches without the high water
                    foreach (Shot shot in w.Shots) if (shot.Target >= 0 && w.SlotOf(shot.Shooter) is >= 0 and var gunner && w.Kind[gunner] == Mover.Ship && w.Team[gunner] != w.Team[hit] && w.Kind[shot.Target] == Mover.Fixed && Far(shot) > w.RangeOf(w.Player[gunner], w.Type[gunner])) over++;
                    int worth = Math.Min(over, 6) * 15 + Math.Min(ships, 6) * 6 + Math.Min(ashore, 6) * 5 + Math.Min(homes, 10) * 2 + Math.Min(guards, 6);
                    if (over > 0 && worth > most.Worth) most = (worth, $"--map=\"{job.Map}\" --sea={job.Sea} --seed={job.Seed} --countries={string.Join(',', job.Pair)} --level={level} at {w.Tick},{(w.X[hit] + x / ships) / 2000},{(w.Y[hit] + y / ships) / 2000}: {ships} ships fire, {over} shells from further than without high water, {ashore} ashore, {guards} guards, {homes} buildings");
                }
            }
            lock (best) best.Add(most);
        });
        foreach ((int worth, string words) in best.Where(b => b.Worth > 0).OrderByDescending(b => b.Worth).Take(12)) Console.WriteLine($"{worth,4} {words}");
        return 0;
    }

    private static int Far(Shot shot) => (int)Math.Sqrt(Math.Pow(shot.ToX - shot.FromX, 2) + Math.Pow(shot.ToY - shot.FromY, 2));
}
