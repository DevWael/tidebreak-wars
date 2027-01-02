namespace TidebreakWars.Rules;

// Where it is narrow, one goes after the other. Of two friends who are both on their way, the one with less of his way left goes first: the other
// makes room and slows down before he touches him. Since that is an order among all of them, somebody can always go on, and nobody
// is pushed back and forth. Before, both pushed with the same force, and in front of a bridge a whole army shook on the spot. docs/drills.md
public sealed partial class World
{
    private const int Behind = 1500;                // mm: from this gap on it slows down for the one in front
    private const int NoCloser = 250;               // mm: and here it stands

    private const int Grazes = 250;                 // of 1000: who is less in its way than this does not slow it down
    private const int GivesWay = 50, HoldsLine = 12; // percent of an overlap that the one who waits is pushed, and the one who goes first
    private const int Merges = 24_000;              // mm before a bridge at which those from the wrong side join the column

    private readonly int[] _yields;                 // the last tick in which it stood because somebody else goes first

    private bool Queues(int i) => (_yields[i] >= Tick - 2 && _yields[i] > 0 || Tick <= _banks[i] && _banks[i] > 0) && Has(i, Wit.Queues);

    /// <summary>Soldiers slip past each other, and nobody queues who runs from the sea or stands where it comes soon.</summary>
    private bool IsPolite(int i) => _queuesUp[i];
    private readonly bool[] _queuesUp;              // worked out with _headX

    /// <summary>They come towards each other: then nobody waits, and each goes a little to his right, as in Push.</summary>
    private bool Meets(int i, int other) => _headX[i] * _headX[other] + _headY[i] * _headY[other] < 100_000L && !(_mouth[i] is >= 0 and var mine && _mouth[other] is >= 0 and var theirs && Map.Between(mine, theirs) < 12_000L * 12_000);

    /// <summary>The first cell of the narrow place that it is on its way to, or -1. Who goes into the same one from two sides does not meet but queues.</summary>
    private int MouthOf(int i) => _neckFrom[i] is > 0 and var from && from > _next[i] && from <= _path[i].Count ? _path[i][from - 1].Cell : -1;

    private readonly int[] _mouth;                  // the same, worked out once in each tick

    private int StopsLeft(int i) => _path[i].Count - _next[i];

    /// <summary>Which of two friends goes first: who has the lower number, and else who was made earlier. An order among all, so that somebody can always go on.</summary>
    private bool GoesFirst(int i, int other) => _rank[i] < _rank[other] || _rank[i] == _rank[other] && i < other;

    private const int NeckAhead = 40, NeckBeyond = 8; // stops: so far ahead it knows a narrow place, and so far behind it the place counts as still in front of the others
    private const int Leaving = 1_000_000;
    private readonly int[] _rank;                   // the lower, the earlier it goes: worked out in each tick
    private readonly int[] _neckFrom, _neckTo;      // the first and the last stop of the next narrow place on its way, plus one, or 0

    private readonly int[] _neckSeen;               // the stop up to which it has looked, or 0 with a new way

    /// <summary>The next place on its way where two of them do not fit side by side. Asked with a new way and then every two seconds, and then only for the stops that have come nearer.</summary>
    private void FindNeck(int i)
    {
        if (Kind[i] is Mover.Air or Mover.Fixed || !Has(i, Wit.Queues)) { (_neckFrom[i], _neckTo[i]) = (0, 0); return; }
        List<PathFinder.Stop> path = _path[i];
        int from = Math.Max(1, _next[i] - NeckBeyond);
        if (_neckSeen[i] == 0 || _neckTo[i] > 0 && _neckTo[i] - 1 < from) (_neckFrom[i], _neckTo[i], _crosses[i]) = (0, 0, 0);
        int n = Math.Max(from, _neckSeen[i]);
        for (int last = Math.Min(path.Count - 1, _next[i] + NeckAhead); n < last; n++)
        {
            if (_neckFrom[i] > 0 && n + 1 > _neckTo[i] + 4) break;
            if (_crosses[i] == 0 && Map.IsDeck(path[n].Cell) && Map.CraneAt(path[n].Cell) < 0 && !Map.PassesBelow(Kind[i], path[n].Cell)) _crosses[i] = (Map.BridgeAt(path[n].Cell) + 1) * (GoesForth(path, n) ? 1 : -1);
            if (IsNarrow(i, path[n - 1].Cell, path[n].Cell, path[n + 1].Cell)) { if (_neckFrom[i] == 0) _neckFrom[i] = n + 1; _neckTo[i] = n + 1; }
        }
        _neckSeen[i] = n;
    }

