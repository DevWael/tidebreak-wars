using System.Diagnostics;
using System.Text.Json;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>
/// Reads the tapes of a folder and writes what the story of each match says, for tools/story_sheet.py: whether the turning point is the
/// right one can only be judged by looking. "story FOLDER [threads=3] [back]". The tapes come from "film ... out=FILE".
/// </summary>
internal static class StoryCheck
{
    public static int Run(string folder, ParallelOptions parallel, bool back)
    {
        string[] files = [.. Directory.GetFiles(folder, "*.tidereplay").Order()];
        Parallel.ForEach(files, parallel, file =>
        {
            (SaveTrouble trouble, ReplayHead? head, Tape? tape) = ReplayFile.Open(File.ReadAllBytes(file), ReplayFile.Front(new MemoryStream(File.ReadAllBytes(file))).Head?.Build ?? "");
            if (tape == null) { Console.WriteLine($"{file}: {trouble}"); return; }
            (Match match, Story story, Chart chart, double took, double noted) = Watch(tape);
            Chart.Fight[] fights = chart.Fights();
            long[][] strength = story.Strength, worth = chart.Worth(strength, [.. tape.Setup.Players.Select(p => (byte)p.Side)]);
            int ahead = match.Winner;
            Tipping.Point? point = chart.Points is { Length: > 0 } race ? Tipping.InRace(race, chart.Vents, v => (match.World.Map.Vents[v].X, match.World.Map.Vents[v].Y), ahead) : Tipping.Find(worth, fights, chart.Blows, ahead);
            Chart.Push[] pushes = chart.Pushes(fights);
            Console.WriteLine($"{Path.GetFileName(file)} {tape.Setup.Map}, {tape.Ticks / 1200.0:F1} min, winner {match.Winner}, turned at {(point is { } p ? $"{p.Tick / 1200.0:F1} min ({p.Kind})" : "-")}, {fights.Length} fights, {pushes.Length} attacks, {chart.Houses.Length} buildings; played in {took:F1} s, of which the chart took {noted:F2} s");
            if (back) PlayOn(tape, head!.Me);
            File.WriteAllText(file + ".json", JsonSerializer.Serialize(new
            {
                name = Path.GetFileNameWithoutExtension(file), map = tape.Setup.Map, ticks = tape.Ticks, winner = match.Winner, sides = worth[0].Length, worth,
                point = point is { } q ? new { q.Tick, q.From, q.Until, q.X, q.Y } : null,
                fights = fights.Where(f => f.All >= 1500).Select(f => new { f.From, f.Until, f.X, f.Y, f.Lost }),
                blows = chart.Blows.Select(b => new { b.Start, b.Hits, b.Side }),
                turns = story.Turns().Select(t => new { t.Tick, Kind = t.Kind.ToString(), t.Side }),
                money = chart.Money, every = chart.Every,
            }));
        });
        return 0;
    }

    /// <summary>What it costs to be able to play on from every moment.</summary>
    private static void PlayOn(Tape tape, int me)
    {
        long start = Stopwatch.GetTimestamp();
        using var comeback = new Comeback(tape, tape.Setup.Players[me].Side);
        while (!comeback.Done) Thread.Sleep(20);
        double all = Stopwatch.GetElapsedTime(start).TotalSeconds;
        start = Stopwatch.GetTimestamp();
        comeback.At(Math.Max(0, comeback.Proven - 1));
        Console.WriteLine($"    to play on: proven to {comeback.Proven / 1200.0:F1} min in {all:F1} s ({comeback.Wrong ?? "no difference"}), {comeback.Memory / 1048576.0:F0} MB, the way to a moment {Stopwatch.GetElapsedTime(start).TotalSeconds:F1} s");
    }

    internal static (Match Match, Story Story, Chart Chart, double Took, double Noted) Watch(Tape tape, int eyes = -1)
    {
        (MatchState state, Projector projector) = Projector.Begin(tape);
        Match match = state.Match;
        match.World.KeepEvents = true;
        var story = new Story();
        var chart = new Chart(eyes);
        long start = Stopwatch.GetTimestamp(), noted = 0;
        while (match.World.Tick < tape.Ticks)
        {
            int tick = match.World.Tick;
            projector.Step(match);
            if (match.World.Tick == tick) break;
            story.Note(match);
            long now = Stopwatch.GetTimestamp();
            chart.Note(match);
            noted += Stopwatch.GetTimestamp() - now;
            match.World.Events.Clear();
        }
        return (match, story, chart, Stopwatch.GetElapsedTime(start).TotalSeconds, noted / (double)Stopwatch.Frequency);
    }
}
