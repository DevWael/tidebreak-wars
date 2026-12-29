namespace TidebreakWars.Rules;

// A mission for two persons: docs/missions-together.md. Each has a goal, the same or one of his own, and both are "own" for the
// file of the mission. Everything else is the mission for one: Match.Missions.cs.
public sealed partial class Match
{
    // Who leads the army of a person that is away. The computers of the other matches build a base and know nothing of a goal.
    private readonly List<MissionPilot> _pilots = [];

    /// <summary>A mission that two persons play together.</summary>
    public bool IsForTwo => Mission != null && MissionPlan!.IsTwo;

    /// <summary>What a player has to do now, as a number in the plan, or -1.</summary>
    public int GoalOf(int player) => Mission is not { } mission ? -1 : IsForTwo && player == MissionPlan!.Friend ? mission.Second : mission.Goal;

    /// <summary>The other person of a mission for two, or -1.</summary>
    public int FriendOf(int player) => !IsForTwo ? -1 : player == 0 ? MissionPlan!.Friend : 0;

    private int SinceOf(MissionGoal goal) => Mission is { Second: >= 0 } mission && MissionPlan!.Goals[mission.Second] == goal && (mission.Goal < 0 || MissionPlan.Goals[mission.Goal] != goal) ? mission.SecondSince : Mission!.GoalSince;

    // As long as one of the two can go on, both do. A base is lost for both only when no base is left.
    private bool GoesOn()
    {
        int[] persons = [0, MissionPlan!.Friend];
        return persons.All(IsBaseless) ? Count("own", null, null) > 0 : persons.Any(p => !IsBaseless(p) && HasCore(p));
    }
}
