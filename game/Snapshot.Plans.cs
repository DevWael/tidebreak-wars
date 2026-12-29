using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is drawn on the map: only what the own side has drawn. See Battle.Plans.cs.
public sealed partial class Snapshot
{
    public readonly List<PlanView> Plans = [];

    private void ReadPlans(Match match) { if (match.Plans.Count > 0) match.ReadPlans(_replay ? Open ? -1 : _own : Sides.Own, Plans); else if (Plans.Count > 0) Plans.Clear(); }
}
