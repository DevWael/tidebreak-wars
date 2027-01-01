namespace TidebreakWars.Rules;

// Near is what is near by the way. An army that was sent into a fort got places in a block around the goal, and some of them lay behind the
// wall: there they stood for good, near the point and on the wrong side. docs/drills.md, seen in a match
public sealed partial class World
{
    private const int InsideReach = 36;              // cells around the goal that are looked at
    private const int WallsWithin = 24;              // cells: a place further from the goal than this is no part of a block any more
    private readonly List<int> _inside = [];         // the cells around a goal, by the length of the way to them
    private readonly HashSet<int> _insideSeen = [];
    private (int Goal, Mover Kind, int Tick, bool Turned, int Team) _insideOf = (-1, default, -1, false, 0);

    /// <summary>The place for one of a group: the one it was dealt, or when that lies behind a wall the nearest free one on the side of the goal.</summary>
    private int OnThisSide(int i, int place, int goal)
    {
        Mover kind = Kind[i];
        if (goal < 0 || goal == place || kind is not (Mover.Land or Mover.Hover or Mover.Foot) || IsGiant(i) || !Has(i, Wit.Parks)) return place;
        int region = Map.Region(kind, CellOf(i));
        int free = FreePlace(i, Player[i], kind, place, region);
        if (free < 0 || Map.Region(kind, goal) != region || !Map.InGrid(goal) || IsOpenBetween(kind, goal, free, Team[i])) return place;
        LookAround(kind, goal, IsTurned(i), Team[i]);
        int beeline = Math.Max(Math.Abs(free % Map.Width - goal % Map.Width), Math.Abs(free / Map.Width - goal / Map.Width));
        if (beeline > WallsWithin || _inside.IndexOf(free) is >= 0 and var n && n < 9 * (beeline + 3) * (beeline + 3)) return place; // round a rock it is not far
        foreach (int cell in _inside)
            if (Map.CanPark(kind, cell) && Map.Region(kind, cell) == region && (_finder.ReservedUntil[Team[i]][cell] <= Tick || _reservedBy[Team[i]][cell] == i)) return cell;
        return place;
    }

    /// <summary>No step in the straight line between two cells is too high, whatever the sea does.</summary>
    private bool IsOpenBetween(Mover kind, int from, int to, int team)
    {
        int fx = Map.CentreX(from), fy = Map.CentreY(from), dx = Map.CentreX(to) - fx, dy = Map.CentreY(to) - fy;
        int steps = Math.Max(Math.Abs(dx), Math.Abs(dy)) / 1000 + 1, last = from;
        for (int n = 1; n <= steps; n++)
        {
            int cell = Map.CellAt(fx + (int)((long)dx * n / steps), fy + (int)((long)dy * n / steps));
            if (cell == last) continue;
            if (!Map.CanStep(kind, last, cell) || Map.HasWalls && Map.IsWalled(team, cell)) return false;
            last = cell;
        }
        return true;
    }

    /// <summary>All cells that a unit gets to from the goal, the nearest by the way first. The same for a whole order.</summary>
    private void LookAround(Mover kind, int goal, bool turned, int team)
    {
        if (_insideOf == (goal, kind, Tick, turned, team)) return;
        _insideOf = (goal, kind, Tick, turned, team);
        _inside.Clear();
        _insideSeen.Clear();
        _inside.Add(goal);
        _insideSeen.Add(goal);
        int width = Map.Width, gx = goal % width, gy = goal / width;
        for (int n = 0; n < _inside.Count; n++)
        {
            int cell = _inside[n], steps = Map.StepsFrom(kind, cell);
            foreach (int straight in (ReadOnlySpan<int>)[1, 3, 4, 6]) // the four sides, so that a gap between two corners is none
            {
                int way = !turned ? straight : Map.Plan.Facing ? straight switch { 3 => 4, 4 => 3, _ => straight } : 7 - straight;
                if ((steps >> way & 1) == 0) continue;
                int next = cell + way switch { 1 => -width, 3 => -1, 4 => 1, _ => width };
                if (Math.Abs(next % width - gx) <= InsideReach && Math.Abs(next / width - gy) <= InsideReach && !(Map.HasWalls && Map.IsWalled(team, next)) && _insideSeen.Add(next)) _inside.Add(next);
            }
        }
    }
}
