using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Finds ways for the people of the land over the cells of a map. The rules know nothing of it, and it knows only the ground.</summary>
public sealed class LifeSearch(Map map)
{
    private readonly float[] _cost = new float[map.Cells];
    private readonly int[] _came = new int[map.Cells], _stamp = new int[map.Cells];
    private readonly PriorityQueue<int, float> _open = new();
    private int _round;
    /// <summary>All cells that the last search reached, the nearest first.</summary>
    public readonly List<int> Reached = [];

    /// <summary>Goes out from a cell in all directions.</summary>
    /// <param name="price">For each cell what a step onto it costs for each m, or 0 where nobody can go.</param>
    /// <param name="step">The highest step between two cells, in mm.</param>
    /// <param name="most">How dear a way may become.</param>
    public void Spread(int from, float[] price, int step, float most)
    {
        _round++;
        Reached.Clear();
        _open.Clear();
        (_cost[from], _came[from], _stamp[from]) = (0, -1, _round);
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
                    float dear = price[next];
                    if (dear <= 0 || Math.Abs(HeightOf(next) - HeightOf(cell)) > step && so > 5) continue; // out of the house the step does not count
                    if (dx != 0 && dy != 0 && (price[cell + dx] <= 0 || price[cell + dy * map.Width] <= 0)) continue; // not through corners
                    float all = so + dear * (dx != 0 && dy != 0 ? 2.83f : 2);
                    if (all > most || _stamp[next] == _round && _cost[next] <= all) continue;
                    (_stamp[next], _cost[next], _came[next]) = (_round, all, cell);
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
        for (; cell >= 0; cell = _came[cell]) way.Add(cell);
        way.Reverse();
        return way;
    }
}
