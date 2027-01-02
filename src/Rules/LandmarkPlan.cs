namespace TidebreakWars.Rules;

/// <summary>
/// Lays out the places to capture. Forts are where the map has them. An oil rig lies between two neighbours, equally far
/// from both, so every player has as many of them near as the next one. Lighthouse, hospital and radio mast are there
/// once, where nobody has a much longer way than the others, and what one of them takes from a player the next one gives back.
/// Only the players of this match count, not empty start places. The seed chooses among the good places.
/// </summary>
internal sealed class LandmarkPlan
{
    private const int Grid = 5;                 // cells between two places that are looked at
    private const int FromBase = 165_000;       // mm: nobody needs that ground for his base
    private const int FromVent = 48_000, FromSalvage = 34_000, FromFort = 45_000, FromFront = 90_000, Apart = 110_000, FromEdge = 24_000;
    private const int Open = 4;                 // cells around a building that are level and free as well
    private const int Soldier = 180;            // mm a tick: how fast the men walk who take a place
    private const int Good = 6;                 // so many of the best places are left for chance to choose from
    private const int Never = int.MaxValue / 4;

    private readonly Map _map;
    private readonly Catalogue _types;
    private readonly int[] _starts;             // of the players, in order around the map
    private readonly int[][] _time;             // for each of them: how long a squad walks to every cell at Ebb, in ticks
    private readonly List<Landmark> _laid = [];
    private Random64 _dice;

    /// <summary>For the match tool: the walk in ticks from each of these start places to some cells.</summary>
    internal static int[][] Ways(Map map, int[] starts, int[] cells) { var plan = new LandmarkPlan(map, Catalogue.Standard, starts, 0); return [.. starts.Select(s => cells.Select(c => plan._time[Array.IndexOf(plan._starts, s)][c]).ToArray())]; }

    public static Landmark[] Lay(Map map, Catalogue types, int[] starts, ulong seed) => new LandmarkPlan(map, types, starts, seed).Lay();

    private LandmarkPlan(Map map, Catalogue types, int[] starts, ulong seed)
    {
        (_map, _types, _starts) = (map, types, [.. starts.Distinct().Order()]);
        _dice = new Random64((seed + 1303) * 0x9E3779B97F4A7C15UL + 77);
        for (int n = 0; n < 8; n++) _dice.Next(2);
        // From all of them at the same time: each looks only at the land. What a step costs is worked out once for all.
        _time = new int[_starts.Length][];
        var steps = new Lazy<byte[]>(StepTimes);
        Parallel.For(0, _starts.Length, n => _time[n] = map.Once(("the walk of soldiers", _starts[n]), () => Walk(_starts[n], steps.Value)));
    }

    private Landmark[] Lay()
    {
        foreach (FortPlace fort in _map.Plan.Forts ?? []) if (Fort(fort) is { } place) _laid.Add(place);
        for (int n = 0; n < _map.Bridges.Length; n++)
            if (_map.Bridges[n].Plan is { Crane: true } crane && (crane.Stand ?? crane.From) is var at) _laid.Add(new Landmark(LandmarkKind.Crane, _map.CellAt(at[0], at[1]), crane.Name, 0, []) { Bridge = n });
        LayRigs();
        LayThree();
        return [.. _laid.OrderBy(l => l.Kind)]; // that order is stable
    }

    // ---- How far it is ----

    /// <summary>The ticks of a step on to each cell at Ebb: straight, and in the next place across.</summary>
    private byte[] StepTimes()
    {
        var steps = new byte[2 * _map.Cells];
        for (int cell = 0; cell < _map.Cells; cell++)
        {
            int speed = Math.Max(1, PathFinder.SpeedOn(_map, Tread.Foot, Soldier, cell, 0));
            (steps[2 * cell], steps[2 * cell + 1]) = ((byte)Math.Clamp(2000 / speed, 1, 255), (byte)Math.Clamp(2828 / speed, 1, 255));
        }
        return steps;
    }

