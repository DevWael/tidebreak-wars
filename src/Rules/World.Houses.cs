namespace TidebreakWars.Rules;

// Soldiers in buildings. There is one rule for houses, bunkers and the walls of forts (Map.Houses): whoever is ordered in, or ends
// his way on one, goes inside. He stays a unit like every other and stands at a window. So sight, fog, targets, veterans and all
// weapons work as they always do. Only this is different inside: he sees and shoots further, suffers less, and nobody pushes him.
//
// Three ways to clear a house: soldiers storm it (they are ordered in as well), fire drives everybody out, and shells bring it down.
public sealed partial class World
{
    /// <summary>How much less soldiers inside suffer, in percent. A flame gets behind every wall.</summary>
    public const int InsideCover = 75;
    private const int RuinCover = 30;               // the same between the stones of a house that has fallen
    /// <summary>How much further they shoot and see, in percent.</summary>
    public const int WindowRange = 120, WindowSight = 125;
    /// <summary>How long a house burns after a hit with fire. Nobody gets in meanwhile.</summary>
    public const int BurnTicks = 8 * Tide.TicksPerSecond;
    private const int BurnHarm = 6;                 // percent of their health in a second, for those who are still inside
    private const int RuinHarm = 50;                // percent of their health that a falling house takes from everybody inside
    private const int StormTicks = 6 * Tide.TicksPerSecond; // how long two equal sides fight inside
    private const int HoldersEdge = 125;            // percent: who was there first knows the stairs
    private const int DoorReach = 12;               // cells around a door where somebody who comes out finds a place

    private readonly int[] _within;                 // the number of the house a unit is in, plus 1, or 0
    private readonly int[] _burns, _holder;         // for each house: until when it burns, and the side that has it, plus 1
    private readonly int[] _sidesIn;                // for each house the sides that are inside, a bit for each: worked out anew in each step
    private readonly List<int> _insiders = [];
    private readonly int _brick;                    // a building: what harms its walls harms a house
    /// <summary>What is left of each house of the map, in 1/100 of a hit point. 0: a ruin. The wall of a fort never falls.</summary>
    public readonly int[] Houses;

    /// <summary>The house a unit is in, or -1.</summary>
    public int HouseOf(int i) => _within[i] - 1;
    public bool IsInside(int i) => _within[i] != 0;
    public bool IsRuin(int house) => !Map.Houses[house].IsWall && Houses[house] <= 0;
    public bool Burns(int house) => _burns[house] > Tick;
    /// <summary>Two sides fight inside: nobody shoots from a window.</summary>
    public bool IsStormed(int house) => (_sidesIn[house] & _sidesIn[house] - 1) != 0;

    /// <summary>Whether this kind of unit goes into houses: people on foot, but no riders and no walking statues.</summary>
    public static bool FitsInside(UnitType type) => type is { Mover: Mover.Foot, Armour: Armour.Infantry, Rides: false, Robs: false };

    /// <summary>For how many more squads of a side there is room, those counted who are on their way. Enemies inside do not count: who goes in then storms it.</summary>
    /// <param name="but">Somebody who does not count.</param>
    public int RoomFor(int side, int house, int but = -1)
    {
        if (IsRuin(house) || Burns(house)) return 0;
        int room = Map.Houses[house].Room;
        for (int i = 0; i < Count; i++) if (i != but && Alive[i] && Team[i] == side && (_within[i] == house + 1 || GoesInto(i) == house)) room--;
        return Math.Max(0, room);
    }

    /// <summary>The house a unit is on its way into, or -1.</summary>
    public int GoesInto(int i) => Order[i] == OrderKind.Enter && _goal[i] >= 0 && _boards[i] == 0 ? Map.HouseAt(_goal[i]) : -1;

    private bool HasFoesInside(int side, int house) => (_sidesIn[house] & ~(1 << side)) != 0;

