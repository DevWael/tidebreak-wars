namespace TidebreakWars.Rules;

// Jumping, climbing and digging: a unit crosses in a straight line what it would otherwise have to go round. It is one rule
// for all three, and for everything that stands on the ground. A way that has been found gets a shortcut (Shorten): two
// stops that do not touch. At the first one the unit sets off (SetOff), and until it is at the second one it follows no
// ground, meets nobody and does nothing else. CellOf says where it will come down, so whoever asks where it stands, what
// is under it and where its next way begins gets one answer.
public sealed partial class World
{
    private const int LeapPace = 1100, ClimbPace = 150;     // mm a tick; who digs goes as fast as he walks
    private const int LeapRest = 8 * Tide.TicksPerSecond, DigRest = 3 * Tide.TicksPerSecond;
    private const int LeastSaved = 14_000, LeastDig = 25_000; // mm of its way that a shortcut has to save, and the shortest way worth digging
    private const int BreaksUp = Tide.TicksPerSecond * 3 / 2; // how long he needs to climb out of his hole
    /// <summary>Who digs is seen by everybody who sees the place so long before he comes up: the ground shakes.</summary>
    public const int Shakes = 3 * Tide.TicksPerSecond;
    /// <summary>And from this near all the way, in mm.</summary>
    public const int ShakesWithin = 22_000;

    private readonly int[] _landsAt, _setOffAt;             // the tick in which a crossing ends, or 0, and the one in which it began
    private readonly int[] _overX, _overY, _downAt;         // where it began, in mm, and the cell where it ends
    private readonly int[] _crossFrom;                      // the tick from which it can do that again

    /// <summary>How a unit crosses something at this moment. None: it stands on the ground like everybody else.</summary>
    public Crossing CrossingOf(int i) => _landsAt[i] == 0 || IsLifted(i) ? Crossing.None : _aloft[i] != 0 ? Crossing.Lift : _hauled[i] ? Crossing.Haul : TypeOf(i).Crosses;
    /// <summary>How far it has come, from 0 to 1000.</summary>
    public int CrossedOf(int i) => _landsAt[i] == 0 ? 0 : Math.Clamp((Tick - _setOffAt[i]) * 1000 / Math.Max(1, _landsAt[i] - _setOffAt[i]), 0, 1000);
    /// <summary>Where the crossing began and where it ends, as cells.</summary>
    public (int From, int To) CrossingPlaces(int i) => (Map.CellAt(_overX[i], _overY[i]), _downAt[i]);
    /// <summary>Ticks until it can jump or dig again.</summary>
    public int CrossRestOf(int i) => Math.Max(0, _crossFrom[i] - Tick);
    /// <summary>It is under the ground, where nothing reaches it.</summary>
    public bool IsBelow(int i) => _landsAt[i] != 0 && CrossingOf(i) == Crossing.Dig;
    /// <summary>Ticks until somebody who digs comes up.</summary>
    public int UpIn(int i) => IsBelow(i) ? _landsAt[i] - Tick : 0;
    /// <summary>The cell under a unit, also while it jumps, climbs or digs over it. CellOf says where it comes down.</summary>
    public int CellUnder(int i) => _landsAt[i] == 0 ? CellOf(i) : Map.CellAt(X[i], Y[i]);
    /// <summary>Ticks until a crossing ends.</summary>
    public int LandsIn(int i) => _landsAt[i] == 0 ? 0 : _landsAt[i] - Tick;
    /// <summary>Whether it stands somewhere and can hold a place: not in the water, not on a jump, and no copy.</summary>
    public bool Holds(int i) => !IsSwimming(i) && _landsAt[i] == 0 && !IsCopy(i) && !TypeOf(i).IsSnare;

    /// <summary>On a jump only what shoots at aircraft hits it, and no blast.</summary>
    private bool CanBeHitBy(int i, Weapon gun) => gun.Flight == Flight.Torpedo && TypeOf(i).Foils && IsOnFoils(i) ? false : _landsAt[i] == 0 || !IsLifted(i) && CrossingOf(i) switch { Crossing.Dig => false, Crossing.Leap => gun.Ceiling >= 12, _ => true };

