namespace TidebreakWars.Rules;

// What the computer players of a match with several teams share: whom each of them fights, and what all of them would
// otherwise measure for themselves on a large map.
public sealed partial class Match
{
    private int[]? _camps, _basins, _roads;

    /// <summary>The player whom a computer player fights now, or -1. Allies tell each other, and the match tool counts it.</summary>
    internal int RivalOf(int player)
    {
        foreach (Builder builder in _builders) if (builder.Player == player) return builder.Rival;
        return -1;
    }

    /// <summary>The computer that plays for a player, or null: for tests.</summary>
    internal Builder? BuilderOf(int player) => _builders.Find(b => b.Player == player);

    /// <summary>Places all over the map that the sea never reaches, with room for an army.</summary>
    internal int[] Camps => _camps ??= FindCamps();

    private int[] FindCamps()
    {
        const int step = 12, room = 6;
        var camps = new List<int>();
        for (int y = step / 2; y < Map.High; y += step)
            for (int x = step / 2; x < Map.Wide; x += step)
            {
                bool dry = true;
                for (int dy = -room; dy <= room && dry; dy += 3)
                    for (int dx = -room; dx <= room && dry; dx += 3)
                        dry = (uint)(x + dx) < (uint)Map.Wide && (uint)(y + dy) < (uint)Map.High && (y + dy) * Map.Width + x + dx is var cell && Map.NeverCloses(Mover.Land, cell) && Map.CanPark(Mover.Land, cell);
                if (dry) camps.Add(y * Map.Width + x);
            }
        return [.. camps];
    }

    /// <summary>How long the way is by land from one start place to another without ever crossing ground that the sea covers, in m, or -1 when there is none.</summary>
    internal int Road(int start, int to) => (_roads ??= FindRoads())[start * Map.Plan.Starts.Length + to];

    private int[] FindRoads()
    {
        int starts = Map.Plan.Starts.Length;
        var roads = new int[starts * starts];
        Array.Fill(roads, -1);
        var steps = new int[Map.Cells];
        var queue = new Queue<int>();
        for (int from = 0; from < starts; from++)
        {
            Array.Clear(steps);
            int first = Map.Home(from, Mover.Land);
            steps[first] = 1;
            queue.Enqueue(first);
            while (queue.TryDequeue(out int here))
                foreach (int next in (ReadOnlySpan<int>)[here - 1, here + 1, here - Map.Width, here + Map.Width])
                {
                    if (!Map.InGrid(next) || steps[next] > 0 || Math.Abs(next % Map.Width - here % Map.Width) > 1 || !Map.Has(next) || !Map.NeverCloses(Mover.Land, next)) continue;
                    steps[next] = steps[here] + 1;
                    queue.Enqueue(next);
                }
            // A cell is 2 m wide. The steps go along the edges of the cells, and a tank cuts the corners.
            for (int to = 0; to < starts; to++) if (steps[Map.Home(to, Mover.Land)] is > 0 and var far) roads[from * starts + to] = (far - 1) * 2 * 4 / 5;
        }
        return roads;
    }

    /// <summary>For each cell that ships can always sail: the number of its piece of sea, from 1 on.</summary>
    internal int[] Basins => _basins ??= FindBasins();

    private int[] FindBasins()
    {
        var basins = new int[Map.Cells];
        var queue = new Queue<int>();
        for (int start = 0, next = 0; start < Map.Cells; start++)
        {
            if (basins[start] > 0 || !IsOpen(start)) continue;
            basins[start] = ++next;
            queue.Enqueue(start);
            while (queue.TryDequeue(out int from))
                foreach (int to in (ReadOnlySpan<int>)[from - 1, from + 1, from - Map.Width, from + Map.Width])
                {
                    if (!Map.InGrid(to) || basins[to] > 0 || Math.Abs(to % Map.Width - from % Map.Width) > 1 || !IsOpen(to)) continue;
                    basins[to] = next;
                    queue.Enqueue(to);
                }
        }
        return basins;
        bool IsOpen(int c) => Map.Has(c) && Map.NeverCloses(Mover.Ship, c);
    }
}
