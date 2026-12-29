namespace TidebreakWars.Rules;

// Friends keep a little air between them, so that one can count them: aircraft that hover or fly together most of all, vehicles on the
// march and ships a little. It is softer than hulls that touch (Push), it never holds anybody up, and it ends where the way is narrow.
public sealed partial class World
{
    private const int Wings = 120;                   // percent of what two aircraft need from the middle to the bow
    private const int Lane = 1700;                  // mm between two hulls on the ground and at sea
    private const int Hovers = 160;                 // mm a tick at most for one that hangs in the air
    private const int Sidle = 110;                  // mm a tick at most for one that stands on the ground
    private readonly int[] _roomX, _roomY;          // where to it makes room in this tick

    private bool KeepsRoom(int i) => Kind[i] is not (Mover.Foot or Mover.Ship) && Order[i] != OrderKind.Escort && !Locked[i] && !_stunned[i] && Has(i, Wit.Room); // dug in or locked down means that it cannot move

    /// <summary>One friend near a unit: how far it should be, and how far it is.</summary>
    private void MakeRoom(int i, int other, bool moving, long dx, long dy, int far, int want, ref long roomX, ref long roomY)
    {
        if (far >= want) return;
        // One right behind or over the other: a friend made earlier goes to one side and the later one to the other, foes each to their own right.
        // It hangs on where they look and not on the map, or the two start places would not be the same.
        bool right = Team[i] != Team[other] || i < other;
        if (far < 100) (dx, dy, far) = right ? (-FaceY[i], FaceX[i], 1000) : (FaceY[i], -FaceX[i], 1000);
        long part = (want - far) / 8;
        if (moving)
        {
            // Only sideways, so nobody comes later for it.
            long side = (-(long)FaceY[i] * dx + (long)FaceX[i] * dy) / 1000;
            if (side == 0) side = right ? 1 : -1;
            long much = part * Math.Clamp(side * 1000 / far, -1000, 1000) / 1000;
            roomX -= FaceY[i] * much / 1000;
            roomY += FaceX[i] * much / 1000;
            return;
        }
        roomX += dx * part / far;
        roomY += dy * part / far;
    }

    /// <summary>In the air everybody near counts, foes in sight too, and those higher or lower: from above one sees no heights. Large airships drift by themselves.</summary>
    private void KeepAway(int i, int other, bool moving, long dx, long dy, long square, ref long roomX, ref long roomY)
    {
        long want = (TypeOf(i).Reach + TypeOf(other).Reach) * Wings / 100;
        if (square >= want * want || !IsUp(other) || IsAirborneShip(TypeOf(other)) || Team[other] != Team[i] && !Shows(i, other)) return;
        MakeRoom(i, other, moving, dx, dy, Numbers.Sqrt(square), (int)want, ref roomX, ref roomY);
    }

    /// <summary>As much of it as one does in a tick.</summary>
    private void TakeRoom(int i, bool moving, long x, long y)
    {
        long far = Numbers.Sqrt(x * x + y * y), most = moving ? SpeedOf(i) / 5 : IsUp(i) ? Hovers : Sidle;
        (_roomX[i], _roomY[i]) = far <= most ? ((int)x, (int)y) : ((int)(x * most / far), (int)(y * most / far));
    }

    /// <summary>Never right onto the edge between two cells: it belongs to only one of them, and so to only one of two sides that mirror each other.</summary>
    private void Sidestep(int i)
    {
        int x = X[i] + _roomX[i], y = Y[i] + _roomY[i];
        if (x % Map.CellSize == 0 || y % Map.CellSize == 0 || x < 0 || y < 0 || x >= Map.Wide * Map.CellSize || y >= Map.High * Map.CellSize) return;
        int from = CellOf(i), to = Map.CellAt(x, y);
        if (Kind[i] != Mover.Air)
        {
            if (Map.IsDeck(from) || Map.IsFrozen(from, Tick)) return; // over a bridge and over ice they go one behind the other
            // Nor to where the sea comes earlier: whoever waits on a safe place must not be moved off it.
            if (to != from && Map.Shore(Kind[i]) is var kind && !Map.NeverCloses(kind, to) && (Map.NeverCloses(kind, from) || Map.UntilClosed(kind, to, Tick) < Map.UntilClosed(kind, from, Tick))) return;
            // Nor out of the wood that hides it, nor among mines that its side knows.
            if (to != from && !IsMoving(i) && Map.Hides(from) && !Map.Hides(to)) return;
            if (to != from && Map.MineCost(Team[i], Kind[i]) is { } mines && mines[to] >= Map.EnemyMine && mines[from] < Map.EnemyMine) return;
        }
        TryMove(i, from, _roomX[i], _roomY[i]);
    }
}
