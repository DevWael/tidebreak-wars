namespace TidebreakWars.Rules;

/// <summary>
/// "Where can he be now?" Works out how far a unit can have come since it was last seen, with the sea as it was at every
/// moment. It only uses what the asking side knows: on ground nobody has explored it takes every way to be open.
/// It reads nothing that changes during a match, so the screen can ask it while the rules run.
/// </summary>
public sealed class Whereabouts(Map map)
{
    private readonly int _row = (map.Width * Map.CellSize / Sightlines.CellSize + 63) / 64, _rows = map.Height * Map.CellSize / Sightlines.CellSize; // as in Sightlines
    private readonly int[] _arrive = new int[map.Cells];
    private readonly PriorityQueue<int, (int, int)> _queue = new();

    /// <summary>One bit for each cell of sight (see Vision) that the unit can have reached.</summary>
    /// <param name="cell">Where it was seen last, a cell of the Map.</param>
    /// <param name="seenAt">When that was.</param>
    /// <param name="knows">Whether the asking side has ever seen a cell of the Map.</param>
    public ulong[] Of(UnitType type, int cell, int seenAt, int now, Func<int, bool> knows)
    {
        var reached = new ulong[_rows * _row];
        Array.Fill(_arrive, int.MaxValue);
        _queue.Clear();
        _queue.Enqueue(cell, (_arrive[cell] = seenAt * 16, cell));
        while (_queue.TryDequeue(out int from, out var time))
        {
            if (time.Item1 != _arrive[from]) continue;
            int x = from % map.Width, y = from / map.Width;
            int column = x * Map.CellSize / Sightlines.CellSize, row = y * Map.CellSize / Sightlines.CellSize;
            reached[row * _row + column / 64] |= 1UL << column % 64;
            bool known = knows(from);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if ((dx | dy) == 0 || (uint)nx >= map.Wide || (uint)ny >= map.High) continue;
                    int next = ny * map.Width + nx, length = dx != 0 && dy != 0 ? 2828 : 2000, arrive;
                    if (known && knows(next))
                    {
                        if (!map.EverOpen(type.Mover, next) || !map.CanStep(type.Mover, from, next)) continue;
                        arrive = time.Item1 + length * 16 / PathFinder.SpeedOn(map, type.Tread, type.Speed, next, time.Item1 / 16);
                        // It may have waited for the sea.
                        if (map.IsClosed(type.Mover, next, arrive / 16)) arrive += map.UntilOpen(type.Mover, next, arrive / 16) * 16;
                    }
                    else arrive = time.Item1 + length * 16 / type.Speed;
                    if (arrive > now * 16 || arrive >= _arrive[next]) continue;
                    _queue.Enqueue(next, (_arrive[next] = arrive, next));
                }
        }
        return reached;
    }
}
