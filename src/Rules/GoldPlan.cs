namespace TidebreakWars.Rules;

/// <summary>
/// Lays out the gold. Two small fields lie near each start place, also near those where nobody starts in this match. A
/// large one lies between every two neighbours, about as far for the one as for the other, some of them on the flats. One or
/// two very large ones lie where everybody has a long way. The seed chooses among the good places.
/// </summary>
internal sealed class GoldPlan
{
    private const int Step = 2;                 // cells: the ways are measured on a grid of 4 m
    private const int Look = 6;                 // cells between two places that are looked at
    private const int Never = int.MaxValue / 4;
    private const int FromBase = 78_000, FromVent = 34_000, FromSalvage = 30_000, FromPlace = 34_000, FromFort = 16_000, FromEdge = 40_000; // mm, from the edge of a field but for the base
    private const int Apart = 70_000;           // between the middles of two fields
    private const int Tries = 8;
    private const int Good = 6;                 // so many of the best places are left for chance

    private readonly Map _map;
    private readonly Landmark[] _landmarks;
    private readonly int[] _starts;             // of the players, in order around the map
    private readonly int _wide, _high;
    private readonly int[][] _way;              // for each start place of the map: how far a truck drives to every point of the grid, in 1/10 m
    private readonly List<(GoldSize Size, int Cell)> _laid = [];
    private Random64 _dice;

    public static GoldField[] Lay(Map map, Landmark[] landmarks, int[] starts, ulong seed, int sides) =>
        [.. new GoldPlan(map, landmarks, starts, seed).Lay().Select(f => new GoldField(f.Size, f.Cell, map.CentreX(f.Cell), map.CentreY(f.Cell), sides))];

    /// <summary>For the match tool: how far it is from each start place to each of some cells, in m.</summary>
    internal static int[][] Ways(Map map, int[] cells) { var plan = new GoldPlan(map, [], [], 0); return [.. cells.Select(cell => plan._way.Select(w => w[plan.Point(cell)] / 10).ToArray())]; }

    private GoldPlan(Map map, Landmark[] landmarks, int[] starts, ulong seed)
    {
        (_map, _landmarks, _starts) = (map, landmarks, [.. starts.Distinct().Order()]);
        (_wide, _high) = (map.Width / Step, map.High / Step);
        _dice = new Random64((seed + 811) * 0x9E3779B97F4A7C15UL + 31);
        for (int n = 0; n < 8; n++) _dice.Next(2);
        _way = new int[map.Plan.Starts.Length][];
        Parallel.For(0, _way.Length, start => _way[start] = map.Once(("the ways of trucks", start), () => Ways(start), atEverySpeed: true)); // each looks only at the land
    }

    private int Point(int cell) => cell / _map.Width / Step * _wide + cell % _map.Width / Step;

    private List<(GoldSize Size, int Cell)> Lay()
    {
        List<int> small = Places(GoldSize.Small, flats: false), dry = Places(GoldSize.Large, flats: false), great = Places(GoldSize.Great, flats: false);
        // At high water nobody would ever get to the flats.
        List<int> flats = _map.Clock.Speed == SeaSpeed.HighWater ? [] : Places(GoldSize.Large, flats: true);
        // Several times over, and the most even one counts.
        (GoldSize Size, int Cell)[] best = [];
        int least = int.MaxValue;
        for (int n = 0; n < Tries; n++)
        {
            _laid.Clear();
            LayGreat(great, dry);
            LayLarge(dry, flats);
            LaySmall(small);
            int uneven = Uneven();
            if (n > 0 && uneven >= least) continue;
            (least, best) = (uneven, [.. _laid]);
        }
        return [.. best];
    }

    /// <summary>How much more lies around the best player than around the worst one, in 1/1000. A field that is missing counts heavily.</summary>
    private int Uneven()
    {
        long most = 0, few = long.MaxValue, all = 0;
        foreach (int start in _starts)
        {
            long worth = Of(GoldSize.Small, 2, 2) + Of(GoldSize.Large, 2, 3) + Of(GoldSize.Great, 1, 3);
            (most, few, all) = (Math.Max(most, worth), Math.Min(few, worth), all + worth);

            // What a truck fetches in the same time, for the nearest fields of a size.
            long Of(GoldSize size, int count, int weight) => _laid.Where(l => l.Size == size).Select(l => Way(start, l.Cell)).Order().Take(count).Sum(way => weight * 10_000_000L / (1000 + way));
        }
        int missing = 2 * _way.Length - _laid.Count(l => l.Size == GoldSize.Small) + Math.Max(2, _starts.Length) - _laid.Count(l => l.Size == GoldSize.Large)
            + (_starts.Length > 4 ? 2 : 1) - _laid.Count(l => l.Size == GoldSize.Great);
        return (int)((most - few) * 1000 * _starts.Length / Math.Max(1, all)) + 500 * missing;
    }

    // ---- How far it is ----

