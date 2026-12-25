using TidebreakWars.Record;
using TidebreakWars.Rules;

/// <summary>
/// Plays whole matches of two computers and counts for how many winners each condition of a medal was true, as if a person had
/// played them. A medal that no computer ever gets is not impossible, but then something else has to show that it is not.
/// </summary>
internal static class MedalCheck
{
    /// <param name="only">Matches with bases or for vents, or all when empty.</param>
    public static int All(int count, ulong from, string map, string only, BotLevel level, ParallelOptions parallel)
    {
        BotLevel[] enemies = [BotLevel.Medium, BotLevel.Hard, BotLevel.Admiral];
        var played = new PlayedMatch?[enemies.Length * count * 2];
        Parallel.For(0, played.Length, parallel, n =>
        {
            (int e, int m, bool bases) = (n / 2 % enemies.Length, n / 2 / enemies.Length, n % 2 == 0);
            if (only != "" && bases != (only == "bases")) return;
            ulong seed = from + (ulong)m;
            byte me = (byte)(m % 2);
            string[] countries = [.. Country.All.Select(c => c.Id)];
            var levels = new BotLevel[2];
            (levels[me], levels[1 - me]) = (level, enemies[e]);
            MatchSetup setup = (bases ? MatchSetup.Bases(seed, levels[0], levels[1]) : MatchSetup.Duel(seed, levels[0], levels[1])) with { Map = map };
            var match = new Match(setup.With(countries[m % countries.Length], countries[(m * 3 + 5) % countries.Length]));
            match.World.KeepEvents = true;
            var witness = new Witness(me);
            while (match.Winner < 0 && match.World.Tick < 60 * 60 * Tide.TicksPerSecond) { match.World.Events.Clear(); match.Step(); witness.Note(match); }
            if (match.Winner >= 0) played[n] = PlayedMatch.Of(match, me, [], DateTime.UnixEpoch.AddHours(n), "", 0, witness.Deeds);
        });
        PlayedMatch[] all = [.. played.OfType<PlayedMatch>()];
        Console.WriteLine($"{all.Length} matches on {map}, a computer on {level} as the player: {all.Count(m => m.Won)} won");
        foreach (var group in all.GroupBy(m => (m.Kind, m.Level)))
            Console.WriteLine($"  {group.Key.Kind} against {group.Key.Level}: {group.Count(m => m.Won)} of {group.Count()} won, {group.Min(m => m.Seconds) / 60:F1} to {group.Max(m => m.Seconds) / 60:F1} minutes");
        foreach (Medal medal in Medal.All)
        {
            // Each match alone, and all of them together for what takes more than one.
            PlayedMatch? first = all.FirstOrDefault(m => Medal.Count([m]).Single(s => s.Medal == medal).Won != null);
            int alone = all.Count(m => Medal.Count([m]).Single(s => s.Medal == medal).Won != null);
            MedalState state = Medal.Count(all).Single(s => s.Medal == medal);
            Console.WriteLine($"  {medal.Rank,-6} {medal.Id,-20} {alone,4} matches  {(state.Won != null ? "won" : $"{state.Progress} of {medal.Goal} {state.Closest}")}{(first == null ? "" : $"  first: {first.Kind} seed {first.Seed}, {first.Level}, as player {first.Me}, {first.Seconds / 60:F1} minutes")}");
        }
        PlayedMatch[] won = [.. all.Where(m => m.Won)];
        foreach ((string name, Func<PlayedMatch, int> fact) in (ReadOnlySpan<(string, Func<PlayedMatch, int>)>)[
            ("ebb vents", m => m.Deeds!.EbbVents), ("flood vents", m => m.Deeds!.FloodVents), ("ebb kills", m => m.Deeds!.EbbKills), ("flood kills", m => m.Deeds!.FloodKills), ("held flood", m => m.Deeds!.HeldFlood),
            ("flood raid", m => m.Deeds!.FloodRaid), ("at sea", m => m.Deeds!.AtSea), ("wrecks", m => m.Deeds!.Wrecks), ("top rank", m => m.Deeds!.TopRank), ("captured", m => m.Deeds!.Captured), ("buildings lost", m => m.Deeds!.BuildingsLost),
            ("behind", m => m.Deeds!.Behind), ("strikes", m => m.Deeds!.Strikes), ("enemy strikes", m => m.Deeds!.EnemyStrikes), ("lost to sea", m => m.OwnTeam.LostToSea), ("theirs to sea", m => (int)m.TheirsToSea), ("their points", m => m.Teams[1 - m.Own.Team].Points)])
            foreach (var kind in won.GroupBy(m => m.Kind))
            {
                int[] sorted = [.. kind.Select(fact).Order()];
                Console.WriteLine($"  winners, {kind.Key}: {name,-14} least {sorted[0]}, a quarter {sorted[sorted.Length / 4]}, half {sorted[sorted.Length / 2]}, three quarters {sorted[sorted.Length * 3 / 4]}, nine tenths {sorted[sorted.Length * 9 / 10]}, most {sorted[^1]}");
            }
        return 0;
    }
}
