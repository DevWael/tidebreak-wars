using TidebreakWars.Rules;


/// <summary>Plays missions with the pilot of the tests and tells what happens: missions [id] [level] [skill=50] [friend=50] [story] [trace] [file=PLAN.json]. file: a plan that is not built in yet. luck=N: with that file, other dice. two: all missions for two. nolift: ships reach no further at high water. friend: how much of his army the second person uses, as skill for the first. trace: where everybody is, every ten seconds.</summary>
internal static class Missions
{
    public static void Run(string[] words)
    {
        int skill = words.FirstOrDefault(w => w.StartsWith("skill="))?[6..] is { } share ? int.Parse(share) : 100;
        int friend = words.FirstOrDefault(w => w.StartsWith("friend="))?[7..] is { } part ? int.Parse(part) : skill;
        BotLevel[] levels = words.Select(w => Enum.TryParse(w, true, out BotLevel level) && !int.TryParse(w, out _) ? level : (BotLevel?)null).OfType<BotLevel>().ToArray() is { Length: > 0 } some ? some : Enum.GetValues<BotLevel>();
        string[] files = [.. words.Where(w => w.StartsWith("file=")).Select(w => w[5..])];
        foreach (MissionPlan plan in files.Length > 0 ? files.Select(f => Trial(f) is var trial && words.FirstOrDefault(w => w.StartsWith("luck="))?[5..] is { } luck ? Lucky(trial, int.Parse(luck)) : trial) : words.Contains("two") ? MissionPlan.Two : MissionPlan.All.Concat(MissionPlan.Two.Where(m => words.Contains(m.Id))).Where(m => words.Contains(m.Id) || !words.Any(w => MissionPlan.Find(w) != null)))
            foreach (BotLevel level in levels) Play(plan, level, skill, friend, words.Contains("story"), words.Contains("trace"));
    }

    // luck=N: other dice than the file wants. Pilots of 96 to 99% often lead the same army, and then six of them are one.
    private static MissionPlan Lucky(MissionPlan plan, int luck)
    {
        MissionPlan.Extra.Remove(plan);
        plan = plan with { Seed = plan.Seed + 1000 * luck };
        MissionPlan.Extra.Add(plan);
        return plan;
    }

    // The match looks for its plan by the id, so this one gets an id of its own.
    internal static MissionPlan Trial(string file)
    {
        string text = File.ReadAllText(file);
        MissionPlan plan = text.Contains("\"friend\":") ? MissionPlan.ReadTwo(text) : MissionPlan.Read(text);
        plan = plan with { Id = "trial-" + plan.Id };
        MissionPlan.Extra.Add(plan);
        return plan;
    }

    private static void Play(MissionPlan plan, BotLevel level, int skill, int friend, bool story, bool trace)
    {
        var match = new Match(plan.Setup(level, plan.Players[0].Base && skill > 0 ? level : null));
        MissionPilot[] pilots = plan.IsTwo ? [new(match, skill), new(match, friend, (byte)plan.Friend)] : [new(match, skill)];
        World world = match.World;
        if (Environment.GetCommandLineArgs().Contains("nolift")) world.Unlifted = ~0; // as if high water did nothing for the guns of ships
        world.KeepEvents = true;
        string Now() => $"{world.Tick / 1200}:{world.Tick / 20 % 60:00} {world.Map.Clock.Phase(world.Tick)}";
        string Armies() => string.Join("  ", Enumerable.Range(0, match.Players.Length).Select(p => $"{p}: {match.ArmySize(p)}"));
        string Giants() => string.Concat(world.Giants.Select(g => world.SlotOf(g.Unit)).Where(i => i >= 0).Select(i => $"  {world.TypeOf(i).Id} of {world.Player[i]} at {world.X[i] / 1000},{world.Y[i] / 1000} {world.Health[i] / world.TypeOf(i).Health}%"));
        long worst = 0, all = 0;
        while (match.Winner < 0 && world.Tick < 60 * 1200)
        {
            foreach (MissionPilot pilot in pilots) pilot.Think();
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            match.Step();
            long took = System.Diagnostics.Stopwatch.GetTimestamp() - start;
            (worst, all) = (Math.Max(worst, took), all + took);
            foreach (Event e in world.Events)
                if (!story) break;
                else if (e.Kind == EventKind.MissionSaid) Console.WriteLine($"  {Now()}  {plan.Events[e.Unit].Do[e.Other].Say}: {plan.Events[e.Unit].Do[e.Other].Text}");
                else if (e.Kind is EventKind.GoalGiven or EventKind.GoalDone) Console.WriteLine($"  {Now()}  {(e.Kind == EventKind.GoalDone ? "DONE" : "GOAL")}{(e.Other > 0 ? $" {e.Other}" : "")} {plan.Goals[e.Unit].Text}   [{Armies()}]");
            world.Events.Clear();
            if (trace && world.Tick % 200 == 0)
                Console.WriteLine($"    {Now()} mines {world.Mines.Count(m => m.IsKnownTo(0))}/{world.Mines.Count}  " + string.Join("  ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && !world.IsAboard(i) && world.Kind[i] != Mover.Fixed)
                    .GroupBy(i => (Player: world.Player[i], world.TypeOf(i).Id)).Select(g => $"{g.Key.Player} {g.Key.Id} " + string.Join(" ", g.Select(i => $"{world.X[i] / 1000},{world.Y[i] / 1000}" + (world.TypeOf(i).Seats > 0 ? $"({world.PassengersOf(i).Count})" : ""))))));
            if (story && world.Tick % 600 == 0) Console.WriteLine($"  {Now()}  [{Armies()}] money {match.Players[0].Money}{Giants()}");
        }
        double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        Console.WriteLine($"{plan.Title}, {level}, skill {skill}{(plan.IsTwo ? $"+{friend}" : "")}: {(match.Winner == 0 ? "won" : match.Winner < 0 ? "NOT OVER" : $"lost: {(match.Mission!.LostBy >= 0 ? plan.Events[match.Mission.LostBy].Id : "nobody left")}")} after {Now()}  lost {world.LostInBattle[0]} and {world.LostInBattle[1]}, sea {world.LostToWater[0]} and {world.LostToWater[1]}, print {match.Fingerprint():x16}, tick {all * ms / Math.Max(1, world.Tick):F2} ms, worst {worst * ms:F0}");
    }
}