    private readonly int[] _crosses;                // the bridge on its way, plus one, and below zero when it goes over it from its end to its beginning
    private int[] _flows = [];                      // for each side and bridge: 1 when somebody goes forth over it, 2 back, 3 both

    private bool GoesForth(List<PathFinder.Stop> path, int n)
    {
        BridgePlan plan = Map.Bridges[Map.BridgeAt(path[n].Cell)].Plan;
        int one = path[Math.Max(0, n - 2)].Cell, two = path[Math.Min(path.Count - 1, n + 2)].Cell;
        return (long)(two % Map.Width - one % Map.Width) * (plan.To[0] - plan.From[0]) + (long)(two / Map.Width - one / Map.Width) * (plan.To[1] - plan.From[1]) >= 0;
    }

    private bool IsNarrow(int i, int before, int cell, int after)
    {
        if (Map.IsDeck(cell) && !Map.PassesBelow(Kind[i], cell)) return true;
        int width = Map.Width, wx = after % width - before % width, wy = after / width - before / width; // two steps, so up to 2 long
        int sides = 0, reach = TypeOf(i).Radius * 2 / Map.CellSize + 1, x = cell % width, y = cell / width;
        for (int side = -1; side <= 1; side += 2)
            for (int far = 1; far <= reach; far++)
            {
                int px = x - Math.Sign(wy) * side * far, py = y + Math.Sign(wx) * side * far;
                if ((uint)px < Map.Wide && (uint)py < Map.High && py * width + px is var place && Map.StepsFrom(Kind[i], place) != 0 && Map.EverOpen(Kind[i], place) && Math.Abs(Map.Floor[place] - Map.Floor[cell]) < far * Map.MaxStep && !(Map.HasWalls && Map.IsWalled(Team[i], place))) continue;
                sides++;
                break;
            }
        return sides == 2;
    }

    private int RankOfWay(int i)
    {
        int next = _next[i] + 1, left = StopsLeft(i);
        if (_neckFrom[i] == 0 || next > _neckTo[i] + NeckBeyond) return left;
        return next < _neckFrom[i] ? _neckFrom[i] - next : _neckTo[i] + NeckBeyond - next - Leaving;
    }

    private readonly int[] _headX, _headY;          // where to each one wants to drive in this tick, 1000 long: worked out before all look at each other

    private readonly int[] _banks;                   // until this tick it waits on dry ground, because too many are still in front of it in the river bed
    private readonly int[] _dares;                   // 1: its player has given this order twice, and it does not wait on the bank
    private const int BankLooks = 10, BankNear = 3;  // ticks between two looks, and stops before the first cell that the sea takes
    private const int EachAhead = 24;                // ticks that each one in front costs at a narrow place
    private const int BankSpare = 15 * Tide.TicksPerSecond;

    /// <summary>
    /// The way itself would be quick enough, but there is a jam on it: then nobody drives down into a river bed that the sea takes soon. About
    /// ten vehicles once stood there for twenty seconds with the water coming, because the gap behind the river was narrow.
    /// </summary>
    private bool StaysOnTheBank(int i)
    {
        if (_dares[i] != 0) return false;
        if (Tick < _banks[i]) return true;
        if ((Tick + i) % BankLooks != 0 || _step[i] >= 0 || Map.Shore(Kind[i]) != Mover.Land || !Map.NeverCloses(Mover.Land, CellOf(i)) || Order[i] is not (OrderKind.Move or OrderKind.AttackMove or OrderKind.Patrol)) return false;
        List<PathFinder.Stop> path = _path[i];
        int first = _next[i], last = path.Count - 1;
        while (first <= last && first < _next[i] + BankNear && Map.NeverCloses(Mover.Land, path[first].Cell)) first++;
        if (first > last || first == _next[i] + BankNear || Map.IsClosed(Mover.Land, path[first].Cell, Tick) || path[first].NotBefore > Tick) return false;
        // How long until the first cell of this stretch is under water, and where the stretch ends.
        int open = int.MaxValue, end = first;
        for (; end <= last && end < first + 100 && !Map.NeverCloses(Mover.Land, path[end].Cell); end++) open = Math.Min(open, Map.UntilClosed(Mover.Land, path[end].Cell, Tick));
        int beyond = path[Math.Min(last, end + 6)].Cell, travel = (end - _next[i] + 6) * 2400 / Math.Max(1, TravelSpeed(i));
        if (open > travel + BankSpare + EachAhead * 60) return false; // time enough for any jam
        long reach = Numbers.Sqrt(Map.Between(path[first].Cell, beyond)) + 8000L, mine = Distance(i, beyond);
        int ahead = 0;
        for (int o = 0; o < Count; o++)
            if (o != i && Alive[o] && Team[o] == Team[i] && Kind[o] is Mover.Land or Mover.Hover && IsMoving(o) && Tick >= _banks[o] && Distance(o, beyond) is var his && his < reach * reach && his < mine) ahead++;
        if (ahead < 5 || open > travel + BankSpare + EachAhead * ahead) return false;
        _banks[i] = Tick + BankLooks;
        return true;
    }

