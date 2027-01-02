namespace TidebreakWars.Rules;

/// <summary>
/// Plays a mission in the way that is meant, for tests: whatever can fight goes to the mark of the goal, together. When the player
/// has a base a computer builds in his place, and this one leads his army when the goal asks for it.
/// </summary>
public sealed class MissionPilot(Match match, int skill = 100, byte player = 0)
{
    /// <summary>How much of the army it uses, in percent: a bad player leaves the rest at home. 0: it does nothing at all.</summary>
    public readonly int Skill = skill;
    private const int Escort = 24; // so many are enough before the cargo follows
    private const int Every = 3 * Tide.TicksPerSecond;
    private int _goal = -2, _sent;

    private World World => match.World;
    /// <summary>Whom it leads: in a mission for two each person has one of his own.</summary>
    public byte Who { get; } = player;

    // Of those with a name only the own ones, when there are two who may have them.
    private int[] Named(string tag) => match.IsForTwo ? [.. match.UnitsOf(tag).Where(i => World.Player[i] == Who)] : match.UnitsOf(tag);

    /// <summary>The same pilot for a copy of the match.</summary>
    public MissionPilot For(Match copy) => new(copy, Skill) { _goal = _goal, _sent = _sent, _boats = _boats };

    private MissionGoal? _boats; // the last goal that needed transports