    /// <summary>How far a truck drives from a start place to every point of the grid. What the sea closes for a while counts as open.</summary>
    private int[] Ways(int start)
    {
        const int straight = 40, across = 57, buckets = 64;
        var way = new int[_wide * _high];
        Array.Fill(way, Never);
        var queue = new List<int>[buckets];
        for (int n = 0; n < buckets; n++) queue[n] = [];
        int home = Point(_map.Home(start, Mover.Land)), waiting = 1;
        way[home] = 0;
        queue[0].Add(home);
        for (int now = 0; waiting > 0; now++)
        {
            List<int> here = queue[now % buckets];
            for (int n = 0; n < here.Count; n++)
            {
                int point = here[n];
                waiting--;
                if (way[point] != now) continue;
                int cell = point / _wide * Step * _map.Width + point % _wide * Step, steps = _map.StepsFrom(Mover.Land, cell);
                for (int bit = 0; bit < 8; bit++)
                {
                    if ((steps >> bit & 1) == 0) continue;
                    int turn = bit < 4 ? bit : bit + 1, dx = turn % 3 - 1, dy = turn / 3 - 1, middle = cell + dy * _map.Width + dx;
                    if (point % _wide + dx < 0 || point % _wide + dx >= _wide || point / _wide + dy < 0 || point / _wide + dy >= _high || (_map.StepsFrom(Mover.Land, middle) >> bit & 1) == 0) continue;
                    int next = point + dy * _wide + dx, arrive = now + (dx == 0 || dy == 0 ? straight : across);
                    if (arrive >= way[next]) continue;
                    way[next] = arrive;
                    queue[arrive % buckets].Add(next);
                    waiting++;
                }
            }
            here.Clear();
        }
        return way;
    }

    // ---- Where gold can lie ----

    private List<int> Places(GoldSize size, bool flats)
    {
        var found = new List<int>();
        int edge = (FromEdge + GoldField.Reach(size)) / Map.CellSize;
        for (int y = edge; y < _map.High - edge; y += Look)
            for (int x = edge; x < _map.Wide - edge; x += Look)
                if (y * _map.Width + x is var cell && Fits(cell, GoldField.Reach(size), flats)) found.Add(cell);
        return found;
    }

    private bool Fits(int cell, int reach, bool flats)
    {
        if (_map.NeverCloses(Mover.Land, cell) == flats || !_map.EverOpen(Mover.Land, cell) || !_map.CanPark(Mover.Land, cell)) return false;
        int point = Point(cell);
        foreach (int[] way in _way) if (way[point] >= Never) return false;
        for (int start = 0; start < _way.Length; start++)
            if (Near(cell, _map.Home(start, Mover.Land), FromBase) || Near(cell, _map.Front(start), reach + 20_000)) return false;
        foreach (Vent vent in _map.Vents) if (Near(cell, vent.Cell, reach + FromVent)) return false;
        foreach (int field in _map.Salvage) if (Near(cell, field, reach + FromSalvage)) return false;
        foreach (Landmark place in _landmarks) if (Near(cell, place.Cell, reach + FromPlace)) return false;
        foreach (FortPlace fort in _map.Plan.Forts ?? []) if (Near(cell, _map.CellAt(fort.Place[0], fort.Place[1]), fort.Reach * Map.CellSize + reach + FromFort)) return false;
        int cells = reach / Map.CellSize, low = int.MaxValue, high = int.MinValue;
        for (int dy = -cells; dy <= cells; dy += 2)
            for (int dx = -cells; dx <= cells; dx += 2)
            {
                if (dx * dx + dy * dy > cells * cells) continue;
                int near = cell + dy * _map.Width + dx;
                if (!_map.CanPark(Mover.Land, near) || _map.Hides(near) || _map.IsRamp(near) || _map.IsIce(near) || _map.KindAt(near).Id == "road" || _map.NeverCloses(Mover.Land, near) == flats || !_map.EverOpen(Mover.Land, near)) return false;
                (low, high) = (Math.Min(low, _map.Ground[near]), Math.Max(high, _map.Ground[near]));
            }
        return high - low < 4000;
    }

    private bool Near(int a, int b, long distance) => _map.Between(a, b) < distance * distance;

    private bool IsFree(int cell, GoldSize size) => !_laid.Exists(l => Near(l.Cell, cell, Math.Max(Apart, GoldField.Reach(l.Size) + GoldField.Reach(size) + 40_000)));

    private int Way(int start, int cell) => _way[start][Point(cell)];

    /// <summary>One of the best places by chance. Two that lie side by side count as one.</summary>
    private int Draw(IEnumerable<(int Cell, long Cost)> places)
    {
        var best = new List<int>();
        foreach ((int cell, _) in places.OrderBy(p => p.Cost).ThenBy(p => p.Cell))
        {
            if (best.Exists(b => Near(b, cell, 36_000))) continue;
            best.Add(cell);
            if (best.Count == Good) break;
        }
        return best.Count == 0 ? -1 : best[_dice.Next(best.Count)];
    }

    // ---- The three sizes ----

