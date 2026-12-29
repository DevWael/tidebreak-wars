namespace TidebreakWars.Rules;

/// <summary>
/// The wild land of a coast that nobody has drawn by hand. Each number gives other land, so what happens there looks for its own
/// place: a volcano where a ridge parts two neighbours and runs down to a beach, a rockfall where a mountain stands over the
/// flats, a wall of sand in the desert, and a whirlwind wherever the water is wide. Whole numbers only: the same land has the
/// same places on every computer. docs/wild.md
/// </summary>
internal sealed class WildFinder
{
    private const int Wet = Tide.FloodLevel - Map.WadeDepth;    // mm: under this the Flood stops tanks
    private const int Deep = -Map.ShipDraft;                    // under this ships swim at every tide
    private const int Even = 122;                               // percent: how much further it may be for one neighbour than for the other
    private const int HomeFree = 100;                           // m between a danger and a start place

    private readonly MapPlan _plan;
    private readonly int _wide, _high;                          // cells
    private readonly short[] _ground;
    private readonly byte[] _kind;
    private readonly bool[] _bars;                              // kinds of ground that no track gets through
    private readonly bool[] _open, _dry;                        // where tanks from the start places get at the Ebb, and at the Flood
    private bool[]? _alone;                                     // where the first of them gets at the Ebb
    private readonly (int X, int Z)[] _homes;
    private readonly (int A, int B)[] _pairs;

    // The sixteen directions, times 1000.
    private static readonly (int X, int Z)[] _ways = [(1000, 0), (924, 383), (707, 707), (383, 924), (0, 1000), (-383, 924), (-707, 707), (-924, 383), (-1000, 0), (-924, -383), (-707, -707), (-383, -924), (0, -1000), (383, -924), (707, -707), (924, -383)];

    private WildFinder(MapPlan plan)
    {
        _plan = plan;
        (_wide, _high, _ground, _kind) = MapFile.Read(plan.Id);
        _homes = [.. plan.Starts.Select(s => (s.Land[0] / 1000, s.Land[1] / 1000))];
        _bars = [.. GroundKind.All.Select(k => k.Speed[(int)Tread.Tracks] == 0)];
        (bool[] open, bool[] dry) = ([], []);
        Parallel.Invoke(() => open = Reached(int.MinValue, _homes), () => dry = Reached(Wet, _homes));
        (_open, _dry) = (open, dry);
        // Neighbours: nobody else stands in the circle between them.
        _pairs = [.. from a in Enumerable.Range(0, _homes.Length) from b in Enumerable.Range(a + 1, _homes.Length - a - 1)
            where Enumerable.Range(0, _homes.Length).All(c => c == a || c == b || Square(_homes[a], _homes[c]) + Square(_homes[b], _homes[c]) >= Square(_homes[a], _homes[b])) select (a, b)];
    }

    /// <summary>What a coast can do, or nothing.</summary>
    public static WildPlan? Find(MapPlan plan)
    {
        var land = new WildFinder(plan);
        string climate = MapFile.Alike(plan.Id);
        if (climate is "estuary" && land.Woods() is var trees && land.IsFair(WildKind.Fire, trees)) return new WildPlan(WildKind.Fire, trees);
        if (climate is "storm-coast" or "estuary" or "great-delta" && land.Shores(true) is var hull && land.IsFair(WildKind.Ship, hull)) return new WildPlan(WildKind.Ship, hull);
        if (climate == "salt-coast" && land.Sand() is var sand && land.IsFair(WildKind.Sand, sand)) return new WildPlan(WildKind.Sand, sand);
        if (climate is "ember" or "coral" && land.Noses(true) is var fire && land.IsFair(WildKind.Volcano, fire)) return new WildPlan(WildKind.Volcano, fire);
        if (land.Noses(false) is var rock && land.IsFair(WildKind.Slide, rock)) return new WildPlan(WildKind.Slide, rock);
        // Somebody can draw a coast on which nothing is fair: there the land lies still.
        return land.Shores(false) is { Length: > 0 } wind && (NewCoast.Coast.NumberOf(plan.Id) != null || land.IsFair(WildKind.Whirl, wind)) ? new WildPlan(WildKind.Whirl, wind) : null;
    }

    /// <summary>At least two places, and for each two neighbours one that is even or two that make up for each other.</summary>
    private bool IsFair(WildKind kind, WildPlace[] places) => places.Length > 1 && _pairs.All(p =>
        WildClock.EvenPlaces(_plan, new WildPlan(kind, places), [0, 1], [p.A, p.B]) is { } found && (!found.Pair || WildClock.Leaning(_plan, kind, places[found.Places[0]], places[found.Places[1]], p.A, p.B) <= 1300));

