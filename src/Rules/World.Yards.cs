namespace TidebreakWars.Rules;

// What a factory has made gathers in rows, each of one kind, and looks away from the factory. The way straight out of the door stays free,
// and there is room to drive between the rows. The rows begin where a new unit is sent to: at the gathering point, or in front of the
// door. Only who comes out of the factory stands like that: an order of the player means what it says. docs/drills.md, how units stand
public sealed partial class World
{
    private const int YardRow = 15_000;              // mm from one row to the next
    private const int YardLane = 7_000;              // mm: the way out of the door
    private const int YardAir = 2200;                // mm between two in one row
    private static ReadOnlySpan<int> Uneven => [0, 2000, 0, 0, 0, 0, 2000]; // mm that a place lies out of its row: people do not park like a parade
    private const int YardRows = 8, YardSide = 4;    // rows, and how many stand on each side of the lane

    private readonly int[] _yard;                    // the id of the factory in whose rows it stands, plus one, or 0. Below zero: it comes out of that one now, and has no order yet

    /// <summary>The next order of a new unit is the way out of its factory.</summary>
    internal void ComesOutOf(int i, int maker)
    {
        if (Kind[i] is Mover.Land or Mover.Hover && !IsGiant(i) && Has(i, Wit.Parks)) _yard[i] = -IdOf(maker) - 1;
    }

    /// <summary>Where a new unit goes when its factory has no gathering point: right before the door, and a ship towards the middle of the bay.</summary>
    internal int FrontOf(int maker, int unit)
    {
        int front = Math.Clamp(CellOf(maker) + Map.South(StartOf(Player[maker])) * (TypeOf(maker).Deep / 2 + (IsGiant(unit) ? 14 : 6)) * Map.Width, 0, Map.Cells - 1);
        return Kind[unit] is Mover.Ship or Mover.Hover && TypeOf(maker).OnWater && Has(unit, Wit.Berths) ? MiddleOfBay(front, IsTurned(unit)) : front;
    }

    /// <summary>Gives a new vehicle that is on its way out its place in the rows. Where there is none it goes as everybody does.</summary>
    private void GatherInRows(int i, int goal)
    {
        int maker = SlotOf(-_yard[i] - 1);
        _yard[i] = 0;
        if (maker < 0) return;
        if (TypeOf(maker).OnWater && Kind[i] == Mover.Hover && Has(i, Wit.Berths) && BerthFor(i, goal) is >= 0 and var berth)
        {
            // It comes from a Naval Yard: on the water it lies among the ships, and not wherever there is a gap.
            Release(i);
            Reserve(i, berth, 60 * Tide.TicksPerSecond);
            _goal[i] = berth;
            return;
        }
        bool turned = IsTurned(i);
        int own = OwnCell(goal, turned), region = Map.Region(Kind[i], CellOf(i)), yard = IdOf(maker) + 1;
        long gx = Map.CentreX(own), gy = Map.CentreY(own);
        (long mx, long my) = OwnPlace(X[maker], Y[maker], turned);
        int way = WayTo(gx - mx, gy - my);
        (int ax, int ay) = _ways[way];
        Span<int> kinds = stackalloc int[YardRows];
        kinds.Fill(-1);
        _lying.Clear();
        for (int o = 0; o < Count; o++)
        {
            if (o == i || !Alive[o] || Team[o] != Team[i] || Kind[o] is not (Mover.Land or Mover.Hover) || _spot[o] < 0) continue;
            int at = HasBerth(o) ? _berthAt[o] : _spot[o];
            (long ox, long oy) = OwnPlace(Map.CentreX(at), Map.CentreY(at), turned);
            if (Math.Abs(ox - gx) > YardRows * YardRow + 20_000 || Math.Abs(oy - gy) > YardRows * YardRow + 20_000) continue;
            int mine = _berth[o] > 0 ? OwnWay(_berth[o] - 1, turned) : -1;
            (int fx, int fy) = mine >= 0 ? _ways[mine] : !turned ? (FaceX[o], FaceY[o]) : (-FaceX[o], Map.Plan.Facing ? FaceY[o] : -FaceY[o]);
            _lying.Add(new Lies(ox, oy, fx, fy, TypeOf(o).Reach, TypeOf(o).Radius, mine));
            if (mine < 0 || _yard[o] != yard) continue;
            long row = ((ox - gx) * ax + (oy - gy) * ay) / 1000 + YardRow / 2;
            if (row >= 0 && row / YardRow < YardRows) kinds[(int)(row / YardRow)] = Type[o];
        }
        bool dry = Map.NeverCloses(Map.Shore(Kind[i]), goal);
        for (int pass = 0; pass < 2; pass++) // first the rows of its own kind, then an empty one
            for (int row = 0; row < YardRows; row++)
            {
                if (kinds[row] != (pass == 0 ? Type[i] : -1)) continue;
                for (int n = 0; n < 2 * YardSide; n++)
                {
                    long a = row * YardRow + Uneven[(row * 3 + n) % Uneven.Length], b = (YardLane / 2 + TypeOf(i).Radius + n / 2 * (2 * TypeOf(i).Radius + YardAir)) * ((n & 1) == 0 ? 1 : -1);
                    int x = (int)(gx + (a * ax - b * ay) / 1000), y = (int)(gy + (a * ay + b * ax) / 1000);
                    if (x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize) continue;
                    int cell = Map.CellAt(x, y);
                    if (!IsFreeBerth(i, Map.CentreX(cell), Map.CentreY(cell), ax, ay, 1000, 700) || !IsGroundFor(i, cell, ax, ay, region, turned, dry)) continue;
                    int place = OwnCell(cell, turned);
                    Release(i);
                    Reserve(i, place, 60 * Tide.TicksPerSecond);
                    (_goal[i], _berth[i], _berthAt[i], _nudges[i], _yard[i]) = (place, OwnWay(way, turned) + 1, place, 0, yard);
                    return;
                }
            }
    }

