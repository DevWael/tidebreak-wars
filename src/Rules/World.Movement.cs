namespace TidebreakWars.Rules;

// How units travel, keep apart and react to the tide.
public sealed partial class World
{
    /// <summary>Every two seconds a unit checks that its route still works, that it is moving and that it is safe.</summary>
    private void Think(int i)
    {
        if (_drag[i] >= 100 || _landsAt[i] != 0) { _idle[i] = 0; return; } // something holds it, or it is on a jump, so it is not stuck
        if (Kind[i] == Mover.Air || TypeOf(i).IsGiant || OfIsle(i)) return; // the sea and the ground do not matter up there
        int cell = CellOf(i);
        Mover kind = Kind[i];
        bool fighting = IsMoving(i) && (StopsToFight(i) || _step[i] >= 0);
        // A building came down on it, and a friend beside it pushes back with the same force: then it slips past, as on any other way.
        if (_step[i] >= 0 && fighting && Map.IsBlocked(cell) && Has(i, Wit.Slips))
        {
            bool stands = Square(X[i] - _checkX[i]) + Square(Y[i] - _checkY[i]) < 1000L * 1000;
            (_checkX[i], _checkY[i]) = (X[i], Y[i]);
            if (stands && ++_idle[i] >= 2) _slip[i] = Tick + SlipsFor;
        }
        if (!IsMoving(i) || fighting)
        {
            if (!fighting) Reserve(i, IsAtAnchor(i) ? _berthAt[i] : cell, 60);
            if (_within[i] != 0 && Order[i] == OrderKind.None && _later[i] < 0) { _idle[i] = 0; return; } // a house stands above every sea
            if (!fighting && _later[i] >= 0)
            {
                if (!Map.IsSafe(Team[i], kind, cell)) { GoToSafety(i, OrderKind.Retreat); return; }
                // Now the order that had to wait for the tide goes on.
                int goal = _later[i];
                _later[i] = _guard[i] = -1;
                Order[i] = _laterOrder[i];
                _march[i] = Order[i] == OrderKind.AttackMove ? goal : -1;
                _goal[i] = goal;
                Request(i);
                return;
            }
            if (!fighting && Order[i] == OrderKind.Retreat && !_queued[i]) { GoToSafety(i, OrderKind.Retreat); return; } // it was aground
            // Leave in time for the distance to safe ground. Hold Ground means what it says, and so does a lock that the player ordered.
            if (Stances[i] == Stance.HoldGround && !HasStanding(i) || Locked[i] && !_ownLock[i]) return;
            // Nobody stays on a ramp for good: a unit with nothing to do steps aside to the nearest level place.
            bool inTheWay = !fighting && !Locked[i] && Order[i] == OrderKind.None && _guard[i] < 0 && !Map.CanPark(kind, cell);
            // A soldier who is on his way somewhere swims. Only the others get out of the water.
            if (kind == Mover.Foot && (_queued[i] || Order[i] is not (OrderKind.None or OrderKind.AwaitTide or OrderKind.Retreat))) return;
            // The water is here already: it is late, but not too late to crawl out.
            bool caught = Settings.Combat && !Floats(i) && Map.Shore(kind) == Mover.Land && Map.IsClosed(Mover.Land, cell, Tick) && !IsCarried(i); // in the crowd test nobody drowns
            if (!caught && (!IsTrapFor(i, cell, Tick) && !HasWetFeet(i, cell) || IsCarried(i)))
            {
                int aside = inTheWay ? FreePlace(i, Player[i], kind, cell, Map.Region(kind, cell)) : -1;
                if (aside >= 0 && Has(i, Wit.Parks) && _finder.ReservedUntil[Team[i]][aside] > Tick && _reservedBy[Team[i]][aside] != i) aside = -1; // all are taken: it stays on the slope
                if (aside >= 0) { _berth[i] = 0; Step(i, aside); } else if (!fighting && LeavesTheDoor(i)) { } else if (fighting || !GoesBackToBerth(i)) StayDeep(i);
                return;
            }
            Unlock(i);
            if (Order[i] == OrderKind.Enter && _boards[i] > 0) _boards[i] = -_boards[i]; // it was called into a transport, and goes on with that when it is safe
            if (Order[i] == OrderKind.AwaitTide) _plan[i].Insert(0, (OrderKind.AwaitTide, _until[i], -1, 0)); // it waits on safe ground instead
            GoToSafety(i, OrderKind.Retreat);
            return;
        }
        if (LeavesTheShallows(i, cell)) return;
        long dx = X[i] - _checkX[i], dy = Y[i] - _checkY[i];
        bool still = dx * dx + dy * dy < 1000L * 1000;
        _checkX[i] = X[i];
        _checkY[i] = Y[i];
        if (still && !WaitingForTide(i) && !Waits(i) && !HoldsBack(i) && _breach[i] == 0)
        {
            if (Queues(i)) return; // somebody goes first, and he gets on
            _idle[i]++;
            if (GivesUpLeg(i) || GivesUpAtWall(i)) return;
            if (_idle[i] >= 2 && Has(i, Wit.Slips)) _slip[i] = Tick + SlipsFor;
            if (_idle[i] >= 2) Request(i);
            // Close enough and blocked by friends: call it done.
            if (_idle[i] >= 3 && Near(i, _path[i][^1].Cell, 20_000) &&
                (_goal[i] > PathFinder.Safety || IsHaven(i, cell))) Arrive(i);
            return;
        }
        _idle[i] = 0;
        if (Order[i] == OrderKind.Attack || !RouteStillWorks(i)) Request(i);
        FindGate(i);
        FindNeck(i);
        if (WantsOut(i)) Request(i);
    }

