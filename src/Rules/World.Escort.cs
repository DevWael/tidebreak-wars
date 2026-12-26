namespace TidebreakWars.Rules;

// Escort: a unit stays with a friend. While nothing happens it keeps a place beside him and goes at his speed. When somebody
// attacks, it guards that place as every idle unit guards its post: the same thinking, the same leash. So an escort fights
// what comes near, and does not run far away. The place moves along with the friend.
//
// What happens when he is hard to follow:
// - He falls, or is sold or taken: the escort guards the place where it is, or goes on with its other orders.
// - He goes where it cannot follow, or the sea is between them: it waits on safe ground as near to him as it can, and comes
//   again when it can.
// - He is a jet: others guard his airfield. Jets fly around him, land when he has landed, and rise with him.
// - He dives: ships stay a little further away. Submarines who escort keep hidden, and look for deep water beside him.
// - He is told to escort his own escort: the newer order counts, and the older one ends. So nobody walks in circles.
public sealed partial class World
{
    private const int EscortEvery = 10;             // ticks between looks at the friend
    private const int Beside = 6000;                // mm: the room between the hulls
    private const int StaysWithin = 12_000;         // mm: while he stands still, this near to its place is near enough
    private const int ReturnsTo = 20_000;           // mm: who came back from a fight that led too far first comes this near
    private const int JetGuards = 90_000;           // mm: how far from its friend a jet attacks

    private readonly int[] _ward;                   // the id of the friend, plus one, or 0

    // The places around him, as sixteenths of a circle from straight ahead. Never right in front, where they would be in his way.
    private static readonly int[] _armedPlaces = [2, 14, 6, 10, 4, 12, 8, 7], _unarmedPlaces = [8, 7, 9, 6, 10, 5, 11, 4];

    /// <summary>The slot of the friend that a unit escorts, or -1.</summary>
    public int WardOf(int i) => SlotOf(_ward[i] - 1);

    private void ObeyEscort(Command command, int[] units)
    {
        int friend = SlotOf(command.Target);
        if (friend < 0) return;
        foreach (int i in units)
        {
            // Who is told to go with himself goes on with what he does: the others of his group come along.
            if (i == friend || Team[i] != Team[friend]) continue;
            if (command.Queue && (Order[i] != OrderKind.None || _plan[i].Count > 0 || HasStanding(i))) { _plan[i].Add((OrderKind.Escort, -1, command.Target, 0)); continue; }
            _plan[i].Clear();
            StartAfresh(i, command.Cautious);
            BeginEscort(i, command.Target);
        }
    }

    private bool BeginEscort(int i, int id)
    {
        int friend = SlotOf(id);
        if (friend < 0 || friend == i) return false;
        EndStanding(i);
        // The escort of an ally is his: then the new order comes to nothing.
        for (int other = friend, n = 0; WardOf(other) is >= 0 and var next && n < Count; other = next, n++) if (next == i && Player[other] != Player[i]) return false;
        // Nobody escorts his own escort, not even over others: whoever of them escorts this one stops. What he had planned behind
        // that can be to escort this one again, so look once more. Two who escort each other would be a circle without an end.
        for (int other = friend; WardOf(other) is >= 0 and var next;)
            if (next == i) { StopEscort(other); other = friend; } else other = next;
        Unlock(i);
        Halt(i);
        Release(i);
        _guard[i] = -1;
        _ward[i] = id + 1;
        return true;
    }

    /// <summary>The escort is over: it guards where it is, or does what was planned behind it.</summary>
    private void StopEscort(int i)
    {
        EndStanding(i);
        if (Order[i] == OrderKind.Escort) Halt(i);
        NextWaypoint(i);
    }

