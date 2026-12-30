using TidebreakWars.Rules;

/// <summary>What computers do with spies: how many they send, what those steal, how they end, and whether whoever has them wins more often.</summary>
internal static class SpyCheck
{
    private sealed record Result(int Winner, Union Union, bool First, int Minutes, int[] Made, int[] Thefts, int[] Lost, int Found, int[] Won);

    /// <param name="who">half: every second side sends none. all: everybody may. none: nobody.</param>
    public static int Show(string map, string teams, int matches, BotLevel level, int minutes, string who, ulong from, int threads, bool story)
    {
        var results = new Result[matches];
        var causes = new SortedDictionary<string, int>();
        // By twos, so that each union has them as often as the other.
        Builder.WithoutSpies = (match, player) => who == "none" || who == "half" && match.Setup.Players[player].Side % 2 == (int)(match.Setup.Seed / 2 % 2);
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => results[n] = Play(from + (ulong)n));
        Result[] ended = [.. results.Where(r => r.Winner >= 0)];
        Console.WriteLine($"{map}, {teams}, {level}, {who} send spies: {matches} matches, {ended.Length} ended, {(ended.Length == 0 ? 0 : ended.Average(r => r.Minutes)):F0} minutes; NATO won {ended.Count(r => r.Union == Union.Nato)}");
        if (who == "half") Console.WriteLine($"  those with spies won {ended.Count(r => r.Winner % 2 == 0 == r.First)} of {ended.Length}");
        for (int kind = 0; kind < 2; kind++)
            Console.WriteLine($"  {(kind == 0 ? "understudy" : "rusalka"),-10} a match: made {results.Average(r => r.Made[kind]):F1}, robbed {results.Average(r => r.Won[kind]):F1}, shot {results.Average(r => r.Lost[kind]):F1}");
        Console.WriteLine($"  found out {results.Average(r => r.Found):F1} times; thefts: {string.Join(", ", Enum.GetValues<Loot>().Skip(1).Select(l => $"{l} {results.Average(r => r.Thefts[(int)l]):F1}"))}");
        Console.WriteLine($"  found out by: {string.Join(", ", causes.OrderByDescending(c => c.Value).Select(c => $"{c.Key} {c.Value / (double)matches:F1}"))}");
        return 0;

        Result Play(ulong seed)
        {
            MatchSetup setup = MatchSetup.Teams(seed, map, teams, level);
            if (seed % 2 == 1) setup = setup with { Players = [.. setup.Players.Select(p => p with { Country = null, Army = p.Side % 2 == 0 ? Union.Soviet : Union.Nato })] };
            else setup = setup with { Players = [.. setup.Players.Select(p => p with { Country = null, Army = p.Side % 2 == 0 ? Union.Nato : Union.Soviet })] };
            var match = new Match(setup);
            World world = match.World;
            world.KeepEvents = true;
            int[] made = new int[2], lost = new int[2], won = new int[2], thefts = new int[Enum.GetValues<Loot>().Length];
            int found = 0;
            int Kind(int i) => world.TypeOf(i).ComesBack ? 0 : 1;
            while (match.Winner < 0 && world.Tick < minutes * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                foreach (Event e in world.Events)
                {
                    if (e.Kind == EventKind.Arrived && world.TypeOf(e.Unit).Robs) made[Kind(e.Unit)]++;
                    if (e.Kind == EventKind.Destroyed && world.TypeOf(e.Unit).Robs) { lost[Kind(e.Unit)]++; if (story) Console.WriteLine($"{seed} {world.Tick / 1200}:{world.Tick / 20 % 60:00} player {world.Player[e.Unit]} lost {world.TypeOf(e.Unit).Id}, lived {(world.Tick - world.Born[e.Unit]) / 20} s, masked {world.IsMasked(e.Unit)}, from own base {Math.Sqrt(world.Map.Between(world.CellOf(e.Unit), world.Map.Home(world.StartOf(world.Player[e.Unit]), Mover.Land))) / 1000:F0} m"); }
                    if (e.Kind == EventKind.Unmasked)
                    {
                        found++;
                        int near = Enumerable.Range(0, world.Count).Where(o => world.Alive[o] && world.Team[o] != world.Team[e.Unit] && world.SeesThrough(o) > 0 && world.DistanceBetween(o, e.Unit) < (long)world.SeesThrough(o) * world.SeesThrough(o)).FirstOrDefault(-1);
                        string why = world.RobberyOf(e.Unit) > 0 ? "at the door" : near >= 0 ? world.TypeOf(near).Id : world.Health[e.Unit] < world.TypeOf(e.Unit).Health * 100 ? world.AttackerOf(e.Unit) is >= 0 and var a && world.Order[a] == OrderKind.ForceFire ? "somebody who shot at the place" : "hit" : world.IsOnWall(e.Unit) ? "wall" : "stands";
                        lock (causes) causes[why] = causes.GetValueOrDefault(why) + 1;
                        if (story) Console.WriteLine($"{seed} {world.Tick / 1200}:{world.Tick / 20 % 60:00} player {e.Other} found out: {why}, order {world.Order[e.Unit]} aim {(world.AttackerOf(e.Unit) is >= 0 and var by && world.Aim[by] >= 0 ? world.TypeOf(world.Aim[by]).Id + (world.Aim[by] == e.Unit ? " HIM" : "") + " at " + Math.Sqrt(world.DistanceBetween(world.Aim[by], e.Unit)) / 1000 : "-")} of {world.AttackerOf(e.Unit)} spy {world.TypeOf(e.Unit).Id} born {(world.Tick - world.Born[e.Unit]) / 20} seen {world.Views[1 - world.Team[e.Unit]].CanSee(e.Unit)}");
                    }
                    if (e.Kind != EventKind.Robbed) continue;
                    Loot what = match.Thefts.FindLast(t => t.Building == world.IdOf(e.Unit)).What;
                    thefts[(int)what]++;
                    won[setup.Players[e.Other].Union == Union.Nato ? 0 : 1]++;
                    if (story) Console.WriteLine($"{seed} {world.Tick / 1200}:{world.Tick / 20 % 60:00} player {e.Other} robs {what} from {world.Player[e.Unit]}");
                }
                world.Events.Clear();
            }
            return new Result(match.Winner, match.Winner < 0 ? default : setup.Players.First(p => p.Side == match.Winner).Union, seed / 2 % 2 == 1, world.Tick / 1200, made, thefts, lost, found, won);
        }
    }
}