    // Of soldiers only those who freeze it under their feet.
    private bool Wades(int i) => Kind[i] == Mover.Foot ? Floats(i) : _edge[Player[i]].Wades;

    /// <summary>It is on its way now. Who waits on the shore for the sea stands there, and makes room as one that is parked: else a whole army waits on one spot.</summary>
    private bool Drives(int i) => IsMoving(i) && !StopsToFight(i) && !Waits(i);

    private readonly int[] _gate, _gateAt;          // the tick at which the sea opens its way, and the cell before that; 0 when nothing holds it up
    private readonly int[] _queues;                 // the last tick in which it stood behind somebody who waits for the same water

    private readonly bool[] _behind;                // it does so in this tick: written down when all have looked, or it would hang on their numbers

    /// <summary>Whether it stands before water that is still too high for its way, or behind somebody who does.</summary>
    public bool WaitsAtTheShore(int i) => Waits(i) || IsMoving(i) && Tick < _gate[i] && WaitingForTide(i);

    private bool Waits(int i) => Has(i, Wit.Room) && Kind[i] is not (Mover.Foot or Mover.Air) && IsMoving(i) && Map.NeverCloses(Kind[i], CellOf(i)) && (WaitingForTide(i) || HoldsBack(i) || _queues[i] >= Tick - 1 && Tick < _gate[i]);

    /// <summary>Where the sea bars its way within the next steps, looked up every two seconds.</summary>
    private void FindGate(int i)
    {
        _gate[i] = 0;
        List<PathFinder.Stop> path = _path[i];
        for (int n = _next[i], last = Math.Min(path.Count, n + 40); n < last; n++)
            if (path[n].NotBefore > Tick) { (_gate[i], _gateAt[i]) = (path[n].NotBefore, path[n].Cell); return; }
    }

    /// <summary>It got on in this tick, and not only by a push.</summary>
    internal bool HasMoved(int i) => _moved[i];

    private bool WaitingForTide(int i) => IsMoving(i) &&
        (_path[i][_next[i]].NotBefore > Tick || Map.IsClosed(Kind[i], _path[i][_next[i]].Cell, Tick));

