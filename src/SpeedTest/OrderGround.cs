using System.Text;
using TidebreakWars.Rules;

/// <summary>Looks for places on the big maps where a field order can happen, and writes data/orders/ground.json: docs/field-orders.md. Again after every change of a map: orders ground.</summary>
internal static class OrderGround
{
    private const int Apart = 105, SandApart = 80, SeaApart = 150, Far = 95; // m, m, m, seconds of a tank

    public static void Write(string file)
    {
        MapPlan[] maps = [.. MapFile.All.Where(m => !m.Practice && m.Starts.Length >= 4)];
        string[] parts = new string[maps.Length];
        Parallel.For(0, maps.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => parts[n] = Survey(maps[n]));
        File.WriteAllText(file, "[\n" + string.Join(",\n", parts) + "\n]\n");
    }

    private static string Survey(MapPlan plan)
    {
        var map = new Map(plan.Title);
        int wide = map.Wide, high = map.High, cells = map.Cells;
        int ebb = 600, flood = Tide.FloodAt + 600;
        bool[] dry = new bool[cells], sand = new bool[cells], deep = new bool[cells], low = new bool[cells];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                int c = y * map.Width + x;
                if (map.IsBlocked(c)) continue;
                dry[c] = map.NeverCloses(Mover.Land, c);
                low[c] = dry[c] || !map.IsClosed(Mover.Land, c, ebb);
                sand[c] = low[c] && !dry[c] && map.IsClosed(Mover.Land, c, flood);
                deep[c] = map.NeverCloses(Mover.Ship, c);
            }
        int[] dryRoom = Room(map, dry), sandRoom = Room(map, sand), deepRoom = Room(map, deep), dryArea = Areas(map, dry, Mover.Land), deepArea = Areas(map, deep, Mover.Ship);
        // The edge is no place: half of the picture would be empty.
        List<int> drys = Pick(map, c => dryRoom[c] >= 7 && dryArea[c] > 2500, Apart, c => dryRoom[c], 60), sands = Pick(map, c => sandRoom[c] >= 6, SandApart, c => sandRoom[c], 60), seas = Pick(map, c => deepRoom[c] >= 8 && deepArea[c] > 30000, SeaApart, c => deepRoom[c], 30);
        foreach (FortPlace fort in plan.Forts ?? [])
        {
            int at = map.CellAt(fort.Place[0], fort.Place[1]);
            if (!dry[at]) at = Around(map, at, 24_000).Where(c => dry[c]).OrderBy(c => map.Between(c, at)).FirstOrDefault(-1);
            if (at < 0) continue;
            drys.RemoveAll(c => map.Between(c, at) < 50_000L * 50_000);
            drys.Add(at);
        }
        string Spot(int c) => $"{map.CentreX(c) / 1000},{map.CentreY(c) / 1000}";
        int Fort(int c) => Array.FindIndex(plan.Forts ?? [], f => map.Between(map.CellAt(f.Place[0], f.Place[1]), c) < 30_000L * 30_000);
        int Homes(int c) => map.Houses.Count(h => map.Between(h.Cells[0], c) < 60_000L * 60_000);
        var text = new StringBuilder($"{{\"map\": \"{plan.Title}\",\n \"dry\": [{string.Join(", ", drys.Select(c => $"[{Spot(c)},{Math.Min(40, dryRoom[c] * 2)},{dryArea[c] / 2500},{Fort(c)},{Homes(c)}]"))}],\n");
        text.Append($" \"sand\": [{string.Join(", ", sands.Select(c => $"[{Spot(c)},{Math.Min(40, sandRoom[c] * 2)}]"))}],\n \"sea\": [{string.Join(", ", seas.Select(c => $"[{Spot(c)}]"))}],\n");
        // Where a ship can lie beside a place on land at every hour.
        List<(int Dry, int Cell)> docks = [];
        for (int n = 0; n < drys.Count; n++)
            if (Around(map, drys[n], 90_000).Where(c => deepRoom[c] >= 5 && deepArea[c] > 30000).OrderBy(c => map.Between(c, drys[n])).FirstOrDefault(-1) is >= 0 and var dock) docks.Add((n, dock));
        List<string> ways = [], flats = [], lanes = [];
        var kinds = new SortedSet<string>();
        for (int n = 0; n < drys.Count; n++)
        {
            (Dictionary<int, double> over, _) = Reach(map, dry, drys[n], drys, null);
            (Dictionary<int, double> all, Dictionary<int, int> from) = Reach(map, low, drys[n], drys, sands);
            for (int m = n + 1; m < drys.Count; m++)
            {
                if (!all.TryGetValue(drys[m], out double short_)) continue;
                bool stays = over.TryGetValue(drys[m], out double long_);
                // How much of the way at low water lies under water later, and where its middle is.
                List<int> way = [];
                for (int c = drys[m]; c != drys[n]; c = from[c]) way.Add(c);
                int[] wet = [.. way.Where(c => !dry[c])];
                int middle = wet.Length == 0 ? way[way.Count / 2] : wet[wet.Length / 2];
                string kind = wet.Length == 0 ? "" : wet.GroupBy(c => map.IsIce(c) ? "ice" : map.KindAt(c).Id).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).First().Key;
                if (kind != "") kinds.Add(kind);
                ways.Add($"[{n},{m},{(stays ? (int)long_ : 0)},{(int)short_},{Spot(middle)},{wet.Length * 2},\"{kind}\"]");
            }
            for (int m = 0; m < sands.Count; m++) if (all.TryGetValue(sands[m], out double far) && far < 60) flats.Add($"[{n},{m},{(int)far}]");
        }
        for (int d = 0; d < docks.Count; d++)
        {
            (Dictionary<int, double> sail, _) = Reach(map, deep, docks[d].Cell, seas, null, true);
            for (int s = 0; s < seas.Count; s++) if (sail.TryGetValue(seas[s], out double far)) lanes.Add($"[{d},{s},{(int)far}]");
        }
        text.Append($" \"docks\": [{string.Join(", ", docks.Select(d => $"[{d.Dry},{Spot(d.Cell)}]"))}],\n \"ways\": [{string.Join(", ", ways)}],\n \"flats\": [{string.Join(", ", flats)}],\n \"lanes\": [{string.Join(", ", lanes)}]}}");
        Console.WriteLine($"{plan.Title}: {drys.Count} dry, {sands.Count} sand, {seas.Count} sea, {docks.Count} docks, {ways.Count} ways, {flats.Count} flats, {lanes.Count} lanes; {string.Join(" ", kinds)}");
        return text.ToString();
    }

    private static IEnumerable<int> Around(Map map, int cell, int reach)
    {
        int r = reach / Map.CellSize, x = cell % map.Width, y = cell / map.Width;
        for (int b = Math.Max(0, y - r); b <= Math.Min(map.High - 1, y + r); b++) for (int a = Math.Max(0, x - r); a <= Math.Min(map.Wide - 1, x + r); a++) if ((a - x) * (a - x) + (b - y) * (b - y) <= r * r) yield return b * map.Width + a;
    }

    // How many cells it is to the nearest one that is not of this kind.
    private static int[] Room(Map map, bool[] on)
    {
        int[] far = new int[map.Cells];
        for (int pass = 0; pass < 2; pass++)
            for (int n = 0; n < map.High * map.Wide; n++)
            {
                int k = pass == 0 ? n : map.High * map.Wide - 1 - n, x = k % map.Wide, y = k / map.Wide, c = y * map.Width + x;
                if (!on[c] || x == 0 || y == 0 || x == map.Wide - 1 || y == map.High - 1) { far[c] = 0; continue; }
                int near = pass == 0 ? Math.Min(Math.Min(far[c - 1], far[c - map.Width]), Math.Min(far[c - map.Width - 1], far[c - map.Width + 1])) : Math.Min(Math.Min(far[c + 1], far[c + map.Width]), Math.Min(far[c + map.Width - 1], far[c + map.Width + 1]));
                far[c] = pass == 0 ? near + 1 : Math.Min(far[c], near + 1);
            }
        return far;
    }

    // For each cell how many belong to its piece.
    private static int[] Areas(Map map, bool[] on, Mover mover)
    {
        int[] area = new int[map.Cells];
        bool[] seen = new bool[map.Cells];
        for (int c = 0; c < map.Cells; c++)
        {
            if (!on[c] || seen[c]) continue;
            List<int> piece = [c];
            seen[c] = true;
            for (int n = 0; n < piece.Count; n++) foreach (int next in Beside(map, piece[n])) if (on[next] && !seen[next] && (mover == Mover.Ship || map.CanStep(mover, piece[n], next))) { seen[next] = true; piece.Add(next); }
            foreach (int one in piece) area[one] = piece.Count;
        }
        return area;
    }

    private static IEnumerable<int> Beside(Map map, int c)
    {
        int x = c % map.Width, y = c / map.Width;
        if (x > 0) yield return c - 1;
        if (x < map.Wide - 1) yield return c + 1;
        if (y > 0) yield return c - map.Width;
        if (y < map.High - 1) yield return c + map.Width;
    }

    private static List<int> Pick(Map map, Func<int, bool> fits, int apart, Func<int, int> worth, int edge)
    {
        List<int> found = [];
        int e = edge * 1000 / Map.CellSize;
        foreach (int c in Enumerable.Range(0, map.Cells).Where(c => c % map.Width is var x && c / map.Width is var y && x >= e && y >= e && x < map.Wide - e && y < map.High - e && x % 2 == 0 && y % 2 == 0 && fits(c)).OrderByDescending(c => Math.Min(16, worth(c))).ThenBy(c => c * 2654435761L % 1000003).ToArray())
            if (found.All(f => map.Between(f, c) >= apart * 1000L * (apart * 1000L))) found.Add(c);
        return found;
    }

    // Seconds of a tank to all goals within Far, or metres of a ship within 700.
    private static (Dictionary<int, double>, Dictionary<int, int>) Reach(Map map, bool[] on, int start, List<int> goals, List<int>? more, bool ship = false)
    {
        var far = new Dictionary<int, double> { [start] = 0 };
        var from = new Dictionary<int, int>();
        var queue = new PriorityQueue<int, double>();
        var done = new HashSet<int>();
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out int c, out double at))
        {
            if (at > (ship ? 700 : Far)) break;
            if (!done.Add(c)) continue;
            foreach (int next in Beside(map, c))
            {
                if (!on[next] || !ship && !map.CanStep(Mover.Land, c, next)) continue;
                double to = at + (ship ? 1.85 : 2 * 0.93 / (6.0 * Math.Max(20, map.SpeedAt(Tread.Tracks, next)) / 100));
                if (far.TryGetValue(next, out double old) && old <= to) continue;
                (far[next], from[next]) = (to, c);
                queue.Enqueue(next, to);
            }
        }
        return (goals.Concat(more ?? []).Where(g => g != start && done.Contains(g)).Distinct().ToDictionary(g => g, g => far[g]), from);
    }
}