    /// <summary>Goes on with a crossing. Call it for each unit that is on one, in place of moving.</summary>
    private void Cross(int i)
    {
        if (_aloft[i] != 0) { Swing(i); return; }
        int oldX = X[i], oldY = Y[i], toX = Map.CentreX(_downAt[i]), toY = Map.CentreY(_downAt[i]), all = Math.Max(1, _landsAt[i] - _setOffAt[i]), gone = Math.Min(all, Tick + 1 - _setOffAt[i]);
        X[i] = _checkX[i] = _overX[i] + (int)((long)(toX - _overX[i]) * gone / all);
        Y[i] = _checkY[i] = _overY[i] + (int)((long)(toY - _overY[i]) * gone / all);
        if (!_hauled[i]) FaceTowards(i, toX - _overX[i], toY - _overY[i]);
        (_wayX[i], _wayY[i], _moved[i], _idle[i]) = (X[i] - oldX, Y[i] - oldY, true, 0);
        if (gone < all) return;
        Crossing how = CrossingOf(i);
        bool dug = how == Crossing.Dig;
        _landsAt[i] = 0;
        _crossFrom[i] = Math.Max(_crossFrom[i], Tick + (how switch { Crossing.Leap => LeapRest, Crossing.Dig => DigRest, _ => 0 }));
        if (dug) _busyUntil[i] = Tick + BreaksUp;
        Note(EventKind.Landed, i, (int)how);
        if (how == Crossing.Haul)
        {
            // What was its way lies somewhere else now. It looks for a new one, and drives when it is free.
            _hauled[i] = false;
            _step[i] = -1;
            if (IsMoving(i) && _goal[i] != -1) Request(i);
            return;
        }
        // It goes on from here. A longer way may have another shortcut.
        if (IsMoving(i)) { if (_next[i] < _path[i].Count - 1) Request(i); else if (_path[i][_next[i]].Cell == CellOf(i)) Arrive(i); }
    }

    // Long legs step up a cliff faster than a man with a rope.
    private int ClimbPaceOf(int i) => Kind[i] == Mover.Foot ? ClimbPace : Math.Max(ClimbPace, SpeedOf(i) * 6 / 10);

    private void SetOff(int i, int cell)
    {
        long dx = Map.CentreX(cell) - X[i], dy = Map.CentreY(cell) - Y[i];
        int far = Numbers.Sqrt(dx * dx + dy * dy), pace = TypeOf(i).Crosses switch { Crossing.Leap => LeapPace, Crossing.Climb => ClimbPaceOf(i), _ => Math.Max(1, SpeedOf(i)) };
        (_overX[i], _overY[i], _downAt[i], _setOffAt[i], _landsAt[i]) = (X[i], Y[i], cell, Tick, Tick + Math.Max(12, far / pace));
        Aim[i] = -1;
        Note(EventKind.SetOff, i, (int)TypeOf(i).Crosses);
    }

    /// <summary>Whether the next stop of a unit is the far end of a shortcut. Then it sets off as soon as it can, or waits for that.</summary>
    private bool TakesShortcut(int i, int target)
    {
        if (TypeOf(i).Crosses == Crossing.None || Near(i, target, 5500)) return false;
        if (_next[i] > 0 && !Near(i, _path[i][_next[i] - 1].Cell, 5000)) return false;
        if (!Near(i, target, TypeOf(i).CrossReach + 4000L)) return false;
        if (Tick < _crossFrom[i]) return true;
        if (IsSwimming(i) || !CanLand(i, target)) { Request(i); return true; }
        SetOff(i, target);
        return true;
    }

    /// <summary>Whether it can come down at a place now.</summary>
    private bool CanLand(int i, int cell) => Map.CanPark(Kind[i], cell) && !Map.IsClosed(Map.Shore(Kind[i]), cell, Tick);

    /// <summary>A new order for somebody who digs: he comes up at the next place on his way where he can.</summary>
    private void CutShort(int i)
    {
        if (!IsBelow(i) || _landsAt[i] - Tick <= Shakes) return;
        int toX = Map.CentreX(_downAt[i]), toY = Map.CentreY(_downAt[i]);
        long left = Numbers.Sqrt((long)(toX - X[i]) * (toX - X[i]) + (long)(toY - Y[i]) * (toY - Y[i]));
        for (long ahead = (long)SpeedOf(i) * Shakes; ahead < left; ahead += Map.CellSize)
        {
            int cell = Map.CellAt((int)(X[i] + (toX - X[i]) * ahead / left), (int)(Y[i] + (toY - Y[i]) * ahead / left));
            if (!CanLand(i, cell) || Map.Region(Kind[i], cell) != Map.Region(Kind[i], _downAt[i])) continue;
            (_overX[i], _overY[i], _setOffAt[i], _downAt[i]) = (X[i], Y[i], Tick, cell);
            _landsAt[i] = Tick + (int)(ahead / Math.Max(1, SpeedOf(i)));
            return;
        }
    }

    // ---- Finding a shortcut ----

