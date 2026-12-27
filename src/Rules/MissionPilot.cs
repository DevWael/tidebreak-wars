namespace TidebreakWars.Rules;

/// <summary>
/// Plays a mission in the way that is meant, for tests: whatever can fight goes to the mark of the goal, together. When the player
/// has a base a computer builds in his place, and this one leads his army when the goal asks for it.
/// </summary>
public sealed class MissionPilot(Match match, int skill = 100)
{
    /// <summary>How much of the army it uses, in percent: a bad player leaves the rest at home. 0: it does nothing at all.</summary>
    public readonly int Skill = skill;
    private const int Every = 3 * Tide.TicksPerSecond;
    private int _goal = -2, _sent;

    private World World => match.World;

    /// <summary>Before each step.</summary>
    public void Think()
    {
        if (match.Mission is not { } mission || match.Winner >= 0 || Skill == 0 || World.Tick % Every != 0) return;
        MissionPlan plan = match.MissionPlan!;
        if (match.BuilderOf(0) is { } builder) builder.Saves = mission.Goal >= 0 && plan.Goals[mission.Goal].Money != null && (World.Tick > 7 * 60 * Tide.TicksPerSecond && match.ArmySize(0) >= 14 || match.ArmySize(0) >= 30);
        if (mission.Goal < 0 || plan.Goals[mission.Goal] is not { At: { } at, Money: null } goal) return;
        int cell = plan.Places.ContainsKey(at) ? match.PlaceOf(at) : mission.Units.Where(u => Match.TagsOf(plan) is var tags && u.Tag >= 0 && tags[u.Tag] == at && World.SlotOf(u.Id) is >= 0 and var s && World.Alive[s]).Select(u => World.CellOf(World.SlotOf(u.Id))).FirstOrDefault(-1);
        if (cell < 0) return;
        int[] all = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.Kind[i] is not (Mover.Fixed or Mover.Air) && !World.IsAboard(i) && World.TypeOf(i).Role != Role.GoldTruck && (World.TypeOf(i).Damage > 0 || World.TypeOf(i).Repairs))];
        int[] army = [.. all.Take(Math.Max(1, all.Length * Skill / 100))];
        // A base first gets an army together. After that all who are far from the mark and have nothing to do go there.
        if (plan.Players[0].Base && _goal != mission.Goal && army.Length < 14 && World.Tick - mission.GoalSince < 5 * 60 * Tide.TicksPerSecond) return;
        // Until the sea comes the soldiers hold the walls.
        if (goal.Until != null)
        {
            // Two squads stay at the mark, or an enemy could walk in between them.
            foreach (int i in army.Where(i => World.FitsInside(World.TypeOf(i))).Skip(2).Where(i => !World.IsInside(i) && World.Order[i] != OrderKind.Enter && World.Map.Between(World.CellOf(i), cell) < 60_000L * 60_000))
                if (World.Map.Houses.Where(h => World.RoomFor(0, h.Index) > 0 && h.Cells.Min(c => World.Map.Between(c, cell)) < 60_000L * 60_000).OrderBy(h => h.Cells.Min(c => World.Map.Between(c, World.CellOf(i)))).FirstOrDefault() is { } house)
                    match.Give(new Command(0, OrderKind.Enter, house.Cells[0], -1, [World.IdOf(i)]));
            army = [.. army.Where(i => !World.IsInside(i) && World.Order[i] != OrderKind.Enter)];
        }
        bool fresh = _goal != mission.Goal || World.Tick - _sent > 45 * Tide.TicksPerSecond;
        if (fresh) (_goal, _sent) = (mission.Goal, World.Tick);
        int[] go = [.. army.Where(i => World.Map.Between(World.CellOf(i), cell) > 12_000L * 12_000 && (fresh || World.Order[i] == OrderKind.None && World.Aim[i] < 0)).Select(World.IdOf)];
        if (go.Length > 0) match.Give(new Command(0, OrderKind.AttackMove, cell, -1, go));
    }
}
