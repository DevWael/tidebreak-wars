using TidebreakWars.Rules;

/// <summary>Plays the sharp battles with the pilots of the tests: sharp [id...] [Trick|Plain|Nothing] [sea=Slow] [story] [late=10] [trace=5] [file=PLAN.json] [nolift]. trace: where everybody is, every so many seconds.</summary>
internal static class Sharp
{
    public static void Run(string[] words)
    {
        SharpWay[] ways = [.. words.Where(w => Enum.TryParse(w, true, out SharpWay _)).Select(w => Enum.Parse<SharpWay>(w, true))];
        if (ways.Length == 0) ways = Enum.GetValues<SharpWay>();
        // Program takes this word away from all modes, so it is read from the command line.
        SeaSpeed? sea = Environment.GetCommandLineArgs().FirstOrDefault(w => w.StartsWith("sea=")) is { } said ? Enum.Parse<SeaSpeed>(said[4..], true) : null;
        int late = words.FirstOrDefault(w => w.StartsWith("late=")) is { } waits ? int.Parse(waits[5..]) : 0;
        int trace = words.FirstOrDefault(w => w.StartsWith("trace=")) is { } each ? int.Parse(each[6..]) : 0;
        MissionPlan[] plans = [.. MissionPlan.Sharp.Where(m => words.Contains(m.Id) || !words.Any(w => MissionPlan.Find(w) != null))];
        string[] told = new string[plans.Length * ways.Length];
        // Side by side when nobody wants to read a story.
        Parallel.For(0, told.Length, new ParallelOptions { MaxDegreeOfParallelism = words.Contains("story") || trace > 0 ? 1 : 3 }, n => told[n] = Play(plans[n / ways.Length], ways[n % ways.Length], sea, words.Contains("story"), trace, late));
        foreach (string line in told) Console.WriteLine(line);
    }

    private static string Play(MissionPlan plan, SharpWay way, SeaSpeed? sea, bool story, int trace, int late)
    {
        MatchSetup setup = plan.Setup(BotLevel.Medium);
        var match = new Match(sea is { } speed ? setup with { Sea = speed } : setup);
        var pilot = new SharpPilot(match, way, late);
        World world = match.World;
        if (Environment.GetCommandLineArgs().Contains("nolift")) world.Unlifted = ~0; // as if high water did nothing for the guns of ships
        world.KeepEvents = true;
        string Now() => $"{world.Tick / 1200}:{world.Tick / 20 % 60:00} {world.Map.Clock.Phase(world.Tick)}";
        while (match.Winner < 0 && world.Tick < 40 * 1200)
        {
            pilot.Think();
            match.Step();
            if (story)
                foreach (Event e in world.Events)
                    if (e.Kind is EventKind.Destroyed or EventKind.Drowned) Console.WriteLine($"  {Now()}  {e.Kind} {world.TypeOf(e.Unit).Id} of {world.Player[e.Unit]} at {world.X[e.Unit] / 1000},{world.Y[e.Unit] / 1000}");
                    else if (e.Kind is EventKind.GoalGiven or EventKind.GoalDone) Console.WriteLine($"  {Now()}  {e.Kind} {plan.Goals[e.Unit].Text}");
                    else if (e.Kind is EventKind.Captured or EventKind.Hacked or EventKind.BridgeDown or EventKind.MineHit or EventKind.GiantPart or EventKind.GiantWakes or EventKind.GiantFalls) Console.WriteLine($"  {Now()}  {e.Kind}");
            world.Events.Clear();
            if (trace > 0 && world.Tick % (trace * 20) == 0)
                Console.WriteLine($"    {Now()}  " + string.Join("  ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && !world.IsAboard(i))
                    .GroupBy(i => (Player: world.Player[i], world.TypeOf(i).Id)).Select(g => $"{g.Key.Player} {g.Key.Id} " + string.Join(" ", g.Select(i => $"{world.X[i] / 1000},{world.Y[i] / 1000}:{world.Health[i] / world.TypeOf(i).Health}")))));
        }
        string stars = string.Concat(Enumerable.Range(0, 3).Select(n => (match.Stars >> n & 1) != 0 ? '*' : '-'));
        return $"{plan.Id,-10} {match.Setup.Sea,-8} {way,-8} {stars}  {(match.Winner == 0 ? "won" : match.Winner < 0 ? "NOT OVER" : $"lost: {(match.Mission!.LostBy >= 0 ? plan.Events[match.Mission.LostBy].Id : "nobody left")}")} after {Now()}  "
            + string.Join(", ", plan.Stars!.Select(s => $"{s.Text}: {match.CountOf(s.Count, s.Of)}")) + $"  lost {match.CountOf(MissionCount.Lost, null)}, they {world.LostInBattle[1]} + sea {world.LostToWater[1]}, shots {world.Fired[0]}";
    }
}