    private static long Square((int X, int Z) a, (int X, int Z) b) => (long)(a.X - b.X) * (a.X - b.X) + (long)(a.Z - b.Z) * (a.Z - b.Z);
    private static int Far((int X, int Z) a, (int X, int Z) b) => Numbers.Sqrt(Square(a, b));
    private bool Has(int x, int z) => x >= 0 && z >= 0 && x < _wide * 2 && z < _high * 2;
    private int Cell(int x, int z) => z / 2 * _wide + x / 2;
    private int At(int x, int z) => Has(x, z) ? _ground[Cell(x, z)] : int.MinValue / 2;
    private static (int X, int Z) Along((int X, int Z) from, (int X, int Z) way, int far) => (from.X + way.X * far / 1000, from.Z + way.Z * far / 1000);

    /// <param name="bow">With a hull that lies there, from its bow to its stern.</param>
    private bool[] Reached(int least, (int X, int Z)[] homes, (int X, int Z)? bow = null, (int X, int Z) stern = default)
    {
        least = Math.Max(least, -Map.WadeDepth);
        var seen = new bool[_ground.Length];
        // Under the hull nobody gets through. It is marked first, so that only the cells around it are asked.
        var under = new List<int>();
        if (bow is { } b)
        {
            const int beside = WildPlan.HullHalf + 3;
            for (int z = Math.Max(0, (Math.Min(b.Z, stern.Z) - beside) / 2 - 1); z <= Math.Min(_high - 1, (Math.Max(b.Z, stern.Z) + beside) / 2 + 1); z++)
                for (int x = Math.Max(0, (Math.Min(b.X, stern.X) - beside) / 2 - 1); x <= Math.Min(_wide - 1, (Math.Max(b.X, stern.X) + beside) / 2 + 1); x++)
                    if (WildClock.FromLine(x * 2, z * 2, b.X, b.Z, stern.X, stern.Z).Far <= beside) under.Add(z * _wide + x);
        }
        foreach (int cell in under) seen[cell] = true;
        var queue = new List<int>();
        var starts = new HashSet<int>();
        foreach ((int x, int z) in homes) if (starts.Add(Cell(x, z))) { seen[Cell(x, z)] = true; queue.Add(Cell(x, z)); }
        for (int n = 0; n < queue.Count; n++)
        {
            int cell = queue[n], x = cell % _wide, ground = _ground[cell];
            if (x + 1 < _wide) Go(cell + 1);
            if (x > 0) Go(cell - 1);
            if (cell + _wide < seen.Length) Go(cell + _wide);
            if (cell >= _wide) Go(cell - _wide);

            void Go(int next)
            {
                if (seen[next] || _ground[next] < least || _bars[_kind[next]] || Math.Abs(_ground[next] - ground) > Map.MaxStep) return;
                seen[next] = true;
                queue.Add(next);
            }
        }
        foreach (int cell in under) if (!starts.Contains(cell)) seen[cell] = false;
        return seen;
    }

    /// <summary>How much further a place is for the second of its two next start places than for the first, in percent.</summary>
    private int Uneven((int X, int Z) at, out (int A, int B) pair)
    {
        int[] near = [.. Enumerable.Range(0, _homes.Length).OrderBy(n => Square(at, _homes[n])).ThenBy(n => n).Take(2)];
        pair = (Math.Min(near[0], near[1]), Math.Max(near[0], near[1]));
        // Far outside of both nobody would go for it.
        return Far(at, _homes[near[1]]) > Far(_homes[near[0]], _homes[near[1]]) ? 1000 : Far(at, _homes[near[1]]) * 100 / Math.Max(1, Far(at, _homes[near[0]]));
    }

    private bool IsClear((int X, int Z) at, int danger) => _homes.All(h => Far(h, at) > danger + HomeFree) && (_plan.Forts ?? []).All(f => Far((f.Place[0] / 1000, f.Place[1] / 1000), at) > danger / 2 + f.Reach);
    private bool IsVentNear((int X, int Z) at, int far) => _plan.Vents.Any(v => v.Places.Any(p => p.Any(c => Far((c[0] / 1000, c[1] / 1000), at) < far)));