    /// <summary>Somebody of them waits on the bank, and is sent to the same place again: whoever says it twice means it.</summary>
    private bool IsSaidAgain(int[] units, Command command)
    {
        if (command.Kind is not (OrderKind.Move or OrderKind.AttackMove) || !Map.InGrid(command.Cell)) return false;
        foreach (int i in units) if (_banks[i] > 0 && Tick < _banks[i] + 2 * Tide.TicksPerSecond && _goal[i] >= 0 && IsThere(_goal[i], command.Cell) && Has(i, Wit.Insists)) return true;
        return false;

        bool IsThere(int goal, int cell) => Map.Between(goal, cell) < 60_000L * 60_000; // each has a place of its own around the goal
    }

    private void FindHeads()
    {
        if (Map.Bridges.Length > 0)
        {
            if (_flows.Length == 0) _flows = new int[Sides * Map.Bridges.Length];
            Array.Clear(_flows);
            for (int i = 0; i < Count; i++) if (_crosses[i] != 0 && Alive[i] && IsMoving(i)) _flows[Team[i] * Map.Bridges.Length + Math.Abs(_crosses[i]) - 1] |= _crosses[i] > 0 ? 1 : 2;
        }
        for (int i = 0; i < Count; i++)
        {
            _queuesUp[i] = false;
            if (Alive[i] && Kind[i] == Mover.Land && IsMoving(i) && Has(i, Wit.Parks)) StaysOnTheBank(i);
            if (!Alive[i] || Kind[i] is Mover.Air or Mover.Fixed or Mover.Foot || !IsMoving(i) || _goal[i] <= PathFinder.Safety || !Has(i, Wit.Queues) || Hurries(i)) continue;
            (_headX[i], _headY[i]) = WayOf(i);
            _queuesUp[i] = true;
            _rank[i] = RankOfWay(i);
            _mouth[i] = MouthOf(i);
        }
    }

    /// <summary>The direction to the next stop of its way, 1000 long.</summary>
    private (int X, int Y) WayOf(int i)
    {
        int cell = _path[i][_next[i]].Cell;
        long dx = Map.CentreX(cell) - X[i], dy = Map.CentreY(cell) - Y[i], far = Numbers.Sqrt(dx * dx + dy * dy);
        return far < 200 ? (FaceX[i], FaceY[i]) : ((int)(dx * 1000 / far), (int)(dy * 1000 / far));
    }

    /// <summary>Slows down for one who goes first and is in the way.</summary>
    /// <param name="nearX">From the nearest point of his hull to that of this one, so many mm long.</param>
    private void LetPass(int i, int other, long wayX, long wayY, long nearX, long nearY, int near, int radii)
    {
        if (near == 0 || -(wayX * nearX + wayY * nearY) / near is var towards && towards < Grazes) return; // he is beside it or behind it
        int slow = (int)Math.Clamp((near - radii - NoCloser) * 1000L * 1000 / ((Behind - NoCloser) * towards), 0, 1000);
        if (slow < 100) _yields[i] = Tick;
        _slow[i] = Math.Min(_slow[i], slow);
    }

    private const int BridgeAhead = 12;             // stops before a bridge from which on it goes to its half of the road
    private const int BridgeBeyond = 14_000;        // mm behind the bridge until which it stays on its half, so that those who wait there leave room