    private bool RouteStillWorks(int i)
    {
        // Look up to 200 cells ahead with the time the unit will really need.
        List<PathFinder.Stop> path = _path[i];
        int speed = TravelSpeed(i), last = Math.Min(path.Count, _next[i] + 200);
        long time = (long)Tick << 4;
        int previous = CellOf(i);
        bool inside = Map.IsBlocked(previous); // it comes out of the building that made it, and has to cross that first
        Tread tread = TypeOf(i).Tread;
        bool wades = Wades(i);
        long keel = tread == Tread.Keel ? 2400L * 16 / PathFinder.SpeedOn(Map, tread, speed, previous, Tick, wades) : 0; // a ship is as quick everywhere
        for (int n = _next[i]; n < last; n++)
        {
            int cell = path[n].Cell, at = (int)(time >> 4);
            inside &= Map.IsBlocked(cell);
            if (!inside && Map.IsBlocked(cell) || !Map.EverOpen(Kind[i], cell) || Map.HasWalls && Kind[i] != Mover.Foot && Map.IsWalled(Team[i], cell) && !Map.IsEnemyWall(Team[i], cell) || Kind[i] == Mover.Land && Map.IsShut(Team[i], cell)) return false; // somebody has built there, or the bridge is gone
            time += keel != 0 ? keel : 2400L * 16 / PathFinder.SpeedOn(Map, tread, speed, cell, at, wades);
            time = Math.Max(time, (long)path[n].NotBefore << 4);
            if (Map.NeverCloses(Kind[i], cell)) { previous = cell; continue; }
            at = (int)(time >> 4);
            if (Map.IsClosed(Kind[i], cell, at))
            {
                int wait = Map.UntilOpen(Kind[i], cell, at);
                if (Map.IsClosed(Kind[i], previous, at) || Map.UntilClosed(Kind[i], previous, at) < wait) return false;
                time += (long)wait << 4;
            }
            else if (_goal[i] > PathFinder.Safety && Map.UntilClosed(Kind[i], cell, at) < Settings.Margin / 2) return false; // too little time left
            previous = cell;
        }
        return true;
    }

    private void Arrive(int i)
    {
        if (_step[i] >= 0) { StopStep(i); _idle[i] = 0; return; } // a step of its own ends no order
        if (_later[i] >= 0 && _goal[i] <= PathFinder.Safety)
        {
            // It only waits here. The order goes on when the tide allows.
            StopStep(i);
            _idle[i] = 0;
            Order[i] = _laterOrder[i];
            return;
        }
        if (Order[i] == OrderKind.LayMines || _boards[i] != 0 && Order[i] == OrderKind.Enter) { StopStep(i); _idle[i] = 0; return; } // now it lays the mine: World.Mines.cs
        ReachPoint(i);
        if (Order[i] is not (OrderKind.Attack or OrderKind.ForceFire)) Order[i] = OrderKind.None;
        _path[i].Clear();
        _next[i] = 0;
        _goal[i] = _march[i] = -1;
        _idle[i] = _pace[i] = 0;
        OrdersDone++;
        if (Order[i] == OrderKind.None) NextWaypoint(i);
    }

    private void FillBuckets()
    {
        Array.Fill(_bucketHead, -1);
        if (_bucketOf.Length == 0) _bucketOf = new int[X.Length];
        for (int i = Count - 1; i >= 0; i--)
        {
            if (!Alive[i]) continue;
            int bucket = Y[i] / BucketSize * BucketsX + X[i] / BucketSize;
            _bucketOf[i] = bucket;
            _bucketNext[i] = _bucketHead[bucket];
            _bucketHead[bucket] = i;
        }
    }

