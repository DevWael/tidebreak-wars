namespace TidebreakWars.Rules;

/// <summary>What the sea does to one point of a route.</summary>
public enum Risk : byte
{
    None,
    /// <summary>Driving on without a stop, the unit finds this place closed: the sea is there first (or, for a ship, gone).</summary>
    SeaFirst,
    /// <summary>The unit gets there, but if it stays it cannot get back before the sea comes (or goes).</summary>
    NoWayBack,
}

/// <summary>A cell of a route, the tick at which the unit gets there, and what the sea means for it.</summary>
public readonly record struct RoutePoint(int Cell, int Tick, Risk Risk);

/// <summary>One step of a queue: how the unit gets there and when.</summary>
/// <param name="Goal">Where the step ends, or where it was meant to end when there is no way.</param>
/// <param name="Found">False when the unit can never get there.</param>
/// <param name="Points">The way, without the start. Empty when it can stay where it is.</param>
/// <param name="Arrive">The tick at which it gets there.</param>
/// <param name="Done">The tick at which the next step can start.</param>
/// <param name="Wait">Ticks it stands still on the way because the sea is in the way.</param>
/// <param name="WaitAt">The point in <paramref name="Points"/> before which it waits, or -1.</param>
public sealed record RouteLeg(OrderKind Kind, int Goal, bool Found, IReadOnlyList<RoutePoint> Points, int Arrive, int Done, int Wait, int WaitAt)
{
    /// <summary>The way leads over ground that the player has not explored. What comes after that point is left out: only the goal is there.</summary>
    public bool Blind { get; init; }
    /// <summary>The cell from which it sets off.</summary>
    public int From { get; init; } = -1;
    /// <summary>The sea is in the way when a patrol comes, so it leaves this point out. For the step that closes a circle: the first point.</summary>
    public bool LeftOut { get; init; }
    public Risk Risk => Points.Count == 0 ? Risk.None : Points.Any(p => p.Risk == Risk.SeaFirst) ? Risk.SeaFirst : Points[^1].Risk;
}

/// <summary>A patrol that goes on already: where its first point is, to which point it goes now, and whether it is on the way back.</summary>
public readonly record struct Round(int Start, int Next, bool Back);

/// <summary>
/// Works out in advance how one unit would carry out a queue of orders: every way, every arrival time, and where the sea
/// gets there first. It uses the same route search as the units and changes nothing in the match, so the screen can ask
/// it at any moment, also while the match runs. One forecast answers one question at a time.
/// </summary>
/// <remarks>
/// A patrol is several steps, one for each point. A step without a place closes it into a circle. The sea is no danger for a
/// patrol, because it leaves out what is closed; so its steps have no Risk, and LeftOut instead.
/// </remarks>
/// <param name="player">Whose units: a country may have faster ones. Left out: the numbers of the table.</param>
public sealed partial class RouteForecast(World world, int player = -1)
{
    private Map Map => world.Map;
    public const int ForceFireTicks = 10 * Tide.TicksPerSecond;

    private readonly Map _map = world.Map;
    private readonly PathFinder _finder = new(world.Map) { Margin = world.Settings.Margin };

    /// <param name="start">The cell from which the unit sets off.</param>
    /// <param name="tick">The tick at which it sets off.</param>
    /// <param name="steps">What it has to do, in order, each with its place or -1.</param>
    /// <param name="round">The patrol at the front of the steps, when it goes on already.</param>
    /// <param name="knows">Whether the player has seen a cell: a patrol must not tell him what the sea does elsewhere. Left out: he knows all.</param>
    public List<RouteLeg> Plan(int team, UnitType type, int start, int tick, IEnumerable<(OrderKind Kind, int Cell)> steps, Round? round = null, Func<int, bool>? knows = null)
    {
        var legs = new List<RouteLeg>();
        (OrderKind Kind, int Cell)[] all = [.. steps];
        bool unsure = false; // nobody can say when the rest begins
        for (int n = 0; n < all.Length; n++)
        {
            if (all[n].Kind == OrderKind.Patrol)
            {
                int end = n;
                while (end < all.Length && all[end].Kind == OrderKind.Patrol) end++;
                List<RouteLeg> patrol = GoRound(team, type, ref start, ref tick, [.. all[n..end].Select(s => s.Cell)], n == 0 ? round : null, knows, ref unsure);
                legs.AddRange(patrol);
                n = end - 1;
                continue;
            }
            RouteLeg leg = Step(team, type, start, tick, all[n].Kind, all[n].Cell) with { From = start };
            if (unsure) leg = leg with { Blind = true, Wait = 0, WaitAt = -1, Points = [.. leg.Points.Select(p => p with { Risk = Risk.None })] };
            legs.Add(leg);
            if (leg.Points.Count > 0) start = leg.Points[^1].Cell;
            // An escort ends when the friend is gone, wherever he is then.
            if (leg.Kind == OrderKind.Escort) { unsure = true; if (leg.Goal >= 0 && Nearest(type.Mover, leg.Goal, _map.Region(type.Mover, start)) is >= 0 and var there) start = there; }
            tick = leg.Done;
        }
        if (legs.Count > 0) MarkTheEnd(team, type, legs);
        return legs;
    }

