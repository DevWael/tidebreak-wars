namespace TidebreakWars.Rules;

// Transports: ships and aircraft that carry others inside (UnitType.Seats). There are two orders, the same as for a house: Enter with
// a Target sends somebody in, and Leave to a transport lets everybody out, also while it is on its way. Who is inside keeps his slot
// and his number. He does nothing, sees nothing, and nobody sees or hits him, as under an aircraft that lifts him (World.Lifts.cs).
// When the transport is lost, every second one gets out with half of his health, if there is ground for him beside it. The others go with it.
public sealed partial class World
{
    /// <summary>How many places one squad of soldiers takes, and one vehicle.</summary>
    public const int SquadSeats = 1, VehicleSeats = 2;
    private const int DoorTicks = 7;                        // between one who goes in or out and the next
    private const int BoardReach = 13_000;                  // mm from its hull: so near somebody has to be to get in, and so far he comes when he gets out
    private const int FromAboveReach = 9_000;               // the same for an aircraft
    private const int HighestBank = 3_000;                  // mm above the water: higher than that nobody gets from a ship to the shore
    private const int ShoreSearch = 90, OutSearch = 45;     // cells around it: for a place to fetch somebody, and for one to let him out
    private const int WaitsAtShore = 60 * Tide.TicksPerSecond; // so long somebody waits for a transport that does not come
    private const int OneStep = 3_000;                      // mm
    private const int NearShore = 60_000;                   // mm: a transport that goes to a place so near comes for him
    private const int WaitsForThem = 90 * Tide.TicksPerSecond; // and so long the plan of a transport waits for somebody on his way

    private readonly int[] _calledAt;                       // when he was called, or his transport was last on its way to him: so long its plan has waited for him
    private readonly int[] _boards, _boardsSince;           // of who is sent into a transport: its id plus 1, or 0, and since when. Less than 0 while he runs from the sea
    private readonly int[] _letsOut;                        // of a transport that lets everybody out: the tick in which that began, plus 1, or 0
    private readonly int[] _doorAt;                         // the tick from which the next one can use its door
    private bool _hasTransports;                            // most matches ask no further

    /// <summary>It is inside a transport: it does nothing, and nobody sees or reaches it.</summary>
    public bool IsAboard(int i) => _lifter[i] != 0 && LifterOf(i) is >= 0 and var by && TypeOf(by).Seats > 0;
    /// <summary>The transport that a unit is on its way into, or -1.</summary>
    public int BoardsOf(int i) => _boards[i] == 0 || Order[i] != OrderKind.Enter ? -1 : SlotOf(_boards[i] - 1);
    /// <summary>He was called into a transport, had to run from the sea and goes there when he is safe.</summary>
    public bool WasCalled(int i) => _boards[i] < 0;
    /// <summary>Everybody inside is to get out, as soon as there is ground for him.</summary>
    public bool LetsOut(int i) => _letsOut[i] != 0;

    /// <summary>Somebody gets in now, or stands beside it and is about to.</summary>
    public bool IsLoading(int transport)
    {
        if (Tick < _doorAt[transport]) return true;
        if (IsMoving(transport)) return false;
        int id = IdOf(transport) + 1;
        for (int i = 0; i < Count; i++) if (_boards[i] == id && Alive[i] && DistanceBetween(i, transport) < Square(30_000)) return true;
        return false;
    }

    /// <summary>How many places somebody takes, or 0 when he does not fit: no base, no gold truck, nothing of which there is only one.</summary>
    public static int SeatsFor(UnitType transport, UnitType type)
    {
        if (transport.Seats == 0 || type.Mover is not (Mover.Foot or Mover.Land or Mover.Hover) || type.Loyal || type.Single || type.Holds > 0 || type.Role == Role.BaseVehicle || type.Life > 0) return 0;
        return type.Mover == Mover.Foot && type.Armour == Armour.Infantry ? SquadSeats : VehicleSeats;
    }

