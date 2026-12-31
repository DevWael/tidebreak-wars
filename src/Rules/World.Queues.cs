namespace TidebreakWars.Rules;

// Where it is narrow, one goes after the other. Of two friends who are both on their way, the one with less of his way left goes first: the other
// makes room and slows down before he touches him. Since that is an order among all of them, somebody can always go on, and nobody
// is pushed back and forth. Before, both pushed with the same force, and in front of a bridge a whole army shook on the spot. docs/drills.md
public sealed partial class World
{
    private const int Behind = 1500;                // mm: from this gap on it slows down for the one in front
    private const int NoCloser = 250;                  // mm: and here it stands

    private readonly int[] _yields;                 // the last tick in which it stood because somebody else goes first

    private bool Queues(int i) => _yields[i] >= Tick - 2 && _yields[i] > 0 && Has(i, Wit.Queues);

    private int StopsLeft(int i) => _path[i].Count - _next[i];

    /// <summary>Which of two friends goes first: who is nearer to the end of his way, and else who was made earlier.</summary>
    private bool GoesFirst(int i, int left, int other) => StopsLeft(other) is var theirs && (left < theirs || left == theirs && i < other);

    /// <summary>The direction to the next stop of its way, 1000 long.</summary>
    private (long X, long Y) WayOf(int i)
    {
        int cell = _path[i][_next[i]].Cell;
        long dx = Map.CentreX(cell) - X[i], dy = Map.CentreY(cell) - Y[i], far = Numbers.Sqrt(dx * dx + dy * dy);
        return far < 200 ? (FaceX[i], FaceY[i]) : (dx * 1000 / far, dy * 1000 / far);
    }

    /// <summary>Slows down for one who goes first and is in the way.</summary>
    /// <param name="nearX">From the nearest point of his hull to that of this one, so many mm long.</param>
    private void LetPass(int i, int other, long wayX, long wayY, long nearX, long nearY, int near, int radii)
    {
        if (near == 0 || -(wayX * nearX + wayY * nearY) / near < 400) return; // he is beside it or behind it
        int gap = near - radii, slow = Math.Clamp((gap - NoCloser) * 1000 / (Behind - NoCloser), 0, 1000);
        if (slow < 100) _yields[i] = Tick;
        _slow[i] = Math.Min(_slow[i], slow);
    }

    private const int BridgeAhead = 12;             // stops before a bridge from which on it goes to its half of the road
    private const int BridgeBeyond = 14_000;        // mm behind the bridge until which it stays on its half, so that those who wait there leave room

    /// <summary>On a bridge everybody keeps to the right half of the road, so that two columns pass each other. False where the road is too narrow for two of them.</summary>
    private bool KeepsRight(int i, out int x, out int y)
    {
        x = y = 0;
        if (Map.Bridges.Length == 0 || !Has(i, Wit.Queues) || _step[i] >= 0 || Kind[i] is not (Mover.Land or Mover.Hover or Mover.Foot)) return false;
        List<PathFinder.Stop> path = _path[i];
        int next = _next[i], from = Math.Max(0, next - 7), last = Math.Min(path.Count, next + BridgeAhead), number = -1, on = -1;
        for (int n = from; n < last && number < 0; n++) if (Map.IsDeck(path[n].Cell)) (number, on) = (Map.BridgeAt(path[n].Cell), n);
        if (number < 0) return false;
        BridgePlan plan = Map.Bridges[number].Plan;
        if (plan.Wide < TypeOf(i).Radius * 4 + 2000) return false;
        int one = path[Math.Max(0, on - 2)].Cell, two = path[Math.Min(path.Count - 1, on + 2)].Cell;
        // Along the bridge as this one goes over it.
        long alongX = plan.To[0] - plan.From[0], alongY = plan.To[1] - plan.From[1], length = Math.Max(1, Numbers.Sqrt(alongX * alongX + alongY * alongY));
        if ((two % Map.Width - one % Map.Width) * alongX + (two / Map.Width - one / Map.Width) * alongY < 0) (alongX, alongY) = (-alongX, -alongY);
        long middleX = (plan.From[0] + plan.To[0]) / 2, middleY = (plan.From[1] + plan.To[1]) / 2;
        long at = ((X[i] - middleX) * alongX + (Y[i] - middleY) * alongY) / length;
        if (at > length / 2 + BridgeBeyond || at > length / 2 && path.Count - next < 8) return false;
        long to = Math.Max(at + 7000, -length / 2), half = plan.Wide / 4;
        x = (int)(middleX + (alongX * to - alongY * half) / length);
        y = (int)(middleY + (alongY * to + alongX * half) / length);
        return IsClear(i, X[i], Y[i], x, y);
    }
}