    /// <summary>On a bridge every vehicle keeps to the right half of the road when friends come the other way, so that two columns pass each other. Else they go two abreast. False where the road is too narrow for two of them.</summary>
    private bool KeepsRight(int i, out int x, out int y)
    {
        x = y = 0;
        if (_crosses[i] == 0 || !Has(i, Wit.Queues) || _step[i] >= 0 || Kind[i] is not (Mover.Land or Mover.Hover)) return false; // soldiers slip past each other
        List<PathFinder.Stop> path = _path[i];
        int next = _next[i], number = Math.Abs(_crosses[i]) - 1, near = next;
        if (number < 0) return false;
        for (int last = Math.Min(path.Count, next + BridgeAhead); near < last && !Map.IsDeck(path[near].Cell); near++) { }
        if (near == Math.Min(path.Count, next + BridgeAhead) && _neckTo[i] > next + 1) return false; // it is still far away
        BridgePlan plan = Map.Bridges[number].Plan;
        if (plan.Wide < TypeOf(i).Radius * 4 + 2000) return false;
        // Along the bridge as this one goes over it.
        long alongX = plan.To[0] - plan.From[0], alongY = plan.To[1] - plan.From[1], length = Math.Max(1, Numbers.Sqrt(alongX * alongX + alongY * alongY));
        if (_crosses[i] < 0) (alongX, alongY) = (-alongX, -alongY);
        long middleX = (plan.From[0] + plan.To[0]) / 2, middleY = (plan.From[1] + plan.To[1]) / 2;
        long at = ((X[i] - middleX) * alongX + (Y[i] - middleY) * alongY) / length;
        if (at > length / 2 + BridgeBeyond || at > length / 2 && path.Count - next < 8) return false;
        long to = Math.Max(at + 7000, -length / 2), half = plan.Wide / 4, across = ((Y[i] - middleY) * alongX - (X[i] - middleX) * alongY) / length;
        // Whoever comes from the other side goes behind the others, and leaves the way free for those who come out.
        bool alone = _flows[Team[i] * Map.Bridges.Length + number] != 3;
        if (alone && across < 0) half = -half; // the whole road is theirs: two abreast
        if (!alone && at < -length / 2 && across < TypeOf(i).Radius / 2) to = Math.Min(to, -length / 2 - Merges);
        x = (int)(middleX + (alongX * to - alongY * half) / length);
        y = (int)(middleY + (alongY * to + alongX * half) / length);
        return IsClear(i, X[i], Y[i], x, y);
    }

    private const int Nearly = 12;                  // stops: so near dry ground on its way it goes on and does not turn back

    /// <summary>
    /// A ship under way where the water is about to run off goes to deep water first and on from there. In a crowd it came too late, and lay on
    /// the mud until the next tide. The same for a vehicle that the sea has caught on its way, or that stands in line where the sea comes soon: it crawled on
    /// towards its goal until it was full of water.
    /// </summary>
    private bool LeavesTheShallows(int i, int cell)
    {
        Mover kind = Kind[i];
        if (kind is not (Mover.Ship or Mover.Land) || !IsUnderWay(i) || Map.NeverCloses(kind, cell)) return false;
        bool closed = Map.IsClosed(kind, cell, Tick);
        if (kind == Mover.Ship ? closed || !IsTrap(Team[i], Type[i], cell, Tick + 30 * Tide.TicksPerSecond) : !Settings.Combat || !closed && !(IsTrap(Team[i], Type[i], cell, Tick) && (WaitingForTide(i) || _yields[i] >= Tick - 2 && _yields[i] > 0)) || IsNearlyOut(i)) return false;
        WaitsInSafety(i);
        return true;
    }

    private const int WetFeet = 300;                 // mm of water

    /// <summary>The sea rises around a vehicle that has nothing to do there and will take the place: it does not stand in it until the last moment.</summary>
    private bool HasWetFeet(int i, int cell) => Settings.Combat && Kind[i] == Mover.Land && Order[i] == OrderKind.None && Aim[i] < 0 && Has(i, Wit.Parks) && !Map.NeverCloses(Mover.Land, cell) && Map.Clock.Phase(Tick) == TidePhase.Rising && Map.Clock.Level(Tick) > Map.Ground[cell] + WetFeet;

    private bool IsUnderWay(int i) => _goal[i] >= 0 && _step[i] < 0 && Order[i] is OrderKind.Move or OrderKind.AttackMove or OrderKind.Patrol && Has(i, Wit.Queues);