    /// <summary>The places inside that are taken, with those who are on their way or without.</summary>
    /// <param name="but">Somebody who does not count.</param>
    public int SeatsTaken(int transport, bool coming = false, int but = -1)
    {
        int id = IdOf(transport) + 1, taken = 0;
        for (int i = 0; i < Count; i++) if (i != but && Alive[i] && (_lifter[i] == id || coming && _boards[i] == id)) taken += SeatsFor(TypeOf(transport), TypeOf(i));
        return taken;
    }

    /// <summary>Who is inside, in the order of their slots.</summary>
    public List<int> PassengersOf(int transport)
    {
        var inside = new List<int>();
        int id = IdOf(transport) + 1;
        for (int i = 0; i < Count; i++) if (Alive[i] && _lifter[i] == id) inside.Add(i);
        return inside;
    }

    /// <summary>What sits in a transport is worth a shot too. Everybody sees the number over it.</summary>
    private int CargoCost(int transport)
    {
        if (!_hasTransports || TypeOf(transport).Seats == 0) return 0;
        int cost = 0;
        foreach (int i in PassengersOf(transport)) cost += TypeOf(i).Cost;
        return cost;
    }

    // ---- In ----

    /// <summary>
    /// Sends units into a transport of their player. When it has nothing to do it comes to fetch them: a ship to the shore that is
    /// best for both, an aircraft to where they are. For whom there is no room, he goes there too and waits beside it.
    /// </summary>
    private void Board(int[] units, int transport)
    {
        if (transport < 0 || TypeOf(transport).Seats == 0) return;
        int[] fit = [.. units.Where(i => i != transport && Player[i] == Player[transport] && SeatsFor(TypeOf(transport), TypeOf(i)) > 0 && !IsCopy(i) && !IsCharmed(i))]; // a guest could go back to his own side in there
        if (fit.Length == 0) return;
        bool free = Order[transport] == OrderKind.None && !IsMoving(transport) && _plan[transport].Count == 0 && !HasStanding(transport);
        _letsOut[transport] = 0;
        int left = TypeOf(transport).Seats - SeatsTaken(transport, coming: true), first = -1, spot = -1;
        long nearest = long.MaxValue;
        foreach (int i in fit) if (DistanceBetween(i, transport) < nearest) (nearest, first) = (DistanceBetween(i, transport), i);
        if (IsAtDoor(first, transport)) spot = CellOf(first);
        else if (free && Kind[transport] == Mover.Air) { spot = CellOf(first); Go(transport, OrderKind.Move, spot); }
        else if (Kind[transport] == Mover.Air) spot = Destination(transport) is >= 0 and var there ? there : CellOf(transport);
        else
        {
            (int ship, int shore) = MeetingPlace(transport, first, free ? CellOf(transport) : Destination(transport) is >= 0 and var goal ? goal : CellOf(transport), free ? ShoreSearch : OutSearch);
            if (ship < 0) return;
            spot = shore;
            if (free) Go(transport, OrderKind.Move, ship);
        }
        foreach (int i in fit)
        {
            int seats = SeatsFor(TypeOf(transport), TypeOf(i));
            if (left < seats) { Go(i, OrderKind.Move, spot); continue; }
            left -= seats;
            GoAboard(i, transport, spot);
        }
    }

    private void GoAboard(int i, int transport, int spot)
    {
        int place = FreePlace(i, Player[i], Kind[i], spot, Map.Region(Kind[i], CellOf(i)));
        if (place < 0) return;
        Unlock(i);
        Reserve(i, place, 60 * Tide.TicksPerSecond);
        Order[i] = OrderKind.Enter;
        (_boards[i], _boardsSince[i], _calledAt[i]) = (IdOf(transport) + 1, Tick, Tick);
        _goal[i] = place;
        _step[i] = _march[i] = _guard[i] = -1;
        Request(i);
    }

    /// <summary>Whether somebody is near enough to get in.</summary>
    private bool IsAtDoor(int i, int transport, int more = 0)
    {
        int reach = (Kind[transport] == Mover.Air ? FromAboveReach : BoardReach) + more;
        if (FarFrom(transport, X[i], Y[i], reach) >= reach) return false;
        return Kind[transport] == Mover.Air || Bank(CellOf(i), transport) <= HighestBank;
    }

