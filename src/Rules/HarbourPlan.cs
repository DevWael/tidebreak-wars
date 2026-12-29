namespace TidebreakWars.Rules;

/// <summary>
/// Finds the two harbours of a match about them, by the ground alone, so a new map needs nothing: low ground where the sea
/// carries ships at high water and tanks drive at low water, away from the bases, vents and everything else, and about as
/// far for every player of this match. What the first one takes from a player the second one gives back. The seed chooses among the fairest pairs.
/// </summary>
internal sealed class HarbourPlan
{
    private const int Grid = 6;                 // cells between two places that are looked at
    private const int FromBase = 200_000, FarFromBase = 320_000, FromFront = 130_000, FromVent = 22_000, FromPlace = 45_000, FromEdge = 60_000; // mm, some of them on top of the ring
    private const int Apart = 260_000, Nearer = 160_000; // between the two; the second when the map has nothing better
    private const int Middle = 10;             // cells around the pier
    private const int Tank = 325;               // mm a tick
    private const int Each = 60, Good = 6;      // places that are combined, and pairs that are left for chance
    private const int Never = int.MaxValue / 4;

    private readonly Map _map;
    private readonly int[] _starts;
    private readonly List<int> _others;         // cells of what is there already
    private readonly int _low, _high;           // a moment of low water and one of high water
    private readonly int[][] _drive, _sail;     // for each player: the way to every cell, in ticks of a tank

    private HarbourPlan(Map map, int[] starts, IEnumerable<int> others)
    {
        (_map, _starts, _others) = (map, [.. starts.Distinct().Order()], [.. others]);
        SeaClock clock = map.Clock;
        (_low, _high) = clock.Still ? (0, 0) : (0, Tide.FloodAt * clock.Slower);
        bool drives = clock.Speed != SeaSpeed.HighWater, sails = clock.Speed != SeaSpeed.LowWater;
        _drive = drives ? ByLand() : [];
        _sail = sails ? BySea() : [];
    }

    private int[][] ByLand() => [.. _starts.Select(s => Way(Mover.Land, _map.Home(s, Mover.Land), _low))];
    private int[][] BySea() => [.. _starts.Select(s => Way(Mover.Ship, _map.Home(s, Mover.Ship), _high))];
    private int[] Way(Mover mover, int home, int tick) => _map.Once(("the ways to a harbour", mover, home, tick), () => Ways(mover, home, tick));

    /// <summary>The cells of the first harbour and of the one it moves to. Empty when the map has no two such places.</summary>
    /// <param name="starts">The start places of the players of this match.</param>
    /// <param name="others">Cells of what needs its own room: places to capture and gold.</param>
    public static int[] Lay(Map map, int[] starts, IEnumerable<int> others, ulong seed) => new HarbourPlan(map, starts, others).Pick(seed);

    /// <summary>For the match tool: the ways of each start place to some cells, by land at low water and by sea at high water.</summary>
    internal static (int[][] Drive, int[][] Sail) Measure(Map map, int[] starts, int[] cells)
    {
        var plan = new HarbourPlan(map, starts, []);
        int[][] Of(int[][] ways) => [.. starts.Select(s => ways.Length == 0 ? [] : cells.Select(c => ways[Array.IndexOf(plan._starts, s)][c]).ToArray())];
        return (Of(plan._drive), Of(plan._sail));
    }

    private int[] Pick(ulong seed)
    {
        var dice = new Random64((seed + 907) * 0x9E3779B97F4A7C15UL + 9);
        for (int n = 0; n < 8; n++) dice.Next(2);
        // Strict first. A small or a very wet map may have to do with less.
        foreach ((int wet, int apart, int home) in (ReadOnlySpan<(int, int, int)>)[(60, Apart, FarFromBase), (35, Apart, FarFromBase), (60, Apart, FromBase), (35, Apart, FromBase), (35, Nearer, FromBase), (20, Nearer, FromBase)])
        {
            List<int> places = Places(wet, home);
            var pairs = new List<(long Cost, int A, int B)>();
            for (int a = 0; a < places.Count; a++)
                for (int b = a + 1; b < places.Count; b++)
                    if (!Near(places[a], places[b], apart)) pairs.Add((CostOf(places[a], places[b]), places[a], places[b]));
            if (pairs.Count == 0) continue;
            pairs.Sort();
            // Chance only has a say among those that are nearly as good as the best.
            int most = pairs.TakeWhile((p, n) => n < Good && p.Cost <= pairs[0].Cost * 5 / 4).Count();
            (_, int one, int other) = pairs[dice.Next(most)];
            return dice.Next(2) == 0 ? [one, other] : [other, one];
        }
        return Wherever(dice);
    }