    /// <summary>Takes out of a leg what its player cannot know: the way over ground he has not explored, and what the sea does there.</summary>
    /// <param name="knows">Whether the player has seen a cell of the map.</param>
    /// <param name="blind">An earlier leg was blind already, so nobody can say when this one starts.</param>
    public RouteLeg Veil(RouteLeg leg, Func<int, bool> knows, bool blind = false)
    {
        if (blind)
        {
            RouteLeg veiled = Veil(leg, knows);
            return veiled with { Blind = true, Wait = 0, WaitAt = -1, Points = [.. veiled.Points.Select(p => p with { Risk = Risk.None })] };
        }
        // That there is no way is only certain when the player knows the ground between.
        if (!leg.Found) return leg.Goal < 0 || KnowsBetween(leg.From, leg.Goal, knows) ? leg : leg with { Found = true, Blind = true, Points = [new RoutePoint(leg.Goal, leg.Arrive, Risk.None)] };
        int known = 0;
        while (known < leg.Points.Count && knows(leg.Points[known].Cell)) known++;
        if (known == leg.Points.Count && (leg.Goal < 0 || knows(leg.Goal))) return leg;
        RoutePoint end = new(leg.Goal >= 0 ? leg.Goal : leg.Points[^1].Cell, leg.Arrive, Risk.None);
        return leg with { Blind = true, Points = [.. leg.Points.Take(known).Select(p => p with { Risk = p.Risk == Risk.NoWayBack ? Risk.None : p.Risk }), end], Wait = 0, WaitAt = -1 };
    }

    private bool KnowsBetween(int from, int to, Func<int, bool> knows)
    {
        if (from < 0) return knows(to);
        int steps = Math.Max(1, Math.Max(Math.Abs(from % Map.Width - to % Map.Width), Math.Abs(from / Map.Width - to / Map.Width)));
        for (int n = 0; n <= steps; n++)
            if (!knows((from / Map.Width * (steps - n) + to / Map.Width * n) / steps * Map.Width + (from % Map.Width * (steps - n) + to % Map.Width * n) / steps)) return false;
        return true;
    }

    /// <summary>Whatever flies goes straight there, over land and sea.</summary>
    private RouteLeg Flight(UnitType type, int speed, int start, int tick, OrderKind kind, int cell)
    {
        long dx = _map.CentreX(cell) - _map.CentreX(start), dy = _map.CentreY(cell) - _map.CentreY(start);
        int far = Numbers.Sqrt(dx * dx + dy * dy), parts = far / 10_000 + 1;
        int When(int n) => tick + (int)((long)far * n / parts / Math.Max(1, speed));
        var points = new List<RoutePoint>(parts);
        for (int n = 1; n <= parts; n++) points.Add(new RoutePoint(n == parts ? cell : _map.CellAt((int)(_map.CentreX(start) + dx * n / parts), (int)(_map.CentreY(start) + dy * n / parts)), When(n), Risk.None));
        return new RouteLeg(kind, cell, true, points, When(parts), When(parts) + (kind == OrderKind.ForceFire ? ForceFireTicks : 0), 0, -1);
    }