    /// <summary>How high a place is above the water, or above the ground on which the ship sits, in mm.</summary>
    private int Bank(int cell, int ship) => Map.Floor[cell] - Math.Max(Map.Clock.Level(Tick), Map.Floor[CellOf(ship)]);

    /// <summary>Where a ship and somebody on land meet: water for the ship, and ground right beside it to which he gets. The shortest way for both.</summary>
    private (int Ship, int Shore) MeetingPlace(int ship, int i, int middle, int search)
    {
        int region = Map.Region(Mover.Ship, CellOf(ship)), land = Map.Region(Kind[i], CellOf(i)), here = CellOf(i);
        (int Ship, int Shore) best = (-1, -1);
        long least = long.MaxValue;
        Look(middle);
        if (Map.Between(middle, here) > Square(search * Map.CellSize)) Look(here);
        return best;

        void Look(int around)
        {
            int x = around % Map.Width, y = around / Map.Width, turned = IsTurned(ship) ? -1 : 1;
            for (int dy = -search; dy <= search; dy += 2)
                for (int dx = -search; dx <= search; dx += 2)
                {
                    int cx = x + dx * turned, cy = y + dy * turned, shore = cy * Map.Width + cx;
                    if ((uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High || Map.Region(Kind[i], shore) != land || !StandsAt(Kind[i], shore)) continue;
                    long way = Numbers.Sqrt(Map.Between(here, shore)) + (long)Numbers.Sqrt(Map.Between(CellOf(ship), shore)) * 2 / 3;
                    if (Kind[i] == Mover.Land && !Map.NeverCloses(Mover.Land, shore)) way += 60_000; // a tank that waits there would run from the sea
                    if (way >= least || WaterBeside(ship, region, shore) is not (>= 0 and var water)) continue;
                    if (!Map.NeverCloses(Mover.Ship, water) && (way += 60_000) >= least) continue; // the sea could be gone before the ship is there
                    (least, best) = (way, (water, shore));
                }
        }
    }

    /// <summary>The nearest place for a ship from which somebody gets to a shore, or -1.</summary>
    private int WaterBeside(int ship, int region, int shore)
    {
        int bank = Map.Floor[shore];
        if (bank - Math.Max(Map.Clock.Level(Tick), Map.Floor[CellOf(ship)]) > HighestBank) return -1;
        int x = shore % Map.Width, y = shore / Map.Width, best = -1, least = int.MaxValue, reach = (BoardReach - 3000) / Map.CellSize;
        bool stuck = Map.IsClosed(Mover.Ship, CellOf(ship), Tick); // it sits on the ground, and nobody waits for the sea
        for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
            {
                int far = dx * dx + dy * dy, cx = x + dx, cy = y + dy, cell = cy * Map.Width + cx;
                if (far >= least || far > reach * reach || (uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High) continue;
                if (cell == CellOf(ship)) { if (bank - Math.Max(Map.Clock.Level(Tick), Map.Floor[cell]) <= HighestBank) return cell; continue; } // where it lies already, also on the ground
                if (stuck || Map.Region(Mover.Ship, cell) != region || Map.IsClosed(Mover.Ship, cell, Tick) || !Map.EverOpen(Mover.Ship, cell) || !Map.CanPark(Mover.Ship, cell)) continue;
                (least, best) = (far, cell);
            }
        return best;
    }

    /// <summary>Whether somebody can stand at a place now, whoever else is there.</summary>
    private bool StandsAt(Mover kind, int cell) => Map.CanPark(kind, cell) && Map.EverOpen(kind, cell) && !Map.IsClosed(Map.Shore(kind), cell, Tick) && Map.HouseAt(cell) < 0;

    private void TakeAboard(int i, int transport)
    {
        if (LureOf(i) >= 0) (_lure[i], _lured[i]) = (0, 0);
        Unlock(i);
        Release(i);
        _plan[i].Clear();
        EndStanding(i);
        ForgetPlans(i);
        Halt(i);
        (_later[i], _guard[i], _target[i], Aim[i], _boards[i], _within[i]) = (-1, -1, -1, -1, 0, 0);
        (_lifter[i], _landsAt[i], _setOffAt[i], _downAt[i]) = (IdOf(transport) + 1, int.MaxValue / 2, Tick, CellOf(transport));
        _doorAt[transport] = Tick + DoorTicks;
        Note(EventKind.Boarded, i, transport);
    }

    // ---- Out ----

    /// <summary>Lets everybody out: here, or on the way as soon as there is ground. When it has nothing to do and there is no ground here, it goes to the nearest.</summary>
    private void LetOut(int transport)
    {
        if (PassengersOf(transport).Count == 0) return;
        _letsOut[transport] = Tick + 1;
        // Who is still on his way to it stops.
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Math.Abs(_boards[i]) != IdOf(transport) + 1) continue;
            _boards[i] = 0;
            if (Order[i] != OrderKind.Enter) continue;
            Halt(i);
            NextWaypoint(i);
        }
    }

