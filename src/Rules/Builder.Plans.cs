namespace TidebreakWars.Rules;

// What a computer does about the drawings of a friend: it sends what fits to an arrow, at the time that the arrow says and along its line, holds what is
// ringed, and has no goal of its own where a cross lies. The own base always comes first. Who draws what is in Match.Plans.cs. docs/war-plan.md
public sealed partial class Builder
{
    /// <summary>The part of its army that it has given for one drawing.</summary>
    private sealed class Part
    {
        public int Plan, Began, Arrived = -1, Strength, Goal, Water, Middle, Reach;
        public bool Holds, Left;
        public readonly List<int> Units = [];
        public readonly List<int> Posts = [];       // for each of the units, its place in a ring
    }

    private const int LooksLate = 60 * Second;      // so long after an arrow is due somebody may still set off
    private const int LeastPart = 3;                // strength of the smallest part of an army
    private const long NearPost = 26_000L * 26_000, AtStage = 45_000L * 45_000;

    private readonly List<Part> _parts = [];

    /// <summary>Whether it goes for a drawing, and whether it is there: for the sign on it.</summary>
    internal bool? Serves(int plan) { foreach (Part part in _parts) if (part.Plan == plan) return part.Arrived >= 0; return null; }

    private void FollowPlans()
    {
        if (_match.Plans.Count == 0 && _parts.Count == 0 || StaysAlone) return;
        for (int n = _parts.Count - 1; n >= 0; n--) if (!GoesOn(_parts[n])) _parts.RemoveAt(n);
        if (_match.IsInAlarm(_player)) return;      // the own base first
        var open = new List<(WarPlan Plan, int Others)>();
        foreach (WarPlan plan in _match.Plans)
        {
            if (!MayFollow(plan) || Serves(plan.Number) != null) continue;
            int others = 0;
            for (int p = 0; p < _match.Players.Length; p++) if (_match.BuilderOf(p)?.Serves(plan.Number) != null) others++;
            open.Add((plan, others));
        }
        // First what nobody follows yet. One that it cannot follow, or does not dare to, keeps it from no other.
        int alone = open.Count(o => o.Others == 0);
        foreach ((WarPlan plan, int others) in open.OrderBy(o => o.Others)) // in the order of the list when equal
        {
            if (Take(plan, Math.Max(1, alone))) return;
            if (others == 0) alone--;
        }
    }

    private bool MayFollow(WarPlan plan) => plan.Kind != PlanKind.Avoid && plan.Player != _player && _match.Setup.Players[plan.Player].Side == _side && IsPerson(plan.Player)
        && _world.Tick - plan.Since >= OnHelp.Delay && plan.Until > _world.Tick + Match.PlanFades && (plan.Kind == PlanKind.Hold || _world.Tick < plan.Due + LooksLate);

    // ---- What it gives ----