    private void Move()
    {
        // First every unit works out how its neighbours push it, using the positions from the start of the tick.
        FillCrowd();
        FindHeads();
        for (int i = 0; i < Count; i++) if (Alive[i] && Kind[i] != Mover.Fixed && !TypeOf(i).Jet && !TypeOf(i).IsGiant && !OfIsle(i) && _landsAt[i] == 0) { if (_within[i] == 0) Push(i); else (_roomX[i], _roomY[i], _pushX[i], _pushY[i], _slow[i]) = (0, 0, 0, 0, 1000); }
        for (int i = 0; i < Count; i++) if (_behind[i]) { _queues[i] = Tick; _behind[i] = false; }
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] == Mover.Fixed || OfIsle(i)) continue;
            if (TypeOf(i).Jet) { if (TypeOf(i).Circles > 0) FlyRound(i); else Fly(i); TakePhoto(i); continue; }
            if (TypeOf(i).IsGiant) { Stride(i); continue; }
            if (_lifter[i] != 0) { Dangle(i); continue; }
            if (_landsAt[i] != 0) { Cross(i); continue; }
            UnitTicks++;
            Mover kind = Kind[i];
            int cell = CellOf(i), moveX = 0, moveY = 0, oldX = X[i], oldY = Y[i];
            if (Map.IsClosed(kind, cell, Tick)) CaughtByKind[(int)kind]++;
            List<PathFinder.Stop> path = _path[i];
            SkipPassedCells(i, path);
            if (_stunned[i] || _breach[i] != 0) { }
            else if (IsMoving(i) && StopsToFight(i)) FaceTowards(i, X[Aim[i]] - X[i], Y[Aim[i]] - Y[i]);
            else if (_queues[i] == Tick && Waits(i) || HoldsBack(i) || Tick < _banks[i]) { if (kind == Mover.Ship) LieWaiting(i, ref moveX, ref moveY); }
            else if (IsMoving(i) && !Locked[i] && Tick >= _busyUntil[i] && _sits[i] == 0)
            {
                int target = path[_next[i]].Cell;
                if (_next[i] == path.Count - 1 && Near(i, target, 1500) && (cell == target || _within[i] == 0 && Map.HouseAt(target) < 0 && !Map.IsBlocked(cell) && !Map.IsWalled(Team[i], cell)) && (_goal[i] > PathFinder.Safety || IsHaven(i, cell))) Arrive(i);
                else if (Map.HasCranes && TakesCrane(i, target)) { if (_landsAt[i] != 0) Cross(i); }
                else if (_drag[i] < 100 && TakesShortcut(i, target)) { if (_landsAt[i] != 0) Cross(i); }
                else if (path[_next[i]].NotBefore > Tick)
                {
                    // Pushed off the waiting place: go back to it.
                    if (!Map.IsSafe(Team[i], kind, cell) && _next[i] > 0) Drive(i, path[_next[i] - 1].Cell, SpeedOf(i) / 2, out moveX, out moveY);
                    else if (kind == Mover.Ship) LieWaiting(i, ref moveX, ref moveY);
                }
                else if (!Map.IsClosed(kind, target, Tick) || kind == Mover.Land && (_goal[i] <= PathFinder.Safety || Map.IsClosed(kind, cell, Tick)))
                {
                    int speed = PathFinder.SpeedOn(Map, TypeOf(i).Tread, SpeedOf(i), cell, Tick, Wades(i)) * _slow[i] / 1000;
                    if (_pace[i] > 0 && _step[i] < 0) speed = Math.Min(speed, _pace[i]);
                    if (_calm[i] > 0 && _step[i] < 0) speed = Math.Min(speed, _calm[i]);
                    if (IsActive(i)) speed = speed * TypeOf(i).Ability.Speed / 100;
                    if (IsJammed(i)) speed = speed * JammedPace / 100;
                    if (Order[i] == OrderKind.Reverse) speed /= 2;
                    if (IsOnWall(i)) speed = speed * PathFinder.Climbs / 100;
                    if (_load[i] != 0 && Carries(i)) speed = speed * LoadedPace / 100;
                    speed = Dragged(i, speed);
                    if (TypeOf(i).Swims > 0 && IsAfloat(i)) speed = speed * TypeOf(i).Swims / 100;
                    if (TypeOf(i).Robs && !IsMasked(i)) speed = speed * RunsAway / 100;
                    if (TypeOf(i).Fins > 0 && IsSwimming(i)) speed = speed * TypeOf(i).Fins / 100;
                    if (OnLane(i, out int laneX, out int laneY)) DriveTo(i, laneX, laneY, speed, out moveX, out moveY); else Drive(i, target, speed, out moveX, out moveY);
                    if (_idle[i] > 0) Stuck++;
                }
            }
            else if (Aim[i] >= 0) FaceTowards(i, X[Aim[i]] - X[i], Y[Aim[i]] - Y[i]);
            else if (_watch[i] != 0 && SlotOf(_watch[i] - 1) is >= 0 and var foe) FaceTowards(i, X[foe] - X[i], Y[foe] - Y[i]);
            else if (_berth[i] != 0) LieInRow(i, ref moveX, ref moveY);
            moveX += _pushX[i];
            moveY += _pushY[i];
            if (kind == Mover.Ship && Map.IsClosed(kind, cell, Tick)) moveX = moveY = 0; // beached
            if (moveX != 0 || moveY != 0)
                if (!TryMove(i, cell, moveX, moveY) && !TryMove(i, cell, moveX, 0)) TryMove(i, cell, 0, moveY);
            (_wayX[i], _wayY[i]) = (X[i] - oldX, Y[i] - oldY);
            _moved[i] = Math.Abs(X[i] - oldX) + Math.Abs(Y[i] - oldY) > 100;
            if (_moved[i] && StillOf(i) > 0) _movedAt[i] = Tick;
            if ((_roomX[i] | _roomY[i]) != 0) Sidestep(i); // after that: making room is no drive, and nobody is harder to hit for it
        }
    }

    private void Drive(int i, int cell, int speed, out int moveX, out int moveY) => DriveTo(i, Map.CentreX(cell), Map.CentreY(cell), speed, out moveX, out moveY);

    private void DriveTo(int i, int x, int y, int speed, out int moveX, out int moveY)
    {
        int dx = x - X[i], dy = y - Y[i];
        int distance = Math.Max(1, Numbers.Sqrt((long)dx * dx + (long)dy * dy));
        // In reverse the front of the hull keeps pointing the other way.
        int way = Order[i] == OrderKind.Reverse ? -1 : 1;
        FaceTowards(i, dx * way, dy * way);
        // Slow down while the hull turns towards the way to go.
        int ahead = way * (int)(((long)FaceX[i] * dx + (long)FaceY[i] * dy) / distance);
        int step = Math.Min(distance, speed * Math.Clamp(ahead + 250, 200, 1000) / 1000);
        moveX = (int)((long)dx * step / distance);
        moveY = (int)((long)dy * step / distance);
    }

    private void FaceTowards(int i, int dx, int dy)
    {
        int distance = Numbers.Sqrt((long)dx * dx + (long)dy * dy);
        if (distance == 0) return;
        int wayX = (int)(dx * 1000L / distance), wayY = (int)(dy * 1000L / distance), turn = TypeOf(i).Turn;
        long side = (long)FaceX[i] * wayY - (long)FaceY[i] * wayX, front = (long)FaceX[i] * wayX + (long)FaceY[i] * wayY;
        if (front > 0 && Math.Abs(side) <= turn * 1000L) { FaceX[i] = wayX; FaceY[i] = wayY; return; }
        int direction = side >= 0 ? 1 : -1;
        int x = FaceX[i] - direction * FaceY[i] * turn / 1000, y = FaceY[i] + direction * FaceX[i] * turn / 1000;
        int length = Math.Max(1, Numbers.Sqrt((long)x * x + (long)y * y));
        FaceX[i] = x * 1000 / length;
        FaceY[i] = y * 1000 / length;
    }

    /// <summary>Moves on along the route when a later cell is already nearer, for example after being pushed aside.</summary>
    private void SkipPassedCells(int i, List<PathFinder.Stop> path)
    {
        if (_next[i] >= path.Count - 1) return;
        if (TypeOf(i).Crosses != Crossing.None && !Near(i, path[_next[i]].Cell, 5500)) return; // the far end of a shortcut
        if (path[_next[i]].NotBefore > Tick) return;
        long best = Distance(i, path[_next[i]].Cell);
        int from = _next[i];
        if (best < 300L * 300 || best < 1500L * 1500 && NoCliff(i, path[from + 1].Cell)) _next[i] = from + 1;
        for (int n = from + 1; n <= Math.Min(from + 5, path.Count - 1); n++)
        {
            if (path[n].NotBefore > Tick) break; // never skip a wait
            long distance = Distance(i, path[n].Cell);
            if (distance > best || !NoCliff(i, path[n].Cell)) continue;
            best = distance;
            _next[i] = n;
        }
    }

    /// <summary>Whether the straight line to a cell has no step that is too high, and for a ship no ground that is dry now.</summary>
    private bool NoCliff(int i, int goal)
    {
        bool sails = Kind[i] == Mover.Ship;
        // Only a ship that gets nowhere looks for it: on a coast a short cut nearly always goes well, and the last metres to somebody on the shore lead over such ground.
        if (sails && (_idle[i] < 2 || Map.IsClosed(Mover.Ship, CellOf(i), Tick))) return true;
        long dx = Map.CentreX(goal) - X[i], dy = Map.CentreY(goal) - Y[i];
        int steps = (int)(Math.Max(Math.Abs(dx), Math.Abs(dy)) / 250) + 1, last = CellOf(i);
        for (int n = 1; n <= steps; n++)
        {
            int cell = Map.CellAt((int)(X[i] + dx * n / steps), (int)(Y[i] + dy * n / steps));
            if (sails) { if (Map.IsClosed(Mover.Ship, cell, Tick)) return false; continue; } // the way leads around a rock that low water has laid bare
            if (cell != last && (!Map.CanStep(Kind[i], last, cell) || Map.HasWalls && Map.IsWalled(Team[i], cell))) return false;
            last = cell;
        }
        return true;
    }

    private const int SlipsFor = 6 * Tide.TicksPerSecond;
    private const int Wedged = 15;                  // looks, one every two seconds: two that push each other with the same force would stand there for good
    private readonly int[] _slip;                   // until this tick friends hardly hold it up, because it got nowhere for a while

    /// <summary>One that others can touch, with what everybody asks first.</summary>
    private readonly record struct Neighbour(int X, int Y, int Reach, int Slot);
    // Those of one bucket stand one behind the other, so that whoever looks for his neighbours does not have to go through all of the memory. Good for one Move.
    private Neighbour[] _crowd = [];
    private int _crowdReach; // the largest of them
    private readonly List<int> _jets = [];   // those in the air that never stand still: see SlipsAside
    private readonly List<int> _flyers = []; // those that keep away from each other in the air: see Berths
    private readonly int[] _crowdFrom, _crowdTo;
    private int[] _bucketOf = [];

    private void FillCrowd()
    {
        if (_crowd.Length < Count) _crowd = new Neighbour[X.Length];
        int at = _crowdReach = 0;
        _flyers.Clear();
        _jets.Clear();
        for (int i = 0; i < Count; i++)
        {
            if (Kind[i] != Mover.Air || !Alive[i]) continue;
            UnitType flyer = TypeOf(i);
            if (flyer.Circles > 0 || IsAirborneShip(flyer)) _flyers.Add(i); else if (flyer.Jet && Air[i] == AirState.Flying) _jets.Add(i);
        }
        for (int first = 0; first < Count; first++)
        {
            int bucket = _bucketOf[first];
            if (_bucketHead[bucket] != first) continue; // the first of each bucket tells of all in it
            _crowdFrom[bucket] = at;
            for (int i = first; i >= 0; i = _bucketNext[i])
            {
                UnitType type = TypeOf(i);
                // The ground under a building is closed, and a jet, a giant and somebody in a house or on a jump touch nobody.
                if (Kind[i] == Mover.Fixed || _landsAt[i] != 0 || _within[i] != 0 || type.Jet || type.IsGiant || type.IsOfIsle) continue;
                _crowd[at++] = new Neighbour(X[i], Y[i], type.Reach, i);
                _crowdReach = Math.Max(_crowdReach, type.Reach);
            }
            _crowdTo[bucket] = at;
        }
    }

    /// <summary>Works out how the hulls around a unit push it aside, and whether it has to queue behind one.</summary>
    private void Push(int i)
    {
        UnitType me = TypeOf(i);
        int x = X[i], y = Y[i], bx = x / BucketSize, by = y / BucketSize;
        bool up = IsUp(i);
        int within = up ? 4000 : 2000; // more than the hulls reach: in the air they keep further apart, see KeepAway
        // Nobody further away than this touches it, so it is mostly enough to look into one or two parts of the map and not into nine.
        int most = me.Reach + _crowdReach + within, left = Math.Max(Math.Max(0, bx - 1), (x - most) / BucketSize), right = Math.Min(Math.Min(BucketsX - 1, bx + 1), (x + most) / BucketSize);
        int top = Math.Max(Math.Max(0, by - 1), (y - most) / BucketSize), bottom = Math.Min(Math.Min(BucketsY - 1, by + 1), (y + most) / BucketSize);
        long pushX = 0, pushY = 0, roomX = 0, roomY = 0;
        bool moving = Drives(i);
        bool slips = moving && Tick < _slip[i], drifts = IsAirborneShip(me);
        bool roomy = KeepsRoom(i) && _idle[i] == 0 && !slips && !drifts;
        bool polite = moving && !slips && IsPolite(i);
        (long wayX, long wayY) = polite ? (_headX[i], _headY[i]) : (0, 0);
        _slow[i] = 1000;
        _behind[i] = false;
        bool queues = Has(i, Wit.Queues), blocked = false;
        for (int cy = top; cy <= bottom; cy++)
            for (int cx = left; cx <= right; cx++)
            {
                int bucket = cy * BucketsX + cx;
                if (_bucketHead[bucket] < 0) continue;
                foreach (ref readonly Neighbour near in _crowd.AsSpan(_crowdFrom[bucket].._crowdTo[bucket]))
                {
                    // Most are too far away to touch, so that is asked first.
                    long dx = x - near.X, dy = y - near.Y, reach = me.Reach + near.Reach + within;
                    long square = dx * dx + dy * dy;
                    int other = near.Slot;
                    if (square >= reach * reach || other == i) continue;
                    UnitType you = TypeOf(other);
                    if (up)
                    {
                        if (roomy) KeepAway(i, other, moving, dx, dy, square, ref roomX, ref roomY);
                        if (square >= (reach - 2000) * (reach - 2000)) continue; // to touch and to queue it has to be as near as on the ground
                    }
                    if (up != IsUp(other) || up && !SameHeight(me, you)) continue; // they pass over each other
                    if (Map.HasHigh && IsOverAndUnder(i, other)) continue; // one on the bridge, the other below it
                    if (Team[other] != Team[i] && (me.Robs || !Shows(i, other))) continue; // hulls do not touch through a cliff, and a spy slips past everybody
                    // Infantry gives way to everything else, and enemies do not push a tank that drives over them.
                    if (Kind[other] == Mover.Foot && Kind[i] != Mover.Foot || Team[other] != Team[i] && Kind[i] == Mover.Foot && you.Crushes) continue;
                    if (_idle[i] > 0 && _ward[other] == IdOf(i) + 1) continue; // who escorts him must not hold him up: like infantry it gives way
                    bool otherMoving = Drives(other);
                    bool orderly = polite && otherMoving && Team[other] == Team[i] && IsPolite(other) && !Meets(i, other), first = orderly && GoesFirst(i, other);
                    if (moving && otherMoving && square > 0 && !slips && !drifts && !orderly)
                    {
                        // Queue behind a unit that goes the same way, instead of driving into it.
                        long ahead = -(FaceX[i] * dx + FaceY[i] * dy) / Numbers.Sqrt(square);
                        long sameWay = (long)FaceX[i] * FaceX[other] + (long)FaceY[i] * FaceY[other];
                        if (ahead > 850 && sameWay > 300_000) _slow[i] = Math.Min(_slow[i], 350);
                    }
                    int radii = me.Radius + you.Radius;
                    if (drifts)
                    {
                        if (IsAirborneShip(you)) DriftFrom(i, other, dx, dy, ref pushX, ref pushY);
                        continue; // small ones give way to it
                    }
                    bool friends = roomy && Team[other] == Team[i] && !up && Kind[other] != Mover.Foot && moving == otherMoving && (me.Joins == 0 || Type[other] != Type[i]); // armour that joins stays close
                    // Behind one who waits for the same water it waits too: else all of them press onto the one place at the front.
                    if (Tick < _gate[i] && !otherMoving && Team[other] == Team[i] && !up && Waits(other) && Distance(other, _gateAt[i]) < Distance(i, _gateAt[i]) && square < Square(me.Reach + you.Reach + Lane)) _behind[i] = true;
                    long nearest = (long)(radii + Lane) * (radii + Lane), nearX = 0, nearY = 0;
                    bool settled = queues && Team[other] == Team[i]; // who stands and shoots stays where he is, and the other finds his way around him
                    int shares = settled ? Math.Min(me.Hull.Length, you.Hull.Length) : 1; // of two friends: side by side all circles of a hull touch, and together they must not push further than it takes: else both bounce
                    foreach (int mine in me.Hull)
                        foreach (int theirs in you.Hull)
                        {
                            long ox = dx + (FaceX[i] * mine - FaceX[other] * theirs) / 1000, oy = dy + (FaceY[i] * mine - FaceY[other] * theirs) / 1000;
                            long gap = ox * ox + oy * oy;
                            if (gap < nearest) (nearest, nearX, nearY) = (gap, ox, oy);
                            if (gap >= (long)radii * radii) continue;
                            if (gap == 0) { ox = i < other == !IsTurned(Math.Min(i, other)) ? -1 : 1; oy = 0; gap = 1; } // two that were made at the same spot; the second side has it turned round
                            int distance = Math.Max(1, Numbers.Sqrt(gap)), overlap = radii - distance;
                            Overlap += overlap;
                            // Parked units step aside for moving ones.
                            int share = orderly ? overlap * (first ? HoldsLine : GivesWay) / 100 : moving == otherMoving ? overlap / 2 : settled && Aim[moving ? other : i] >= 0 ? overlap * (moving ? 4 : 1) / 5 : moving ? overlap / 5 : overlap * 4 / 5;
                            if (shares > 1) share /= shares;
                            if (slips && Team[other] == Team[i]) share = _idle[i] < Wedged ? share / 6 : 0;
                            blocked |= Team[other] != Team[i];
                            pushX += ox * share / distance;
                            pushY += oy * share / distance;
                            // Step to the right of a unit coming the other way, so two columns can pass.
                            if (!moving || !otherMoving) continue;
                            pushX -= oy * share / distance / 2;
                            pushY += ox * share / distance / 2;
                        }
                    if (orderly && !first && nearest < (long)(radii + Behind) * (radii + Behind)) LetPass(i, other, wayX, wayY, nearX, nearY, Numbers.Sqrt(nearest), radii);
                    if (friends && nearest < (long)(radii + Lane) * (radii + Lane)) MakeRoom(i, other, moving, nearX, nearY, Numbers.Sqrt(nearest), radii + Lane, ref roomX, ref roomY);
                }
            }
        TakeRoom(i, moving, roomX, roomY);
        int limit = drifts ? SpeedOf(i) : SpeedOf(i) * (polite && !blocked ? 60 : 150) / 100; // friends let each other through, an enemy does not
        _pushX[i] = (int)Math.Clamp(pushX, -limit, limit);
        _pushY[i] = (int)Math.Clamp(pushY, -limit, limit);
    }

    /// <summary>Tanks on their way to safety may drive through water; it is that or drown.</summary>
    private bool MayWade(int i) => Kind[i] == Mover.Land && _goal[i] <= PathFinder.Safety && IsMoving(i);

    private bool TryMove(int i, int from, int dx, int dy)
    {
        if (dx == 0 && dy == 0) return false;
        int x = Math.Clamp(X[i] + dx, 0, Map.Wide * Map.CellSize - 1), y = Math.Clamp(Y[i] + dy, 0, Map.High * Map.CellSize - 1);
        int to = Map.CellAt(x, y);
        if (to != from)
        {
            Mover kind = Kind[i];
            if (kind == Mover.Air) { X[i] = x; Y[i] = y; return true; }
            if (!Map.CanStep(kind, from, to) || Map.HasWalls && kind != Mover.Foot && Map.IsWalled(Team[i], to) && !Map.IsWalled(Team[i], from)) return false;
            if (kind == Mover.Land && Map.CraneAt(to) >= 0 && Map.CraneAt(from) < 0) return false; // there is no road under the hook
            // Between two cliffs, corner to corner, friends could push it onto a ledge from which no way leads.
            if (Map.LeadsNowhere(kind, from, to)) return false;
            // A unit never steps from safe ground onto a closed cell. Who waits for the sea is on his way to safety too and could wade: but nobody on
            // ground that stays dry has to, and in a crowd the others would push him in and take his place.
            if (Map.IsClosed(kind, to, Tick) && !Map.IsClosed(kind, from, Tick) && (!MayWade(i) || Map.NeverCloses(kind, from))) return false;
        }
        X[i] = x;
        Y[i] = y;
        return true;
    }
}