    /// <summary>Far for everybody, and for nobody much further than for the others. With more than four players there are two of them, on both sides of the middle.</summary>
    private void LayGreat(List<int> wide, List<int> narrow)
    {
        int count = _starts.Length > 4 ? 2 : 1;
        for (int n = 0; n < count; n++)
        {
            if (Draw(Far(wide, n, 350_000)) is >= 0 and var chosen) _laid.Add((GoldSize.Great, chosen));
            // Where there is no room for a second one far away, a narrower place does as well.
            else if (Draw(Far([.. wide, .. narrow], n, 220_000)) is >= 0 and var other) _laid.Add((GoldSize.Great, other));
        }

        List<(int, long)> Far(List<int> cells, int n, int apart)
        {
            var good = new List<(int, long)>();
            foreach (int cell in cells)
            {
                if (!IsFree(cell, GoldSize.Great) || _laid.Exists(l => Near(l.Cell, cell, apart))) continue;
                long[] ways = [.. _starts.Select(s => (long)Way(s, cell)).Order()];
                if (ways[0] < 2200) continue;
                // The nearest half of the players counts: a great field is not for all of them.
                int half = count == 1 ? ways.Length : (ways.Length + 1) / 2;
                long cost = (ways[half - 1] - ways[0]) * 2 + ways[half - 1];
                // The second one makes up for the first: it is for those who had the longer way there.
                if (n == 1) { long most = 0, least = long.MaxValue; foreach (int s in _starts) { long mine = Math.Min(Way(s, cell), Way(s, _laid[0].Cell)); (most, least) = (Math.Max(most, mine), Math.Min(least, mine)); } cost = (most - least) * 3 + ways[half - 1]; }
                good.Add((cell, cost));
            }
            return good;
        }
    }

    /// <summary>One between every two neighbours, so each player has a share in two. Two players have two between them.</summary>
    private void LayLarge(List<int> dry, List<int> flats)
    {
        int players = _starts.Length, first = _dice.Next(2);
        (int A, int B)[] pairs = players == 1 ? [(0, 0), (0, 0)] : players == 2 ? [(0, 1), (0, 1)] : [.. Enumerable.Range(0, players).Select(n => (n, (n + 1) % players))];
        int[] ways = [.. pairs.Select(p => Between(p.A, p.B, false)).Where(f => f.Count > 0).Select(f => f.Min(c => c.Way)).Order()];
        int way = ways.Length == 0 ? 0 : ways[ways.Length / 2], before = _laid.Count;
        // The pair with the fewest places chooses first.
        foreach (int n in Enumerable.Range(0, pairs.Length).OrderBy(n => Between(pairs[n].A, pairs[n].B, n % 2 == first).Count).ThenBy(n => n).ToArray())
            if (Draw(Between(pairs[n].A, pairs[n].B, n % 2 == first).Select(f => (f.Cell, (long)Math.Abs(f.Way - way)))) is >= 0 and var cell) _laid.Add((GoldSize.Large, cell));
        // One for everybody or none at all.
        if (_laid.Count - before < pairs.Length) _laid.RemoveRange(before, _laid.Count - before);

        List<(int Cell, int Way)> Between(int a, int b, bool wet)
        {
            foreach ((int unfair, int others) in (ReadOnlySpan<(int, int)>)[(6, 100), (12, 95), (22, 90), (40, 70), (70, 50), (120, 40), (250, 25)])
                foreach (List<int> cells in (ReadOnlySpan<List<int>>)(wet ? [flats, dry] : [dry, flats]))
                {
                    var found = new List<(int, int)>();
                    foreach (int cell in cells)
                    {
                        int one = Way(_starts[a], cell), other = Way(_starts[b], cell), least = Math.Min(one, other), most = Math.Max(one, other);
                        if (least < 1700 || (most - least) * 100L > (long)unfair * least || !IsFree(cell, GoldSize.Large)) continue;
                        bool nearest = true;
                        for (int p = 0; p < players; p++) nearest &= p == a || p == b || Way(_starts[p], cell) * 100L > (long)most * others;
                        if (nearest) found.Add((cell, (one + other) / 2));
                    }
                    if (found.Count >= (unfair < 30 ? Good : 1)) return found;
                }
            return [];
        }
    }

    /// <summary>Two for each start place, for all of them about equally far.</summary>
    private void LaySmall(List<int> cells)
    {
        int starts = _way.Length;
        List<int>[] own = [.. Enumerable.Range(0, starts).Select(s => cells.Where(c => Way(s, c) is < 2600 and var way && Enumerable.Range(0, starts).All(o => o == s || Way(o, c) > way * 3 / 2)).ToList())];
        foreach (int wanted in (ReadOnlySpan<int>)[1100 + _dice.Next(150), 1500 + _dice.Next(200)])
        {
            for (int s = 0; s < starts; s++)
            {
                int start = s;
                // The place nearest to the wanted distance; within 8 m chance decides.
                (int Cell, long Cost)[] good = [.. own[s].Where(c => IsFree(c, GoldSize.Small)).Select(c => (c, (long)Math.Max(0, Math.Abs(Way(start, c) - wanted) / 80)))];
                if (good.Length == 0) continue;
                long least = good.Min(g => g.Cost);
                int[] equal = [.. good.Where(g => g.Cost == least).Select(g => g.Cell).Order()];
                _laid.Add((GoldSize.Small, equal[_dice.Next(equal.Length)]));
            }
        }
    }
}