    /// <summary>
    /// A coast that somebody has drawn may have no flats at all, or no sea that everybody sails on. Then a harbour lies wherever every player gets to, by land or
    /// by sea, on low ground if there is some, and if there is no such place either, wherever there is room. Only on a paper without any room there is none.
    /// </summary>
    private int[] Wherever(Random64 dice)
    {
        (_land, _sea) = (ByLand(), BySea()); // both, also where the sea stands still: at high water there can be land everywhere
        // How far it is from the bases, how far from each other, and whether everybody has to get there and nothing else may lie there.
        foreach ((int home, int apart, bool all, bool alone) in (ReadOnlySpan<(int, int, bool, bool)>)[(FromBase, Apart, true, true), (FromBase, Nearer, true, true), (130_000, 110_000, true, false), (FromBase, Nearer, false, true), (110_000, 90_000, false, false), (70_000, 50_000, false, false)])
        {
            var found = new List<(long Cost, int Cell)>();
            for (int y = Middle + 2; y < _map.High - Middle - 2; y += Grid)
                for (int x = Middle + 2; x < _map.Wide - Middle - 2; x += Grid)
                    if (y * _map.Width + x is var cell && HasRoom(cell, home, all, alone)) found.Add((Unlike(cell, cell) + (IsLow(cell) ? 0 : 600), cell));
            found.Sort();
            var places = new List<int>();
            foreach ((_, int cell) in found) if (places.Count < Each && !places.Exists(c => Near(c, cell, 40_000))) places.Add(cell);
            var pairs = new List<(long Cost, int A, int B)>();
            for (int a = 0; a < places.Count; a++)
                for (int b = a + 1; b < places.Count; b++)
                    if (!Near(places[a], places[b], apart)) pairs.Add((Unlike(places[a], places[b]) + (IsLow(places[a]) ? 0 : 300) + (IsLow(places[b]) ? 0 : 300), places[a], places[b]));
            if (pairs.Count == 0) continue;
            pairs.Sort();
            (_, int one, int other) = pairs[0];
            return dice.Next(2) == 0 ? [one, other] : [other, one];
        }
        return [];
    }

    /// <summary>The shorter one of the two ways of a player to a cell.</summary>
    private int WayOf(int player, int cell) => Math.Min(_land[player][cell], _sea[player][cell]);
    private int[][] _land = [], _sea = [];

    /// <summary>What the furthest player has more to go to both than the nearest, in 1/1000 of the way of all. Who does not get there at all has a very long way.</summary>
    private long Unlike(int a, int b)
    {
        long most = 0, least = long.MaxValue, sum = 0;
        for (int p = 0; p < _starts.Length; p++)
        {
            long way = Math.Min(WayOf(p, a), 20_000) + Math.Min(WayOf(p, b), 20_000) + 1;
            (most, least, sum) = (Math.Max(most, way), Math.Min(least, way), sum + way);
        }
        return (most - least) * 1000 * _starts.Length / sum;
    }

    private bool HasRoom(int cell, int home, bool all, bool alone)
    {
        if (all) for (int p = 0; p < _starts.Length; p++) if (WayOf(p, cell) >= Never) return false;
        for (int start = 0; start < _map.Plan.Starts.Length; start++)
            if (Near(cell, _map.Home(start, Mover.Land), home) || Near(cell, _map.Harbour(start), home / 2) || Near(cell, _map.Home(start, Mover.Ship), home / 2) || Near(cell, _map.Front(start), home / 2)) return false;
        int own = alone ? Match.HarbourRadius : 12_000;
        foreach (Vent vent in _map.Vents) if (Near(cell, vent.Cell, own)) return false;
        foreach (int other in _others) if (Near(cell, other, own)) return false;
        for (int dy = -Middle; dy <= Middle; dy++)
            for (int dx = -Middle; dx <= Middle; dx++)
                if (dx * dx + dy * dy <= Middle * Middle && cell + dy * _map.Width + dx is var near && (_map.IsQuicksand(near) || _map.IsDeck(near) || !Enumerable.Range(0, _starts.Length).Any(p => WayOf(p, near) < Never))) return false;
        return true;
    }

    /// <summary>How unfair two places are together, and a little for a long way.</summary>
    private long CostOf(int a, int b)
    {
        long cost = 0;
        foreach (int[][] ways in (ReadOnlySpan<int[][]>)[_drive, _sail])
        {
            if (ways.Length == 0) continue;
            cost += 2 * Edge(ways, a, b) + Edge(ways, a, a) + Edge(ways, b, b);
            foreach (int[] way in ways) cost += (way[a] + way[b]) / (20 * ways.Length);
        }
        return cost;
    }

    /// <summary>What the nearest player has before the furthest, in 1/1000 of what all have on average. To be near counts by how much more often one comes: twice as near is twice as good.</summary>
    private static long Edge(int[][] ways, int a, int b)
    {
        long most = 0, least = long.MaxValue, all = 0;
        foreach (int[] way in ways)
        {
            long near = 10_000_000 / (300 + way[a]) + 10_000_000 / (300 + way[b]);
            (most, least, all) = (Math.Max(most, near), Math.Min(least, near), all + near);
        }
        return (most - least) * 1000 * ways.Length / all;
    }