    /// <summary>Sends a unit in, to the free window nearest to where the player pointed. When there is none it waits beside the house.</summary>
    private void GoInside(int i, int cell)
    {
        int house = cell >= 0 && Map.InGrid(cell) ? Map.HouseAt(cell) : -1, window = -1;
        if (house < 0) return;
        if (FitsInside(TypeOf(i)) && !IsCopy(i) && (Views.Count == 0 ? RoomFor(Team[i], house, i) : Views[Team[i]].RoomIn(house, i)) > 0) // what his side does not know he finds out at the door
        {
            long nearest = long.MaxValue;
            foreach (int place in Map.Houses[house].Windows)
                if (Map.Between(place, cell) is var far && far < nearest && !IsTaken(i, house, place)) (nearest, window) = (far, place);
        }
        if (window < 0 || Map.Region(Mover.Foot, window) != Map.Region(Kind[i], CellOf(i)))
        {
            if (Kind[i] == Mover.Fixed || _within[i] == house + 1) return;
            Go(i, OrderKind.Move, DoorNear(house, cell));
            return;
        }
        Unlock(i);
        Reserve(i, window, 60 * Tide.TicksPerSecond);
        Order[i] = OrderKind.Enter;
        _goal[i] = window;
        _step[i] = _march[i] = _guard[i] = -1;
        Request(i);
    }

    private bool IsTaken(int i, int house, int window)
    {
        for (int other = 0; other < Count; other++)
            if (other != i && Alive[other] && Team[other] == Team[i] && (GoesInto(other) == house ? _goal[other] == window : _within[other] == house + 1 && !IsMoving(other) && Map.Between(CellOf(other), window) < 3000L * 3000)) return true;
        return false;
    }

    private int DoorNear(int house, int cell)
    {
        int best = -1;
        foreach (int door in Map.Houses[house].Doors) if (best < 0 || Map.Between(door, cell) < Map.Between(best, cell)) best = door;
        return best;
    }

    /// <summary>Somebody comes out through the nearest door and stops in front of it.</summary>
    private void ComeOut(int i)
    {
        int house = _within[i] - 1;
        if (house < 0) return;
        Unlock(i);
        _plan[i].Clear();
        StartAfresh(i, false);
        Halt(i);
        int door = DoorNear(house, CellOf(i)), place = door, dx = door % Map.Width, dy = door / Map.Width, region = Map.Region(Mover.Foot, CellOf(i));
        long nearest = long.MaxValue;
        for (int y = Math.Max(0, dy - DoorReach); y <= Math.Min(Map.Height - 1, dy + DoorReach); y++)
            for (int x = Math.Max(0, dx - DoorReach); x <= Math.Min(Map.Width - 1, dx + DoorReach); x++)
            {
                int cell = y * Map.Width + x;
                if (Map.HouseAt(cell) >= 0 || !Map.CanPark(Mover.Foot, cell) || Map.Region(Mover.Foot, cell) != region || Map.IsClosed(Mover.Land, cell, Tick)) continue;
                if (_finder.ReservedUntil[Team[i]][cell] > Tick && _reservedBy[Team[i]][cell] != i || Map.Between(cell, door) >= nearest) continue;
                (nearest, place) = (Map.Between(cell, door), cell);
            }
        Reserve(i, place, 60 * Tide.TicksPerSecond);
        Order[i] = OrderKind.Move;
        _goal[i] = place;
        Request(i);
    }

