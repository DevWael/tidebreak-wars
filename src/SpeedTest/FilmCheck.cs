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
            : args.Contains("isle") ? MatchSetup.AgainstIsle(seed, TidebreakWars.NewCoast.SkerryBay.Title, level, BotLevel.Hard)
            : args.Contains("survival") ? MatchSetup.Survive(seed, map, level, BotLevel.Hard)
            : MatchSetup.Teams(seed, map, teams, level, mode: args.Contains("vents") ? MatchMode.Vents : MatchMode.Bases) with { Landmarks = args.Contains("places"), Harbour = args.Contains("harbour"), Boons = args.Contains("powers"), Giants = !args.Contains("nogiants") };
        if (Option("first") is { } own) setup.Players[0] = setup.Players[0] with { Computer = Enum.Parse<BotLevel>(own, true) };
        if (Option("mission") == null)
        {
            string[] countries = (Option("countries") ?? "egypt,russia,usa,iran,france,china,germany,north-korea").Split(',');
            setup = setup.With([.. setup.Players.Select((_, n) => countries[n % countries.Length])]);
        }
        if (Option("colours")?.Split(',') is { } colours) for (int n = 0; n < setup.Players.Length && n < colours.Length; n++) setup.Players[n] = setup.Players[n] with { Colour = int.Parse(colours[n]) };
        setup = setup with { Sea = setup.Isle ? SeaSpeed.Normal : sea, Hour = Enum.Parse<DayChoice>(Option("hour") ?? "Day", true), Weather = Enum.Parse<WeatherChoice>(Option("weather") ?? "None", true) };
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
        using var timeline = new Timeline(tape, watch: m => { long now = Stopwatch.GetTimestamp(); scout.Note(m); if (args.Contains("sights")) Look(m); if (args.Contains("moments")) Moments.Look(m); watched += Stopwatch.GetElapsedTime(now).TotalSeconds; });
        while (!timeline.Done) Thread.Sleep(5);
        double again = Stopwatch.GetElapsedTime(start).TotalSeconds;
        start = Stopwatch.GetTimestamp();
        Script script = Editor.Cut(scout);
        Console.WriteLine($"  Watched again in {again:F1} s, of which the scout took {watched:F2} s. The plan took {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F0} ms. {scout.Losses.Count} losses, {timeline.Wrong}");
        Print(script, match.World.Types);
        if (args.Contains("moments")) Moments.Print();
        if (args.Contains("sights")) PrintSights(match.World.Map);
        if (args.Contains("sights")) foreach (Spell spell in match.World.Sky.Spells.Where(w => w.From < tape.Ticks)) Console.WriteLine($"    {spell.Kind} from tick {spell.From} to {spell.Until}");
        return timeline.Wrong == null ? 0 : 1;
    }

    private static readonly Dictionary<(string What, int Time, int X, int Y), int> _sights = [];
    private static readonly List<(int Tick, int X, int Y)> _shots = [];
    private static readonly List<(int Tick, int Slot, string Name, int X, int Y)> _sails = [];

    /// <summary>What is worth a calm look: soldiers on ropes, ships that fire together or sail in peace, giants that walk. For tools/home_film.sh.</summary>
    private static void Look(Match match)
    {
        World world = match.World;
        void Count(string what, int unit, int size) { var key = (what, world.Tick / 100, world.X[unit] / 1000 / size, world.Y[unit] / 1000 / size); _sights[key] = _sights.GetValueOrDefault(key) + 1; }
        foreach (Event one in world.Events)
        {
            if (one.Kind is EventKind.Shot or EventKind.Miss or EventKind.GroundShot && one.Unit >= 0 && one.Unit < world.X.Length) _shots.Add((world.Tick, world.X[one.Unit] / 1000, world.Y[one.Unit] / 1000));
            if (one.Kind == EventKind.WentOut && one.Other >= 0 && world.Kind[one.Other] == Mover.Air && world.TypeOf(one.Unit).Mover == Mover.Foot) Count("ropes", one.Unit, 40);
            if (one.Kind == EventKind.Shot && world.Kind[one.Unit] == Mover.Ship) Count("fleet", one.Unit, 100);
        }
        if (world.Tick % 20 == 0) for (int n = 0; n < world.Count; n++) if (world.Alive[n] && world.Kind[n] == Mover.Ship && world.IsMoving(n)) _sails.Add((world.Tick, n, world.TypeOf(n).Name, world.X[n] / 1000, world.Y[n] / 1000));
        if (world.Tick % 100 == 0) foreach (Giant giant in world.Giants) if (!giant.Falls && world.SlotOf(giant.Unit) is >= 0 and var slot && world.IsMoving(slot)) Count("giant", slot, 40);
    }

    private static void PrintSights(Map map)
    {
        // Ships that sail for 10 seconds while nobody shoots within 350 m of them.
        var peace = new List<(int Tick, string Name, int X, int Y, int ToX, int ToY, int Company)>();
        foreach (var way in _sails.GroupBy(s => s.Slot))
        {
            var at = way.GroupBy(s => s.Tick).ToDictionary(g => g.Key, g => g.First());
            int until = 0;
            foreach (int tick in at.Keys.Order())
            {
                if (tick < until || !Enumerable.Range(0, 11).All(n => at.ContainsKey(tick + n * 20))) continue;
                var (from, to) = (at[tick], at[tick + 200]);
                if (_shots.Any(s => s.Tick > tick - 80 && s.Tick < tick + 220 && Math.Abs(s.X - from.X) < 350 && Math.Abs(s.Y - from.Y) < 350)) continue;
                peace.Add((tick, from.Name, from.X, from.Y, to.X, to.Y, _sails.Count(s => s.Tick == tick && Math.Abs(s.X - from.X) < 120 && Math.Abs(s.Y - from.Y) < 120)));
                until = tick + 300;
            }
        }
        foreach (var one in peace.OrderByDescending(p => p.Company).ThenBy(p => p.Tick).Take(40)) Console.WriteLine($"    sails in peace: {one.Name}, {one.Company} together, tick {one.Tick}, from {one.X},{one.Y} to {one.ToX},{one.ToY}");
        // Villages: how many houses, and how much sea there is around them at high water.
        foreach (var village in map.Houses.Where(h => !h.IsWall).GroupBy(h => (h.X / 90_000, h.Y / 90_000)).OrderByDescending(v => v.Count()).Take(14))
        {
            int x = (int)village.Average(h => h.X), y = (int)village.Average(h => h.Y), wet = 0;
            for (int n = 0; n < 400; n++) { int px = x + (n % 20 - 10) * 9000, py = y + (n / 20 - 10) * 9000; if (px > 0 && py > 0 && px < map.Width * 2000 && map.CellAt(px, py) is var cell && cell >= 0 && cell < map.Ground.Length && map.Ground[cell] < Tide.FloodLevel - 500) wet++; }
            Console.WriteLine($"    village of {village.Count()} houses at {x / 1000},{y / 1000}, {wet / 4}% sea");
        }
        foreach (var group in _sights.GroupBy(s => s.Key.What))
            foreach (((string what, int time, int x, int y), int count) in group.OrderByDescending(s => s.Value).Take(12))
            { int size = what == "fleet" ? 100 : 40; Console.WriteLine($"    {what} {count} at tick {time * 100} ({time / 12}:{time * 5 % 60:D2}), {x * size + size / 2},{y * size + size / 2}"); }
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
