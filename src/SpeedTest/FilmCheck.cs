using System.Diagnostics;
using TidebreakWars.Film;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

/// <summary>Plays a match, looks for the moments of its film, and prints the plan. With out=FILE the tape is kept, for pictures: tools/film.sh.</summary>
internal static class FilmCheck
{
    public static int Run(string teams, string map, int minutes, BotLevel level, ulong seed, SeaSpeed sea, string[] args)
    {
        string? Option(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        MatchSetup setup = Option("mission") is { } mission ? MissionPlan.Find(mission)!.Setup(level, BotLevel.Medium)
            : args.Contains("survival") ? MatchSetup.Survive(seed, map, level, BotLevel.Hard)
            : MatchSetup.Teams(seed, map, teams, level, mode: args.Contains("vents") ? MatchMode.Vents : MatchMode.Bases) with { Landmarks = args.Contains("places"), Harbour = args.Contains("harbour"), Boons = args.Contains("powers"), Giants = !args.Contains("nogiants") };
        if (Option("first") is { } own) setup.Players[0] = setup.Players[0] with { Computer = Enum.Parse<BotLevel>(own, true) };
        if (Option("mission") == null)
        {
            string[] countries = (Option("countries") ?? "egypt,russia,usa,iran,france,china,germany,north-korea").Split(',');
            setup = setup.With([.. setup.Players.Select((_, n) => countries[n % countries.Length])]);
        }
        setup = setup with { Sea = sea, Hour = Enum.Parse<DayChoice>(Option("hour") ?? "Day", true), Weather = Enum.Parse<WeatherChoice>(Option("weather") ?? "None", true) };
        var match = new Match(setup);
        MissionPilot? pilot = setup.Mission != null ? new MissionPilot(match) : null;
        match.World.KeepEvents = true;
        var chronicle = new Chronicle();
        long start = Stopwatch.GetTimestamp();
        while (match.Winner < 0 && match.World.Tick < minutes * Chronicle.Minute)
        {
            chronicle.Print(match);
            match.World.Events.Clear();
            pilot?.Think();
            if (match.Survival is { Won: true }) match.Give(new Command(0, OrderKind.EndSurvival, -1, -1, [])); // as a player who has seen enough
            match.Step();
            chronicle.Note(match);
        }
        Tape tape = Tape.Of(match, chronicle);
        Console.WriteLine($"{teams} on {map}, seed {seed}: {tape.Ticks / 1200.0:F1} min, winner {match.Winner}, played in {Stopwatch.GetElapsedTime(start).TotalSeconds:F0} s{(match.Strikes.Any(s => s.Power.Nuclear && match.World.Tick >= s.Start + s.Power.Warning) ? ", with a nuclear strike in the end" : "")}");
        if (Option("out") is { } file)
        {
            ReplayHead head = ReplayHead.Of(match, 0, match.Winner < 0 ? ReplayResult.Left : match.Winner == match.World.SideOf(0) ? ReplayResult.Won : ReplayResult.Lost) with { Match = $"film-{seed}", Played = DateTime.UtcNow, Game = "0", Build = Option("build") ?? ReplayFile.Build };
            File.WriteAllBytes(file, ReplayFile.Pack(head, tape));
        }
        start = Stopwatch.GetTimestamp();
        var scout = new Scout();
        double watched = 0;
        using var timeline = new Timeline(tape, watch: m => { long now = Stopwatch.GetTimestamp(); scout.Note(m); watched += Stopwatch.GetElapsedTime(now).TotalSeconds; });
        while (!timeline.Done) Thread.Sleep(5);
        double again = Stopwatch.GetElapsedTime(start).TotalSeconds;
        start = Stopwatch.GetTimestamp();
        Script script = Editor.Cut(scout);
        Console.WriteLine($"  Watched again in {again:F1} s, of which the scout took {watched:F2} s. The plan took {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms. {scout.Losses.Count} losses, {timeline.Wrong}");
        Print(script, match.World.Types);
        return timeline.Wrong == null ? 0 : 1;
    }

    private static void Print(Script script, Catalogue types)
    {
        Console.WriteLine($"  The film: {script.Name}");
        for (int n = 0; n < script.Scenes.Length; n++)
        {
            Scene one = script.Scenes[n];
            Console.WriteLine($"    {one.Tick / 1200}:{one.Tick / 20 % 60:00} {one.Kind,-10} worth {one.Worth,6}  side {one.Side,2} at {one.X / 1000},{one.Y / 1000}{(one.Weapon >= 0 ? " " + types[one.Weapon].Name : "")}{(one.Turn ? " (the turn)" : "")}{(n == script.Climax ? " <- the great moment" : "")}");
        }
    }
}