    /// <summary>The best of each pair of neighbours first, then the second of each, and none too near to another.</summary>
    private static WildPlace[] Choose(List<(long Bad, (int A, int B) Pair, WildPlace Place)> found, int most, int apart, Func<WildPlace, bool> stands)
    {
        var chosen = new List<WildPlace>();
        var count = new Dictionary<(int, int), int>();
        for (int round = 0; round < 2; round++)
            foreach (var one in found.OrderBy(f => f.Bad).ThenBy(f => f.Place.Peak[0]).ThenBy(f => f.Place.Peak[1]))
            {
                if (chosen.Count == most || count.GetValueOrDefault(one.Pair) > round) continue;
                if (chosen.Any(c => Far((c.Peak[0], c.Peak[1]), (one.Place.Peak[0], one.Place.Peak[1])) < apart || Far((c.Gift[0], c.Gift[1]), (one.Place.Gift[0], one.Place.Gift[1])) < apart) || !stands(one.Place)) continue;
                chosen.Add(one.Place);
                count[one.Pair] = count.GetValueOrDefault(one.Pair) + 1;
            }
        return [.. chosen];
    }

    // ---- A volcano or a rockfall: a high ridge between two neighbours whose foot the Flood reaches ----

    private WildPlace[] Noses(bool fire)
    {
        var found = new List<(long, (int, int), WildPlace)>();
        for (int z = 24; z < _high * 2 - 24; z += 8)
            for (int x = 24; x < _wide * 2 - 24; x += 8)
            {
                if (At(x, z) < (fire ? 14_000 : 12_000) || !IsClear((x, z), fire ? 100 : 130)) continue;
                for (int way = 0; way < _ways.Length; way++) if (Nose((x, z), way, fire) is { } one) found.Add(one);
            }
        return Choose(found, 8, 170, Swims);
    }