    /// <summary>What an escort does next.</summary>
    private void Attend(int i)
    {
        int friend = WardOf(i);
        if (friend < 0) { StopEscort(i); return; }
        if (Order[i] is not (OrderKind.None or OrderKind.Escort)) return; // it is on its way out of the water
        if (Locked[i] && !_ownLock[i] || Tick < _busyUntil[i]) return;
        if (TypeOf(i).Jet) { FlyAlong(i, friend); return; }

        bool flies = TypeOf(friend).Jet, moves = _moved[friend] && !flies;
        (int hisX, int hisY) = flies ? PadPlace(friend) ?? (Map.CentreX(HomeOf(friend)), Map.CentreY(HomeOf(friend))) : (X[friend], Y[friend]);
        int ring = TypeOf(friend).Reach + TypeOf(i).Reach + Beside + (IsUnder(friend) && !IsUnder(i) ? 12_000 : 0) + (flies ? 14_000 : 0);
        int place = PlaceBeside(i, friend, ref ring, ref hisX, ref hisY, moves);
        long dx = X[i] - hisX, dy = Y[i] - hisY, square = dx * dx + dy * dy;
        bool fights = TypeOf(i).Damage > 0 && Stances[i] != Stance.HoldFire && (Aim[i] >= 0 || Tick - _lastHit[i] < 60 || Tick - _lastHit[friend] < 60 || Tick - _fought[i] < 40);
        long limit = ring + (Order[i] == OrderKind.Escort ? ReturnsTo : Leash(i)), near = ring + StaysWithin;
        if (fights && square < limit * limit)
        {
            if (Order[i] == OrderKind.Escort) Halt(i);
            // Its post moves along with him.
            if (_guard[i] < 0 || Beyond(_guard[i], hisX, hisY, near)) _guard[i] = FindBeside(i, place, 20) is >= 0 and var post ? post : CellOf(i);
            return;
        }
        // He stands still, and it stands well: it does not dance around him when he turns.
        if (!moves && (!IsMoving(i) || _step[i] >= 0) && square < near * near && !IsTrap(Team[i], Type[i], CellOf(i), Tick)) { if (Order[i] == OrderKind.Escort) Halt(i); _missed[i] = 0; return; }
        if ((Kind[i] != Mover.Foot || Order[i] == OrderKind.None) && IsLate(i, CellOf(i), Tick)) { GoToSafety(i, OrderKind.Retreat); return; } // first the sea, then he
        if (Tick < _restUntil[i] || _queued[i] || _searching[Team[i]].Unit == IdOf(i)) return;
        int goal = FindBeside(i, place, 60);
        bool far = goal < 0;
        // He is far out where it cannot go: the nearest place on the way from him to where it stands.
        for (int n = 1; n < 8 && goal < 0; n++) goal = FindBeside(i, Map.CellAt((int)((Map.CentreX(place) * (8L - n) + X[i] * (long)n) / 8), (int)((Map.CentreY(place) * (8L - n) + Y[i] * (long)n) / 8)), 15);
        if (far && goal >= 0)
        {
            _restUntil[i] = Tick + 2 * Tide.TicksPerSecond; // that look is a long one
            if (Map.Between(goal, place) >= Distance(i, place)) goal = CellOf(i);
        }
        if (goal < 0)
        {
            // Nowhere near him can it stand now. It stays where it is; the lookout for the tide takes care of the rest.
            if (Order[i] == OrderKind.Escort) Halt(i);
            _restUntil[i] = Tick + Math.Min(6, ++_missed[i]) * 5 * Tide.TicksPerSecond;
            return;
        }
        // At his side it goes as he does. Whoever has fallen behind hurries.
        long left = Distance(i, goal);
        int his = Numbers.Sqrt((long)_wayX[friend] * _wayX[friend] + (long)_wayY[friend] * _wayY[friend]);
        int pace = moves && left < 15_000L * 15_000 ? Math.Max(60, his * (left < 5000L * 5000 ? 100 : 120) / 100) : 0;
        if (left < 2000L * 2000 && !IsMoving(i)) { if (Order[i] == OrderKind.Escort) Halt(i); _missed[i] = 0; return; }
        if (Order[i] == OrderKind.Escort && _goal[i] >= 0 && IsNearEnough(_goal[i], goal, left)) { _pace[i] = pace; return; }
        Unlock(i);
        Order[i] = OrderKind.Escort;
        _step[i] = _march[i] = _guard[i] = _later[i] = -1;
        _pace[i] = pace;
        _goal[i] = goal;
        Release(i);
        Reserve(i, goal, 5 * Tide.TicksPerSecond);
        Request(i);
    }

    /// <summary>The way it goes is good enough. Far behind him it does not look for a new one at every step of his.</summary>
    private bool IsNearEnough(int old, int goal, long left) => Map.Between(old, goal) is var off && (off < 5000L * 5000 || off < left / 64);