    private RouteLeg Step(int team, UnitType type, int start, int tick, OrderKind kind, int cell)
    {
        if (type.IsBuilding) return Stay(0);
        if (kind == OrderKind.Escort) return Stay(0) with { Goal = cell, Blind = true };
        if (kind == OrderKind.Ability) return Stay(type.Ability.Holds ? type.Ability.Setup : 0);
        if (kind == OrderKind.AwaitTide) return Stay(_map.Clock.Still ? 0 : _map.Clock.TicksUntil((TidePhase)cell, tick));
        if (kind is not (OrderKind.Move or OrderKind.AttackMove or OrderKind.Attack or OrderKind.Retreat or OrderKind.Reverse or OrderKind.ForceFire or OrderKind.Patrol or OrderKind.Enter)) return Stay(0);
        if (type.Mover == Mover.Air) return kind == OrderKind.Retreat || cell < 0 ? Stay(0) : Flight(type, player < 0 ? type.Speed : world.SpeedOf(player, type.Index), start, tick, kind, cell);
        Mover mover = type.Mover;
        int goal = PathFinder.Safety;
        bool home = kind == OrderKind.Retreat && cell >= 0 && _map.NeverCloses(Map.Shore(mover), start) && Nearest(mover, cell, _map.Region(mover, start)) >= 0;
        if (kind != OrderKind.Retreat || home)
        {
            goal = cell < 0 ? -1 : Nearest(mover, cell, _map.Region(mover, start));
            if (goal < 0) return new RouteLeg(kind, cell, false, [], tick, tick, 0, -1);
        }
        int speed = player < 0 ? type.Speed : world.SpeedOf(player, type.Index), range = player < 0 ? type.Range : world.IsHighWater ? world.RangeAtHighWater(player, type.Index) : world.RangeOf(player, type.Index);
        bool wades = player >= 0 && world.EdgeOf(player).Wades;
        if (kind == OrderKind.Reverse) speed /= 2;
        var path = new List<PathFinder.Stop>();
        if (!_finder.Find(team, type.Tread, speed, start, goal, tick, path, wades)) return new RouteLeg(kind, cell, false, [], tick, tick, 0, -1);

        if (player >= 0 && (world.Wits[player] & Wit.Shelters) != 0) world.WaitInShelter(team, type.Index, speed, start, tick, path, asks: true);
        // The search knows only when each part is entered at the earliest. Walk the way once more for the time at every cell.
        var points = new List<RoutePoint>(path.Count);
        long now = (long)tick << 4, straight = now;
        int from = start, wait = 0, waitAt = -1;
        bool shoots = kind is OrderKind.Attack or OrderKind.ForceFire;
        foreach (PathFinder.Stop stop in path)
        {
            if (shoots && Within(from, cell, range * 8L / 10)) break;
            long length = from % Map.Width != stop.Cell % Map.Width && from / Map.Width != stop.Cell / Map.Width ? 2828 : 2000;
            now += length * 16 / PathFinder.SpeedOn(_map, type.Tread, speed, stop.Cell, (int)(now >> 4), wades);
            straight += length * 16 / PathFinder.SpeedOn(_map, type.Tread, speed, stop.Cell, (int)(straight >> 4), wades);
            long opens = (long)stop.NotBefore << 4;
            if (opens > now) { wait += (int)(opens - now >> 4); if (waitAt < 0) waitAt = points.Count; now = opens; }
            points.Add(new RoutePoint(stop.Cell, (int)(now >> 4), _map.IsClosed(mover, stop.Cell, (int)(straight >> 4)) ? Risk.SeaFirst : Risk.None));
            from = stop.Cell;
        }
        int arrive = (int)(now >> 4);
        return new RouteLeg(kind, kind == OrderKind.Retreat ? from : cell, true, points, arrive, kind == OrderKind.ForceFire ? arrive + ForceFireTicks : arrive, wait, waitAt);

        RouteLeg Stay(int ticks) => new(kind, start, true, [], tick, tick + ticks, 0, -1);
    }

    /// <summary>The unit stays where its last order ends, so there it matters whether it can still get away.</summary>
    private void MarkTheEnd(int team, UnitType type, List<RouteLeg> legs)
    {
        int last = legs.FindLastIndex(l => l.Points.Count > 0);
        if (last < 0) return;
        RouteLeg leg = legs[last];
        if (leg.Kind == OrderKind.Patrol || leg.Blind || legs[^1].Kind is OrderKind.Patrol or OrderKind.Escort) return; // it does not stay there
        if (type.Mover == Mover.Foot) return; // soldiers swim
        var points = leg.Points.ToArray();
        for (int n = points.Length - 1; n >= 0 && world.IsTrap(team, type.Index, points[n].Cell, leg.Arrive); n--)
            if (points[n].Risk == Risk.None) points[n] = points[n] with { Risk = Risk.NoWayBack };
        legs[last] = leg with { Points = points };
    }

    /// <summary>The place nearest to a cell where the unit can stand and that it can reach, or -1.</summary>
    private int Nearest(Mover mover, int cell, int region)
    {
        int cx = cell % Map.Width, cy = cell / Map.Width;
        for (int ring = 0; ring <= 60; ring++)
            for (int y = Math.Max(0, cy - ring); y <= Math.Min(Map.Height - 1, cy + ring); y++)
                for (int x = Math.Max(0, cx - ring); x <= Math.Min(Map.Width - 1, cx + ring); x++)
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) == ring && y * Map.Width + x is var place && _map.CanPark(mover, place) && _map.Region(mover, place) == region) return place;
        return -1;
    }

    private bool Within(int a, int b, long distance)
    {
        long dx = Map.CentreX(a) - Map.CentreX(b), dy = Map.CentreY(a) - Map.CentreY(b);
        return dx * dx + dy * dy <= distance * distance;
    }
}
