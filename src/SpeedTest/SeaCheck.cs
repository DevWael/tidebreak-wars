using TidebreakWars.Rules;

/// <summary>What the sea of each map is worth to a fleet: room for a yard, how wide the narrowest place on the way to the enemies is, and what guns reach from the water. For docs/arsenal.md, chapter 29e.</summary>
internal static class SeaCheck
{
    private static readonly int[] _reaches = [62, 80, 105, 150]; // m

    public static int All(string? only)
    {
        UnitType command = Catalogue.Standard[Catalogue.Standard.Find("harbour-command")], yard = Catalogue.Standard[Catalogue.Standard.Find("naval-yard")];
        foreach (MapPlan plan in MapFile.All)
        {
            if (plan.Practice || only != null && plan.Title != only) continue;
            var map = new Map(plan.Title);
            Console.WriteLine($"{plan.Title}, {plan.Starts.Length} start places. Reaches: {string.Join(", ", _reaches)} m");
            (int[] Clear, string Name)[] seas = [(Clearance(map, 600), "Ebb"), (Clearance(map, Tide.FloodAt + 600), "Flood")];
            for (int start = 0; start < plan.Starts.Length; start++)
            {
                int home = map.Home(start, Mover.Land), harbour = map.Harbour(start), yards = 0;
                for (int dy = -12; dy <= 12; dy += 2)
                    for (int dx = -12; dx <= 12; dx += 2)
                    {
                        int at = harbour + dy * map.Width + dx;
                        long across = Math.Max(0, Math.Abs(at % map.Width - home % map.Width) * 2 - command.Wide - yard.Wide), along = Math.Max(0, Math.Abs(at / map.Width - home / map.Width) * 2 - command.Deep - yard.Deep);
                        if (map.SiteFor(yard, at, false, 0) == Site.Fine && across * across + along * along <= 88 * 88) yards++;
                    }
                string line = $"  {start + 1}: {yards,3} yards";
                foreach ((int[] clear, string name) in seas)
                {
                    int[] wide = Widest(map, clear, harbour);
                    int[] others = [.. Enumerable.Range(0, plan.Starts.Length).Where(s => s != start)];
                    string ways = string.Join(" ", others.Select(s => wide[map.Harbour(s)] is > 0 and var w ? $"{(2 * w - 1) * 2}" : "-"));
                    // Only water where a hull of 9 m has room.
                    string hits = string.Join(" ", _reaches.Select(r => $"{others.Count(s => Near(map, wide, map.Home(s, Mover.Land), r))}/{map.Vents.Count(v => (v.Start < 0 ? true : v.Start != start) && Near(map, wide, v.Cell, r))}"));
                    line += $" | {name}: narrowest m to each enemy harbour {ways}; bases/vents of others in reach {hits}";
                }
                Console.WriteLine(line);
            }
        }
        return 0;
    }

    /// <summary>For each cell, how many cells it is away from the nearest place that ships cannot sail on at a tick. 0: they cannot sail here.</summary>
    private static int[] Clearance(Map map, int tick)
    {
        var far = new int[map.Cells];
        Array.Fill(far, -1);
        var queue = new Queue<int>();
        for (int c = 0; c < map.Cells; c++) if (!map.Has(c) || map.IsClosed(Mover.Ship, c, tick)) { far[c] = 0; if (map.Has(c)) queue.Enqueue(c); }
        while (queue.TryDequeue(out int c))
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (c + dy * map.Width + dx is var to && to >= 0 && to < map.Cells && far[to] < 0) { far[to] = far[c] + 1; queue.Enqueue(to); }
        return far;
    }

    /// <summary>For each cell the widest way there: the clearance at its narrowest place.</summary>
    private static int[] Widest(Map map, int[] clear, int from)
    {
        var best = new int[map.Cells];
        var queue = new PriorityQueue<int, int>();
        best[from] = Math.Max(1, clear[from]);
        queue.Enqueue(from, -best[from]);
        while (queue.TryDequeue(out int c, out int so))
        {
            if (-so < best[c]) continue;
            for (int way = 0; way < 4; way++)
            {
                int to = c + (way switch { 0 => 1, 1 => -1, 2 => map.Width, _ => -map.Width });
                if (to < 0 || to >= map.Cells || clear[to] <= 0 || Math.Min(best[c], clear[to]) is var w && w <= best[to]) continue;
                best[to] = w;
                queue.Enqueue(to, -w);
            }
        }
        return best;
    }

    private static bool Near(Map map, int[] wide, int cell, int metres)
    {
        int cells = metres / 2;
        for (int dy = -cells; dy <= cells; dy += 2)
            for (int dx = -cells; dx <= cells; dx += 2)
                if (dx * dx + dy * dy <= cells * cells && cell + dy * map.Width + dx is var c && c >= 0 && c < map.Cells && wide[c] >= 3) return true;
        return false;
    }
}