    /// <summary>The best places that fit, apart from each other.</summary>
    /// <param name="wet">How much of the ring ships and tanks have to reach, in percent.</param>
    /// <param name="home">How far it is from every base, in mm.</param>
    private List<int> Places(int wet, int home)
    {
        var found = new List<(long Cost, int Cell)>();
        int edge = FromEdge / Map.CellSize;
        for (int y = edge; y < _map.High - edge; y += Grid)
            for (int x = edge; x < _map.Wide - edge; x += Grid)
                if (y * _map.Width + x is var cell && Fits(cell, wet, home)) found.Add((CostOf(cell, cell), cell));
        found.Sort();
        var chosen = new List<int>();
        foreach ((_, int cell) in found)
        {
            if (chosen.Count == Each) break;
            if (!chosen.Exists(c => Near(c, cell, 50_000))) chosen.Add(cell);
        }
        return chosen;
    }

    private bool Fits(int cell, int wet, int home)
    {
        // The cheap questions first: most cells fall out here.
        foreach (int[] way in _drive) if (way[cell] >= Never) return false;
        foreach (int[] way in _sail) if (way[cell] >= Never) return false;
        for (int start = 0; start < _map.Plan.Starts.Length; start++)
            if (Near(cell, _map.Home(start, Mover.Land), home) || Near(cell, _map.Harbour(start), FromBase / 2) || Near(cell, _map.Home(start, Mover.Ship), FromBase / 2) || Near(cell, _map.Front(start), FromFront)) return false;
        foreach (Vent vent in _map.Vents) if (Near(cell, vent.Cell, Match.HarbourRadius + FromVent)) return false;
        foreach (int other in _others) if (Near(cell, other, Match.HarbourRadius + FromPlace)) return false;
        foreach (int field in _map.Salvage) if (Near(cell, field, Match.HarbourRadius)) return false;
        // Around the pier everybody gets at his time, and so he does in the larger part of the ring.
        for (int dy = -Middle; dy <= Middle; dy++)
            for (int dx = -Middle; dx <= Middle; dx++)
                if (dx * dx + dy * dy <= Middle * Middle && !(Drives(cell + dy * _map.Width + dx) && Sails(cell + dy * _map.Width + dx) && IsLow(cell + dy * _map.Width + dx))) return false;
        const int reach = Match.HarbourRadius / Map.CellSize, step = 3;
        int all = 0, drive = 0, sail = 0, low = 0;
        for (int dy = -reach; dy <= reach; dy += step)
            for (int dx = -reach; dx <= reach; dx += step)
            {
                if (dx * dx + dy * dy > reach * reach) continue;
                int near = cell + dy * _map.Width + dx;
                if (_map.IsQuicksand(near) || _map.IsDeck(near) || _map.Hides(near)) return false;
                all++;
                if (IsLow(near)) low++;
                if (Drives(near)) drive++;
                if (Sails(near)) sail++;
            }
        // Also where the sea stands still a harbour is low ground, or it would be a meadow.
        return low * 100 >= all * wet && drive * 100 >= all * wet && sail * 100 >= all * wet;
    }

    private bool Drives(int cell) => _drive.Length == 0 || _drive[0][cell] < Never;

    private bool Sails(int cell) => _sail.Length == 0 || _sail[0][cell] < Never;

    /// <summary>Tanks drive over the ice, and ships through what is left of it.</summary>
    private bool IsLow(int cell) => _map.IsTidal(cell) || _map.IsIce(cell);

    private bool Near(int a, int b, long distance) => _map.Between(a, b) < distance * distance;

    /// <summary>How long a tank drives at low water, or a ship as quick as it sails at high water, from one cell to all others.</summary>
    private int[] Ways(Mover mover, int home, int tick)
    {
        const int buckets = 256;
        var time = new int[_map.Cells];
        Array.Fill(time, Never);
        var queue = new List<int>[buckets];
        for (int n = 0; n < buckets; n++) queue[n] = [];
        int waiting = 1;
        time[home] = 0;
        queue[0].Add(home);
        // Every step takes less than all buckets together, so the one with number now % buckets only holds this time.
        for (int now = 0; waiting > 0; now++)
        {
            List<int> here = queue[now % buckets];
            for (int n = 0; n < here.Count; n++)
            {
                int cell = here[n];
                waiting--;
                if (time[cell] != now) continue;
                int steps = _map.StepsFrom(mover, cell);
                for (int bit = 0; bit < 8; bit++)
                {
                    if ((steps >> bit & 1) == 0) continue;
                    int turn = bit < 4 ? bit : bit + 1, next = cell + (turn / 3 - 1) * _map.Width + turn % 3 - 1;
                    if (time[next] <= now || _map.IsClosed(mover, next, tick)) continue;
                    int speed = mover == Mover.Ship ? Tank : PathFinder.SpeedOn(_map, Tread.Tracks, Tank, next, tick);
                    int arrive = now + Math.Clamp((turn % 2 == 0 ? 2828 : 2000) / Math.Max(1, speed), 1, buckets - 1);
                    if (arrive >= time[next]) continue;
                    time[next] = arrive;
                    queue[arrive % buckets].Add(next);
                    waiting++;
                }
            }
            here.Clear();
        }
        return time;
    }
}
