using TidebreakWars.Rules;

/// <summary>
/// bombs [matches] [level] maps="Storm Coast,Wadden Sea" [from=1] [minutes=30] [threads=4] [teams=1v1]: when the first weapon of mass destruction stands and falls in the usual match,
/// against the first high water that comes after the start, what it takes, and whether its owner wins. See docs/sea-power.md.
/// </summary>
internal static class Bombs
{
    private sealed record Row(int Winner, int Ticks, int Built, int Launched, int By, int Second, long Took, long Stood, int From, int To);

    public static int Show(int matches, BotLevel level, string[] maps, string teams, ulong from, int minutes, int threads)
    {
        Console.WriteLine($"{matches} matches {teams} on each coast, {level}, the usual match, {minutes} minutes at most. Times in minutes, of the matches that have it: a tenth, half and nine tenths of them by then");
        var all = new List<Row>();
        foreach (string map in maps)
        {
            var rows = new Row[matches];
            Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = threads }, n => rows[n] = Play(map, from + (ulong)n));
            Line(map, rows);
            all.AddRange(rows);
        }
        if (maps.Length > 1) Line("all", [.. all]);
        return 0;

        void Line(string name, Row[] of)
        {
            Row[] fell = [.. of.Where(r => r.Launched > 0)];
            int before = fell.Count(r => r.Launched < r.From), during = fell.Count(r => r.Launched >= r.From && r.Launched < r.To), after = fell.Length - before - during;
            Row[] won = [.. fell.Where(r => r.Winner >= 0)];
            Console.WriteLine($"{name,-18} over {of.Count(r => r.Winner >= 0)} of {of.Length}, {of.Average(r => r.Ticks / 1200.0):F0} min | high water {of[0].From / 1200.0:F1} to {of[0].To / 1200.0:F1} | the building {Times(of.Select(r => r.Built))} | first launch {Times(of.Select(r => r.Launched))}, by both {Times(of.Select(r => r.Second))}");
            Console.WriteLine($"{"",-18} before that high water {before}, during {during}, after {after}, never {of.Length - fell.Length} | took {(fell.Length == 0 ? 0 : 100 * fell.Sum(r => r.Took) / Math.Max(1, fell.Sum(r => r.Stood)))}% of what the buildings of the enemy cost | who fired first won {won.Count(r => r.Winner == r.By)} of {won.Length}");
        }

        static string Times(IEnumerable<int> ticks)
        {
            int[] some = [.. ticks.Where(t => t > 0).Order()];
            return some.Length == 0 ? "never" : $"{some[some.Length / 10] / 1200.0:F1} {some[some.Length / 2] / 1200.0:F1} {some[some.Length * 9 / 10] / 1200.0:F1}";
        }

        Row Play(string map, ulong seed)
        {
            MatchSetup plain = UsualSeats.InTurn(MatchSetup.Teams(seed, map, teams, level), seed / 4); // the start places of the game
            Country[] nato = [.. Country.All.Where(c => c.Union == Union.Nato)], soviet = [.. Country.All.Where(c => c.Union == Union.Soviet)];
            var match = new Match(UsualMatch.Of(plain) with { Players = [.. plain.Players.Select((p, at) => (at + (int)(seed % 2)) % 2 == 0 ? Of(p, nato, at) : Of(p, soviet, at))] });
            PlayerSetup Of(PlayerSetup p, Country[] own, int at) { Country one = own[(int)((seed / 2 + (ulong)at) % (ulong)own.Length)]; return p with { Country = one.Id, Bonus = one.Bonus }; }
            World world = match.World;
            (int from, int to) = (0, 0);
            bool low = false;
            for (int t = 0; to == 0; t++)
            {
                low |= world.Map.Clock.Phase(t) == TidePhase.Ebb;
                bool high = world.Map.Clock.Phase(t) == TidePhase.Flood;
                if (low && high && from == 0) from = t;
                if (from > 0 && !high) to = t;
            }
            int built = 0, launched = 0, by = -1, second = 0;
            long stood = 0, took = 0;
            while (match.Winner < 0 && world.Tick < minutes * 1200)
            {
                match.Step();
                if (built == 0 && world.Tick % 20 == 0) for (int p = 0; p < match.Players.Length; p++) if (match.PowersOf(p).Any()) built = world.Tick;
                foreach (Strike strike in match.Strikes)
                {
                    if (by < 0) { (by, launched) = (match.Setup.Players[strike.Player].Side, world.Tick); stood = Worth(); }
                    else if (second == 0 && match.Setup.Players[strike.Player].Side != by) second = world.Tick;
                }
                if (launched > 0 && world.Tick == launched + 60 * 20) took = stood - Worth();
            }
            return new Row(match.Winner, world.Tick, built, launched, by, second, Math.Max(0, took), stood, from, to);

            long Worth() => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Kind[i] == Mover.Fixed && world.Player[i] < match.Players.Length && match.Setup.Players[world.Player[i]].Side != by).Sum(i => (long)world.TypeOf(i).Cost);
        }
    }
}