    /// <summary>How long a squad walks at Ebb from a start place to every cell. It wades and swims where it has to.</summary>
    private int[] Walk(int start, byte[] steps)
    {
        ReadOnlySpan<int> ways = [-_map.Width - 1, -_map.Width, -_map.Width + 1, -1, 1, _map.Width - 1, _map.Width, _map.Width + 1];
        const int across = 0b10100101; // of the eight neighbours those over a corner
        const int buckets = 256;
        var time = new int[_map.Cells];
        Array.Fill(time, Never);
        var queue = new List<int>[buckets];
        for (int n = 0; n < buckets; n++) queue[n] = [];
        int home = _map.Home(start, Mover.Land), waiting = 1;
        time[home] = 0;
        queue[0].Add(home);
        // Every step takes less than all buckets together, so the one with number time % buckets only holds this time.
        for (int now = 0; waiting > 0; now++)
        {
            List<int> here = queue[now % buckets];
            for (int n = 0; n < here.Count; n++)
            {
                int cell = here[n];
                waiting--;
                if (time[cell] != now) continue;
                for (uint open = (uint)_map.StepsFrom(Mover.Foot, cell); open != 0; open &= open - 1)
                {
                    int bit = System.Numerics.BitOperations.TrailingZeroCount(open), next = cell + ways[bit];
                    if (time[next] <= now) continue; // half of them are nearer already, and need no asking
                    int arrive = now + steps[2 * next + (across >> bit & 1)];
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

    // ---- Where something can stand ----

    private List<int> Places(string building, bool flats)
    {
        UnitType type = _types[_types.Find(building)];
        var found = new List<int>();
        int edge = FromEdge / Map.CellSize;
        for (int y = edge; y < _map.High - edge; y += Grid)
            for (int x = edge; x < _map.Wide - edge; x += Grid)
                if (y * _map.Width + x is var cell && Fits(type, cell, flats)) found.Add(cell);
        return found;
    }

    private bool Fits(UnitType type, int cell, bool flats)
    {
        // The cheap questions first: most cells fall out here.
        if (_map.NeverCloses(Mover.Land, cell) == flats || !_map.EverOpen(Mover.Land, cell) || _map.IsIce(cell) || !_map.CanPark(Mover.Land, cell)) return false;
        foreach (int[] time in _time) if (time[cell] >= Never) return false;
        for (int start = 0; start < _map.Plan.Starts.Length; start++)
            if (Near(cell, _map.Home(start, Mover.Land), FromBase) || Near(cell, _map.Front(start), FromFront)) return false;
        foreach (Vent vent in _map.Vents) if (Near(cell, vent.Cell, FromVent)) return false;
        foreach (int field in _map.Salvage) if (Near(cell, field, FromSalvage)) return false;
        foreach (FortPlace fort in _map.Plan.Forts ?? []) if (Near(cell, _map.CellAt(fort.Place[0], fort.Place[1]), fort.Reach * Map.CellSize + FromFort)) return false;
        int low = int.MaxValue, high = int.MinValue;
        foreach (int near in _map.Under(type, cell, Open))
        {
            if (!_map.CanPark(Mover.Land, near) || _map.Hides(near) || _map.IsRamp(near) || _map.IsIce(near) || _map.KindAt(near).Id == "road" || !flats && !_map.NeverCloses(Mover.Land, near)) return false;
            (low, high) = (Math.Min(low, _map.Ground[near]), Math.Max(high, _map.Ground[near]));
        }
        return high - low < 2500 && _map.SiteFor(type, cell, false, 0) == Site.Fine;
    }

    private bool Near(int a, int b, long distance) => _map.Between(a, b) < distance * distance;

    private bool IsFree(int cell) => !_laid.Exists(l => Near(l.Cell, cell, Apart));

    private void Put(LandmarkKind kind, int cell)
    {
        UnitType type = _types[_types.Find(Landmark.BuildingOf(kind)!)];
        _map.Block(type, cell, true);
        _laid.Add(new Landmark(kind, cell, type.Name, kind == LandmarkKind.Hospital ? 45_000 : 0, []));
    }

    /// <summary>One of the best places by chance. Two that lie side by side count as one.</summary>
    private int Draw(IEnumerable<(int Cell, long Cost)> places)
    {
        var best = new List<int>();
        foreach ((int cell, _) in places.OrderBy(p => p.Cost).ThenBy(p => p.Cell))
        {
            if (best.Exists(b => Near(b, cell, 50_000))) continue;
            best.Add(cell);
            if (best.Count == Good) break;
        }
        return best.Count == 0 ? -1 : best[_dice.Next(best.Count)];
    }

    // ---- The rigs ----

    private void LayRigs()
    {
        int players = _starts.Length;
        // The flats first: a rig there can only be taken while the sea is out. At high water nobody would ever get it.
        List<int> flats = _map.Clock.Speed == SeaSpeed.HighWater ? [] : Places("oil-rig", true), dry = Places("oil-rig", false);
        // Who shares one with whom: with an even number every second pair of neighbours, with an odd one all of them. Two share both.
        int first = _dice.Next(2);
        if (players > 2 && players % 2 == 0 && Lack(first) > Lack(1 - first)) first = 1 - first;
        (int A, int B)[] pairs = Pairs(first);
        // About as far for one pair as for the other.
        int[] ways = [.. pairs.Select(p => Between(p.A, p.B)).Where(f => f.Count > 0).Select(f => f.Min(c => c.Way)).Order()];
        int way = ways.Length == 0 ? 0 : ways[ways.Length / 2];
        int before = _laid.Count;
        foreach ((int a, int b) in pairs)
            if (Draw(Between(a, b).Select(f => (f.Cell, (long)Math.Abs(f.Way - way)))) is >= 0 and var cell) Put(LandmarkKind.OilRig, cell);
        // One for everybody or none at all: at high water the land can be too small.
        if (_laid.Count - before == pairs.Length) return;
        foreach (Landmark rig in _laid.Skip(before)) _map.Block(_types[_types.Find("oil-rig")], rig.Cell, false);
        _laid.RemoveRange(before, _laid.Count - before);

        (int A, int B)[] Pairs(int from) => players == 1 ? [(0, 0)] : players == 2 ? [(0, 1), (0, 1)] :
            [.. Enumerable.Range(0, players).Where(n => players % 2 == 1 || n % 2 == from).Select(n => (n, (n + 1) % players))];

        int Lack(int from) => Pairs(from).Count(p => Between(p.A, p.B).Count == 0);

        // Fair for both, and nearer to them than to anybody else. Where the land has no such place it may be a little less of both.
        List<(int Cell, int Way)> Between(int a, int b)
        {
            foreach ((int unfair, int others) in (ReadOnlySpan<(int, int)>)[(5, 100), (10, 100), (20, 90), (35, 70), (60, 50)])
                foreach (List<int> cells in (ReadOnlySpan<List<int>>)[flats, dry])
                {
                    var found = new List<(int, int)>();
                    foreach (int cell in cells)
                    {
                        int one = _time[a][cell], other = _time[b][cell], least = Math.Min(one, other), most = Math.Max(one, other);
                        if ((most - least) * 100L > (long)unfair * least || !IsFree(cell)) continue;
                        bool nearest = true;
                        for (int p = 0; p < _time.Length; p++) nearest &= p == a || p == b || _time[p][cell] * 100L > (long)most * others;
                        if (nearest) found.Add((cell, (one + other) / 2));
                    }
                    if (found.Count >= (unfair < 30 ? Good : 1)) return found;
                }
            return [];
        }
    }

    // ---- What is there once ----

    /// <summary>
    /// All three at once: of every way to combine some good places the fairest ones, and chance takes one of them. One by
    /// one the last would have to make up for what the first has spoiled.
    /// </summary>
    private void LayThree()
    {
        const int each = 22, best = 30;
        LandmarkKind[] kinds = [LandmarkKind.Lighthouse, LandmarkKind.Hospital, LandmarkKind.RadioMast];
        int[][] choices = [.. kinds.Select(Choices)];
        var found = new PriorityQueue<(int, int, int), (long, int)>(); // the worst comes out first
        int number = 0;
        foreach (int a in choices[0])
            foreach (int b in choices[1])
            {
                if (Near(a, b, Apart)) continue;
                foreach (int c in choices[2])
                {
                    if (Near(a, c, Apart) || Near(b, c, Apart)) continue;
                    long most = 0, least = long.MaxValue, all = 0;
                    foreach (int[] time in _time) { long sum = (long)time[a] + time[b] + time[c]; (most, least) = (Math.Max(most, sum), Math.Min(least, sum)); all += sum; }
                    long cost = (most - least) * 2 + (Spread(a) + Spread(b) + Spread(c)) / 2 + all / _time.Length;
                    found.Enqueue((a, b, c), (-cost, -number++));
                    if (found.Count > best) found.Dequeue();
                }
            }
        if (found.Count == 0) return;
        for (int skip = _dice.Next(found.Count); skip > 0; skip--) found.Dequeue();
        (int light, int heals, int hears) = found.Dequeue();
        Put(kinds[0], light);
        Put(kinds[1], heals);
        Put(kinds[2], hears);

        // Places apart from each other, those first that are as far for one as for the other.
        int[] Choices(LandmarkKind kind)
        {
            List<int> cells = [.. Places(Landmark.BuildingOf(kind)!, false).Where(IsFree)], chosen = [];
            if (kind == LandmarkKind.Lighthouse && cells.Where(IsAtSea).ToList() is { Count: >= Good } shore) cells = shore;
            int[] sorted = [.. cells.OrderBy(c => Spread(c) + _time.Sum(t => (long)t[c]) / _time.Length).ThenBy(c => c)];
            foreach (int cell in sorted) if (chosen.Count < each && !chosen.Exists(c => Near(c, cell, 60_000))) chosen.Add(cell);
            return [.. chosen];
        }
    }

    /// <summary>How much longer the last one walks to a place than the first.</summary>
    private long Spread(int cell)
    {
        int most = 0, least = int.MaxValue;
        foreach (int[] time in _time) (most, least) = (Math.Max(most, time[cell]), Math.Min(least, time[cell]));
        return most - least;
    }

    private bool IsAtSea(int cell)
    {
        const int far = 18;
        for (int turn = 0; turn < 8; turn++)
        {
            (int dx, int dy) = turn switch { 0 => (far, 0), 1 => (-far, 0), 2 => (0, far), 3 => (0, -far), 4 => (13, 13), 5 => (-13, 13), 6 => (13, -13), _ => (-13, -13) };
            if (cell + dy * _map.Width + dx is var there && _map.InGrid(there) && _map.EverOpen(Mover.Ship, there)) return true;
        }
        return false;
    }

    // ---- Forts ----

    /// <summary>One stands in the yard of a fort to take it, beside the vent if there is one. The guns look at the gates.</summary>
    private Landmark? Fort(FortPlace fort)
    {
        int middle = _map.CellAt(fort.Place[0], fort.Place[1]), x = middle % _map.Width, y = middle / _map.Width, best = -1;
        long inside = fort.Reach * (long)Map.CellSize * 7 / 10, least = long.MaxValue;
        for (int cy = Math.Max(2, y - fort.Reach); cy < Math.Min(_map.High - 2, y + fort.Reach); cy++)
            for (int cx = Math.Max(2, x - fort.Reach); cx < Math.Min(_map.Wide - 2, x + fort.Reach); cx++)
            {
                int cell = cy * _map.Width + cx;
                if (!Near(cell, middle, inside) || !IsYard(cell, 2)) continue;
                // Beside the ring of a vent and not in it. Where the yard is too small they share it.
                long cost = Numbers.Sqrt(_map.Between(cell, middle)) / 1000;
                foreach (Vent vent in _map.Vents) cost += Math.Max(0, 2 * Match.VentRadius / 1000 - Numbers.Sqrt(_map.Between(cell, vent.Cell)) / 1000) * 4L;
                if (cost < least) (least, best) = (cost, cell);
            }
        if (best < 0) return null;
        UnitType gun = _types[_types.Find("fort-gun")];
        int[] gates = [.. (fort.Gates ?? []).Concat((fort.Weak ?? []).Select(w => w.Place)).Select(g => _map.CellAt(g[0], g[1]))];
        bool[]? court = fort.Great ? Court(best, gates, inside + 8000) : null;
        var posts = new List<int>();
        for (int n = 0; n < (fort.Great ? 4 : 2); n++)
        {
            int post = -1;
            least = long.MaxValue;
            for (int cy = Math.Max(4, y - fort.Reach); cy < Math.Min(_map.High - 4, y + fort.Reach); cy++)
                for (int cx = Math.Max(4, x - fort.Reach); cx < Math.Min(_map.Wide - 4, x + fort.Reach); cx++)
                {
                    int cell = cy * _map.Width + cx;
                    if (!Near(cell, middle, inside + 8000) || court?[cell] == false || Near(cell, best, 9000) || !IsYard(cell, 2) || gates.Any(g => Near(cell, g, 9000)) || posts.Exists(p => Near(cell, p, 11_000))) continue;
                    // One gun for each gate, and what is left as far from the others as it can be.
                    long cost = n < gates.Length ? _map.Between(cell, gates[n]) / 1000 : -posts.DefaultIfEmpty(middle).Min(p => _map.Between(cell, p)) / 1000;
                    if (cost < least && _map.SiteFor(gun, cell, false, 0, rough: true) == Site.Fine) (least, post) = (cost, cell);
                }
            if (post < 0) break;
            posts.Add(post);
            _map.Block(gun, post, true); // the next one must not close the way together with it
        }
        foreach (int post in posts) _map.Block(gun, post, false);
        return new Landmark(fort.Great ? LandmarkKind.Fortress : LandmarkKind.Fort, best, fort.Name, Math.Max(45_000, fort.Reach * Map.CellSize), [.. posts]);
    }

    /// <summary>What one reaches from the yard of a fort without going through a gate or the broken wall: its guns stand inside.</summary>
    private bool[] Court(int yard, int[] gates, long reach)
    {
        var court = new bool[_map.Width * _map.High];
        var next = new Queue<int>([yard]);
        court[yard] = true;
        while (next.TryDequeue(out int cell))
            foreach (int side in (int[])[cell - 1, cell + 1, cell - _map.Width, cell + _map.Width])
            {
                if (side < 0 || side >= court.Length || court[side] || !Near(side, yard, 2 * reach) || _map.IsBarred(Mover.Land, side) || gates.Any(g => Near(side, g, 7000))) continue;
                court[side] = true;
                next.Enqueue(side);
            }
        return court;
    }

    /// <summary>Dry and level ground where soldiers and tanks can stand, not the top of a wall.</summary>
    private bool IsYard(int cell, int room)
    {
        for (int dy = -room; dy <= room; dy++)
            for (int dx = -room; dx <= room; dx++)
                if (cell + dy * _map.Width + dx is var near && (!_map.InGrid(near) || !_map.NeverCloses(Mover.Land, near) || !_map.CanPark(Mover.Land, near) || _map.Hides(near))) return false;
        foreach (int[] time in _time) if (time[cell] >= Never) return false;
        return true;
    }
}