    private bool IsNearlyOut(int i)
    {
        List<PathFinder.Stop> path = _path[i];
        for (int n = _next[i], last = Math.Min(path.Count, n + Nearly); n < last && path[n].NotBefore <= Tick; n++) if (!Map.IsClosed(Kind[i], path[n].Cell, Tick) && Map.UntilClosed(Kind[i], path[n].Cell, Tick) > 60 * Tide.TicksPerSecond) return true;
        return false;
    }

    /// <summary>It goes to where no sea comes, and on with its order from there.</summary>
    private void WaitsInSafety(int i)
    {
        (_later[i], _laterOrder[i]) = (_goal[i], Order[i]);
        _goal[i] = PathFinder.Safety;
        Request(i);
    }

    /// <summary>The sea has closed the way of a vehicle while it was on the flats, so that no way was found any more. It forgot its order for that, saved itself and stayed there.</summary>
    private bool KeepsOrder(int i, int cell) => Kind[i] == Mover.Land && IsUnderWay(i) && !Map.NeverCloses(Mover.Land, cell) && Map.Region(Mover.Land, cell) == Map.Region(Mover.Land, _goal[i]);

    /// <summary>
    /// The places of a block, dealt out so that nobody has to push through those who are there already: who is in front gets a place at the far
    /// end, and in each row who is on the left gets one on the left. Nothing for a few, or when they stand around the place already.
    /// </summary>
    private (int Unit, int Cell)[]? FarthestFirst(int[] units, int target)
    {
        if (units.Length < Front || !Has(units[0], Wit.Queues) || Kind[units[0]] is Mover.Air or Mover.Fixed) return null;
        long x = 0, y = 0;
        foreach (int i in units) { x += X[i]; y += Y[i]; }
        // Rounded towards the group and not towards the corner of the map, so that both sides get the same.
        long dx = (Map.CentreX(target) * (long)units.Length - x) / units.Length, dy = (Map.CentreY(target) * (long)units.Length - y) / units.Length, far = Numbers.Sqrt(dx * dx + dy * dy);
        if (far < 15_000) return null;
        (dx, dy) = (dx * 1000 / far, dy * 1000 / far);
        int row = Math.Max(1, Numbers.Sqrt(units.Length));
        int[] cells = [.. Enumerable.Range(0, units.Length).Select(n => Slot(units, n, target))];
        // In rows across the way, and each row from left to right.
        var places = cells.Select((c, n) => (Cell: c, N: n)).OrderByDescending(c => Map.CentreX(c.Cell) * dx + Map.CentreY(c.Cell) * dy).ThenBy(c => c.N).Chunk(row).SelectMany(r => r.OrderBy(c => Map.CentreY(c.Cell) * dx - Map.CentreX(c.Cell) * dy).ThenBy(c => c.N));
        var order = units.OrderByDescending(i => X[i] * dx + Y[i] * dy).ThenBy(IdOf).Chunk(row).SelectMany(r => r.OrderBy(i => Y[i] * dx - X[i] * dy).ThenBy(IdOf));
        return [.. order.Zip(places, (i, p) => (i, p.Cell))];
    }

    private const int Abreast = 2000;               // mm between the wings of two jets of one side

    /// <summary>How far a jet slips aside in this tick, in mm, so that a whole wing on one target flies beside each other and not inside each other. It never slows down for it.</summary>
    private int SlipsAside(int i, int speed)
    {
        if (!Has(i, Wit.Queues)) return 0;
        long aside = 0;
        foreach (int other in _jets)
        {
            if (other == i || !Alive[other] || Team[other] != Team[i] || Air[other] != AirState.Flying) continue;
            long dx = X[i] - X[other], dy = Y[i] - Y[other], room = TypeOf(i).Radius + TypeOf(other).Radius + Abreast;
            if (Math.Abs(dx) >= room || Math.Abs(dy) >= room || dx * dx + dy * dy is var square && square >= room * room) continue;
            long across = (FaceX[i] * dy - FaceY[i] * dx) / 1000; // on his right it goes further to the right
            bool right = across == 0 ? i < other == !IsTurned(Math.Min(i, other)) : across > 0;
            aside += (right ? 1 : -1) * (room - Numbers.Sqrt(square)) * speed / (room * 4);
        }
        return (int)Math.Clamp(aside, -speed / 4, speed / 4);
    }
}