    private const int DoorWide = 3500, DoorDeep = 12_000; // mm from the middle of the door to each side, and out of it
    private bool[] _makes = [];                      // for each type of building: vehicles come out of it

    /// <summary>Whoever has nothing to do does not stand right before the door of a factory, but in its rows. True when it goes there.</summary>
    private bool LeavesTheDoor(int i)
    {
        if (Kind[i] is not (Mover.Land or Mover.Hover) || IsGiant(i) || !Has(i, Wit.Parks) || Order[i] != OrderKind.None || _guard[i] >= 0 || Aim[i] >= 0 || Locked[i] || IsMoving(i) || Stances[i] == Stance.HoldGround || Quiet(i) < 5 * Tide.TicksPerSecond) return false;
        if (_makes.Length == 0) _makes = [.. Enumerable.Range(0, Types.Count).Select(t => Types[t].IsBuilding && !Types[t].OnWater && Types.All.Any(u => u.Mover is Mover.Land or Mover.Hover && !u.IsBuilding && u.MadeBy.Contains(t)))];
        for (int o = 0; o < Count; o++)
        {
            if (Kind[o] != Mover.Fixed || !Alive[o] || Player[o] != Player[i] || !_makes[Type[o]]) continue;
            int south = Map.South(StartOf(Player[o])), front = (Y[i] - Y[o]) * south - TypeOf(o).Deep * Map.CellSize / 2;
            if (Math.Abs(X[i] - X[o]) > DoorWide || front < 0 || front > DoorDeep) continue;
            _yard[i] = -IdOf(o) - 1;
            _berth[i] = 0;
            GatherInRows(i, CellOf(o) + south * (TypeOf(o).Deep / 2 + 6) * Map.Width);
            if (_berth[i] == 0) return false;
            Step(i, _berthAt[i]);
            return true;
        }
        return false;
    }

    private bool IsGroundFor(int i, int cell, int ax, int ay, int region, bool turned, bool dry)
    {
        for (int n = -1; n <= 1; n++)
            for (int m = -1; m <= 1; m++)
            {
                long a = n * TypeOf(i).Reach, b = m * TypeOf(i).Radius;
                int x = Map.CentreX(cell) + (int)((a * ax - b * ay) / 1000), y = Map.CentreY(cell) + (int)((a * ay + b * ax) / 1000);
                if (x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize) return false;
                int at = OwnCell(Map.CellAt(x, y), turned);
                if (!Map.Has(at) || Map.Region(Kind[i], at) != region || !Map.CanPark(Kind[i], at) || dry && !Map.NeverCloses(Map.Shore(Kind[i]), at)) return false;
            }
        return true;
    }
}
