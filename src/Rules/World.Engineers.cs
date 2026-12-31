namespace TidebreakWars.Rules;

// Engineers capture enemy buildings that are half destroyed, and repair what is theirs.
public sealed partial class World
{
    public const int CaptureTicks = 5 * Tide.TicksPerSecond;
    /// <summary>A building can be captured below this share of its health, in percent. A command structure has to be nearly lost.</summary>
    public const int CaptureBelow = 50, CaptureCommandBelow = 25;
    private const int CrewRepairs = 40;             // hit points a second
    private const int CrewLooks = 28_000;           // mm: how far an idle crew goes to repair something

    /// <summary>Buildings that were captured in this step, and by whom. The match hands them over.</summary>
    internal readonly List<(int Building, byte Player)> Handovers = [];

    /// <summary>Whether a unit does something else than shooting to another: capture it or repair it.</summary>
    public bool HasWorkAt(int i, int target) => TypeOf(i).Robs ? Team[target] != Team[i] && Kind[target] == Mover.Fixed && LootAt(target) != Loot.None : TypeOf(i).Repairs && (Team[target] == Team[i] ? IsMendable(i, target) : Kind[target] == Mover.Fixed && !TypeOf(target).IsOfPlace);

    /// <summary>Whether a building is weak enough to be captured.</summary>
    public bool CanBeCaptured(int building) => !TypeOf(building).IsOfPlace && Health[building] < (long)TypeOf(building).Health * (TypeOf(building).Role == Role.Command ? CaptureCommandBelow : CaptureBelow);

    private bool IsAtWork(int i, int target) => FarFrom(target, X[i], Y[i], 8000) < 7000;

    private bool WorksAtWalls(int i, int target) => Kind[target] == Mover.Fixed && !IsGiant(i) && Kind[i] != Mover.Air && HasWorkAt(i, target);

    /// <summary>The nearest free place at the walls of a building from which a crew reaches it, or -1. From its middle one cannot say it: some are long, and beside a small one there would be none.</summary>
    private int WorkPlace(int i, int building)
    {
        const int Near = 5000; // less than IsAtWork asks for, because a crew may stand a step beside its cell
        Mover kind = Kind[i];
        int region = Map.Region(kind, CellOf(i)), middle = CellOf(building), cx = middle % Map.Width, cy = middle / Map.Width, best = -1, wet = -1;
        int wide = TypeOf(building).Wide / 2 + Near / Map.CellSize + 1, deep = TypeOf(building).Deep / 2 + Near / Map.CellSize + 1;
        long nearest = long.MaxValue, nearestWet = long.MaxValue;
        bool swims = TypeOf(i).Robs && (TypeOf(building).OnWater || Legs[building]); // a spy works on the door from the water too, see Rob
        for (int y = Math.Max(0, cy - deep); y <= Math.Min(Map.Height - 1, cy + deep); y++)
            for (int x = Math.Max(0, cx - wide); x <= Math.Min(Map.Width - 1, cx + wide); x++)
            {
                int cell = y * Map.Width + x;
                if (Map.Region(kind, cell) != region || Distance(i, cell) >= nearest || FarFrom(building, Map.CentreX(cell), Map.CentreY(cell), Near + 1000) > Near) continue;
                if (!Map.CanPark(kind, cell)) continue;
                if (!Map.IsClosed(Map.Shore(kind), cell, Tick)) (nearest, best) = (Distance(i, cell), cell);
                else if (swims && Distance(i, cell) < nearestWet) (nearestWet, wet) = (Distance(i, cell), cell);
            }
        return best >= 0 ? best : wet;
    }

    /// <summary>The nearest free place beside the hull of a vehicle or a ship from which a crew reaches it, or -1.</summary>
    private int MendPlace(int i, int friend)
    {
        const int Near = 5000; // as beside a building: IsAtWork asks for less than 7000
        int region = Map.Region(Kind[i], CellOf(i)), middle = CellOf(friend), cx = middle % Map.Width, cy = middle / Map.Width, best = -1, wide = (TypeOf(friend).Reach + Near) / Map.CellSize + 1, speed = SpeedOf(i);
        long nearest = long.MaxValue;
        int turn = IsTurned(i) ? -1 : 1; // of two places that are equally near each side takes the mirrored one
        for (int down = -wide; down <= wide; down++)
            for (int across = -wide; across <= wide; across++)
            {
                (int x, int y) = (cx + turn * across, cy + turn * down);
                if ((uint)x >= Map.Width || (uint)y >= Map.Height) continue;
                int cell = y * Map.Width + x;
                if (Map.Region(Kind[i], cell) != region || Distance(i, cell) >= nearest || FarFrom(friend, Map.CentreX(cell), Map.CentreY(cell), Near + 1000) is var far && (far > Near || far < TypeOf(i).Reach + 500)) continue;
                // The room around him is kept free for him, but not from those who repair him.
                int travel = Numbers.Sqrt(Distance(i, cell)) / speed;
                bool his = _finder.ReservedUntil[Team[i]][cell] > Tick && _reservedBy[Team[i]][cell] == friend && Map.CanPark(Kind[i], cell) && !Map.IsClosed(Kind[i], cell, Tick + travel) && !IsTrapFor(i, cell, Tick + travel);
                if (his || CanStand(i, cell, travel)) (nearest, best) = (Distance(i, cell), cell);
            }
        return best;
    }

