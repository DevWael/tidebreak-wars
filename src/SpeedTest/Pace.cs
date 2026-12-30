using TidebreakWars.Rules;

/// <summary>
/// Where a mission makes the player wait: pace [id] [level] [skill=70] [luck=N] [file=PLAN.json] [long]. The pilot of the tests plays, and for each second
/// it is asked whether the player has something to do, to decide or to see. Words alone are none of the three. A hold is a goal that only a clock ends, and
/// an army without a base stands when most of it has not gone 15 m in half a minute: then the player only looks on, however much is shot. long: each gap of 30 seconds, with the goal of that time.
/// </summary>
internal static class Pace
{
    private const int Fresh = 10;    // so many seconds something that has happened fills
    private const int Empty = 15;    // a minute with fewer full seconds than this is an empty one
    private const int Told = 30;     // gaps from this length on are listed

    public static void Run(string[] words)
    {
        int Number(string name, int other) => words.FirstOrDefault(w => w.StartsWith(name + "=")) is { } w ? int.Parse(w[(name.Length + 1)..]) : other;
        BotLevel level = words.Select(w => Enum.TryParse(w, true, out BotLevel l) && !int.TryParse(w, out _) ? l : (BotLevel?)null).FirstOrDefault(l => l != null) ?? BotLevel.Medium;
        MissionPlan[] plans = [.. words.Where(w => w.StartsWith("file=")).Select(w => Missions.Trial(w[5..]))];
        if (plans.Length == 0) plans = [.. MissionPlan.All.Concat(MissionPlan.Two).Where(p => !p.IsSharp && (words.Contains(p.Id) || !words.Any(w => MissionPlan.Find(w) != null)))];
        string[] told = new string[plans.Length];
        Parallel.For(0, plans.Length, new ParallelOptions { MaxDegreeOfParallelism = Number("at", 3) }, n => told[n] = Play(plans[n], level, Number("skill", 100), Number("luck", 0), words.Contains("long")));
        Console.WriteLine("| Mission | Id | End | Full | Empty minutes | Longest gap | at | Stands | Longest hold | After the peace |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (string line in told) Console.WriteLine(line);
    }

    private static string Play(MissionPlan plan, BotLevel level, int skill, int luck, bool isLong)
    {
        MatchSetup setup = plan.Setup(level, plan.Players[0].Base && skill > 0 ? level : null);
        var match = new Match(setup with { Seed = setup.Seed + (ulong)luck });
        MissionPilot[] pilots = plan.IsTwo ? [new(match, skill), new(match, skill, (byte)plan.Friend)] : [new(match, skill)];
        World world = match.World;
        world.KeepEvents = true;
        var full = new List<bool>();     // for each second
        var goals = new List<int>();
        var seen = new HashSet<int>();
        var stands = new List<bool>();
        var before = new Dictionary<int, (int X, int Y)>();
        int until = 0, peace = -1;
        (TidePhase tide, WeatherKind? sky) = (world.Map.Clock.Phase(0), null);
        bool Own(int i) => i >= 0 && i < world.Count && world.Player[i] == 0;
        while (match.Winner < 0 && world.Tick < 60 * 1200)
        {
            foreach (MissionPilot pilot in pilots) pilot.Think();
            match.Step();
            int second = world.Tick / Tide.TicksPerSecond;
            foreach (Event e in world.Events)
            {
                int lasts = e.Kind switch
                {
                    EventKind.Shot or EventKind.Miss when Own(e.Unit) || Own(e.Other) => 4,
                    EventKind.GroundShot when Own(e.Unit) => 4,
                    EventKind.MineHit or EventKind.MineGone or EventKind.WentIn or EventKind.Boarded or EventKind.WentOut when Own(e.Unit) => 5,
                    EventKind.Arrived when Own(e.Unit) => Fresh,
                    EventKind.Ready when e.Unit == 0 => Fresh,
                    EventKind.GoalGiven when e.Other != 2 => Fresh,
                    EventKind.GoalDone when e.Other != 2 => Fresh,
                    EventKind.VentTaken or EventKind.PlaceTaken or EventKind.GiantWakes or EventKind.GiantStrikes or EventKind.GiantFalls or EventKind.IsleTurns or EventKind.IsleHits or EventKind.BridgeDown => Fresh,
                    _ => 0,
                };
                until = Math.Max(until, world.Tick + lasts * Tide.TicksPerSecond);
            }
            world.Events.Clear();
            if (world.Tick % Tide.TicksPerSecond != 0) continue;
            if (peace < 0 && match.Mission!.Peace) peace = second;
            // A new enemy in sight, another sea, other weather: something to look at.
            bool fresh = false;
            for (int i = 0; i < world.Count; i++)
                if (world.Alive[i] && world.Team[i] == 1 && world.Kind[i] != Mover.Fixed && world.Views[0].CanSee(i)) fresh |= seen.Add(world.IdOf(i));
            TidePhase now = world.Map.Clock.Phase(world.Tick);
            WeatherKind? air = world.Sky.At(world.Tick) is { } spell ? spell.Kind : null;
            if (fresh || now != tide || air != sky) until = Math.Max(until, world.Tick + Fresh * Tide.TicksPerSecond);
            (tide, sky) = (now, air);
            full.Add(world.Tick < until);
            goals.Add(match.Mission!.Goal);
            stands.Add(stands.Count > 0 && stands[^1]);
            if (second % 30 != 0) continue;
            int[] army = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 0 && world.Kind[i] is not (Mover.Fixed or Mover.Air))];
            int still = army.Count(i => before.TryGetValue(world.IdOf(i), out var was) && Math.Abs(world.X[i] - was.X) + Math.Abs(world.Y[i] - was.Y) < 15_000);
            bool stand = !plan.Players[0].Base && still * 2 > army.Length;
            for (int s = Math.Max(0, stands.Count - 30); s < stands.Count; s++) stands[s] = stand;
            before = army.ToDictionary(world.IdOf, i => (world.X[i], world.Y[i]));
        }
        int end = peace < 0 ? full.Count : Math.Min(peace, full.Count), empty = 0, gap = 0, at = 0, longest = 0;
        for (int minute = 0; minute * 60 + 30 <= end; minute++) if (full.Skip(minute * 60).Take(Math.Min(60, end - minute * 60)).Count(f => f) < Empty) empty++;
        string gaps = "", held = "";
        int hold = 0, most = 0;
        for (int s = 0; s < end; s++)
        {
            bool holds = goals[s] >= 0 && plan.Goals[goals[s]] is { Carry: null, Money: null, Counts: null, Need: null } goal && (goal.Until != null || goal.Seconds != null);
            hold = !holds ? 0 : s > 0 && goals[s] == goals[s - 1] ? hold + 1 : 1;
            if (hold > most) (most, held) = (hold, plan.Goals[goals[s]].Text);
        }
        int stood = stands.Take(end).Count(s => s);
        for (int s = 0; s <= end; s++)
        {
            if (s < end && !full[s]) { gap++; continue; }
            if (gap > longest) (longest, at) = (gap, s - gap);
            if (gap >= Told) gaps += $"\n    {Clock(s - gap)} to {Clock(s)} ({gap} s): {(goals[s - 1] is >= 0 and var g ? plan.Goals[g].Text : "no goal")}";
            gap = 0;
        }
        return $"| {plan.Title}{(plan.IsTwo ? ", for two" : "")} | {plan.Id} | {(match.Winner == 0 ? "won" : match.Winner < 0 ? "NOT OVER" : "lost")} {Clock(full.Count)} | {full.Take(end).Count(f => f) * 100 / Math.Max(1, end)}% | {empty} of {(end + 30) / 60} | {longest} s | {Clock(at)} | {(plan.Players[0].Base ? "base" : $"{stood * 100 / Math.Max(1, end)}%")} | {Clock(most)} {held} | {full.Count - end} s |{(isLong ? gaps : "")}";
    }

    private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
}
