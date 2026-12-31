namespace TidebreakWars.Rules;

// Everybody in a group finds nearly the same best way, so without this a group walks in single file and meets the enemy one by
// one. Here each has a lane of its own beside the way, and gets back onto the way itself where there is no room.
public sealed partial class World
{
    private const int Front = 5;                    // so many at least: fewer are no front, and in a mission every step of a small squad counts
    private const int LaneAhead = 4;                // stops: a unit aims at its lane this far ahead
    private const int Broadest = 32_000;            // mm from the first lane to the last
    private const int Narrow = 3500;                // mm between two lanes at least
    private const int FoldsFor = 24;                // stops before a bridge from which on the group becomes a column again
    private const int DryFor = 60 * Tide.TicksPerSecond;

    private readonly int[] _laneAt;                 // the cell it drives to beside the way, plus one, looked for every fourth tick; 0: it keeps to the way
    private readonly int[] _lane;                   // mm beside the way, to its right above zero

    /// <summary>Deals out the lanes for a way to a place: whose place there is on the left goes on the left, so nobody has to cross at the end, where it is narrow.</summary>
    private void Spread(int[] units, int target)
    {
        if (!Settings.Combat || target < 0) return; // the crowd test stays as it is
        int[] all = [.. units.Where(i => Kind[i] is Mover.Land or Mover.Foot or Mover.Ship && Has(i, Wit.Abreast) && TypeOf(i).Joins == 0)];
        foreach (int i in units) _lane[i] = _laneAt[i] = 0; // wagons that join their armour stay close, so they get none
        if (all.Length < Front) return;
        long x = 0, y = 0;
        foreach (int i in all) { x += X[i]; y += Y[i]; }
        long dx = Map.CentreX(target) - x / all.Length, dy = Map.CentreY(target) - y / all.Length, far = Numbers.Sqrt(dx * dx + dy * dy);
        if (far < 15_000) return;
        long Beside(int i) => _plan[i].Count > 0 ? At(i, _plan[i][^1].Cell) : At(i, _goal[i]);
        long At(int i, int place) => place < 0 ? (Y[i] * dx - X[i] * dy) / far : (Map.CentreY(place) * dx - Map.CentreX(place) * dy) / far;
        int lanes = Math.Min(7, Numbers.Sqrt(all.Length * 2)), gap = Math.Max(Narrow, all.Max(i => TypeOf(i).Reach) * 2);
        gap = Math.Min(gap, Broadest / (lanes - 1));
        // A kind with enough of its own takes the whole breadth: at the goal every kind has a corner for itself, so that all tanks would go
        // behind each other. The few of the others share it, or they would weave through one another and a small squad would come in pieces.
        foreach (IGrouping<int, int> kind in all.GroupBy(i => all.Count(k => Type[k] == Type[i]) < Front ? -1 : Type[i]))
        {
            int[] row = [.. kind.OrderBy(Beside).ThenBy(IdOf)];
            for (int n = 0; n < row.Length; n++) _lane[row[n]] = ((2 * n + 1) * lanes / (2 * row.Length) * 2 - lanes + 1) * gap / 2;
        }
    }

    /// <summary>The place on its lane that a unit drives to now. False where it has to keep to the way itself.</summary>
    private bool OnLane(int i, out int x, out int y)
    {
        x = y = 0;
        if (KeepsRight(i, out x, out y)) return true;
        if (_idle[i] > 0) _lane[i] = 0; // it got stuck: from here on it keeps to the way like everybody before
        x = y = 0;
        if (_lane[i] == 0 || _step[i] >= 0 || Order[i] is not (OrderKind.Move or OrderKind.AttackMove or OrderKind.Retreat) || _goal[i] <= PathFinder.Safety) return false;
        if ((Tick + i & 3) == 0) _laneAt[i] = FindLane(i, out x, out y) ? Map.CellAt(x, y) + 1 : 0; // the ground beside the way is a long look, and four ticks are half a metre
        if (_laneAt[i] == 0) return false;
        (x, y) = (Map.CentreX(_laneAt[i] - 1), Map.CentreY(_laneAt[i] - 1));
        return true;
    }

    private bool FindLane(int i, out int x, out int y)
    {
        x = y = 0;
        List<PathFinder.Stop> path = _path[i];
        int next = _next[i], ahead = next + LaneAhead;
        if (path.Count - ahead < AtTheGoal) return false;
        for (int n = next; n <= ahead; n++) if (path[n].NotBefore > Tick) return false;
        int from = path[next].Cell, to = path[ahead].Cell;
        long dx = Map.CentreX(to) - Map.CentreX(from), dy = Map.CentreY(to) - Map.CentreY(from), far = Numbers.Sqrt(dx * dx + dy * dy);
        if (far == 0) return false;
        int free = FoldsFor; // stops until a bridge or ice: over them they go one behind the other
        if (Map.Bridges.Length > 0 || Map.HasIce || Map.HasRoads) for (int n = Math.Max(0, next - 1), last = Math.Min(path.Count, next + FoldsFor); n < last; n++) if (Map.IsDeck(path[n].Cell) || Map.IsFrozen(path[n].Cell, Tick)) { free = n - ahead; break; }
        if (free <= 0) return false;
        for (int lane = _lane[i] * free / FoldsFor, tries = 0; tries < 2; tries++, lane /= 2)
        {
            x = (int)(Map.CentreX(to) - dy * lane / far);
            y = (int)(Map.CentreY(to) + dx * lane / far);
            if (IsClear(i, X[i], Y[i], x, y) && IsClear(i, x, y, Map.CentreX(to), Map.CentreY(to)) && IsClear(i, X[i], Y[i], Map.CentreX(from), Map.CentreY(from))) return true; // never with something between it and the way
        }
        return false;
    }

    /// <summary>Whether the straight line to a point is good ground all along: no step, wall, mine or quicksand, and dry for a while.</summary>
    private bool IsClear(int i, int fromX, int fromY, int x, int y)
    {
        if (x < 0 || y < 0 || x >= Map.Wide * Map.CellSize || y >= Map.High * Map.CellSize) return false;
        Mover kind = Kind[i];
        ushort[]? mines = Map.MineCost(Team[i], kind);
        long dx = x - fromX, dy = y - fromY;
        int steps = (int)(Math.Max(Math.Abs(dx), Math.Abs(dy)) / (Map.CellSize / 2)) + 1, last = Map.CellAt(fromX, fromY);
        bool walls = Map.HasWalls, sands = Map.HasQuicksand && kind != Mover.Ship;
        for (int n = 1; n <= steps; n++)
        {
            int cell = Map.CellAt((int)(fromX + dx * n / steps), (int)(fromY + dy * n / steps));
            if (cell == last) continue;
            if (Map.IsBlocked(cell) || !Map.CanStep(kind, last, cell) || Map.LeadsNowhere(kind, last, cell) || mines != null && mines[cell] > 0 || walls && Map.IsWalled(Team[i], cell)) return false;
            if (sands && Map.IsQuicksand(cell)) return false;
            if (!Map.NeverCloses(kind, cell) && (Map.IsClosed(kind, cell, Tick) || Map.UntilClosed(kind, cell, Tick) < DryFor)) return false; // most ground stays dry
            last = cell;
        }
        return true;
    }
}