    /// <summary>What a crew has its hands on now: it repairs it, or takes it over. -1: nothing. Only for the eye.</summary>
    public int HandsOn(int i)
    {
        if (!TypeOf(i).Repairs || IsMoving(i)) return -1;
        int target = Order[i] == OrderKind.Attack ? _target[i] : Order[i] == OrderKind.None && Stances[i] is not (Stance.HoldFire or Stance.HoldGround) ? _work[i] - 1 : -1;
        return target >= 0 && target < Count && HasWorkAt(i, target) && IsAtWork(i, target) && (Team[target] == Team[i] || CanBeCaptured(target)) ? target : -1;
    }

    /// <summary>The work of a crew: what it was ordered to do, or what needs it near by.</summary>
    private void Serve(int i)
    {
        if (Order[i] == OrderKind.None && HasMore(i)) NextWaypoint(i);
        if (Order[i] == OrderKind.Attack)
        {
            int target = _target[i];
            if (target < 0 || !Knows(i, target) || !HasWorkAt(i, target)) { _target[i] = -1; _work[i] = 0; Halt(i); NextWaypoint(i); return; }
            if (Shows(i, target) && IsAtWork(i, target))
            {
                if (IsMoving(i)) { _path[i].Clear(); _next[i] = 0; _goal[i] = -1; }
                if (IsSwimming(i) && !TypeOf(target).OnWater && !Legs[target]) return; // what stands in the water they reach from the water
                FaceTowards(i, X[target] - X[i], Y[target] - Y[i]);
                if (Team[target] == Team[i]) Repair(i, target);
                else if (!CanBeCaptured(target) || Tick - _lastHit[i] < 2) _work[i] = 0; // a hit makes it start again
                else
                {
                    if (_work[i]++ == 0) Note(EventKind.Capturing, target, i);
                    if (_work[i] >= CaptureTicks) Handovers.Add((target, Player[i]));
                    if (_work[i] >= CaptureTicks) Destroy(i, EventKind.Used); // the crew stays inside
                }
                return;
            }
            _work[i] = 0;
            if ((Tick + _beat[i]) % 20 == 0 && !_queued[i] && !IsMoving(i)) Follow(i);
            return;
        }
        if (Order[i] != OrderKind.None || Stances[i] is Stance.HoldFire or Stance.HoldGround || IsSwimming(i) || Tick < _sally[i]) return;
        if ((Tick + _beat[i]) % 20 == 0) _work[i] = 1 + Neediest(i);  // the slot it looks after, plus one
        int friend = _work[i] - 1;
        if (friend < 0 || !IsMendable(i, friend)) { ServesBridge(i); return; }
        if (IsAtWork(i, friend)) { if (!IsMoving(i)) Repair(i, friend); return; }
        if ((Tick + _beat[i]) % 20 != 0 || _queued[i] || _step[i] >= 0 || _seenCount > 0 && Tick - _lastSeen[i] < 20) return;
        bool beside = !WorksAtWalls(i, friend) && Has(i, Wit.Obeys) && Kind[i] != Mover.Air && !IsGiant(i);
        int place = beside ? MendPlace(i, friend) : WorksAtWalls(i, friend) ? WorkPlace(i, friend) : FiringPlace(i, CellOf(friend), reach: TypeOf(friend).Reach + 3500);
        if (place < 0 || !beside && !CanStand(i, place, Numbers.Sqrt(Distance(i, place)) / SpeedOf(i))) return;
        if (_guard[i] < 0) _guard[i] = CellOf(i);
        _lastSeen[i] = Tick; // it goes back to its post when nothing has needed it for a while
        Step(i, place);
    }

    private void Repair(int i, int target)
    {
        _lastSeen[i] = Tick;
        if (Tick % WorkEvery == 0) Health[target] = Math.Min(TypeOf(target).Health * 100, Health[target] + CrewRepairs * 100 * WorkEvery / Tide.TicksPerSecond * FiguresOf(i) / TypeOf(i).Figures);
    }

    /// <summary>What needs a crew most near its post: the dearest damage for the way to it.</summary>
    private int Neediest(int i)
    {
        int post = _guard[i] >= 0 ? _guard[i] : CellOf(i), best = -1;
        long most = 0;
        for (int other = 0; other < Count; other++)
        {
            if (!IsMendable(i, other) || _moved[other]) continue;
            long square = Distance(other, post);
            if (square > (long)CrewLooks * CrewLooks) continue;
            long need = (long)TypeOf(other).Cost * (TypeOf(other).Health * 100 - Health[other]) / (TypeOf(other).Health * 100) * 1000 / (10 + Numbers.Sqrt(square) / 1000);
            if (need > most) (most, best) = (need, other);
        }
        return best;
    }
}