    /// <summary>Somebody is on his way into it. What is planned for the transport after that waits for him, but not for ever.</summary>
    private bool IsAwaited(int transport)
    {
        if (!_hasTransports || TypeOf(transport).Seats == 0) return false;
        int id = IdOf(transport) + 1;
        for (int i = 0; i < Count; i++) if (_boards[i] == id && Alive[i] && BoardsOf(i) == transport && Tick - _calledAt[i] < WaitsForThem) return true;
        return false;
    }

    /// <summary>The same as a step of a plan: it stays until all are out.</summary>
    private bool BeginLetOut(int transport)
    {
        if (TypeOf(transport).Seats == 0) return false;
        LetOut(transport);
        if (_letsOut[transport] == 0) return false;
        Halt(transport);
        Order[transport] = OrderKind.Leave;
        return true;
    }

    /// <summary>A ship on its way somewhere stops for that when there is ground beside it now. What is planned behind it comes after they are out.</summary>
    private bool StopsToLetOut(int ship)
    {
        if (!Has(ship, Wit.Lands) || Kind[ship] != Mover.Ship || Order[ship] is not (OrderKind.Move or OrderKind.AttackMove) || HasStanding(ship) || !PassengersOf(ship).Exists(i => OutPlace(ship, i) >= 0)) return false;
        Release(ship);
        _later[ship] = -1;
        return BeginLetOut(ship);
    }

    /// <summary>It has an order to go somewhere, and the sea does not let it.</summary>
    private bool IsHeldUp(int ship) => Has(ship, Wit.Lands) && Kind[ship] == Mover.Ship && Order[ship] is OrderKind.Move or OrderKind.AttackMove && !HasStanding(ship) && (_later[ship] >= 0 || WaitingForTide(ship));

    /// <summary>
    /// Sent with somebody inside onto land that is dry now, it waited before the bank for high water, and was sunk there with all of them. It lands them where it
    /// can now, if that is near. When the sea rises already it waits: then it is there soon, and the ground before it is no place for anybody.
    /// </summary>
    private void LandsBefore(int ship)
    {
        if (Order[ship] != OrderKind.Move || !IsHeldUp(ship) || _plan[ship].Count > 0 && _plan[ship][0].Kind != OrderKind.Leave || Map.Clock.Phase(Tick) == TidePhase.Rising) return;
        int goal = GoalOf(ship);
        if (goal < 0 || Map.Floor[goal] <= Map.Clock.Level(Tick) || Map.Between(CellOf(ship), goal) > Square(OutSearch * Map.CellSize)) return;
        if (StopsToLetOut(ship)) return;
        foreach (int i in PassengersOf(ship)) if (LandingPlace(ship, i) is >= 0 and var landing) { LandAt(ship, landing); return; }
    }

    /// <summary>It goes there and not where it was going, and all get out.</summary>
    private void LandAt(int ship, int landing)
    {
        if (_plan[ship].Count == 0 || _plan[ship][0].Kind != OrderKind.Leave) _plan[ship].Insert(0, (OrderKind.Leave, -1, -1, 0));
        Release(ship);
        Halt(ship);
        _later[ship] = -1;
        Go(ship, OrderKind.Move, landing);
    }