    /// <summary>The place of an escort beside its friend: each has one of its own, and it lies a little ahead while he moves.</summary>
    /// <param name="ring">How far from him that is.</param>
    private int PlaceBeside(int i, int friend, ref int ring, ref int hisX, ref int hisY, bool moves)
    {
        int n = 0;
        for (int other = 0; other < i; other++) if (_ward[other] == _ward[i] && Alive[other] && Kind[other] == Mover.Air == (Kind[i] == Mover.Air) && !TypeOf(other).Jet) n++;
        int[] places = TypeOf(i).Damage > 0 ? _armedPlaces : _unarmedPlaces;
        ring += n / places.Length * (2 * TypeOf(i).Reach + 4000);
        int way = places[n % places.Length];
        if (IsTurned(i) && Map.Plan.Facing) way = -way & 15; // the other side of the map is a mirror image there
        long x = ((long)FaceX[friend] * WayX[way] - (long)FaceY[friend] * WayY[way]) / 1000, y = ((long)FaceX[friend] * WayY[way] + (long)FaceY[friend] * WayX[way]) / 1000;
        if (moves) (hisX, hisY) = (hisX + _wayX[friend] * 20, hisY + _wayY[friend] * 20);
        return Map.CellAt((int)Math.Clamp(hisX + x * ring / 1000, 0, Map.Wide * Map.CellSize - 1), (int)Math.Clamp(hisY + y * ring / 1000, 0, Map.High * Map.CellSize - 1));
    }

    /// <summary>The place nearest to a cell where a unit can stand now and gets away in time. A submarine takes one where it can hide, if there is one near.</summary>
    private int FindBeside(int i, int cell, int rings)
    {
        if (Kind[i] == Mover.Air) return cell;
        if (TypeOf(i).Dives > 0 && FindNear(i, cell, Math.Min(rings, 20), deep: true) is >= 0 and var hidden) return hidden;
        return FindNear(i, cell, rings, deep: false);
    }

    private int FindNear(int i, int cell, int rings, bool deep)
    {
        // The second side looks in the mirrored order, like FreePlace.
        bool turned = IsTurned(i);
        if (turned) cell = Map.Opposite(cell);
        int cx = cell % Map.Width, cy = cell / Map.Width, region = Map.Region(Kind[i], CellOf(i)), speed = SpeedOf(i);
        for (int ring = 0; ring <= rings; ring++)
            for (int y = Math.Max(0, cy - ring); y <= Math.Min(Map.Height - 1, cy + ring); y++)
                for (int x = cx - ring, across = ring == 0 || Math.Abs(y - cy) == ring ? 1 : 2 * ring; x <= cx + ring; x += across)
                {
                    if ((uint)x >= Map.Width) continue;
                    int place = turned ? Map.Opposite(y * Map.Width + x) : y * Map.Width + x;
                    if (!Map.CanPark(Kind[i], place) || Map.Region(Kind[i], place) != region) continue;
                    int travel = Numbers.Sqrt(Distance(i, place)) / speed;
                    if (CanStand(i, place, travel) && !IsLate(i, place, Tick + travel) && (!deep || IsDeep(place, Tick + travel) && IsDeep(place, Tick + travel + StaysDeepFor))) return place;
                }
        return -1;
    }

    /// <summary>A jet circles around its friend. When he is a jet too and has landed, it goes home as well.</summary>
    private void FlyAlong(int i, int friend)
    {
        if (!IsAloft(i)) { if (Air[i] == AirState.Flying && _work[i] == 0 && SlotOf(_field[i]) >= 0) Become(i, AirState.Returning); return; }
        _guard[i] = CellOf(friend);
    }

    /// <summary>Whether a jet that escorts has somebody in the air, or on the ground, to look after.</summary>
    private bool IsAloft(int i) => WardOf(i) is >= 0 and var friend && !(TypeOf(friend).Jet && Air[friend] == AirState.Landed);

    /// <summary>A jet that patrols or escorts goes home when it is badly hurt, and stays a while to be repaired.</summary>
    private bool NeedsRest(int i) => HasStanding(i) && Health[i] < TypeOf(i).Health * (Air[i] == AirState.Flying ? 25 : 70) && !(Air[i] == AirState.Landed && Tick - AirSince[i] > 60 * Tide.TicksPerSecond);
}
