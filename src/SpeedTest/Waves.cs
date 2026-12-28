using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Survival with a computer in the place of the player: how far each level gets, what ends the waves, and how long a tick takes.</summary>
internal static class Waves
{
    public static int Show(string map, int matches, BotLevel waves, BotLevel player, BotLevel? friend, int people, bool rich, bool places, bool story, int most, ulong from, SeaSpeed sea, ParallelOptions parallel)
    {
        var results = new string[matches];
        var reached = new int[matches];
        Parallel.For(0, matches, story ? new ParallelOptions { MaxDegreeOfParallelism = 1 } : parallel, n => (reached[n], results[n]) = Play((people > 1 ? MatchSetup.SurviveTogether(from + (ulong)n, map, waves, new BotLevel?[people]) with { Giants = true } : MatchSetup.Survive(from + (ulong)n, map, waves, player, friend)) with { UnlimitedMoney = rich, Sea = sea, Landmarks = places }, player, most, story));
        foreach (string line in results) Console.WriteLine(line);
        Console.WriteLine($"{map}, waves {waves}, player {player}{(people > 1 ? $" x{people}" : "")}{(friend is { } ally ? $" with {ally}" : "")}{(rich ? ", unlimited money" : "")}{(places ? ", places" : "")}: waves survived {string.Join(" ", reached.Order())}, middle {reached.Order().ElementAt(matches / 2)}, won {reached.Count(r => r >= Survival.Goal)} of {matches}");
        return 0;
    }

    private static (int, string) Play(MatchSetup setup, BotLevel player, int most, bool story)
    {
        var match = new Match(setup);
        for (int p = 0; setup.Shared && p < setup.Players.Length - 1; p++) match.StandIn((byte)p, player); // computers in the places of persons
        var falls = new List<string>();
        World world = match.World;
        world.KeepEvents = true;
        Survival waves = match.Survival!;
        int began = 0, late = 0, withdrew = 0, blown = 0, came = 0, touched = 0, contact = -1;
        var times = new List<double>();
        double planned = 0;
        while (match.Winner < 0 && waves.Survived < most)
        {
            bool plans = !waves.Fights && waves.Groups.Count == 0 || waves.Fights && world.Tick % 40 == 0 || !waves.Fights && world.Tick >= waves.Until;
            int wave = waves.Wave;
            bool fought = waves.Fights;
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (story && times[^1] > 150) Console.WriteLine($"{world.Tick / 1200.0,5:F1} min  a slow tick {world.Tick}: {times[^1]:F0} ms, wave {wave} {(fought ? "fights" : "break")}{(waves.Wave != wave ? ", over" : waves.Fights != fought ? ", starts" : "")}, groups {waves.Groups.Count}, units {Enumerable.Range(0, world.Count).Count(i => world.Alive[i])}, garbage {GC.CollectionCount(2)}");
            if (plans && (waves.Wave != wave || waves.Fights != fought)) planned = Math.Max(planned, times[^1]);
            foreach (Event e in world.Events)
            {
                if (e.Kind is EventKind.PlayerDown or EventKind.PlayerUp) falls.Add($"{(e.Kind == EventKind.PlayerUp ? '+' : '-')}{e.Unit}@{waves.Wave}");
                if (e.Kind == EventKind.WaveCame)
                {
                    (began, contact) = (world.Tick, -1);
                    came += e.Other;
                    if (story) Console.WriteLine($"{world.Tick / 1200.0,5:F1} min  wave {e.Unit,2} {match.TrialOf(e.Unit)} at {world.Map.Clock.Phase(world.Tick),-7} worth {match.WorthOfWave(e.Unit),6}, army {match.ArmySize(0),3}, buildings {Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Kind[i] == Mover.Fixed),3}: " +
                        string.Join("; ", waves.Groups.Select(g => $"{g.Kind} from {g.Side} against {g.Against} ({string.Join(", ", g.Units.Select(u => $"{u.Count} {world.Types[u.Type].Id} {Math.Sqrt(world.Map.Between(u.From, world.CellOf(FirstOf(match, g.Against)))) / 1000:F0} m"))}{(g.Squads is { } s ? $", {s.Count} {world.Types[s.Type].Id} on board" : "")})")));
                }
                else if (e.Kind == EventKind.WaveOver)
                {
                    if (e.Other == 0) late++;
                    if (contact >= 0) touched++;
                    if (story) Console.WriteLine($"{"",11}over after {(world.Tick - began) / 20} s, first contact after {(contact < 0 ? -1 : (contact - began) / 20)} s{(e.Other == 0 ? $", TIME UP with {waves.Left} left" : "")}");
                }
                else if (e.Kind == EventKind.Withdrew) { withdrew++; if (story) Console.WriteLine($"{"",11}{world.TypeOf(e.Unit).Id} withdrew at {world.CellOf(e.Unit) % world.Map.Width},{world.CellOf(e.Unit) / world.Map.Width}, {e.X}"); }
                else if (e.Kind == EventKind.Destroyed && e.Other == -1 && match.IsRaider(world.Player[e.Unit])) blown++;
            }
            world.Events.Clear();
            if (contact < 0 && waves.Fights && world.Tick % 20 == 0) for (int i = 0; i < world.Count; i++) if (world.Alive[i] && world.Player[i] == match.Players.Length - 1 && world.Aim[i] >= 0) { contact = world.Tick; break; }
        }
        double[] sorted = [.. times.Order()];
        return (waves.Survived, $"seed {setup.Seed}: survived {waves.Survived} waves, {world.Tick / 1200.0:F0} min; {came} units came, {withdrew} withdrew, {blown} blown up, {late} waves ran out of time, {touched} of {waves.Survived} had contact{(falls.Count > 0 ? ", falls " + string.Join(' ', falls) : "")}; ms a tick {times.Average():F2}, 99% {sorted[(int)(times.Count * 0.99)]:F1}, worst {sorted[^1]:F0}, worst when a wave is planned or starts {planned:F0}");
    }

    private static int FirstOf(Match match, int player)
    {
        for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Player[i] == player && match.World.TypeOf(i).IsCore) return i;
        return 0;
    }
}
