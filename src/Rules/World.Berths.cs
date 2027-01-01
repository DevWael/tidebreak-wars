namespace TidebreakWars.Rules;

// Where many stand. A ship gets a berth and not a point: as long and as broad as it is, with water around it, and with the bow the same
// way as those that lie there already. The berths lie in rows that belong to the map, so ships from different orders share them. When a
// bay is full, the next free berth is outside, and nobody anchors where he would close a narrow water. docs/drills.md, how units stand
public sealed partial class World
{
    private const int RowOfShips = 12_000;           // mm from the middle of a ship to the middle of the one beside it. A broader one takes a second row
    private const int WaterAhead = 4000, WaterAbeam = 2500; // mm between two hulls
    private const int BerthReach = 120_000;              // mm from the goal, and twice as far when all are taken
    private const int RightThere = 30_000;           // mm from the goal
    private const int Detour = 50_000;               // mm: so much further it goes so as not to lie in a narrow water
    private const int SameBow = 70_000;              // mm: so near to the goal others show it which way to look
    private const int Drifts = 14_000, DriftPace = 90; // mm, and mm a tick: so near to its berth it does not turn and sail for it
    private const int Fairway = 24_000;              // mm before and behind a narrow water that stay free
    private const int NarrowWater = 20;              // cells from shore to shore

    private readonly int[] _berth;                   // which way it looks where it lies: 1 to 8, or 0
    private readonly int[] _berthAt;                 // and the cell
    private readonly int[] _nudges;                  // how often it has gone back there after somebody pushed it away

    private static readonly (int X, int Y)[] _ways = [(1000, 0), (707, 707), (0, 1000), (-707, 707), (-1000, 0), (-707, -707), (0, -1000), (707, -707)];

    private readonly record struct Lies(long X, long Y, int FaceX, int FaceY, int Long, int Broad, int Way);
    private readonly List<Lies> _lying = [];
    private bool _deepOnly;                          // NearestBerth looks for a place where a submarine can hide at every tide

    // Both sides look at the map from their own start, so that the same order gives mirrored places.
    private int OwnCell(int cell, bool turned) => turned ? Map.Opposite(cell) : cell;
    private int OwnWay(int way, bool turned) => !turned ? way : Map.Plan.Facing ? 4 - way & 7 : way + 4 & 7;
    private (long X, long Y) OwnPlace(int x, int y, bool turned) => !turned ? (x, y) : (Map.Width * Map.CellSize - x, Map.Plan.Facing ? y : Map.Height * Map.CellSize - y);

    private static int WayTo(long dx, long dy)
    {
        long wide = Math.Abs(dx), high = Math.Abs(dy);
        if (wide * 5 > high * 12) return dx >= 0 ? 0 : 4;
        if (high * 5 > wide * 12) return dy >= 0 ? 2 : 6;
        return dx >= 0 ? dy >= 0 ? 1 : 7 : dy >= 0 ? 3 : 5;
    }

