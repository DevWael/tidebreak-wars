namespace TidebreakWars.Rules;

/// <summary>What became of an order that the pilot of the missions has played, without drawing. Nothing is offered that it could not win.</summary>
/// <param name="Why">The event by which it was lost, or "".</param>
/// <param name="Gap">The longest time in seconds without a shot near the player, a new goal, help, words or another sea.</param>
public sealed record OrderTrial(bool Won, string Why, int Seconds, int Lost, int Fell, int Drowned, int Gap, string GapIn = "")
{
    private const int Longest = 60 * 60 * Tide.TicksPerSecond;

    /// <summary>Plays it to its end. Some seconds of work: never on the thread that draws.</summary>
    /// <param name="each">Asked before each second of the match: false breaks it off, and then there is no result.</param>
    public static OrderTrial Play(MissionPlan plan, int skill = 100, Func<bool>? each = null)
    {
        BotLevel level = new OrderCode(0, plan.Order!.Hard).Level;
        var match = new Match(plan.Setup(level, plan.Players[0].Base ? level : null));
        MissionPilot[] pilots = plan.IsTwo ? [new(match, skill), new(match, skill, (byte)plan.Friend)] : [new(match, skill)];
        World world = match.World;
        world.KeepEvents = true;
        int last = 0, gap = 0;
        string slow = "";
        TidePhase sea = TidePhase.Ebb;
        while (match.Winner < 0 && world.Tick < Longest)
        {
            if (world.Tick % Tide.TicksPerSecond == 0)
            {
                if (each?.Invoke() == false) return new(false, "broken off", 0, 0, 0, 0, 0);
                TidePhase now = world.Map.Clock.Phase(world.Tick);
                if (now != sea) (sea, last) = (now, world.Tick);
                if (Enumerable.Range(0, world.Count).Any(i => world.Alive[i] && world.Player[i] == 0 && world.IsFighting(i))) last = world.Tick;
            }
            foreach (MissionPilot pilot in pilots) pilot.Think();
            match.Step();
            foreach (Event e in world.Events) if (e.Kind is EventKind.GoalGiven or EventKind.GoalDone or EventKind.MissionSaid) last = world.Tick;
            world.Events.Clear();
            if (world.Tick - last > gap) (gap, slow) = (world.Tick - last, match.Mission!.Goal >= 0 ? plan.Goals[match.Mission.Goal].Id : "no goal");
        }
        string why = match.Winner == 0 ? "" : match.Winner < 0 ? "not over" : match.Mission!.LostBy >= 0 ? plan.Events[match.Mission.LostBy].Id : "nobody left";
        return new(match.Winner == 0, why, world.Tick / Tide.TicksPerSecond, world.LostInBattle[0] + world.LostToWater[0], world.LostInBattle[1], world.LostToWater[1], gap / Tide.TicksPerSecond, slow);
    }
}