    /// <summary>Puts a shortcut into the way that was found for a unit, when it saves enough.</summary>
    private void Shorten(int i)
    {
        UnitType type = TypeOf(i);
        List<PathFinder.Stop> path = _path[i];
        if (type.Crosses == Crossing.None || path.Count < 4 || _landsAt[i] != 0) return;
        if (type.Crosses == Crossing.Dig) { DigTo(i, path); return; }
        // How long the way is up to each of its stops, as if all of it were dry: a soldier who swims comes forward much slower.
        int speed = SpeedOf(i), count = Math.Min(path.Count, MostStops), last = CellOf(i);
        Span<int> far = stackalloc int[count];
        long all = 0;
        for (int n = 0; n < count; last = path[n++].Cell)
        {
            all += (long)Numbers.Sqrt(Map.Between(last, path[n].Cell)) * 100 / Math.Clamp(PathFinder.SpeedOn(Map, type.Tread, speed, path[n].Cell, Tick, Wades(i)) * 100 / speed, 20, 100);
            if (path[n].NotBefore > Tick) all = Math.Max(all, (long)(path[n].NotBefore - Tick) * speed);
            far[n] = (int)Math.Min(all, int.MaxValue / 2);
        }
        int from = -2, to = -1;
        long most = LeastSaved;
        // From where it stands (-1), or from every third stop, to every later one that is near enough.
        for (int a = -1; a < count - 2; a += 3)
        {
            int start = a < 0 ? CellOf(i) : path[a].Cell, gone = a < 0 ? 0 : far[a];
            if (a >= 0 && !Map.CanPark(Kind[i], start) || Map.IsClosed(Map.Shore(Kind[i]), start, Tick)) continue;
            for (int b = count - 1; b > a + 2; b -= 2)
            {
                if (far[b] - gone <= most) break;       // nearer ones save even less
                long straight = Map.Between(start, path[b].Cell);
                if (straight > (long)type.CrossReach * type.CrossReach) continue;
                int over = Numbers.Sqrt(straight);
                long saved = far[b] - gone - (type.Crosses == Crossing.Climb ? (long)over * speed / ClimbPaceOf(i) : (long)over * speed / LeapPace);
                if (saved <= most || !CanLand(i, path[b].Cell) || type.Crosses == Crossing.Climb && !IsCliff(start, path[b].Cell)) continue;
                (most, from, to) = (saved, a, b);
            }
        }
        if (to < 0) return;
        path.RemoveRange(from + 1, to - from - 1);
        _neckSeen[i] = 0;
    }
    private const int MostStops = 600;

    /// <summary>Whether it can be climbed: dry rock between two places, no wall of a building.</summary>
    private bool IsCliff(int from, int to)
    {
        int x = from % Map.Width, y = from / Map.Width, dx = to % Map.Width - x, dy = to / Map.Width - y, steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        for (int n = 1; n < steps; n++)
        {
            int cell = (y + dy * n / steps) * Map.Width + x + dx * n / steps;
            if (Map.IsBlocked(cell) || Map.IsClosed(Mover.Land, cell, Tick)) return false;
        }
        return true;
    }

    /// <summary>Who was sent somewhere and has no fight goes under the ground, as far as it stays dry until he is there.</summary>
    private void DigTo(int i, List<PathFinder.Stop> path)
    {
        if (Order[i] != OrderKind.Move || Tick - _lastHit[i] < Tide.TicksPerSecond || IsSwimming(i)) return;
        int goal = path[^1].Cell;
        // To a tunnel he walks, and goes in like everybody else.
        for (int other = 0; other < Count; other++) if (Alive[other] && TypeOf(other).Tunnel && Team[other] == Team[i] && DistanceTo(other, Map.CentreX(goal), Map.CentreY(goal)) <= Mouth) return;
        int best = DigEnd(i, goal);
        if (best < 0) return;
        path.Clear();
        path.Add(new PathFinder.Stop(best, 0));
        if (best != goal) path.Add(new PathFinder.Stop(goal, 0)); // from there he looks for a way again
    }

    /// <summary>How far on the straight way to a place he gets below the ground, or -1.</summary>
    internal int DigEnd(int i, int goal)
    {
        int here = CellOf(i), x = here % Map.Width, y = here / Map.Width, dx = goal % Map.Width - x, dy = goal / Map.Width - y, steps = Math.Max(Math.Abs(dx), Math.Abs(dy)), best = -1;
        for (int n = 1; n <= steps; n++)
        {
            int cell = (y + dy * n / steps) * Map.Width + x + dx * n / steps, far = Numbers.Sqrt(Map.Between(here, cell));
            if (far > TypeOf(i).CrossReach || !Map.Has(cell) || Map.IsClosed(Mover.Land, cell, Tick) || Map.IsClosed(Mover.Land, cell, Tick + far / Math.Max(1, SpeedOf(i)))) break;
            if (far >= LeastDig && CanLand(i, cell) && Map.Region(Kind[i], cell) == Map.Region(Kind[i], here)) best = cell;
        }
        return best;
    }
}
