using System.Diagnostics;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>Whole matches with everything drawn by chance, each saved once at some moment. The loaded one has to go the same way as the one that was never saved, and be equal in every field at the end.</summary>
internal static class SaveCheck
{
    /// <param name="minutes">How long a match goes on after it was saved.</param>
    /// <param name="late">The latest minute at which it is saved.</param>
    public static int Run(int matches, int minutes, int late, int from)
    {
        string[] maps = [.. MapFile.All.Where(m => !m.Practice).Select(m => m.Title), Map.PracticeEight];
        int bad = 0;
        double slowest = 0;
        for (int n = from; n < from + matches; n++)
        {
            var dice = new Random(n);
            string map = maps[n % maps.Length];
            bool bases = dice.Next(4) > 0;
            int starts = MapFile.Plan(map).Starts.Length, players = dice.Next(starts > 2 ? 3 : 2, starts > 2 ? starts + 1 : 7), sides = Math.Min(players, dice.Next(2, starts + 1));
            var setup = new MatchSetup((ulong)dice.Next(), [.. Enumerable.Range(0, players).Select(p => new PlayerSetup((byte)(p % sides), (BotLevel)dice.Next(4), Country: Country.All[dice.Next(Country.All.Count)].Id))],
                Map: map, Mode: bases ? MatchMode.Bases : MatchMode.Vents, Sea: (SeaSpeed)dice.Next(5), MapKnown: dice.Next(2) == 0, UnlimitedMoney: dice.Next(3) == 0, Landmarks: n % 3 != 0);
            long start = Stopwatch.GetTimestamp();
            var match = new Match(setup);
            double begin = Stopwatch.GetElapsedTime(start).TotalSeconds; // a loaded match begins as a new one too
            MatchState state = MatchState.Begin(match);
            int at = dice.Next(late * 60 * Tide.TicksPerSecond);
            while (match.World.Tick < at && match.Winner < 0) match.Step();
            start = Stopwatch.GetTimestamp();
            byte[] bytes = state.Save();
            double save = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            start = Stopwatch.GetTimestamp();
            Match copy = MatchState.Load(bytes).Match;
            double load = Stopwatch.GetElapsedTime(start).TotalSeconds;
            slowest = Math.Max(slowest, load);
            string? way = MatchState.Difference(match, copy);
            int saved = match.World.Tick;
            for (int t = 0; way == null && t < minutes * 60 * Tide.TicksPerSecond && match.Winner < 0; t++)
            {
                match.Step();
                copy.Step();
                if (t % 600 == 0 && match.Fingerprint() != copy.Fingerprint()) way = $"at tick {match.World.Tick}: {MatchState.Difference(match, copy)}";
            }
            way ??= MatchState.Difference(match, copy);
            if (way != null) bad++;
            Console.WriteLine($"{(way == null ? "same" : "DIFFERENT")}  {n}: {map}, {setup.Mode}, {players} players on {sides} sides, sea {setup.Sea}, saved at {saved / 1200.0:F1} min, {match.World.Count} slots, on to {match.World.Tick / 1200.0:F1} min. Save {save:F0} ms, {bytes.Length / 1e6:F1} MB, load {load:F1} s (a new match {begin:F1} s) {way}");
        }
        Console.WriteLine($"{matches} matches, {bad} different, slowest load {slowest:F1} s");
        return bad;
    }
}