    /// <param name="open">So many drawings nobody follows yet: it keeps something for each.</param>
    /// <returns>Whether somebody goes.</returns>
    private bool Take(WarPlan plan, int open)
    {
        int tick = _world.Tick, tip = plan.Middle, from = plan.Cells[0], wait = Math.Max(0, plan.Due - tick);
        int land = NearLand(tip), water = NearestWater(tip);
        if (Far(water, tip) > 60_000L * 60_000) water = -1;
        var free = new List<(int Unit, int Time)>();
        foreach (int i in _mine)
        {
            UnitType type = _world.TypeOf(i);
            if (_role[i] is not (Post.Army or Post.Attacker) || type is not { Damage: > 0, Jet: false, OnlySinks: false, Dives: 0, OnlyProtects: false } || _world.Aim[i] >= 0 || _world.Health[i] < type.Health * 60) continue;
            int here = _world.CellOf(i), goal = _world.Kind[i] == Mover.Ship ? water : _world.Kind[i] is Mover.Land or Mover.Foot ? land : tip;
            if (goal < 0) continue;
            int time = TimeFor(here, goal, [i]);
            if (time > TimeToAttack + wait) continue;
            bool can = _world.Kind[i] switch
            {
                Mover.Air => true,
                Mover.Ship => CanSail(i, goal),
                Mover.Hover => Map.Region(Mover.Hover, here) == Map.Region(Mover.Hover, tip),
                // For an arrow that waits the sea was looked at when it was drawn. Who has to come over other flats first is there late, or not at all.
                _ => Map.Region(Mover.Land, here) == Map.Region(Mover.Land, land) && (wait > 0 ? Far(here, from) < 400_000L * 400_000 || CanCross(here, from, [i]) : CanCross(here, land, [i])),
            };
            if (can) free.Add((i, time));
        }
        free.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Unit.CompareTo(b.Unit));
        int all = Strength(_mine.Where(i => _world.Kind[i] != Mover.Fixed && !_world.TypeOf(i).Jet)), lent = _parts.Sum(p => Strength(p.Units.Where(i => _world.Alive[i])));
        int most = (Math.Min(all * OnHelp.Share / 100, all - NeededAtHome() * 5 / 4) - lent) / open, can2 = Math.Min(most, Strength(free.Select(f => f.Unit)));
        if (can2 < LeastPart) return false;
        // A friend has planned it, so it dares more than for itself. But nobody drives into what will surely kill him.
        int danger = Defended(tip);
        if (can2 * 5 < danger * 2 && Beside(plan) + can2 < danger) return false;
        var part = new Part { Plan = plan.Number, Began = tick, Goal = land, Water = water, Middle = tip, Reach = plan.Reach, Holds = plan.Kind == PlanKind.Hold };
        int strong = 0;
        // One small ring does not need the whole army.
        int enough = part.Holds ? Math.Min(can2, Math.Max(danger * 3 / 2, 8 + plan.Reach / 12_000)) : can2;
        foreach ((int unit, _) in free)
        {
            if (strong >= enough * OneStrong) break;
            part.Units.Add(unit);
            strong += _world.TypeOf(unit).Cost;
        }
        part.Strength = Math.Max(1, Strength(part.Units));
        foreach (int i in part.Units) (_role[i], _sentAt[i], _way[i], _gathers[i]) = (Post.Drawn, tick, -1, false);
        _parts.Add(part);
        if (part.Holds) { part.Left = true; Spread(part, part.Units); }
        else if (wait > 0) WaitAtFoot(part, plan);
        else Leave(part, plan);
        return true;
    }

    /// <summary>The strength of the others of its side who go for the same drawing.</summary>
    private int Beside(WarPlan plan)
    {
        long worth = 0;
        for (int i = 0; i < _world.Count; i++)
        {
            if (!_world.Alive[i] || _world.Team[i] != _side || _world.Player[i] == _player || _world.TypeOf(i) is not { Damage: > 0, IsBuilding: false, Jet: false } type) continue;
            if (Far(_world.CellOf(i), plan.Middle) < Around110 || Far(_world.CellOf(i), plan.Cells[0]) < Around110 || _world.GoalOf(i) is >= 0 and var goal && Far(goal, plan.Middle) < Around110) worth += type.Cost;
        }
        return (int)(worth / OneStrong);
    }

    /// <summary>Ground near a place where its tanks can stand and get to, or -1.</summary>
    private int NearLand(int cell)
    {
        int region = Map.Region(Mover.Land, Map.Front(_start));
        for (int n = 0; n < 700; n++)
        {
            (int x, int y) = Around(n);
            (x, y) = (cell % Map.Width + 2 * x, cell / Map.Width + 2 * y);
            if (OnMap(x, y) && y * Map.Width + x is var at && Map.Region(Mover.Land, at) == region && Map.CanPark(Mover.Land, at)) return at;
        }
        return -1;
    }

    // ---- On the way ----

    /// <summary>Until the sea has gone they wait at the foot of the arrow, those who can get there and stand dry. The others stay where they are.</summary>
    private void WaitAtFoot(Part part, WarPlan plan)
    {
        int foot = NearLand(plan.Cells[0]), sea = NearestWater(plan.Cells[0]);
        if (foot >= 0 && !Map.NeverCloses(Mover.Land, foot)) foot = -1;
        foreach (IGrouping<int, int> group in part.Units.GroupBy(i => _world.Kind[i] == Mover.Ship ? CanSail(i, sea) && Far(sea, plan.Cells[0]) < AtTipOfShips ? sea : -1 : foot))
        {
            int[] go = [.. group.Where(i => group.Key >= 0 && Far(_world.CellOf(i), group.Key) > AtStage && (_world.Kind[i] is not (Mover.Land or Mover.Foot) || CanCross(_world.CellOf(i), group.Key, [i])))];
            if (go.Length > 0) Give(OrderKind.AttackMove, group.Key, go, cautious: true);
        }
    }

    private const long AtTipOfShips = 80_000L * 80_000;

    /// <summary>It is time: they follow the line that was drawn, as far as each of them can.</summary>
    private void Leave(Part part, WarPlan plan)
    {
        part.Left = true;
        List<int> under = [.. Map.Under(plan.Cells)];
        foreach (IGrouping<Mover, int> group in part.Units.GroupBy(i => _world.Kind[i] is Mover.Foot ? Mover.Land : _world.Kind[i]))
        {
            int goal = group.Key == Mover.Ship ? part.Water : group.Key == Mover.Land ? part.Goal : part.Middle;
            if (goal < 0) continue;
            int[] units = [.. group];
            int here = Map.CellAt((int)units.Average(i => (long)_world.X[i]), (int)units.Average(i => (long)_world.Y[i])), region = Map.Region(group.Key, goal);
            // They join the line where it is nearest to them, so nobody drives back first.
            int nearest = 0;
            for (int n = 0; n < under.Count; n += 4) if (Far(under[n], here) < Far(under[nearest], here)) nearest = n;
            bool first = true;
            for (int n = nearest + 25; n < under.Count - 20; n += 25) // every hundred metres
            {
                int at = under[n];
                if (group.Key != Mover.Air && (Map.Region(group.Key, at) != region || Map.IsClosed(group.Key, at, _world.Tick) || !Map.CanPark(group.Key, at))) continue;
                Go(at);
            }
            Go(goal);

            void Go(int cell)
            {
                _match.Give(new Command(_player, OrderKind.AttackMove, cell, -1, [.. units.Select(_world.IdOf)], Cautious: true, Queue: !first));
                first = false;
            }
            foreach (int i in units) (_way[i], _sentAt[i]) = (goal, _world.Tick);
        }
    }

    /// <summary>Those who hold a ring stand all over it and not in one heap: each finds the next of nine places in it.</summary>
    private void Spread(Part part, IEnumerable<int> units)
    {
        foreach (IGrouping<int, int> group in units.GroupBy(i => PostOf(part, i)))
            if (group.Key >= 0) { foreach (int i in group) (_way[i], _sentAt[i]) = (group.Key, _world.Tick); Give(OrderKind.AttackMove, group.Key, group, cautious: true); }
    }

    private int PostOf(Part part, int unit)
    {
        int n = part.Units.IndexOf(unit), count = part.Units.Count;
        bool ship = _world.Kind[unit] == Mover.Ship;
        int middle = ship ? part.Water : _world.Kind[unit] is Mover.Land or Mover.Foot ? part.Goal : part.Middle;
        if (middle < 0 || count < 4 || part.Reach < 30_000) return middle;
        int way = n % 9, far = part.Reach * 6 / 10, slant = far * 7 / 10;
        (int dx, int dy) = way switch { 0 => (0, 0), 1 => (far, 0), 2 => (-far, 0), 3 => (0, far), 4 => (0, -far), 5 => (slant, slant), 6 => (-slant, -slant), 7 => (slant, -slant), _ => (-slant, slant) };
        int x = Map.CentreX(part.Middle) + dx, y = Map.CentreY(part.Middle) + dy;
        if (x < 0 || y < 0 || !OnMap(x / Map.CellSize, y / Map.CellSize)) return middle;
        int at = Map.CellAt(x, y);
        Mover mover = _world.Kind[unit] is Mover.Foot ? Mover.Land : _world.Kind[unit];
        return mover == Mover.Air || Map.Region(mover, at) == Map.Region(mover, middle) && Map.CanPark(mover, at) && (Map.NeverCloses(mover, at) || !Map.NeverCloses(mover, middle)) ? at : middle;
    }

    /// <summary>One look at a part of the army that is out. Tells whether it goes on.</summary>
    private bool GoesOn(Part part)
    {
        int tick = _world.Tick;
        part.Units.RemoveAll(i => !_mine.Contains(i) || _role[i] != Post.Drawn);
        foreach (int i in part.Units.ToArray())
            if (_world.Health[i] < _world.TypeOf(i).Health * 25 && _world.Aim[i] < 0) { _role[i] = Post.Army; part.Units.Remove(i); }
        WarPlan? plan = _match.Of(part.Plan);
        bool wiped = plan == null || plan.Until <= tick + Match.PlanFades;
        if (part.Units.Count == 0 || Strength(part.Units) * 3 < part.Strength) return Ends(part, false); // beaten
        if (_match.IsInAlarm(_player) && Far(part.Middle, Base) > Around110) return Ends(part, false);
        if (wiped && (part.Holds || part.Arrived < 0)) return Ends(part, false); // taken back, or its time is over
        if (!part.Left)
        {
            if (tick >= plan!.Due) Leave(part, plan);
            return true;
        }
        if (part.Arrived < 0)
        {
            long at = part.Holds ? Math.Max(AtGoal, (long)part.Reach * part.Reach) : AtGoal;
            if (Strength(part.Units.Where(i => Far(_world.CellOf(i), part.Middle) < at)) * 5 >= Strength(part.Units) * 2) part.Arrived = tick;
        }
        // The sea comes for those who stand on low ground.
        if (!Map.Clock.Still && part.Goal >= 0 && !Map.NeverCloses(Mover.Land, part.Goal) && TimeToCross() < 25 * Second && part.Units.Exists(i => _world.Kind[i] is Mover.Land or Mover.Foot && !Map.NeverCloses(Mover.Land, _world.CellOf(i)))) return Ends(part, false);
        int[] idle = [.. part.Units.Where(i => _world.Order[i] == OrderKind.None && _world.Aim[i] < 0 && tick - _sentAt[i] > 6 * Second && _way[i] >= 0 && Far(_world.CellOf(i), _way[i]) > NearPost)];
        foreach (IGrouping<int, int> group in idle.GroupBy(i => _way[i])) { foreach (int i in group) _sentAt[i] = tick; Give(OrderKind.AttackMove, group.Key, group, cautious: true); }
        if (part.Holds || part.Arrived < 0) return true;
        // At the tip they stay for a while. When an enemy is near they go on from there as they would by themselves.
        bool foes = Enemies().Exists(e => Far(e.Cell, part.Middle) < 200_000L * 200_000);
        return !(foes ? tick - part.Arrived > 15 * Second : tick - part.Arrived > OnHelp.Holds) || Ends(part, foes);
    }

    /// <summary>It is over: they fight on from where they are, or go home.</summary>
    private bool Ends(Part part, bool fights)
    {
        foreach (int i in part.Units) (_role[i], _sentAt[i], _way[i]) = (fights ? Post.Attacker : Post.Army, 0, -1);
        int[] back = fights ? [] : [.. part.Units.Where(i => _world.Kind[i] != Mover.Ship && Far(_world.CellOf(i), Base) > 200_000L * 200_000 && (_world.Kind[i] is not (Mover.Land or Mover.Foot) || CanCross(_world.CellOf(i), Map.Front(_start), [i])))];
        int[] stop = fights ? [] : [.. part.Units.Except(back)];
        if (back.Length > 0) Give(OrderKind.Move, Map.Front(_start), back, cautious: true);
        if (stop.Length > 0) Give(OrderKind.None, -1, stop);
        return false;
    }

    // ---- Not here ----

    /// <summary>Whether a friend has crossed a place out. What stands near an own building is defended all the same.</summary>
    private bool IsCrossedOut(int cell)
    {
        if (cell < 0 || _match.Plans.Count == 0) return false;
        foreach (WarPlan plan in _match.Plans)
            if (plan.Kind == PlanKind.Avoid && plan.Player != _player && _match.Setup.Players[plan.Player].Side == _side && Far(plan.Middle, cell) < (long)CrossReach(plan) * CrossReach(plan) && Far(cell, Base) > Around110) return !_buildings.Exists(b => Far(_world.CellOf(b), cell) < 75_000L * 75_000);
        return false;
    }

    private static int CrossReach(WarPlan plan) => Math.Clamp(plan.Reach * 5 / 4, 30_000, 220_000);
}