    /// <summary>Whether everybody inside would find a way out here or near here. The screen asks it before the order.</summary>
    public bool FindsWayOut(int transport)
    {
        foreach (int i in PassengersOf(transport)) if (OutPlace(transport, i) >= 0 || Destination(transport) >= 0 || LandingPlace(transport, i) >= 0) return true;
        return false;
    }

    /// <summary>The nearest place beside a transport where somebody inside can stand now, or -1. A ship opens its doors at the bow.</summary>
    private int OutPlace(int transport, int i)
    {
        bool flies = Kind[transport] == Mover.Air;
        UnitType type = TypeOf(transport);
        int doorX = X[transport] + (flies ? 0 : (int)((long)FaceX[transport] * type.Reach / 1000)), doorY = Y[transport] + (flies ? 0 : (int)((long)FaceY[transport] * type.Reach / 1000));
        int reach = flies ? FromAboveReach : BoardReach, wide = (reach + (flies ? 0 : type.Reach)) / Map.CellSize, x = X[transport] / Map.CellSize, y = Y[transport] / Map.CellSize, turned = IsTurned(transport) ? -1 : 1, best = -1;
        long least = long.MaxValue;
        for (int dy = -wide; dy <= wide; dy++)
            for (int dx = -wide; dx <= wide; dx++)
            {
                int cx = x + dx * turned, cy = y + dy * turned, cell = cy * Map.Width + cx;
                if ((uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High || !StandsAt(Kind[i], cell)) continue;
                long ox = Map.CentreX(cell) - doorX, oy = Map.CentreY(cell) - doorY, far = ox * ox + oy * oy;
                if (far >= least || _finder.ReservedUntil[Team[i]][cell] > Tick || FarFrom(transport, Map.CentreX(cell), Map.CentreY(cell), reach) >= reach) continue;
                if (!flies && Bank(cell, transport) > HighestBank || !IsRoomy(Kind[i], cell)) continue;
                (least, best) = (far, cell);
            }
        return best;
    }

    /// <summary>Nobody is put on a rock from which no step leads away.</summary>
    private bool IsRoomy(Mover kind, int cell)
    {
        int region = Map.Region(kind, cell);
        foreach (int way in (ReadOnlySpan<int>)[-1, 1, -Map.Width, Map.Width])
            for (int far = 1; far <= 3; far++) if (!Map.InGrid(cell + way * far) || Map.Region(kind, cell + way * far) != region) return false;
        return true;
    }

    /// <summary>The nearest place from which a transport lets somebody out, or -1.</summary>
    private int LandingPlace(int transport, int i)
    {
        int here = CellOf(transport), x = here % Map.Width, y = here / Map.Width, region = Map.Region(Mover.Ship, here), turned = IsTurned(transport) ? -1 : 1, best = -1;
        long least = long.MaxValue;
        for (int dy = -OutSearch; dy <= OutSearch; dy += 2)
            for (int dx = -OutSearch; dx <= OutSearch; dx += 2)
            {
                int cx = x + dx * turned, cy = y + dy * turned, shore = cy * Map.Width + cx;
                if (dx * dx + dy * dy >= least || (uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High || !StandsAt(Kind[i], shore) || !IsRoomy(Kind[i], shore) || _finder.ReservedUntil[Team[i]][shore] > Tick) continue;
                int place = Kind[transport] == Mover.Air ? shore : WaterBeside(transport, region, shore);
                if (place >= 0 && place != here) (least, best) = (dx * dx + dy * dy, place);
            }
        return best;
    }

    private void PutOut(int i, int transport, int cell)
    {
        bool flies = Kind[transport] == Mover.Air;
        UnitType type = TypeOf(transport);
        _lifter[i] = 0;
        (_overX[i], _overY[i]) = (X[i], Y[i]) = flies ? (X[transport], Y[transport]) : (Math.Clamp(X[transport] + (int)((long)FaceX[transport] * type.Reach * 6 / 10_000), 0, Map.Wide * Map.CellSize - 1), Math.Clamp(Y[transport] + (int)((long)FaceY[transport] * type.Reach * 6 / 10_000), 0, Map.High * Map.CellSize - 1));
        long far = Numbers.Sqrt(Square(Map.CentreX(cell) - X[i]) + Square(Map.CentreY(cell) - Y[i]));
        (_downAt[i], _setOffAt[i], _landsAt[i]) = (cell, Tick, Tick + (int)Math.Clamp(far / 450, flies ? 16 : 10, 50));
        Reserve(i, cell, 60);
        _doorAt[transport] = Tick + DoorTicks;
        Note(EventKind.WentOut, i, transport);
    }

    /// <summary>A transport is gone. Every second one inside gets out, hurt, if there is ground for him beside it.</summary>
    private void LosePassengers(int transport, int by)
    {
        int turn = 0;
        foreach (int i in PassengersOf(transport))
        {
            if (turn++ % 2 == 0 && OutPlace(transport, i) is >= 0 and var place)
            {
                PutOut(i, transport, place);
                Health[i] = Math.Max(100, Math.Min(Health[i], TypeOf(i).Health * 50));
                _lastHit[i] = Tick;
                continue;
            }
            CountLoss(LostInBattle, i);
            (_lifter[i], _landsAt[i]) = (0, 0);
            Vanish(i, EventKind.Used, by);
        }
    }

    // ---- Each tick ----

    private void RunTransports()
    {
        if (!_hasTransports) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i]) continue;
            if (_boards[i] != 0) Approach(i);
            if (_letsOut[i] != 0) Unload(i); else if (TypeOf(i).Seats > 0 && (Tick + _beat[i]) % 20 == 0) LandsBefore(i);
            if (_plan[i].Count > 0 && Order[i] == OrderKind.None && TypeOf(i).Seats > 0 && !IsMoving(i) && !IsAwaited(i)) NextWaypoint(i);
        }
    }

    /// <summary>Who had to run from the sea on his way into a transport goes there as soon as he is safe. A new order of the player ends that: see StartAfresh.</summary>
    private void GoesOn(int i)
    {
        int transport = SlotOf(-_boards[i] - 1);
        if (transport < 0 || LetsOut(transport) || Order[i] is not (OrderKind.None or OrderKind.Retreat)) { _boards[i] = 0; return; }
        if (IsMoving(i) || _queued[i] || (Tick + _beat[i]) % 20 != 0) return;
        if (!Map.IsSafe(Team[i], Kind[i], CellOf(i))) return;
        _boards[i] = 0;
        Board([i], transport);
    }

    private void Approach(int i)
    {
        if (_boards[i] < 0) { GoesOn(i); return; }
        int transport = BoardsOf(i);
        // He loses patience only while nothing happens, and not on a long way, his own or that of the transport.
        if (transport >= 0 && Fetches(transport, i)) _calledAt[i] = Tick;
        if (transport >= 0 && (IsMoving(i) || _queued[i] || Fetches(transport, i))) _boardsSince[i] = Tick;
        if (transport < 0 || Player[transport] != Player[i] || IsCharmed(i) || SeatsTaken(transport, but: i) + SeatsFor(TypeOf(transport), TypeOf(i)) > TypeOf(transport).Seats || Tick - _boardsSince[i] > WaitsAtShore && !IsMoving(i) && !_queued[i])
        {
            _boards[i] = 0;
            if (Order[i] != OrderKind.Enter) return;
            Halt(i);
            NextWaypoint(i);
            return;
        }
        if (_landsAt[i] != 0) return;
        // Who stands a step away from the door gets in too: he counts as there, and would walk no further.
        int step = !IsMoving(i) && !_queued[i] && !IsMoving(transport) ? OneStep : 0;
        if (IsAtDoor(i, transport, step)) { if (Tick >= _doorAt[transport]) TakeAboard(i, transport); return; }
        if (IsMoving(i) || _queued[i] || _goal[i] >= 0 || (Tick + _beat[i]) % 20 != 0 || IsMoving(transport) || _queued[transport]) return;
        // It is not where they were to meet, or others stand in the way. Whoever finds room at the door walks there.
        if (DoorPlace(i, transport) is >= 0 and var beside) { _goal[i] = beside; Reserve(i, beside, 10 * Tide.TicksPerSecond); Request(i); return; }
        // Else a transport with nothing to do comes, to the nearest first, when nobody else is on his way to it.
        if (Order[transport] != OrderKind.None || Tick < _doorAt[transport] + 2 * Tide.TicksPerSecond || !IsNextToBoard(i, transport)) return;
        if (Kind[transport] == Mover.Air) Go(transport, OrderKind.Move, CellOf(i));
        else if (MeetingPlace(transport, i, CellOf(i), OutSearch) is { Ship: >= 0 } meet)
        {
            if (meet.Ship != CellOf(transport)) Go(transport, OrderKind.Move, meet.Ship);
            _doorAt[transport] = Tick;
            _goal[i] = meet.Shore;
            Request(i);
        }
    }

    /// <summary>It is on its way to where he waits.</summary>
    private bool Fetches(int transport, int i) => (IsMoving(transport) || _queued[transport]) && Destination(transport) is >= 0 and var goal && Map.Between(goal, CellOf(i)) < Square(NearShore);

    /// <summary>The nearest free place from which somebody gets in where the transport is now, or -1.</summary>
    private int DoorPlace(int i, int transport)
    {
        int reach = (Kind[transport] == Mover.Air ? FromAboveReach : BoardReach) - 1000, wide = (TypeOf(transport).Reach + reach) / Map.CellSize + 1, region = Map.Region(Kind[i], CellOf(i));
        int x = CellOf(transport) % Map.Width, y = CellOf(transport) / Map.Width, turned = IsTurned(i) ? -1 : 1, best = -1;
        long least = long.MaxValue;
        for (int dy = -wide; dy <= wide; dy++)
            for (int dx = -wide; dx <= wide; dx++)
            {
                int cx = x + dx * turned, cy = y + dy * turned, cell = cy * Map.Width + cx;
                if ((uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High || Map.Region(Kind[i], cell) != region || !StandsAt(Kind[i], cell)) continue;
                long far = Square(Map.CentreX(cell) - X[i]) + Square(Map.CentreY(cell) - Y[i]);
                if (far >= least || Kind[transport] != Mover.Air && Bank(cell, transport) > HighestBank || FarFrom(transport, Map.CentreX(cell), Map.CentreY(cell), reach) >= reach) continue;
                if (_finder.ReservedUntil[Team[i]][cell] > Tick && _reservedBy[Team[i]][cell] != i) continue;
                (least, best) = (far, cell);
            }
        return best;
    }

    /// <summary>Whether a transport comes to him: nobody else walks to it, and none of those who wait is nearer.</summary>
    private bool IsNextToBoard(int i, int transport)
    {
        long far = DistanceBetween(i, transport);
        for (int other = 0; other < Count; other++)
        {
            if (other == i || !Alive[other] || _boards[other] == 0 || BoardsOf(other) != transport || _landsAt[other] != 0) continue;
            long near = DistanceBetween(other, transport);
            if ((IsMoving(other) || _queued[other]) && near < Square(40_000) || near < far || near == far && other < i) return false;
        }
        return true;
    }

    private void Unload(int transport)
    {
        if (Tick < _doorAt[transport]) return;
        List<int> inside = PassengersOf(transport);
        if (inside.Count == 0)
        {
            _letsOut[transport] = 0;
            if (Order[transport] == OrderKind.Leave) { Order[transport] = OrderKind.None; NextWaypoint(transport); }
            return;
        }
        foreach (int i in inside) if (OutPlace(transport, i) is >= 0 and var place) { PutOut(i, transport, place); return; }
        _doorAt[transport] = Tick + 4;                      // it looks again in a moment
        bool waits = IsHeldUp(transport);
        if (!waits && (IsMoving(transport) || _queued[transport] || Order[transport] is not (OrderKind.None or OrderKind.Leave)) || (Tick - _letsOut[transport]) % 40 > 3) return;
        int landing = -1;
        foreach (int i in inside) if ((landing = LandingPlace(transport, i)) >= 0) break;
        if (waits) { if (landing >= 0 && landing != GoalOf(transport)) LandAt(transport, landing); return; }
        bool planned = Order[transport] == OrderKind.Leave;
        if (landing < 0)
        {
            if (Tick - _letsOut[transport] < 10 * Tide.TicksPerSecond) return;
            _letsOut[transport] = 0;                        // there is no ground anywhere near: they stay inside
            if (planned) { Order[transport] = OrderKind.None; NextWaypoint(transport); }
            return;
        }
        if (planned) _plan[transport].Insert(0, (OrderKind.Leave, -1, -1, 0));
        Go(transport, OrderKind.Move, landing);
    }

    /// <summary>For tests: whatever a unit has left is taken from it in one hit that nobody did.</summary>
    internal void Hurt(int i) => _hits.Add((-1, i, Health[i] + 1));

    // ---- For the computers ----

    /// <summary>
    /// Where a ship of a harbour lands somebody nearest to a goal at high water: ground that the sea never covers, from which he gets
    /// to the goal, with water beside it. (-1, -1) when there is none. It asks only the map, so the answer is the same all through a match.
    /// </summary>
    /// <param name="reach">How far from the goal at most, in mm.</param>
    /// <param name="least">And how far at least.</param>
    internal (int Water, int Shore) LandingAt(int goal, int harbour, Mover kind, int reach, int least = 0)
    {
        int region = Map.Region(Mover.Ship, harbour), land = Map.Region(kind, goal), level = Map.Clock.Still ? Map.Clock.Level(0) : Tide.FloodLevel, gx = goal % Map.Width, gy = goal / Map.Width, wide = reach / Map.CellSize, beside = (BoardReach - 4000) / Map.CellSize;
        long nearest = (long)reach * reach;
        // From near to far, so the first place that is good is the nearest one.
        foreach ((int dx, int dy) in Rings.GetOrAdd(wide, Ring))
        {
            int cx = gx + dx, cy = gy + dy, shore = cy * Map.Width + cx;
            if ((uint)cx >= (uint)Map.Wide || (uint)cy >= (uint)Map.High || Map.Between(goal, shore) is var far && far < Square(least)) continue;
            if (far >= nearest) break;
            if (Map.Floor[shore] - level > HighestBank || Map.Region(kind, shore) != land || !Map.NeverCloses(Map.Shore(kind), shore) || !Map.CanPark(kind, shore) || Map.HouseAt(shore) >= 0 || !IsRoomy(kind, shore)) continue;
            int water = -1, closest = int.MaxValue;
            for (int wy = -beside; wy <= beside; wy++)
                for (int wx = -beside; wx <= beside; wx++)
                    if (wx * wx + wy * wy is var gap && gap < closest && gap <= beside * beside && (uint)(cx + wx) < (uint)Map.Wide && (uint)(cy + wy) < (uint)Map.High && shore + wx + wy * Map.Width is var cell && Map.Region(Mover.Ship, cell) == region && Map.EverOpen(Mover.Ship, cell) && Map.CanPark(Mover.Ship, cell)) (closest, water) = (gap, cell);
            if (water >= 0) return (water, shore);
        }
        return (-1, -1);
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, (int X, int Y)[]> Rings = new(); // the same for every match
    /// <summary>Every second cell of a square, the nearest to its middle first. Of those equally far away the one further up comes first, and then the one further left.</summary>
    private static (int X, int Y)[] Ring(int wide)
    {
        var all = new List<(int X, int Y)>();
        for (int y = -wide; y <= wide; y += 2) for (int x = -wide; x <= wide; x += 2) all.Add((x, y));
        return [.. all.OrderBy(c => c.X * c.X + c.Y * c.Y)]; // it keeps the order of equals
    }

    private void AddTransports(ref Hash hash)
    {
        for (int i = 0; i < Count; i++) if ((_boards[i] | _letsOut[i] | _doorAt[i] | _boardsSince[i] | _calledAt[i]) != 0) { hash.Add((long)_boards[i] << 32 | (uint)i); hash.Add((long)_letsOut[i] << 32 | (uint)_doorAt[i]); hash.Add((long)_boardsSince[i] << 32 | (uint)_calledAt[i]); }
    }
}