    /// <summary>Who goes in and out, who fights inside, and what burns. Call it once in a step, before anybody aims.</summary>
    private void RunHouses()
    {
        Array.Clear(_sidesIn);
        _insiders.Clear();
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] != Mover.Foot) continue;
            int house = _landsAt[i] != 0 ? -1 : Map.HouseAt(CellOf(i));
            if (_within[i] != 0 && _within[i] != house + 1) _within[i] = 0;
            if (house < 0) continue;
            if (_within[i] != 0) { _insiders.Add(i); _sidesIn[house] |= 1 << Team[i]; }
        }
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Kind[i] != Mover.Foot || _within[i] != 0 || _landsAt[i] != 0 || Map.HouseAt(CellOf(i)) is not (>= 0 and var house)) continue;
            bool sent = GoesInto(i) == house;
            // Who ends his way on a roof goes in by himself, but only an order makes him storm.
            if (!sent && (Order[i] != OrderKind.None || IsMoving(i) || _queued[i] || HasFoesInside(Team[i], house)) || !FitsInside(TypeOf(i)) || IsCopy(i)) continue;
            if (!sent && (_sidesIn[house] >> Team[i] & 1) != 0 && (Tick + i) % 5 != 0) continue; // on the roof of a full house he looks four times a second
            if (RoomFor(Team[i], house, i) == 0) { if (sent) Go(i, OrderKind.Move, DoorNear(house, CellOf(i))); continue; }
            Unlock(i); // whoever has dug in on the roof
            _within[i] = house + 1;
            _guard[i] = -1;
            _insiders.Add(i);
            _sidesIn[house] |= 1 << Team[i];
            Note(EventKind.WentIn, i, house);
        }
        for (int house = 0; house < Houses.Length; house++)
        {
            int inside = _sidesIn[house];
            if (inside == 0) { _holder[house] = 0; continue; }
            if (IsStormed(house)) { FightInside(house); continue; }
            int side = System.Numerics.BitOperations.TrailingZeroCount(inside) + 1;
            if (_holder[house] != 0 && _holder[house] != side && Notable(house) is >= 0 and var winner) Note(EventKind.Stormed, winner, house);
            _holder[house] = side;
        }
        foreach (int i in _insiders)
        {
            if (!Alive[i] || _within[i] == 0 || !Burns(_within[i] - 1)) continue;
            Harm(i, TypeOf(i).Health * (long)BurnHarm / Tide.TicksPerSecond);
            if (Alive[i] && Order[i] != OrderKind.Move) ComeOut(i);
        }
    }

    private int Notable(int house)
    {
        foreach (int i in _insiders) if (_within[i] == house + 1) return i;
        return -1;
    }

    /// <summary>What a squad counts for hand to hand: its price, what is left of it and what it has learnt. Without a weapon it is a quarter.</summary>
    internal long Fists(int i) => Math.Max(1, (long)TypeOf(i).Cost * Health[i] / (TypeOf(i).Health * 100L) * _skill[Rank[i]] / (TypeOf(i).Damage > 0 ? 100 : 400));

    /// <summary>Each side loses the faster the more the others are. All blows of a step land together.</summary>
    private void FightInside(int house)
    {
        Span<long> strong = stackalloc long[MostPlayers];
        strong.Clear();
        long all = 0;
        foreach (int i in _insiders)
        {
            if (_within[i] != house + 1) continue;
            long own = Fists(i) * (_holder[house] == Team[i] + 1 ? HoldersEdge : 100);
            strong[Team[i]] += own;
            all += own;
        }
        foreach (int i in _insiders)
        {
            if (_within[i] != house + 1 || strong[Team[i]] == 0) continue;
            long own = strong[Team[i]], foes = all - own;
            if (foes <= 0) continue;
            int by = -1;
            foreach (int other in _insiders) if (_within[other] == house + 1 && Team[other] != Team[i] && Alive[other]) { by = other; break; }
            // Never more than a whole squad in a second, also against a crowd.
            long harm = Math.Min(TypeOf(i).Health * 100L / Tide.TicksPerSecond, TypeOf(i).Health * 100L * foes / (own * StormTicks)) + 1;
            if (by >= 0) Learn(by, i, (int)Math.Min(Health[i], harm));
            _blows.Add((i, harm, by < 0 ? -1 : Player[by]));
        }
        foreach ((int i, long harm, int by) in _blows) Harm(i, harm, by);
        _blows.Clear();
    }

    private readonly List<(int Unit, long Harm, int By)> _blows = [];

    /// <summary>What a shot does to a house: when it hits somebody inside, or was ordered at the place. Stray fire does nothing to it.</summary>
    private void StrikeHouse(Shot shot, Weapon gun, int target)
    {
        int house = shot.Target < 0 ? HouseBeside(shot.ToX, shot.ToY, gun.Blast) : target >= 0 && shot.Hits ? _within[target] - 1 : -1;
        if (house < 0) return;
        if (gun.DamageType == DamageType.Fire || gun.Embers > 0) SetOnFire(house);
        HurtHouse(house, (long)Types.Harm(gun, _brick) * shot.Power / 100, OwnerOf(shot.Shooter));
    }

    /// <summary>The house at a place, or the nearest that a blast reaches.</summary>
    private int HouseBeside(int x, int y, int reach)
    {
        int cell = Map.CellAt(x, y), wide = reach / Map.CellSize;
        if (Map.HouseAt(cell) is >= 0 and var here) return here;
        int best = -1;
        long nearest = (long)reach * reach;
        for (int dy = -wide; dy <= wide; dy++)
            for (int dx = -wide; dx <= wide; dx++)
            {
                int at = cell + dy * Map.Width + dx;
                if (!Map.InGrid(at) || Map.HouseAt(at) is not (>= 0 and var house) || Map.Between(at, cell) > nearest) continue;
                (nearest, best) = (Map.Between(at, cell), house);
            }
        return best;
    }

    private void SetOnFire(int house)
    {
        if (IsRuin(house)) return;
        if (!Burns(house) && KeepEvents) Events.Add(new Event(EventKind.HouseBurns, house, -1, Map.Houses[house].X, Map.Houses[house].Y));
        _burns[house] = Tick + BurnTicks;
    }

    /// <summary>Takes health from a house, in 1/100 of a hit point. When none is left it falls on those inside.</summary>
    public void HurtHouse(int house, long harm, int by = -1)
    {
        if (Map.Houses[house].IsWall || Houses[house] <= 0 || harm <= 0) return;
        Houses[house] = (int)Math.Max(0, Houses[house] - harm);
        if (Houses[house] > 0) return;
        if (KeepEvents) Events.Add(new Event(EventKind.HouseFell, house, by, Map.Houses[house].X, Map.Houses[house].Y));
        _burns[house] = 0;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || _within[i] != house + 1) continue;
            Harm(i, TypeOf(i).Health * (long)RuinHarm, by);
            if (!Alive[i]) continue;
            ComeOut(i);
            _within[i] = 0;
        }
    }

    /// <summary>A big weapon hits every house that it reaches.</summary>
    /// <param name="harm">What it does at a distance in mm, in hit points.</param>
    internal void HurtHouses(int x, int y, Func<int, int> harm, long percent, int by)
    {
        for (int n = 0; n < Houses.Length; n++)
        {
            if (IsRuin(n)) continue;
            long dx = Map.Houses[n].X - x, dy = Map.Houses[n].Y - y;
            if (harm(Math.Max(0, Numbers.Sqrt(dx * dx + dy * dy) - 6000)) is > 0 and var hit) HurtHouse(n, hit * percent, by);
        }
    }

    /// <summary>One who was shot at from outside is gone: whoever was sent to get him goes on with the next one in the same house.</summary>
    private void NextInside(int gone)
    {
        if (_within[gone] == 0) return;
        for (int i = 0; i < Count; i++)
        {
            if (!Alive[i] || Order[i] != OrderKind.Attack || _target[i] != gone) continue;
            for (int next = 0; next < Count; next++) if (next != gone && Alive[next] && _within[next] == _within[gone] && Team[next] == Team[gone] && Shows(i, next)) { _target[i] = next; break; }
        }
    }

    private void AddHouses(ref Hash hash)
    {
        for (int n = 0; n < Houses.Length; n++) if (Houses[n] != Map.Houses[n].Health * 100 || _burns[n] != 0 || _holder[n] != 0) { hash.Add((long)n << 32 | (uint)Houses[n]); hash.Add((long)_burns[n] << 32 | (uint)_holder[n]); }
    }
}