    /// <summary>Before each step.</summary>
    public void Think()
    {
        if (match.Mission is not { } mission || match.Winner >= 0 || Skill == 0 || World.Tick % Every != 0) return;
        MissionPlan plan = match.MissionPlan!;
        int goalNow = match.GoalOf(Who), since = Who == 0 ? mission.GoalSince : mission.SecondSince;
        if (match.BuilderOf(Who) is { } builder) builder.Saves = goalNow >= 0 && plan.Goals[goalNow].Money != null && (World.Tick > 7 * 60 * Tide.TicksPerSecond && match.ArmySize(Who) >= 14 || match.ArmySize(Who) >= 30);
        if (match.BuilderOf(Who) is { } leads) leads.Leaves = goalNow >= 0 && plan.Goals[goalNow].Carry is { } cargoes && Named(cargoes) is [var load, ..] && World.TypeOf(load) is { Damage: > 0, IsGiant: false } ? World.IdOf(load) : -1;
        if (goalNow < 0 || plan.Goals[goalNow] is not { At: { } at, Money: null } goal) return;
        if (match.IsHidden(goal)) return; // it finds nothing by itself and waits for the mark
        if (goal.Storm && (World.Sky.At(World.Tick) is not { Kind: not WeatherKind.Clear } storm || storm.Until - World.Tick < 12 * Tide.TicksPerSecond)) return; // it waits for the next one
        int cell = match.SpotOfGoal(at);
        if (cell < 0) return;
        int[] all = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == Who && World.Kind[i] is not (Mover.Fixed or Mover.Air) && !World.IsAboard(i) && World.TypeOf(i).Role != Role.GoldTruck && !World.IsHelpless(i) && (World.TypeOf(i).Damage > 0 || World.TypeOf(i).Repairs))];
        int[] army = [.. all.Take(Math.Max(1, all.Length * Skill / 100))];
        // Behind somebody with a tray: they stand still until he has gone ahead. After three minutes they go without him.
        if (goal.Lures is { } tray && _goal == goalNow && Named(tray) is [var host, ..] && World.Tick - since < 3 * 60 * Tide.TicksPerSecond && World.Map.Between(World.CellOf(host), cell) > 45_000L * 45_000 && army.Count(i => World.DistanceBetween(i, host) < 60_000L * 60_000) >= Math.Min(4, army.Length)) return;
        // A base first gets an army together, except when the sea does not wait for it, or a giant is to go. After that all who are far from the mark and have nothing to do go there.
        if (plan.Players[Who].Base && _goal != goalNow && goal.Until == null && !(goal.Carry is { } giant && Named(giant).Any(i => World.TypeOf(i).IsGiant)) && army.Length < 14 && World.Tick - since < 5 * 60 * Tide.TicksPerSecond) return;
        if (goal.Stay is { } post)
        {
            // Those nearest to it stay there.
            int there = match.PlaceOf(post);
            int[] stays = [.. army.Where(i => World.Map.Between(World.CellOf(i), there) < 60_000L * 60_000).OrderBy(i => World.Map.Between(World.CellOf(i), there)).Take(Math.Max(3, army.Length / 3))];
            army = [.. army.Except(stays)];
            int[] back = [.. stays.Where(i => World.Order[i] == OrderKind.None && World.Aim[i] < 0 && World.Map.Between(World.CellOf(i), there) > 20_000L * 20_000).Select(World.IdOf)]; // a fight has drawn them away from it
            if (back.Length > 0) match.Give(new Command(Who, OrderKind.AttackMove, there, -1, back));
            if (stays.Length < 3) cell = there; // first somebody has to be there again
        }
        if (goal.Escort is { } friend && match.UnitsOf(friend) is [var ward, ..]) army = Guard(army, ward, cell, goal);
        // Whoever still sits in the boats of the goal before is brought ashore too.
        if (_boats is { } old && old.By != goal.By && Named(old.By!).Where(i => World.PassengersOf(i).Count > 0 && !World.LetsOut(i)).ToArray() is { Length: > 0 } full) Ferry(full, [], cell, match.PlaceOf(old.Dock!));
        if (goal.By != null && _boats?.By != goal.By && (_boats == null || !Named(_boats.By!).Any(i => World.PassengersOf(i).Count > 0))) _boats = goal;
        if (goal.By is { } ferries) army = [.. army.Except(Ferry(Named(ferries), army, cell, goal.Stay != null && cell == match.PlaceOf(goal.Stay) ? cell : match.PlaceOf(goal.Dock!)))];
        // Until the sea comes the soldiers hold the walls.
        if (goal.Until != null && goal.Carry == null)
        {
            // Two squads stay at the mark, or an enemy could walk in between them. For two persons these are never the ones who are in the walls already.
            foreach (int i in army.Where(i => World.FitsInside(World.TypeOf(i)) && !(match.IsForTwo && World.IsInside(i))).Skip(2).Where(i => !World.IsInside(i) && World.Order[i] != OrderKind.Enter && World.Map.Between(World.CellOf(i), cell) < 60_000L * 60_000))
                if (World.Map.Houses.Where(h => World.RoomFor(0, h.Index) > 0 && h.Cells.Min(c => World.Map.Between(c, cell)) < 60_000L * 60_000).OrderBy(h => h.Cells.Min(c => World.Map.Between(c, World.CellOf(i)))).FirstOrDefault() is { } house)
                    match.Give(new Command(Who, OrderKind.Enter, house.Cells[0], -1, [World.IdOf(i)]));
            army = [.. army.Where(i => !World.IsInside(i) && World.Order[i] != OrderKind.Enter)];
        }
        // Who is needed for a goal that is an enemy attacks it, and the others stay where they are.
        if (goal.Carry is { } fighters && !plan.Places.ContainsKey(at) && match.UnitsOf(at).Any(i => match.IsFoe(i)))
        {
            int[] idle = [.. Named(fighters).Where(i => World.Order[i] == OrderKind.None && World.Aim[i] < 0).Select(World.IdOf)];
            if (idle.Length > 0) match.Give(new Command(Who, OrderKind.AttackMove, cell, -1, idle));
            return;
        }
        // What has to get there comes behind the army, when enough of it is there or the time is running out. A giant waits for nobody.
        if (goal.Carry is { } carry && Named(carry) is { Length: > 0 } cargo)
        {
            army = [.. army.Except(cargo)];
            if (World.Kind[cargo[0]] == Mover.Ship)
            {
                army = [.. army.Where(i => World.Kind[i] == Mover.Ship)]; // the others stay where they are
                match.Give(new Command(Who, OrderKind.Move, cell, -1, [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == Who && World.CanClear(i) && World.Kind[i] == Mover.Air && World.Order[i] == OrderKind.None).Select(World.IdOf)]));
            }
            int[] first = [.. army.Where(i => World.Kind[i] == Mover.Ship == (World.Kind[cargo[0]] == Mover.Ship))];
            if (World.TypeOf(cargo[0]).IsGiant || first.Count(i => World.Map.Between(World.CellOf(i), cell) < 70_000L * 70_000) >= Math.Min((first.Length + 1) / 2, Escort) || goal.Until != null && match.TicksOfGoal(goal) < 90 * Tide.TicksPerSecond)
                match.Give(new Command(Who, OrderKind.Move, cell, -1, [.. cargo.Where(i => World.Map.Between(World.CellOf(i), cell) > 8_000L * 8_000).Select(World.IdOf)]));
            army = [.. army.Except(Sweep(army, cell))];
        }
        bool fresh = _goal != goalNow || goal.Until != null && plan.Players[Who].Base || World.Tick - _sent > 45 * Tide.TicksPerSecond; // the computer that builds calls them home at once
        if (fresh) (_goal, _sent) = (goalNow, World.Tick);
        int[] go = [.. army.Where(i => World.Map.Between(World.CellOf(i), cell) > 12_000L * 12_000 && (fresh || World.Order[i] == OrderKind.None && World.Aim[i] < 0)).Select(World.IdOf)];
        if (go.Length > 0) match.Give(new Command(Who, goal.Runs ? OrderKind.Move : OrderKind.AttackMove, cell, -1, go));
    }

    /// <summary>Most of the army stays with somebody and goes for whoever comes near him. Returns those who go on to the mark.</summary>
    private int[] Guard(int[] army, int ward, int cell, MissionGoal goal)
    {
        // What is carried drives by itself, but not away from its guards.
        army = [.. army.Where(i => i != ward)];
        int at = World.CellOf(ward), near = army.Count(i => World.Map.Between(World.CellOf(i), at) < 45_000L * 45_000);
        int[] first = goal.Carry != null ? [] : [.. army.OrderByDescending(i => World.TypeOf(i).Speed).Take(Math.Max(3, army.Length / 4))], guards = [.. army.Except(first)];
        int enemy = Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && match.IsFoe(i) && World.Kind[i] is not (Mover.Air or Mover.Fixed) && World.Views[0].CanSee(i) && World.DistanceBetween(ward, i) < 110_000L * 110_000).DefaultIfEmpty(-1).MinBy(i => i < 0 ? 0 : World.DistanceBetween(ward, i));
        bool goes = near >= Math.Min(4, army.Length) && (enemy < 0 || World.DistanceBetween(ward, enemy) > 75_000L * 75_000 || match.World.Tick - (Who == 0 ? match.Mission!.GoalSince : match.Mission!.SecondSince) > 6 * 60 * Tide.TicksPerSecond);
        if (goal.Carry != null) match.Give(new Command(Who, goes ? OrderKind.Move : OrderKind.None, goes ? cell : -1, -1, [World.IdOf(ward)]));
        int to = enemy >= 0 ? World.CellOf(enemy) : at;
        int[] go = [.. guards.Where(i => World.Aim[i] < 0 && World.Map.Between(World.CellOf(i), to) > 22_000L * 22_000).Select(World.IdOf)];
        if (go.Length > 0) match.Give(new Command(Who, OrderKind.AttackMove, to, -1, go));
        return first;
    }

    /// <summary>Transports fill, sail to the dock and let everybody out, again and again. Returns all who are not across yet.</summary>
    private int[] Ferry(int[] ferries, int[] army, int cell, int dock)
    {
        int[] waits = [.. army.Where(i => !ferries.Contains(i) && World.Map.Between(World.CellOf(i), dock) > 120_000L * 120_000 && World.Map.Between(World.CellOf(i), cell) > 90_000L * 90_000)];
        var free = waits.ToList();
        foreach (int ferry in ferries)
        {
            if (World.LetsOut(ferry)) continue;
            int inside = World.PassengersOf(ferry).Count;
            bool boards = waits.Any(i => World.BoardsOf(i) == ferry);
            if (inside > 0 && !boards)
            {
                bool there = World.Map.Between(World.CellOf(ferry), dock) < 24_000L * 24_000 || World.Order[ferry] == OrderKind.None && World.Map.Between(World.CellOf(ferry), dock) < 65_000L * 65_000; // another one lies in the way
                if (there || World.Order[ferry] != OrderKind.Move || match.IsForTwo && World.Tick % (10 * Tide.TicksPerSecond) == 0) match.Give(new Command(Who, there ? OrderKind.Leave : OrderKind.Move, there ? -1 : dock, -1, [World.IdOf(ferry)]));
            }
            else if (inside == 0 && !boards)
            {
                int seats = World.TypeOf(ferry).Seats;
                var crew = new List<int>();
                foreach (int i in free.Where(i => World.BoardsOf(i) < 0).OrderBy(i => World.DistanceBetween(i, ferry)))
                    if (World.SeatsFor(World.TypeOf(ferry), World.TypeOf(i)) is > 0 and var takes && takes <= seats) { crew.Add(i); seats -= takes; }
                free.RemoveAll(crew.Contains);
                if (crew.Count > 0) match.Give(new Command(Who, OrderKind.Enter, -1, World.IdOf(ferry), [.. crew.Select(World.IdOf)]));
            }
        }
        return [.. waits, .. ferries];
    }

    /// <summary>Engineers go first and stop where they find mines. Whoever is on the same way stays behind them. Returns who has had his orders.</summary>
    private int[] Sweep(int[] army, int cell)
    {
        long Far(int i) => World.Map.Between(World.CellOf(i), cell);
        int[] crews = [.. army.Where(i => World.TypeOf(i).Repairs && Far(i) > 40_000L * 40_000)];
        if (crews.Length == 0) return [];
        bool found = crews.Any(i => World.Mines.Any(m => !m.Sea && m.Side != 0 && m.IsKnownTo(0) && World.Map.Between(World.CellOf(i), World.Map.CellAt(m.X, m.Y)) < 27_000L * 27_000));
        int front = crews.MinBy(Far), enemy = Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && match.IsFoe(i) && World.TypeOf(i).Damage > 0 && World.Views[0].CanSee(i) && World.DistanceBetween(front, i) < 90_000L * 90_000).DefaultIfEmpty(-1).MinBy(i => i < 0 ? 0 : World.DistanceBetween(front, i));
        if (enemy >= 0 && !found)
        {
            match.Give(new Command(Who, OrderKind.None, -1, -1, [.. crews.Select(World.IdOf)]));
            match.Give(new Command(Who, OrderKind.AttackMove, World.CellOf(enemy), -1, [.. army.Except(crews).Where(i => World.Aim[i] < 0).Select(World.IdOf)]));
            return army;
        }
        if (!found) match.Give(new Command(Who, OrderKind.Move, cell, -1, [.. crews.Select(World.IdOf)]));
        else foreach (int i in crews) // up to nine metres before the nearest one: from there they clear it
        {
            Mine[] near = [.. World.Mines.Where(m => !m.Sea && m.Side != 0 && m.IsKnownTo(0)).OrderBy(m => World.Map.Between(World.CellOf(i), World.Map.CellAt(m.X, m.Y)))];
            long dx = World.X[i] - near[0].X, dy = World.Y[i] - near[0].Y, far = Math.Max(1, Numbers.Sqrt(dx * dx + dy * dy));
            match.Give(new Command(Who, OrderKind.Move, World.Map.CellAt((int)(near[0].X + dx * 9_000 / Math.Max(far, 9_000)), (int)(near[0].Y + dy * 9_000 / Math.Max(far, 9_000))), -1, [World.IdOf(i)]));
        }
        int first = crews.MinBy(Far), at = World.CellOf(first);
        int[] behind = [.. army.Except(crews).Where(i => Far(i) < Far(first))], follow = [.. army.Except(crews).Except(behind).Where(i => World.Map.Between(World.CellOf(i), at) > 22_000L * 22_000)];
        if (follow.Length > 0) match.Give(new Command(Who, OrderKind.AttackMove, at, -1, [.. follow.Select(World.IdOf)]));
        return [.. army];
    }
}
