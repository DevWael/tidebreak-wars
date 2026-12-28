using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Finds ways for the people of the land over the cells of a map. The rules know nothing of it, and it knows only the ground.</summary>
/// <param name="apart">With paper of its own: for whoever asks while a plan may be under way.</param>
public sealed class LifeSearch(Map map, bool apart = false)
{
    private readonly float[] _cost = apart ? new float[map.Cells] : Blank(ref _oldCost, map.Cells);
    private readonly byte[] _came = apart ? new byte[map.Cells] : Blank(ref _oldCame, map.Cells); // the step onto this cell: 3 * (dy + 1) + dx + 1, and 4 at the start. Whole numbers would ask for four times the memory while a match loads
    private readonly ushort[] _stamp = apart ? new ushort[map.Cells] : Blank(ref _oldStamp, map.Cells);
    private readonly PriorityQueue<int, float> _open = new();

    // Only one plan is made at a time (LifePlan.Of), and nothing asks for its maps afterwards: the next one writes on the same paper.
    private static float[]? _oldCost;
    private static byte[]? _oldCame;
    private static ushort[]? _oldStamp;

    /// <summary>An empty array of at least this size: the one of last time when it is large enough.</summary>
    public static T[] Blank<T>(ref T[]? old, int size)
    {
        if (old == null || old.Length < size) return old = new T[size];
        Array.Clear(old);
        return old;
    }

    private ushort _round;
    /// <summary>All cells that the last search reached, the nearest first.</summary>
    public readonly List<int> Reached = [];

    /// <summary>A price as the maps of prices keep it.</summary>
    public static byte Price(float each) => each <= 0 ? (byte)0 : (byte)Math.Clamp(each * 10 + 0.5f, 1, 255);

    /// <summary>Goes out from a cell in all directions.</summary>
    /// <param name="price">For each cell what a step onto it costs for each m, in tenths (see <see cref="Price"/>), or 0 where nobody can go.</param>
    /// <param name="step">The highest step between two cells, in mm.</param>
    /// <param name="most">How dear a way may become.</param>
    public void Spread(int from, byte[] price, int step, float most)
    {
        if (++_round == 0) { Array.Clear(_stamp); _round = 1; }
        Reached.Clear();
        _open.Clear();
        (_cost[from], _came[from], _stamp[from]) = (0, 4, _round);
        _open.Enqueue(from, 0);
        while (_open.TryDequeue(out int cell, out float so))
        {
            if (so > _cost[cell]) continue;
            Reached.Add(cell);
            int x = cell % map.Width, y = cell / map.Width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0 || x + dx < 1 || y + dy < 1 || x + dx >= map.Wide - 1 || y + dy >= map.High - 1) continue;
                    int next = cell + dy * map.Width + dx;
                    float dear = price[next] * 0.1f;
                    if (dear <= 0 || Math.Abs(HeightOf(next) - HeightOf(cell)) > step && so > 5) continue; // out of the house the step does not count
                    if (dx != 0 && dy != 0 && (price[cell + dx] <= 0 || price[cell + dy * map.Width] <= 0)) continue; // not through corners
                    float all = so + dear * (dx != 0 && dy != 0 ? 2.83f : 2);
                    if (all > most || _stamp[next] == _round && _cost[next] <= all) continue;
                    (_stamp[next], _cost[next], _came[next]) = (_round, all, (byte)(3 * dy + dx + 4));
                    _open.Enqueue(next, all);
                }
        }
    }

    /// <summary>In mm. A bridge counts, whether it stands or not.</summary>
    public int HeightOf(int cell) => map.BridgeAt(cell) is >= 0 and var bridge ? map.Bridges[bridge].Plan.Deck : map.Ground[cell];

    public float CostOf(int cell) => _stamp[cell] == _round ? _cost[cell] : float.MaxValue;

    /// <summary>The cells from the start of the last search to this one.</summary>
    public List<int> WayTo(int cell)
    {
        var way = new List<int>();
        for (; ; cell -= (_came[cell] / 3 - 1) * map.Width + _came[cell] % 3 - 1)
        {
            way.Add(cell);
            if (_came[cell] == 4) break;
        }
        way.Reverse();
        return way;
    }
}