    /// <summary>The berth for a ship that is nearest to a cell, or -1.</summary>
    private int BerthFor(int i, int goal, bool again = false)
    {
        if (!Map.InGrid(goal)) return -1;
        if (TypeOf(i).Seats > 0 && IsNearShore(goal, Map.Region(Mover.Ship, CellOf(i)))) return -1; // it goes there to land somebody or to fetch him
        bool turned = IsTurned(i);
        int region = Map.Region(Mover.Ship, Kind[i] == Mover.Ship ? CellOf(i) : goal), own = OwnCell(goal, turned);
        if (region < 0) return -1; // a hovercraft with a gathering point on land
        long gx = Map.CentreX(own), gy = Map.CentreY(own);
        long nearest = (long)SameBow * SameBow;
        int way = -1;
        _lying.Clear();
        for (int o = 0; o < Count; o++)
        {
            if (o == i || !Alive[o] || Kind[o] != Mover.Ship && (Kind[o] != Mover.Hover || _berth[o] == 0) || Team[o] != Team[i] || _spot[o] < 0) continue;
            int at = Order[o] == OrderKind.Attack ? CellOf(o) : HasBerth(o) ? _berthAt[o] : _spot[o]; // where it lies or will lie
            (long ox, long oy) = OwnPlace(Map.CentreX(at), Map.CentreY(at), turned);
            if (Math.Abs(ox - gx) > 2 * BerthReach + 40_000 || Math.Abs(oy - gy) > 2 * BerthReach + 40_000) continue;
            int mine = _berth[o] > 0 ? OwnWay(_berth[o] - 1, turned) : -1;
            (int fx, int fy) = mine >= 0 ? _ways[mine] : !turned ? (FaceX[o], FaceY[o]) : (-FaceX[o], Map.Plan.Facing ? FaceY[o] : -FaceY[o]);
            _lying.Add(new Lies(ox, oy, fx, fy, TypeOf(o).Reach, TypeOf(o).Radius, mine));
            long far = (ox - gx) * (ox - gx) + (oy - gy) * (oy - gy);
            if (mine >= 0 && far < nearest) (nearest, way) = (far, mine);
        }
        if (way < 0)
        {
            (long hx, long hy) = OwnPlace(X[i], Y[i], turned);
            way = !again ? WayTo(gx - hx, gy - hy) : _berth[i] > 0 ? OwnWay(_berth[i] - 1, turned) : !turned ? WayTo(FaceX[i], FaceY[i]) : WayTo(-FaceX[i], Map.Plan.Facing ? FaceY[i] : -FaceY[i]); // it lies there already: the others will follow its bow
        }
        bool calm = again || Map.NeverCloses(Mover.Ship, goal), careful = again || !IsNarrowWater(own, region, turned);
        // A submarine that is sent to where it could not hide at ebb would leave again by itself later. So it goes to deep water at once if there is any close by. If not, the order counts.
        int cell = -1;
        if (TypeOf(i).Dives > 0 && Stances[i] != Stance.HoldGround && !IsAlwaysDeep(goal))
        {
            _deepOnly = true;
            cell = NearestBerth(i, gx, gy, way, region, turned, calm, Map.Floor[goal], false, RightThere);
            _deepOnly = false;
        }
        if (cell < 0) cell = NearestBerth(i, gx, gy, way, region, turned, calm, Map.Floor[goal], again, RightThere); // close to where it was sent it may lie in a narrow water
        if (cell < 0)
        {
            // Further away only where the water leads there: not to the other side of the land.
            Sound(own, region, turned);
            cell = NearestBerth(i, gx, gy, way, region, turned, calm, Map.Floor[goal], careful, BerthReach, own);
        }
        if (cell < 0) cell = NearestBerth(i, gx, gy, way, region, turned, calm, Map.Floor[goal], careful, 2 * BerthReach);
        // In a river all water is narrow. Then it lies where it was sent, and not far away for the sake of the others.
        if (careful && (cell < 0 || Apart(cell) > Detour) && NearestBerth(i, gx, gy, way, region, turned, calm, Map.Floor[goal], false, BerthReach) is >= 0 and var close && (cell < 0 || Apart(cell) - Apart(close) > Detour)) cell = close;
        if (cell < 0) return -1;
        (_berth[i], _berthAt[i]) = (OwnWay(way, turned) + 1, cell);
        _nudges[i] = 0;
        return cell;

        int Apart(int berth) => Numbers.Sqrt(Map.Between(berth, goal));
    }

    /// <summary>Goes along each row from the middle outwards, until the first free berth on either side.</summary>
    private int NearestBerth(int i, long gx, long gy, int way, int region, bool turned, bool calm, int floor, bool careful, int within, int from = -1)
    {
        (int ax, int ay) = _ways[way];
        // The rows are counted from the middle of the map, which is the same place for both sides.
        long fromX = gx - Map.Width * Map.CellSize / 2, fromY = gy - Map.Height * Map.CellSize / 2, across = (fromY * ax - fromX * ay) / 1000;
        long row = across / RowOfShips * RowOfShips - across;
        long least = (long)within * within;
        int best = -1;
        for (int n = 0; n <= 2 * (within / RowOfShips); n++)
        {
            long b = row + (n + 1) / 2 * RowOfShips * ((n & 1) == 0 ? 1 : -1);
            if (b * b >= least) continue;
            for (int side = 1; side >= -1; side -= 2)
                for (long a = side > 0 ? 0 : -Map.CellSize; ; a += side * Map.CellSize)
                {
                    long far = a * a + b * b;
                    if (far >= least) break;
                    int x = (int)(gx + (a * ax - b * ay) / 1000), y = (int)(gy + (a * ay + b * ax) / 1000);
                    if (x < 0 || y < 0 || x >= Map.Width * Map.CellSize || y >= Map.Height * Map.CellSize) break;
                    int cell = Map.CellAt(x, y);
                    if (from >= 0 && !IsNearByWater(from, cell) || !IsFreeBerth(i, Map.CentreX(cell), Map.CentreY(cell), ax, ay, WaterAhead, WaterAbeam) || !IsWaterFor(i, cell, ax, ay, region, turned, calm, floor) || _deepOnly && !IsAlwaysDeep(OwnCell(cell, turned)) || careful && Closes(i, cell, ax, ay, region, turned)) continue;
                    (least, best) = (far, cell);
                    break;
                }
        }
        return best < 0 ? -1 : OwnCell(best, turned);
    }