    private (long, (int, int), WildPlace)? Nose((int X, int Z) peak, int way, bool fire)
    {
        (int X, int Z) d = _ways[way];
        int top = At(peak.X, peak.Z), foot = 0, trodden = 0;
        for (int far = 4; far <= (fire ? 200 : 150) && foot == 0; far += 4)
        {
            (int x, int z) = Along(peak, d, far);
            int g = At(x, z);
            if (g > top + 1500 || !Has(x, z)) return null;
            if (g < Wet) foot = far;
            else if (_open[Cell(x, z)] && (trodden += 4) > (fire ? 48 : 36)) return null; // it runs down where nobody drives, and is told on the last piece
        }
        if (foot < (fire ? 60 : 40)) return null;
        (int X, int Z) front = Along(peak, d, foot + 20);
        if (Uneven(front, out var pair) is var uneven && uneven > Even || !Has(front.X, front.Z) || !_open[Cell(front.X, front.Z)] || IsVentNear(front, 21)) return null;
        int run = 0;
        for (int far = foot + 4; far <= foot + (fire ? 160 : 56); far += 4)
        {
            (int x, int z) = Along(peak, d, far);
            if (!Has(x, z) || At(x, z) >= Wet || At(x, z) < (fire ? -9000 : -6000)) break;
            run = far - foot;
        }
        if (run < (fire ? 70 : 32)) return null;
        // An arm to each side, to ground that stays dry and from which one gets home.
        var arms = new List<Bend[]>();
        int across = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            Bend[]? best = null;
            for (int turn = 2; turn <= 5; turn++)
            {
                if (Arm(front, _ways[(way + side * turn + 32) % 16], fire) is { } arm && (best == null || Length(arm) < Length(best))) best = arm;
            }
            if (best == null) return null;
            across += Length(best);
            arms.Add(best);
        }
        var stream = new List<Bend>();
        int pieces = Math.Max(2, foot / 32), shore;
        for (int n = 0; n < pieces; n++)
        {
            int far = (foot - 10) * n / pieces;
            (int x, int z) = Along(peak, d, far);
            stream.Add(fire ? new Bend(x, z, 8, At(x, z) / 10 + 150, far * 10 / 36) : new Bend(x, z, 11 + 6 * n / pieces, At(x, z) / 10 + 120, far * 4 / foot));
        }
        shore = stream.Count;
        int began = fire ? foot * 10 / 36 : 4;
        for (int far = foot - 4, n = 0; far <= foot + run; far += Math.Max(16, run / (fire ? 4 : 2)), n++)
        {
            (int x, int z) = Along(peak, d, far);
            stream.Add(new Bend(x, z, fire ? 20 + 2 * n : 20 - 3 * n, 560 - 30 * n, began + (fire ? (far - foot + 4) * 7 / 10 : 2 * n + (n > 0 ? 1 : 0))));
        }
        if (stream.Count < shore + 2) return null;
        Bend[][] streams = [[.. stream], .. arms.Select(a => (Bend[])[.. a.Select(b => b with { Second = b.Second + began + (fire ? 12 : 2) })])];
        (int X, int Z) wind = Along((0, 0), d, -10);
        var place = new WildPlace([peak.X, peak.Z], fire ? 95 : 130, streams, shore, [front.X, front.Z], [wind.X, wind.Z]);
        // All that is dangerous stays away from where people live and fight for a fort.
        int beside = new WildPlan(fire ? WildKind.Volcano : WildKind.Slide, []).Beside;
        if (streams.Skip(1).SelectMany(s => s).Concat(stream.Skip(shore)).Any(b => !IsClear((b.X, b.Z), beside))) return null;
        // Where one gets across at the Flood anyway little is gained.
        bool new_ = !IsShort((arms[0][^1].X, arms[0][^1].Z), (arms[1][^1].X, arms[1][^1].Z), across * 2);
        if (streams.Any(s => IsBuilt(s, s == streams[0] ? shore : 0))) return null;
        return ((new_ ? 0 : 150) + (uneven - 100) * 8 + across + foot / 2 - Math.Min(top, 26_000) / 250, pair, place);
    }

    /// <summary>Whether somebody lives where a stream comes.</summary>
    private bool IsBuilt(Bend[] stream, int from)
    {
        for (int n = Math.Max(0, from - 1); n + 1 < stream.Length; n++)
            for (int z = Math.Min(stream[n].Z, stream[n + 1].Z) - 58; z <= Math.Max(stream[n].Z, stream[n + 1].Z) + 58; z += 2)
                for (int x = Math.Min(stream[n].X, stream[n + 1].X) - 58; x <= Math.Max(stream[n].X, stream[n + 1].X) + 58; x += 2)
                    if (Has(x, z) && GroundKind.All[_kind[Cell(x, z)]].IsRoof && WildClock.FromLine(x, z, stream[n].X, stream[n].Z, stream[n + 1].X, stream[n + 1].Z).Far < 58) return true;
        return false;
    }

    private static int Length(Bend[] arm) => Far((arm[0].X, arm[0].Z), (arm[^1].X, arm[^1].Z));

    private Bend[]? Arm((int X, int Z) from, (int X, int Z) way, bool fire)
    {
        for (int far = 8; far <= 116; far += 4)
        {
            (int x, int z) = Along(from, way, far);
            if (!Has(x, z) || At(x, z) is > 5600 or < -6000) return null;
            if (At(x, z) < 2700 || !_dry[Cell(x, z)]) continue;
            (int ex, int ez) = Along(from, way, far + 10);
            if (!Has(ex, ez) || !_dry[Cell(ex, ez)] || At(ex, ez) is < 2700 or > 7000) continue;
            (int mx, int mz) = Along(from, way, far / 2);
            return [new Bend(from.X, from.Z, 19, 555, 0), new Bend(mx, mz, 17, 540, far * (fire ? 3 : 1) / (fire ? 10 : 24)), new Bend(ex, ez, 13, 510, (far + 10) * (fire ? 6 : 1) / (fire ? 10 : 12))];
        }
        return null;
    }

    /// <summary>Whether tanks get from one place to another at the Flood on a way that is not much longer than the straight one.</summary>
    private bool IsShort((int X, int Z) from, (int X, int Z) to, int most)
    {
        var far = new Dictionary<int, int> { [Cell(from.X, from.Z)] = 0 };
        var queue = new Queue<int>([Cell(from.X, from.Z)]);
        int goal = Cell(to.X, to.Z);
        while (queue.TryDequeue(out int cell))
        {
            if (cell == goal) return true;
            if (far[cell] * 2 >= most) continue;
            foreach (int step in (ReadOnlySpan<int>)[-1, 1, -_wide, _wide])
                if (cell + step is var next && (uint)next < (uint)_dry.Length && _dry[next] && Math.Abs(_ground[next] - _ground[cell]) <= Map.MaxStep && far.TryAdd(next, far[cell] + 1)) queue.Enqueue(next);
        }
        return false;
    }

    /// <summary>Whether ships still get from everywhere to everywhere when it is there.</summary>
    private bool Swims(WildPlace place)
    {
        bool ship = place.Streams.Length == 1;
        int[] lines = ship ? Berth(place) : [.. place.Streams.SelectMany((s, n) => n == 0 ? s.Skip(place.Shore) : s).SelectMany(b => (int[])[b.X, b.Z])];
        int[] seas = [.. _plan.Starts.SelectMany(s => (int[])[Cell(s.Sea[0] / 1000, s.Sea[1] / 1000), Cell(s.Harbour[0] / 1000, s.Harbour[1] / 1000)]).Where(c => _ground[c] <= Deep)];
        var before = Lakes(_ => true);
        var after = Lakes(c =>
        {
            for (int n = 0; n < lines.Length; n += 2) if (Square((lines[n], lines[n + 1]), (c % _wide * 2, c / _wide * 2)) < (ship ? 24 * 24 : 40 * 40)) return false;
            return true;
        });
        return Enumerable.Range(1, seas.Length - 1).All(n => before[seas[n]] != before[seas[0]] || after[seas[n]] == after[seas[0]] && after[seas[0]] > 0);

        int[] Lakes(Func<int, bool> fits)
        {
            var lake = new int[_ground.Length];
            var queue = new Queue<int>();
            int count = 0;
            foreach (int start in seas)
            {
                if (lake[start] != 0 || !fits(start)) continue;
                lake[start] = ++count;
                queue.Enqueue(start);
                while (queue.TryDequeue(out int cell))
                    foreach (int step in (ReadOnlySpan<int>)[-1, 1, -_wide, _wide])
                    {
                        int next = cell + step;
                        if ((uint)next >= (uint)lake.Length || lake[next] != 0 || _ground[next] > Deep || step is 1 or -1 && next / _wide != cell / _wide || !fits(next)) continue;
                        lake[next] = count;
                        queue.Enqueue(next);
                    }
            }
            return lake;
        }
    }

    // ---- A whirlwind, born over wide water and dead on the shore between two neighbours, or a ship that ends there ----

    private const int Block = 8;                                // m: how fine its way is looked for

    private WildPlace[] Shores(bool ship)
    {
        int w = _wide * 2 / Block, h = _high * 2 / Block;
        // How far each block of water is from ground that stays dry, up to ten blocks: it likes the middle.
        var room = new int[w * h];
        for (int n = 0; n < room.Length; n++) room[n] = At(n % w * Block + 4, n / w * Block + 4) < (ship ? -2400 : -600) ? 10 : 0;
        for (int round = 1; round < 10; round++)
        {
            int[] last = [.. room];
            for (int n = 0; n < room.Length; n++)
                if (last[n] >= round && (n % w == 0 || n % w == w - 1 || n < w || n >= w * h - w || Math.Min(Math.Min(last[n - 1], last[n + 1]), Math.Min(last[n - w], last[n + w])) < round)) room[n] = Math.Min(room[n], round);
        }
        var found = new List<(long, (int, int), WildPlace)>();
        for (int z = 40; z < _high * 2 - 40; z += 24)
            for (int x = 40; x < _wide * 2 - 40; x += 24)
            {
                if (!_open[Cell(x, z)] || Uneven((x, z), out var pair) is var uneven && uneven > Even + 6 || !IsClear((x, z), 50) || IsVentNear((x, z), 24) || ship && At(x, z) < 300) continue;
                int near = -1, least = 90 * 90;             // the water that it comes from
                for (int bz = Math.Max(0, z / Block - 11); bz <= Math.Min(h - 1, z / Block + 11); bz++)
                    for (int bx = Math.Max(0, x / Block - 11); bx <= Math.Min(w - 1, x / Block + 11); bx++)
                        if (room[bz * w + bx] >= 2 && Square((bx * Block + 4, bz * Block + 4), (x, z)) is var far && far < least) (near, least) = (bz * w + bx, (int)far);
                if (near < 0 || Way((x, z), near) is not { } way || ship && !Lies(way)) continue;
                int long_ = 0;
                for (int n = 1; n < way.Count; n++) long_ += Far(way[n - 1], way[n]);
                if (long_ < (ship ? 330 : 260)) continue;
                int run = 0;
                var bends = new Bend[way.Count];
                for (int n = 0; n < bends.Length; n++)
                {
                    if (n > 0) run += Far(way[n - 1], way[n]);
                    bends[n] = new Bend(way[n].X, way[n].Z, ship ? WildPlan.HullHalf : 12, 0, run * (ship ? WildPlan.HullSails : 88) / long_);
                }
                // Better on ground that the Flood spares, near the water, after a long way.
                long bad = (uneven - 100) * 10 + (_dry[Cell(x, z)] && At(x, z) >= Wet + 300 ? 0 : 70) + Numbers.Sqrt(least) + ((ship ? 720 : 460) - Math.Min(ship ? 720 : 460, long_)) / 2;
                found.Add((bad, pair, new WildPlace([way[0].X, way[0].Z], ship ? 51 : 46, [bends], bends.Length - 1, [x, z], [1, 0])));
            }
        return Choose(found, 10, 140, place => !ship || Follows(place) && Swims(place) && Drives(place));

        // Over water from the gold to the most roomy place that is far enough, then the other way round.
        List<(int X, int Z)>? Way((int X, int Z) gift, int from)
        {
            var back = new Dictionary<int, (int From, int Far)> { [from] = (-1, 0) };
            var queue = new PriorityQueue<int, (int, int)>();
            queue.Enqueue(from, (0, from));
            (int best, long good) = (-1, 0);
            while (queue.TryDequeue(out int at, out (int Cost, int) cost))
            {
                int far = back[at].Far;
                if (far > (ship ? 92 : 46)) continue;       // blocks, straight or across
                if (far * 3 + room[at] * 6  is var worth && (!ship || IsOutside(at)) && far >= (ship ? 40 : 26) && worth > good) (best, good) = (at, worth);
                foreach (int step in (ReadOnlySpan<int>)[1, -1, w, -w, w + 1, w - 1, -w + 1, -w - 1])
                {
                    int next = at + step;
                    if ((uint)next >= (uint)room.Length || room[next] < (ship ? 3 : 2) || back.ContainsKey(next) || Math.Abs(next % w - at % w) > 1 || !IsClear((next % w * Block + 4, next / w * Block + 4), 50)) continue;
                    back[next] = (at, far + 1);
                    queue.Enqueue(next, (cost.Cost + (10 - room[next]) * 2 + 4, next));
                }
            }
            if (best < 0) return null;
            var way = new List<(int X, int Z)>();
            for (int at = best; at >= 0; at = back[at].From) way.Add((at % w * Block + 4, at / w * Block + 4));
            if (ship) return Straight(way, gift);
            // Every ninth block is a bend. The view draws a soft line through them.
            var bends = way.Where((_, n) => n % 9 == 0 && n < way.Count - 4).ToList();
            bends.Add(gift);
            return bends.Count < 3 ? null : bends;
        }
    }

    /// <summary>The way of a ship: its last piece is straight and longer than its hull, and its bow stops before the gold.</summary>
    private List<(int X, int Z)>? Straight(List<(int X, int Z)> way, (int X, int Z) gift)
    {
        for (int n = way.Count - 1; n >= 9; n--)
        {
            int far = Far(way[n], gift);
            if (far < WildPlan.HullLong + 40) continue;
            if (far > WildPlan.HullLong + 110) return null;
            // No sharp turn at the end: she is long.
            (int ix, int iz, int ox, int oz) = (way[n].X - way[n - 9].X, way[n].Z - way[n - 9].Z, gift.X - way[n].X, gift.Z - way[n].Z);
            if ((long)(ix * ox + iz * oz) * 100 < 35L * far * Far(way[n], way[n - 9])) continue;
            (int X, int Z) Point(int from) => (gift.X + (way[n].X - gift.X) * from / far, gift.Z + (way[n].Z - gift.Z) * from / far);
            // She comes over deep water and ploughs up the last part of the shore with her bow.
            bool fits = true;
            for (int from = 26; from < far && fits; from += 4) fits = Point(from) is var at && At(at.X, at.Z) < (from < 80 ? 2200 : -900) && !IsVentNear(at, 30);
            if (!fits || Point(30) is var bow && At(bow.X, bow.Z) < -2000) continue; // it strikes the ground
            var bends = new List<(int X, int Z)>();
            for (int k = 0; k <= n - 8; k += 11) bends.Add(way[k]);
            bends.Add(way[n]);
            bends.Add(Point(26));
            // Round corners: her hull is stiff and swings out where the way is sharp. Of the last piece only a little is lost.
            var round = new List<(int X, int Z)> { bends[0] };
            for (int k = 1; k + 1 < bends.Count; k++)
            {
                ((int X, int Z) a, (int X, int Z) b, (int X, int Z) c) = (bends[k - 1], bends[k], bends[k + 1]);
                int after = k + 2 == bends.Count ? 10 : 30;
                round.Add((b.X + (a.X - b.X) * 30 / 100, b.Z + (a.Z - b.Z) * 30 / 100));
                round.Add((b.X + (c.X - b.X) * after / 100, b.Z + (c.Z - b.Z) * after / 100));
            }
            round.Add(bends[^1]);
            return round;
        }
        return null;
    }

    /// <summary>Whether she keeps away from the harbours, where fleets lie, and from the bases.</summary>
    private bool Lies(List<(int X, int Z)> way)
    {
        // At first she lies behind the first bend.
        int first = Math.Max(1, Far(way[0], way[1]));
        way = [(way[0].X + (way[0].X - way[1].X) * WildPlan.HullLong / first, way[0].Z + (way[0].Z - way[1].Z) * WildPlan.HullLong / first), .. way];
        for (int n = 0; n + 1 < way.Count; n++)
            for (int part = 0; part < 8; part++)
            {
                (int X, int Z) at = (way[n].X + (way[n + 1].X - way[n].X) * part / 8, way[n].Z + (way[n + 1].Z - way[n].Z) * part / 8);
                if (_plan.Starts.Any(s => Far((s.Harbour[0] / 1000, s.Harbour[1] / 1000), at) < 85) || !IsClear(at, 51) || n + 2 < way.Count && Has(at.X, at.Z) && At(at.X, at.Z) > -900) return false;
            }
        return true;
    }

    /// <summary>Where she lies in the end, as points every 14 m.</summary>
    private static int[] Berth(WildPlace place)
    {
        Bend a = place.Streams[0][^2], b = place.Streams[0][^1];
        int far = Far((a.X, a.Z), (b.X, b.Z));
        return [.. Enumerable.Range(0, WildPlan.HullLong / 14 + 1).SelectMany(n => (int[])[b.X + (a.X - b.X) * 14 * n / far, b.Z + (a.Z - b.Z) * 14 * n / far])];
    }

    private bool IsOutside(int block) => block % (_wide * 2 / Block) is var x && block / (_wide * 2 / Block) is var z && (x < 5 || z < 5 || x >= _wide * 2 / Block - 5 || z >= _high * 2 / Block - 5);

    /// <summary>Whether her stiff hull and its wave stay inside of what the small map shows, also where the way turns.</summary>
    private static bool Follows(WildPlace place)
    {
        Bend[] way = place.Streams[0];
        int beside = new WildPlan(WildKind.Ship, []).Beside * 1000;
        const int second = Tide.TicksPerSecond;
        // Behind the first bend she lies straight, so the line begins as far back.
        (long dx, long dz) = (way[0].X - way[1].X, way[0].Z - way[1].Z);
        long far = Math.Max(1, Numbers.Sqrt(dx * dx + dz * dz));
        int[] line = [(int)(way[0].X * 1000 + dx * 1000 * WildPlan.HullLong / far), (int)(way[0].Z * 1000 + dz * 1000 * WildPlan.HullLong / far), .. way.SelectMany(b => (int[])[b.X * 1000, b.Z * 1000])];
        var she = new Upheaval
        {
            Kind = WildKind.Ship, Place = 0, Told = 0, From = 0, Until = WildPlan.HullSails * second, DangerUntil = WildPlan.HullSails * second, X = way[0].X * 1000, Y = way[0].Z * 1000, Reach = 0, Beside = beside,
            Way = [.. way.Select(b => (b.X * 1000, b.Z * 1000, b.Second * second))], Line = line, Cells = [], When = [], Tops = [], Rocks = [],
        };
        for (int tick = 0; tick <= WildPlan.HullSails * second; tick += second / 2)
        {
            (int bx, int by, int sx, int sy) = she.Hull(tick);
            for (int part = 0; part <= 16; part++) if (she.FromDanger(bx + (sx - bx) / 16 * part, by + (sy - by) / 16 * part) > -27_000) return false;
        }
        return true;
    }

    /// <summary>Whether tanks still get from everywhere to everywhere at the Ebb when the hull lies there.</summary>
    private bool Drives(WildPlace place)
    {
        Bend a = place.Streams[0][^2], b = place.Streams[0][^1];
        int far = Far((a.X, a.Z), (b.X, b.Z));
        (int X, int Z) stern = (b.X + (a.X - b.X) * WildPlan.HullLong / far, b.Z + (a.Z - b.Z) * WildPlan.HullLong / far);
        (bool[] one, bool[] all) = ([], []);
        bool[] before = _alone ??= Reached(int.MinValue, _homes[..1]);
        Parallel.Invoke(() => one = Reached(int.MinValue, _homes[..1], (b.X, b.Z), stern), () => all = Reached(int.MinValue, _homes, (b.X, b.Z), stern));
        if (_homes.Any(h => one[Cell(h.X, h.Z)] != before[Cell(h.X, h.Z)]) || !all[Cell(place.Gift[0], place.Gift[1])]) return false;
        // And no corner of the shore is shut in between the hull and the water: the wreck never goes away.
        int lost = 0;
        for (int cell = 0; cell < all.Length; cell++)
            if (_open[cell] && !all[cell] && WildClock.FromLine(cell % _wide * 2, cell / _wide * 2, b.X, b.Z, stern.X, stern.Z).Far > WildPlan.HullHalf + 3) lost++;
        return lost < 5;
    }

    // ---- A fire: through a wood between two neighbours ----

    private WildPlace[] Woods()
    {
        int w = _wide * 2 / Block, h = _high * 2 / Block;
        var trees = new bool[w * h];
        for (int n = 0; n < trees.Length; n++) trees[n] = GroundKind.All[_kind[Cell(n % w * Block + 4, n / w * Block + 4)]].Burns;
        int Trees((int X, int Z) at, int far)
        {
            int count = 0;
            for (int bz = Math.Max(0, (at.Z - far) / Block); bz <= Math.Min(h - 1, (at.Z + far) / Block); bz++)
                for (int bx = Math.Max(0, (at.X - far) / Block); bx <= Math.Min(w - 1, (at.X + far) / Block); bx++)
                    if (trees[bz * w + bx] && Square((bx * Block + 4, bz * Block + 4), at) <= (long)far * far) count++;
            return count;
        }
        var found = new List<(long, (int, int), WildPlace)>();
        for (int z = 48; z < _high * 2 - 48; z += 16)
            for (int x = 48; x < _wide * 2 - 48; x += 16)
            {
                if (!trees[z / Block * w + x / Block] || !_open[Cell(x, z)] || Uneven((x, z), out var pair) is var uneven && uneven > Even + 8 || IsVentNear((x, z), 20) || !IsClear((x, z), 60)) continue;
                for (int way = 0; way < _ways.Length; way += 2)
                {
                    (int X, int Z)[] line = [Along((x, z), _ways[way], -56), (x, z), Along((x, z), _ways[way], 56)];
                    if (line.Any(p => !Has(p.X, p.Z) || !IsClear(p, 52))) continue;
                    int[] many = [.. line.Select(p => Trees(p, 44))];
                    int all = many.Sum();
                    if (all < 85 || many[0] < 12) continue;     // of about 280: a wood, and it begins between trees
                    found.Add(((uneven - 100) * 10 + (280 - all) * 2, pair, new WildPlace([line[0].X, line[0].Z], 48, [[.. line.Select((p, n) => new Bend(p.X, p.Z, 40, 0, n * WildPlan.FireRuns / 2))]], 0, [x, z], [_ways[way].X / 100, _ways[way].Z / 100])));
                }
            }
        return Choose(found, 8, 130, _ => true);
    }

    // ---- A wall of sand: over the whole land, and it reaches both neighbours at the same time ----

    private WildPlace[] Sand()
    {
        var found = new List<(long, (int, int), WildPlace)>();
        for (int z = 40; z < _high * 2 - 40; z += 16)
            for (int x = 40; x < _wide * 2 - 40; x += 16)
            {
                if (!_dry[Cell(x, z)] || At(x, z) < Tide.FloodLevel || Uneven((x, z), out var pair) is var uneven && uneven > 112 || !IsClear((x, z), 60) || IsVentNear((x, z), 30)) continue;
                if (Enumerable.Range(0, 8).Any(n => Along((x, z), _ways[n * 2], 14) is var by && (!Has(by.X, by.Z) || !_dry[Cell(by.X, by.Z)]))) continue;
                (int dx, int dz) = (Math.Abs(_homes[pair.A].X - _homes[pair.B].X), Math.Abs(_homes[pair.A].Z - _homes[pair.B].Z));
                bool south = dx > dz;                       // across the line between the two
                int all = (south ? _high : _wide) * 2 + 120, lasts = all * 1000 / (Upheaval.SandSpeed * Tide.TicksPerSecond), middle = (south ? _wide : _high);
                // From the side to which the land lies open: where the sea is further away.
                Bend[] way = south ? [new(middle, -60, 0, 0, 0), new(middle, all - 60, 0, 0, lasts)] : [new(-60, middle, 0, 0, 0), new(all - 60, middle, 0, 0, lasts)];
                if ((south ? _homes.Sum(p => p.Z) < _high * _homes.Length : _homes.Sum(p => p.X) < _wide * _homes.Length)) way = [way[1] with { Second = 0 }, way[0] with { Second = lasts }];
                found.Add(((uneven - 100) * 10 + Far((x, z), _homes[pair.A]) / 20, pair, new WildPlace([x, z], 0, [way], 0, [x, z], south ? [0, 1] : [1, 0])));
            }
        return Choose(found, 8, 140, _ => true);
    }
}