    private bool IsNearShore(int cell, int region)
    {
        const int Near = 8; // cells
        int x = cell % Map.Width, y = cell / Map.Width;
        for (int down = -Near; down <= Near; down += 2)
            for (int across = -Near; across <= Near; across += 2)
                if ((uint)(x + across) < Map.Wide && (uint)(y + down) < Map.High && Map.Region(Mover.Ship, (y + down) * Map.Width + x + across) != region) return true;
        return false;
    }

    private bool IsFreeBerth(int i, long x, long y, int ax, int ay, int ahead, int beside)
    {
        int reach = TypeOf(i).Reach + ahead, broad = TypeOf(i).Radius + beside;
        foreach (ref readonly Lies one in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_lying))
        {
            long dx = one.X - x, dy = one.Y - y;
            long same = Math.Abs((long)one.FaceX * ax + (long)one.FaceY * ay) / 1000, cross = Math.Abs((long)one.FaceY * ax - (long)one.FaceX * ay) / 1000; // of 1000
            if (Math.Abs(dx * ax + dy * ay) / 1000 < reach + (same * one.Long + cross * one.Broad) / 1000 && Math.Abs(dy * ax - dx * ay) / 1000 < broad + (cross * one.Long + same * one.Broad) / 1000) return false;
        }
        return true;
    }

    private const int SoundReach = 60;                    // of two cells each: so far around the goal it knows how long the way is
    private readonly List<int> _soundings = [];      // for each place around the goal the steps that a ship needs to it
    private readonly Queue<int> _toSound = [];

    /// <summary>How far it is by water from a cell to all places around it.</summary>
    private void Sound(int own, int region, bool turned)
    {
        const int Side = 2 * SoundReach + 1;
        System.Runtime.InteropServices.CollectionsMarshal.SetCount(_soundings, Side * Side);
        Span<int> steps = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_soundings);
        steps.Fill(-1);
        steps[SoundReach * Side + SoundReach] = 0;
        _toSound.Clear();
        _toSound.Enqueue(SoundReach * Side + SoundReach);
        int left = own % Map.Width - 2 * SoundReach, top = own / Map.Width - 2 * SoundReach;
        while (_toSound.TryDequeue(out int place))
            for (int n = 0; n < 9; n++)
            {
                int x = place % Side + n % 3 - 1, y = place / Side + n / 3 - 1;
                if ((uint)x >= Side || (uint)y >= Side || steps[y * Side + x] >= 0) continue;
                int cx = left + 2 * x, cy = top + 2 * y;
                if ((uint)cx >= (uint)Map.Width || (uint)cy >= (uint)Map.Height || OwnCell(cy * Map.Width + cx, turned) is var at && (!Map.Has(at) || Map.Region(Mover.Ship, at) != region)) continue;
                steps[y * Side + x] = steps[place] + 1;
                _toSound.Enqueue(y * Side + x);
            }
    }

    /// <summary>
    /// The middle of all the water within 90 m of a dock, as a ship sails. New ships lie around it: counted from the dock, the mouth of the bay is as near as its
    /// other side, and they filled the mouth while half of the bay was empty.
    /// </summary>
    private int MiddleOfBay(int front, bool turned)
    {
        const int Side = 2 * SoundReach + 1, Near = 22; // steps of 4 m
        int region = Map.Region(Mover.Ship, front), own = OwnCell(front, turned);
        if (region < 0) return front;
        Sound(own, region, turned);
        long sumX = 0, sumY = 0;
        int all = 0;
        for (int n = 0; n < Side * Side; n++) if (_soundings[n] is >= 0 and <= Near) (sumX, sumY, all) = (sumX + n % Side, sumY + n / Side, all + 1);
        int best = -1, nearest = int.MaxValue;
        for (int n = 0; n < Side * Side; n++)
            if (_soundings[n] is >= 0 and <= Near && Square((int)(n % Side - sumX / all)) + Square((int)(n / Side - sumY / all)) is var far && far < nearest) (nearest, best) = ((int)far, n);
        return OwnCell((own / Map.Width + (best / Side - SoundReach) * 2) * Map.Width + own % Map.Width + (best % Side - SoundReach) * 2, turned);
    }

    private bool IsNearByWater(int own, int cell)
    {
        int dx = cell % Map.Width - own % Map.Width, dy = cell / Map.Width - own / Map.Width, x = dx / 2 + SoundReach, y = dy / 2 + SoundReach;
        return (uint)x <= 2 * SoundReach && (uint)y <= 2 * SoundReach && _soundings[y * (2 * SoundReach + 1) + x] is >= 0 and var steps && steps <= Math.Max(Math.Abs(dx), Math.Abs(dy)) * 4 / 5 + 5; // straight on it is half of that
    }

    /// <summary>Whether there is water for it from the bow to the stern, and at both sides, that does not fall dry earlier than where it was sent.</summary>
    private bool IsWaterFor(int i, int cell, int ax, int ay, int region, bool turned, bool calm, int floor)
    {
        int reach = TypeOf(i).Reach, broad = TypeOf(i).Radius, x = Map.CentreX(cell), y = Map.CentreY(cell);
        for (int n = -2; n <= 2; n++) if (!IsWater(x + ax * (reach * n / 2) / 1000, y + ay * (reach * n / 2) / 1000)) return false;
        return IsWater(x - ay * broad / 1000, y + ax * broad / 1000) && IsWater(x + ay * broad / 1000, y - ax * broad / 1000);

        bool IsWater(int px, int py)
        {
            if (px < 0 || py < 0 || px >= Map.Width * Map.CellSize || py >= Map.Height * Map.CellSize) return false;
            int at = OwnCell(Map.CellAt(px, py), turned);
            return Map.Has(at) && Map.Region(Mover.Ship, at) == region && Map.CanPark(Mover.Ship, at) && (Map.NeverCloses(Mover.Ship, at) || !calm && Map.Floor[at] <= floor);
        }
    }

    /// <summary>Whether its bow, its middle or its stern would lie in a narrow water.</summary>
    private bool Closes(int i, int cell, int ax, int ay, int region, bool turned)
    {
        int reach = TypeOf(i).Reach;
        for (int n = -1; n <= 1; n++) if (IsNarrowWater(Map.CellAt(Map.CentreX(cell) + n * reach / 1000 * ax, Map.CentreY(cell) + n * reach / 1000 * ay), region, turned)) return true;
        // Nor right before it: the way in and out goes straight on there.
        for (int n = 0; n < 12; n++)
        {
            int far = (n / 4 + 1) * (reach + Fairway) / 3, x = Map.CentreX(cell) + _ways[n % 4 * 2].X * (far / 100) / 10, y = Map.CentreY(cell) + _ways[n % 4 * 2].Y * (far / 100) / 10;
            if (x >= 0 && y >= 0 && x < Map.Width * Map.CellSize && y < Map.Height * Map.CellSize && Map.CellAt(x, y) is var there && OwnCell(there, turned) is var at && Map.Has(at) && Map.Region(Mover.Ship, at) == region && IsNarrowWater(there, region, turned)) return true;
        }
        return false;
    }

    /// <summary>A strait or the mouth of a harbour: there is a shore on both sides. Who anchored there would lock the others in.</summary>
    private bool IsNarrowWater(int own, int region, bool turned)
    {
        for (int n = 0; n < 4; n += 2) if (Shore(_ways[n].X, _ways[n].Y) + Shore(-_ways[n].X, -_ways[n].Y) <= NarrowWater) return true;
        return false;

        int Shore(int dx, int dy)
        {
            for (int far = 1; far <= NarrowWater; far++)
            {
                int px = Map.CentreX(own) + dx * far * Map.CellSize / 1000, py = Map.CentreY(own) + dy * far * Map.CellSize / 1000;
                if (px < 0 || py < 0 || px >= Map.Width * Map.CellSize || py >= Map.Height * Map.CellSize) return NarrowWater;
                if (OwnCell(Map.CellAt(px, py), turned) is var at && (!Map.Has(at) || Map.Region(Mover.Ship, at) != region)) return far;
            }
            return NarrowWater;
        }
    }

    private bool IsAtAnchor(int i) => _berth[i] != 0 && Order[i] == OrderKind.None && _guard[i] < 0 && Near(i, _berthAt[i], HomeWithin);
    private const int HomeWithin = 60_000; // mm: whoever is further away after a fight stays there

    /// <summary>After an attack or a patrol, when it is quiet: a friend lies so near that a player could not tell them apart.</summary>
    private bool LiesTooTight(int i)
    {
        if (!Has(i, Wit.Berths) || Order[i] != OrderKind.None || _guard[i] >= 0 || Aim[i] >= 0 || Locked[i] || Stances[i] == Stance.HoldGround || Quiet(i) < 5 * Tide.TicksPerSecond) return false;
        // It fled from the falling water to the very edge of the deep, and a push would set it aground. So it lies down where the water stays.
        if (!Map.NeverCloses(Mover.Ship, CellOf(i))) return Map.Clock.Phase(Tick) is TidePhase.Flood or TidePhase.Falling && !Map.IsClosed(Mover.Ship, CellOf(i), Tick);
        for (int o = 0; o < Count; o++)
        {
            if (o == i || !Alive[o] || Kind[o] != Mover.Ship || Team[o] != Team[i] || Order[o] != OrderKind.None) continue;
            // Beside each other they may lie close. With the bow of one towards the side of the other it is a heap.
            int air = Math.Abs((long)FaceX[i] * FaceX[o] + (long)FaceY[i] * FaceY[o]) < 906_000 ? TooTightAcross : TooTight; // 25 degrees
            long dx = X[o] - X[i], dy = Y[o] - Y[i], reach = TypeOf(i).Reach + TypeOf(o).Reach + air;
            if (dx * dx + dy * dy >= reach * reach) continue;
            int radii = TypeOf(i).Radius + TypeOf(o).Radius + air;
            foreach (int mine in TypeOf(i).Hull)
                foreach (int theirs in TypeOf(o).Hull)
                    if (Square(dx + (FaceX[o] * theirs - FaceX[i] * mine) / 1000) + Square(dy + (FaceY[o] * theirs - FaceY[i] * mine) / 1000) < (long)radii * radii) return true;
        }
        return false;
    }
    private const int TooTight = 1200, TooTightAcross = 8000; // mm between two hulls

    /// <summary>The cell of its berth or its place in a row, or -1.</summary>
    internal int BerthAt(int i) => _berth[i] != 0 ? _berthAt[i] : -1;

    /// <summary>It is his while he fights near it, too.</summary>
    private bool HasBerth(int i) => _berth[i] != 0 && Order[i] is OrderKind.None or OrderKind.Move or OrderKind.Retreat && (Order[i] != OrderKind.None || Near(i, _berthAt[i], HomeWithin));

    /// <summary>Whoever comes in last pushes a little. When it is quiet again a ship goes back to its berth, a few times.</summary>
    private bool GoesBackToBerth(int i)
    {
        if (Kind[i] == Mover.Ship && _berth[i] == 0 && LiesTooTight(i) && BerthFor(i, CellOf(i), again: true) >= 0) { Step(i, _berthAt[i]); return true; }
        if (!IsAtAnchor(i) || Aim[i] >= 0 || Locked[i] || Near(i, _berthAt[i], 2000)) return false;
        int tries = ++_nudges[i];
        if (Kind[i] == Mover.Ship && Near(i, _berthAt[i], Drifts) && tries % 5 != 0) return false; // it drifts there
        if (tries > 60) { _berthAt[i] = CellOf(i); return false; } // so be it
        if (Kind[i] != Mover.Ship && tries > 6) { _berthAt[i] = CellOf(i); return false; }
        if (Kind[i] == Mover.Ship && tries % 5 == 0) { BerthFor(i, CellOf(i), again: true); _nudges[i] = tries; } // somebody lies there: the next free one
        Step(i, _berthAt[i]);
        return true;
    }

    private static ReadOnlySpan<int> Skewed => [0, 70, -45, 25, -80, 50, -20]; // of 1000: up to 4.6 degrees

    /// <summary>A ship at its berth turns its bow the way of the others, and drifts the last metres to its place without turning for them.</summary>
    private void LieInRow(int i, ref int moveX, ref int moveY)
    {
        if (!IsAtAnchor(i) || !Near(i, _berthAt[i], Drifts)) return;
        (int x, int y) = _ways[_berth[i] - 1];
        // Vehicles do not park like a parade: each place has its own few degrees, the same for both sides. A fleet in a full bay needs the room.
        bool turned = IsTurned(i);
        int own = OwnCell(_berthAt[i], turned), skew = _yard[i] <= 0 ? 0 : Skewed[(own % Map.Width * 5 + own / Map.Width * 3) % Skewed.Length] * (turned && Map.Plan.Facing ? -1 : 1);
        FaceTowards(i, x - y * skew / 1000, y + x * skew / 1000);
        if (Kind[i] != Mover.Ship) return; // no tank slides sideways
        int dx = Map.CentreX(_berthAt[i]) - X[i], dy = Map.CentreY(_berthAt[i]) - Y[i], far = Numbers.Sqrt((long)dx * dx + (long)dy * dy);
        if (far < 300 || !Map.NeverCloses(Mover.Ship, _berthAt[i]) && (Map.NeverCloses(Mover.Ship, CellOf(i)) || Map.UntilClosed(Mover.Ship, _berthAt[i], Tick) < Map.UntilClosed(Mover.Ship, CellOf(i), Tick))) return; // not to where the water goes earlier
        int step = Math.Min(far, DriftPace);
        (moveX, moveY) = ((int)((long)dx * step / far), (int)((long)dy * step / far));
    }

    /// <summary>A fleet with an order often waits at the mouth of a bay until the water is high enough. All turn the bow the way they are going to sail, and drift apart where hull lies at hull.</summary>
    private void LieWaiting(int i, ref int moveX, ref int moveY)
    {
        if (!Has(i, Wit.Berths) || Aim[i] >= 0 || Order[i] is not (OrderKind.Move or OrderKind.AttackMove) || _goal[i] <= PathFinder.Safety && _later[i] < 0) return; // not when it flees
        List<PathFinder.Stop> path = _path[i];
        if (_next[i] < path.Count)
        {
            // The way over the place that is closed now: it is the same for all who wait for it, wherever they lie.
            int gate = _next[i];
            while (gate < path.Count - 1 && gate < _next[i] + 60 && path[gate].NotBefore <= Tick) gate++;
            if (path[gate].NotBefore <= Tick + 8 * Tide.TicksPerSecond) return; // it only lets somebody through, or goes on in a moment
            int from = gate > 0 ? path[gate - 1].Cell : CellOf(i), ahead = path[Math.Min(path.Count - 1, gate + 10)].Cell;
            (int x, int y) = _ways[WayTo(Map.CentreX(ahead) - Map.CentreX(from), Map.CentreY(ahead) - Map.CentreY(from))];
            FaceTowards(i, x, y);
        }
        long awayX = 0, awayY = 0;
        for (int o = 0; o < Count; o++)
        {
            if (o == i || Kind[o] != Mover.Ship || !Alive[o] || Team[o] != Team[i]) continue;
            int reach = TypeOf(i).Reach + TypeOf(o).Reach + WaterAbeam, radii = TypeOf(i).Radius + TypeOf(o).Radius + WaterAbeam;
            long dx = X[i] - X[o], dy = Y[i] - Y[o];
            if (dx * dx + dy * dy >= (long)reach * reach) continue;
            foreach (int mine in TypeOf(i).Hull)
                foreach (int theirs in TypeOf(o).Hull)
                {
                    long ax = dx + (FaceX[i] * mine - FaceX[o] * theirs) / 1000, ay = dy + (FaceY[i] * mine - FaceY[o] * theirs) / 1000;
                    if (ax * ax + ay * ay < (long)radii * radii) (awayX, awayY) = (awayX + ax, awayY + ay);
                }
        }
        int far = Numbers.Sqrt(awayX * awayX + awayY * awayY);
        if (far == 0) return;
        int cell = CellOf(i), there = Map.CellAt((int)Math.Clamp(X[i] + awayX * 4000 / far, 0, Map.Width * Map.CellSize - 1), (int)Math.Clamp(Y[i] + awayY * 4000 / far, 0, Map.Height * Map.CellSize - 1));
        if (!Map.Has(there) || !Map.IsSafe(Team[i], Mover.Ship, there) || !Map.NeverCloses(Mover.Ship, there)) return; // never towards the shallows
        (moveX, moveY) = ((int)(awayX * DriftPace / far), (int)(awayY * DriftPace / far));
    }
}
