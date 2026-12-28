using static TidebreakWars.NewCoast.Measure;

namespace TidebreakWars.NewCoast;

/// <summary>A group of vents or of salvage: names (none for salvage) and the choices, each with a cell for every name.</summary>
internal sealed record Group(string[] Names, int[][] Places);

/// <summary>
/// Lays vents and salvage so that every start has the same seconds to its own, and looks whether the coast is as fair as the maps made by hand: the limits are those of
/// tools/maps/check_big.py, each with its reason there. What is wrong is said in words, for tools and tests; the game only asks whether it is good.
/// </summary>
internal sealed class Find
{
    private const float Neighbours = 0.25f, Sailing = 0.35f, Fortress = 0.25f, SmallFort = 0.35f, Contested = 0.30f, OwnSlack = 2.5f, LongSailing = 0.95f /* as on Storm Coast, which is a long coast too */, LongNear = 0.40f, InRows = 0.42f /* who lives at the end of a long coast is far from most others, and has fewer neighbours */, Guard = 70;
    private static readonly (float Least, float Most) Territory = (0.65f, 1.45f);

    public readonly Raise Land;
    public readonly Measure M;
    public readonly int[] Homes, Seas, Harbours, Fronts;
    public readonly List<Group> Vents = [], Salvage = [];
    public readonly List<string> Wrong = [];
    /// <summary>How far this coast misses the limits, all together. 0: it is good.</summary>
    public float Miss { get; private set; }

    private readonly int _count;
    private readonly float[][] _tank, _rising, _high, _ship, _hover; // seconds from each start to every cell
    private readonly int[][] _trail;
    private readonly float[] _far; // m to the nearest place that is taken
    private readonly bool[] _free, _seaFits, _fieldFits, _flatFits, _smallFits, _nearFits, _homeFits, _yardFits;

    private void Bad(string what, float how) { Wrong.Add(what); Miss += how; }

    public Find(Raise land)
    {
        Land = land;
        M = new Measure(land);
        Plan plan = land.Plan;
        _count = plan.Places;
        Homes = [.. Enumerable.Range(0, _count).Select(s => M.Cell(plan.Base(s)))];
        Seas = [.. Enumerable.Range(0, _count).Select(s => M.Cell(plan.Sea(s)))];
        Harbours = [.. Enumerable.Range(0, _count).Select(s => M.Cell(plan.Harbour(s)))];
        Fronts = new int[_count];
        (_tank, _rising, _high, _ship, _hover, _trail) = (new float[_count][], new float[_count][], new float[_count][], new float[_count][], new float[_count][], new int[_count][]);
        foreach ((int mover, int phase) in ((int, int)[])[(Tank, Ebb), (Tank, Rising), (Tank, High), (Ship, High), (Ship, Ebb), (Hover, High)]) M.Costs(mover, phase);
        var ebbShips = new int[1][];
        Parallel.For(0, _count * 5 + 1, k =>
        {
            int s = k / 5;
            float[] Times(int[] ticks) { var t = new float[ticks.Length]; for (int n = 0; n < t.Length; n++) t[n] = Seconds(ticks[n]); return t; }
            if (k == _count * 5) ebbShips[0] = M.Drive(Ship, Ebb, Seas[0]);
            else if (k % 5 == 0) { _trail[s] = new int[M.Count]; _tank[s] = Times(M.Drive(Tank, Ebb, Homes[s], _trail[s])); }
            else if (k % 5 == 1) _rising[s] = Times(M.Drive(Tank, Rising, Homes[s]));
            else if (k % 5 == 2) _high[s] = Times(M.Drive(Tank, High, Homes[s]));
            else if (k % 5 == 3) _ship[s] = Times(M.Drive(Ship, High, Seas[s]));
            else _hover[s] = Times(M.Drive(Hover, High, Homes[s]));
        });

        Grid g = land.G;
        int At(int n) => (n / M.Wide + Grid.Edge) * g.Wide + n % M.Wide + Grid.Edge;
        bool Tall(Soil k) => k is Soil.Forest or Soil.Jungle or Soil.Grove or Soil.Mangrove or Soil.Reeds or Soil.Hedge or Soil.Block or Soil.House or Soil.Wall or Soil.Quicksand;
        bool[] calm = M.Whole(n => !M.Slope[n], 9);
        _free = new bool[M.Count];
        for (int n = 0; n < M.Count; n++) _free[n] = M.Level[n] && !M.Deck[n] && !Tall(M.Kind[n]) && M.Kind[n] != Soil.Ice && calm[n];
        bool Field(int n) => _free[n] && M.Safe(n) && M.Ground[n] > 3000 && land.Base[At(n)] < -3 && land.Level[At(n)] < 0.02f;
        bool Flat(int n) => _free[n] && M.Ground[n] is > 150 and < 1600 && land.Level[At(n)] < 0.02f && land.Basin[At(n)] < 0.05f;
        _seaFits = M.Whole(n => M.Deep(n) && land.Basin[At(n)] < 0.05f, 17);
        _fieldFits = M.Whole(Field, 13);
        _flatFits = M.Whole(Flat, 11);
        _smallFits = M.Whole(Flat, 5);
        _nearFits = M.Whole(n => _free[n] && M.Ground[n] > 150 && land.Base[At(n)] < -3 && land.Level[At(n)] < 0.02f, 5);
        _homeFits = M.Whole(n => _free[n] && M.Safe(n) && land.Base[At(n)] > 5, 11);
        _yardFits = M.Whole(n => _free[n] && land.Court[At(n)], 11);
        _far = new float[M.Count];
        Array.Fill(_far, 9999);

        Bases(ebbShips[0]);
        if (Miss >= 50) return;
        FindFronts();
        Take([.. Homes, .. Harbours, .. Fronts]);
        Between();
        LayVents();
        Shares();
    }

    private void Take(IEnumerable<int> cells)
    {
        int[] all = [.. cells];
        Parallel.For(0, M.High_, r =>
        {
            for (int c = 0, n = r * M.Wide; c < M.Wide; c++, n++)
                foreach (int cell in all) { float dx = (c - cell % M.Wide) * 2, dz = (r - cell / M.Wide) * 2, d = Exact.Hypot(dx, dz); if (d < _far[n]) _far[n] = d; }
        });
    }

    // ---- Each base for itself ----

    private void Bases(int[] shipsAtEbb)
    {
        bool[] command = M.Whole(n => M.Level[n] && M.Safe(n) && M.Ground[n] > 3000 && M.Kind[n] != Soil.Ice, 13);
        bool[] lanes = M.Whole(M.Deep, 8);
        // Water that two ships can pass each other in, from the first fleet on.
        var reached = new bool[M.Count];
        var queue = new Queue<int>();
        if (lanes[Seas[0]]) { reached[Seas[0]] = true; queue.Enqueue(Seas[0]); }
        while (queue.TryDequeue(out int n)) foreach (int to in (int[])[n - 1, n + 1, n - M.Wide, n + M.Wide]) if ((uint)to < (uint)M.Count && lanes[to] && !reached[to]) { reached[to] = true; queue.Enqueue(to); }
        for (int s = 0; s < _count; s++)
        {
            int home = Homes[s], harbour = Harbours[s], room = 0, yards = 0;
            if (!command[home]) Bad($"start {s + 1}: the main building does not stand level", 20);
            for (int dz = -65; dz <= 65; dz++)
                for (int dx = -65; dx <= 65; dx++)
                {
                    int n = home + dz * M.Wide + dx;
                    if (dx * dx + dz * dz < 65 * 65 && (uint)n < (uint)M.Count && M.Level[n] && M.Safe(n) && M.Ground[n] > 3000 && !M.Slope[n] && !M.Barred(Tank, n)) room += 4;
                }
            if (room < 15_000) Bad($"start {s + 1}: {room} m2 of level ground", 20);
            for (int dz = -12; dz <= 12; dz += 2)
                for (int dx = -12; dx <= 12; dx += 2)
                {
                    int at = harbour + dz * M.Wide + dx, across = Math.Max(0, Math.Abs(at % M.Wide - home % M.Wide) * 2 - 28), along = Math.Max(0, Math.Abs(at / M.Wide - home / M.Wide) * 2 - 26);
                    if (across * across + along * along > 88 * 88) continue;
                    bool fits = true;
                    for (int r = -6; r <= 6 && fits; r++) for (int c = -7; c <= 7 && fits; c++) fits = M.Deep(at + r * M.Wide + c);
                    if (fits) yards++;
                }
            if (yards < 8) Bad($"start {s + 1}: {yards} places for the yard", 20);
            if (!reached[Seas[s]] || !reached[harbour]) Bad($"start {s + 1}: ships do not get out to sea", 60);
            if (shipsAtEbb[Seas[s]] == Never) Bad($"start {s + 1}: ships are shut in at low water", 60);
            for (int o = 0; o < s; o++)
            {
                if (float.IsInfinity(_tank[s][Homes[o]])) Bad($"tanks never get from start {s + 1} to {o + 1}", 60);
                if (float.IsInfinity(_hover[s][Homes[o]])) Bad($"hovercraft never get from start {s + 1} to {o + 1} at high water", 60);
                if (float.IsInfinity(_ship[s][Seas[o]])) Bad($"ships never get from start {s + 1} to {o + 1}", 60);
            }
        }
    }

    /// <summary>The front of each base goes where a turret sees every way in: a start whose front missed one lost to whoever came that way.</summary>
    private void FindFronts()
    {
        bool[] turret = M.Whole(n => _free[n] && M.Safe(n) && M.Ground[n] > 3000, 3);
        var miss = new float[_count];
        var ways = new int[_count];
        Parallel.For(0, _count, s =>
        {
            int home = Homes[s];
            var trails = new List<List<int>>();
            for (int o = 0; o < _count; o++)
            {
                if (o == s) continue;
                var trail = new List<int>();
                for (int n = Homes[o]; n >= 0 && n != home; n = _trail[s][n]) if (M.Apart(n, home) is > 45 and < 170) trail.Add(n);
                if (trail.Count > 0) trails.Add(trail);
            }
            float best = 1e9f;
            Fronts[s] = home;
            for (int dz = -46; dz <= 46; dz++)
                for (int dx = -46; dx <= 46; dx++)
                {
                    int n = home + dz * M.Wide + dx, off = Root(4L * (dx * dx + dz * dz));
                    if (off is < 48 or > 92 || (uint)n >= (uint)M.Count || !turret[n] || M.Apart(n, Harbours[s]) < 44) continue;
                    float most = 0;
                    foreach (var trail in trails) { int least = int.MaxValue; foreach (int cell in trail) least = Math.Min(least, M.Apart(cell, n)); most = Math.Max(most, least); }
                    float cost = Math.Max(most, 40) - 0.3f * Math.Min(off, 64);
                    if (cost < best) (best, Fronts[s], miss[s]) = (cost, n, most);
                }
            // A second way in must stay when the first is held.
            for (int n = Homes[(s + 1) % _count]; n >= 0 && n != home; n = _trail[s][n])
                if (M.Apart(n, home) is > 70 and < 78)
                {
                    int gate = n;
                    int[] again = M.Drive(Tank, Ebb, Homes[(s + 1) % _count], null, home, to => M.Apart(to, gate) < 60 && M.Apart(to, home) > 40);
                    ways[s] = again[home] == Never ? 1 : 2;
                    break;
                }
        });
        for (int s = 0; s < _count; s++)
        {
            if (Fronts[s] == Homes[s]) Bad($"start {s + 1}: no place for a turret at the front", 20);
            if (miss[s] > Guard) Bad($"start {s + 1}: tanks pass the front at {miss[s]:F0} m", (miss[s] - Guard) / 10);
            if (ways[s] < 2) Bad($"start {s + 1}: one way in", 10);
        }
    }

    // ---- Between the bases ----

    /// <summary>The best and the worst start may be so far apart, as a part of the best.</summary>
    private void Spread(string what, float[] values, float limit, float slack = 0)
    {
        float low = values.Min(), high = values.Max();
        if (high - low <= slack) return;
        float apart = high / low - 1;
        if (float.IsInfinity(high) || apart > limit) Bad($"{what}: {string.Join(" ", values.Select(v => $"{v:F0}"))}, {100 * apart:F0}% apart", float.IsInfinity(high) ? 30 : 10 * (apart - limit) + 0.5f);
    }

    private void Between()
    {
        float[] Nth(Func<int, int, float> time, int n) => [.. Enumerable.Range(0, _count).Select(s => Enumerable.Range(0, _count).Where(o => o != s).Select(o => time(s, o)).Order().ElementAt(n))];
        float tank(int s, int o) => _tank[s][Homes[o]];
        float ship(int s, int o) => _ship[s][Seas[o]];
        bool long_ = Land.Plan.Open != null && _count == 8;
        Spread("tanks to the nearest start", Nth(tank, 0), Neighbours);
        Spread("tanks to the second nearest", Nth(tank, 1), long_ ? LongNear : Neighbours);
        Spread("tanks to all others", [.. Enumerable.Range(0, _count).Select(s => Enumerable.Range(0, _count).Where(o => o != s).Average(o => tank(s, o)))], long_ ? InRows : Neighbours);
        Spread("ships to the nearest start", Nth(ship, 0), Sailing, 6);
        Spread("ships to the second nearest", Nth(ship, 1), long_ ? LongSailing : Sailing, 6);
        float near = Nth(tank, 0).Min();
        if (near is < 55 or > 135) Bad($"the nearest neighbour is {near:F0} s away", 3);
        // Forts: the way into the court.
        float[] Court(Func<Fortress, bool> which, float[][] time) => [.. Enumerable.Range(0, _count).Select(s => Land.Forts.Where(which).Min(f => Inside(f, time[s])))];
        Spread("tanks to the great fortress", Court(f => f.Great, _tank), long_ ? SmallFort : Fortress);
        Spread("hovercraft to the great fortress", Court(f => f.Great, _hover), Fortress + (long_ ? 0.12f : 0.05f));
        Spread("tanks to the nearest small fort", Court(f => !f.Great, _tank), SmallFort);
        foreach (Fortress fort in Land.Forts)
            foreach (var (gap, at, way) in fort.Holes)
            {
                // Outside each gate and each gap: a tank stands there at Ebb, and before a gap it does not at Flood.
                int outside = M.Cell(at + way * (gap ? 46 : 20));
                float ebb = _tank.Min(t => t[outside]);
                if (float.IsInfinity(ebb) && (!gap || at == fort.Weak.At)) Bad($"no way to {(gap ? "the gap" : "a gate")} of {fort.Stamp.Name}", 8);
                if (gap && !fort.Great && at == fort.Weak.At && M.Safe(outside)) Bad($"the gap of {fort.Stamp.Name} is open at every tide", 4);
            }
        // Land that each one reaches first.
        var first = new int[_count];
        for (int n = 0; n < M.Count; n += 3)
        {
            int who = -1;
            float best = float.PositiveInfinity;
            for (int s = 0; s < _count; s++) if (_tank[s][n] < best) (best, who) = (_tank[s][n], s);
            if (who >= 0 && best < 110) first[who]++;
        }
        for (int s = 0; s < _count; s++)
        {
            float part = first[s] * _count / (float)Math.Max(1, first.Sum());
            if (part < Territory.Least || part > Territory.Most) Bad($"start {s + 1} has {part:F2} of the mean land", 3 * Math.Max(Territory.Least - part, part - Territory.Most) + 1);
        }
    }

    private float Inside(Fortress fort, float[] time)
    {
        int middle = M.Cell(fort.Middle);
        float best = float.PositiveInfinity;
        for (int dz = -9; dz <= 9; dz++) for (int dx = -9; dx <= 9; dx++) best = Math.Min(best, time[middle + dz * M.Wide + dx]);
        return best;
    }

    // ---- Vents and salvage ----

    private static float Luck(int n) => Noise.Luck(n, 7, 5) * 0.10f;

    /// <summary>One place for each start, all about equally many seconds away.</summary>
    /// <param name="who">Only these starts get one.</param>
    private int[]? Own(bool[] fits, float[][] time, float wanted, float gap, float lead, float within, Func<int, int, float>? like = null, int[]? who = null)
    {
        who ??= [.. Enumerable.Range(0, _count)];
        var cand = new List<(int Cell, float Time, float Like)>[who.Length];
        Parallel.For(0, who.Length, w =>
        {
            int s = who[w];
            var list = cand[w] = [];
            for (int n = 0; n < M.Count; n++)
            {
                float t = time[s][n];
                if (!fits[n] || !(t < wanted * 1.7f) || t < wanted * 0.6f || _far[n] <= gap) continue;
                bool ahead = true;
                for (int o = 0; o < _count && ahead; o++) ahead = o == s || t < time[o][n] * lead;
                if (!ahead) continue;
                float more = like?.Invoke(s, n) ?? 0;
                if (more < 50) list.Add((n, t, more + Luck(n)));
            }
        });
        if (cand.Any(c => c.Count == 0)) return null;
        for (int k = 0; k < 60; k++)
        {
            // First the wanted time, then a little less and a little more.
            float t = wanted * (1 + 0.02f * ((k + 1) / 2) * (k % 2 == 0 ? 1 : -1));
            if (t < wanted * 0.62f) continue;
            var picks = new int[who.Length];
            bool all = true;
            for (int s = 0; s < picks.Length && all; s++)
            {
                float best = 1e9f;
                picks[s] = -1;
                foreach (var (cell, seconds, more) in cand[s])
                {
                    float off = Math.Abs(seconds - t);
                    if (off < Math.Max(t * within, 0.8f) && off / t + more < best) (best, picks[s]) = (off / t + more, cell);
                }
                all = picks[s] >= 0;
            }
            if (!all) continue;
            bool apart = true;
            for (int a = 0; a < picks.Length; a++) for (int b = 0; b < a; b++) apart &= M.Apart(picks[a], picks[b]) > gap;
            if (!apart) continue;
            Take(picks);
            return picks;
        }
        return null;
    }

    private string[] Names(string kind) => [.. Enumerable.Range(1, _count).Select(n => $"{kind} Vent {n}")];

    private void OwnVents(string kind, bool[] fits, float[][] time, float wanted, float gap, int choices, float lead, Func<int, int, float>? like = null, float within = 0.05f)
    {
        var got = new List<int[]>();
        for (int k = 0; k < choices; k++) if (Own(fits, time, wanted * (1 + 0.22f * k), gap, lead, within, like) is { } picks) got.Add(picks);
        if (got.Count == 0) { Bad($"no own {kind} vents that are equally far", 12); return; }
        Vents.Add(new(Names(kind), [.. got]));
    }

    private int[] _low = [];

    /// <summary>How badly a place suits a start as the crow flies, for that is how computers and people judge: it lies on his side, and for everybody about equally far.</summary>
    private float Crow(int s, int n, float wanted)
    {
        int own = M.Apart(n, Homes[s]);
        for (int o = 0; o < _count; o++) if (o != s && own * 1.06f > M.Apart(n, Homes[o])) return 99;
        return Math.Abs(own - wanted) / 400;
    }

    /// <summary>Whether there is room for salvage beside a low vent.</summary>
    private bool Beside(int s, int n)
    {
        for (int k = 0; k < 48; k++)
        {
            float off = 42 + 10 * (k % 3), a = k * (Exact.Pi / 24);
            int at = n + Exact.Floor(off / 2 * Exact.Sin(a)) * M.Wide + Exact.Floor(off / 2 * Exact.Cos(a));
            if ((uint)at < (uint)M.Count && _smallFits[at] && _tank[s][at] is > 28 and < 56 && Crow(s, at, 170) < 50) return true;
        }
        return false;
    }

    private void LayVents()
    {
        bool rows = _count == 8 && Land.Plan.Open != null;
        // Where two harbours look at each other across one water nobody has a sea of his own: then each has one that both reach at once.
        int seas = Wrong.Count;
        float clean = Miss;
        if (Land.Plan.Open is { Band: true }) SharedSea();
        else OwnVents("Sea", _seaFits, _ship, Land.Plan.Inward ? 13 : 16, 44, 2, 0.8f);
        foreach (float seconds in (float[])[28, 38]) if (rows && Wrong.Count > seas) { Wrong.RemoveAt(seas); Miss = clean; SharedSea(0.25f, seconds, 2.5f); }
        void SharedSea(float within = 0.12f, float wanted = 21, float lead = 1.7f) => OwnVents("Sea", _seaFits, _ship, wanted, 44, 1, lead, (s, n) => 0.3f * _ship[s][n] / Enumerable.Range(0, _count).Where(o => o != s).Min(o => _ship[o][n]), within);
        // On small islands there is no room for them on dry land. Then everybody gets a second one on the flats.
        int had = Wrong.Count;
        float missed = Miss;
        OwnVents("Field", _fieldFits, _tank, 27, 40, 2, 0.90f);
        if (Wrong.Count > had) { Wrong.RemoveAt(had); Miss = missed; OwnVents("Field", _flatFits, _tank, 27, 40, 2, 0.90f); }
        // The low ones count in a race: tanks have to be there equally soon also while the sea rises, and ships at Flood.
        float wet = 1.12f; // how much longer the way may be while the sea rises
        float ships(int s, int n) => float.IsInfinity(_ship[s][n]) || _rising[s][n] > wet * _tank[s][n] + 1 ? 99 : (rows && !Beside(s, n) ? 0.4f : 0) + 0.002f * _ship[s][n] + (wet > 1.5f ? Math.Min(Crow(s, n, 185), 1) : Crow(s, n, 185));
        int before = Vents.Count;
        (had, missed) = (Wrong.Count, Miss);
        // Where the shore is far for everybody they lie further out, and between many arms of water ships may be a little less even.
        foreach ((float seconds, float lead) in ((float, float)[])[(42, 0.92f), (58, 0.94f), (34, 0.94f), (72, 0.96f), (46, 1.10f), (60, 1.15f), (52, 1.20f)])
        {
            bool last = lead > 1.12f;
            if (last && !rows) break;
            if (lead > 1.18f) wet = 2; // from island to island the way itself goes under
            OwnVents("Mud", _flatFits, _tank, seconds, 42, 1, lead, ships, last ? 0.14f : rows ? 0.09f : 0.05f);
            if (Wrong.Count == had) break;
            if (lead < (rows ? 1.18f : 1)) { Wrong.RemoveAt(had); Miss = missed; }
        }
        if (Vents.Count > before) _low = Vents[^1].Places[0];

        // The first field of salvage lies in sight of the low vent, and the home vent on that side of the base: what the first hovercraft sees on its way decides who is rich after three minutes.
        // Where eight live there is less room for eight such places at once, so there it may lie a little further off, or above the flats.
        int[]? InSight(bool[] fits, int most, float lead, float within) => Own(fits, _tank, 38, 24, lead, within, (s, n) => M.Apart(n, _low[s]) is var off && (off > most || off < 34) ? 99 : Crow(s, n, 170));
        int[]? first = _low.Length == 0 ? null : InSight(_smallFits, 76, 0.94f, 0.12f) ?? (_count == 8 ? InSight(_smallFits, 110, 0.97f, 0.16f) ?? InSight(_nearFits, 110, 0.97f, 0.20f) ?? InSight(_nearFits, 150, 1.02f, 0.20f) : null);
        if (first != null) Salvage.Add(new([], [first]));
        else if (_low.Length > 0) Bad("no salvage in sight of the low vents", 6);
        OwnVents("Home", _homeFits, _tank, 9.5f, 38, 1, 0.85f, (s, n) => Math.Max(Math.Abs(n % M.Wide - Homes[s] % M.Wide), Math.Abs(n / M.Wide - Homes[s] / M.Wide)) * 2 < 34 ? 99 : _low.Length == 0 ? 0 : M.Apart(n, _low[s]) / 300f);
        // The order of the list is that of the maps made by hand.
        if (Vents.Count > 0 && Vents[^1].Names[0] == "Home Vent 1") { Vents.Insert(0, Vents[^1]); Vents.RemoveAt(Vents.Count - 1); }

        // Those that belong to nobody: between each two neighbours, and in the forts.
        string[] names = ["Valley Vent", "Headland Vent", "Quarry Vent", "Marsh Vent", "Old Shore Vent", "Fell Vent", "Farm Vent", "Narrow Sound Vent"];
        // Who is asked first gets the best ground, so it is somebody else on each coast.
        int turn = Land.Plan.Number % _count;
        for (int go = 0; go < _count; go++)
        {
            int q = (go + turn) % _count, a = q, b = (q + 1) % _count, best = -1;
            float good = 1e9f;
            // Where hills and water leave no place that both reach at once, the next best one.
            for (int loose = 0; loose < 3 && best < 0; loose++)
                for (int n = 0; n < M.Count; n++)
                {
                    if (!_fieldFits[n] && !_flatFits[n] || _far[n] <= 36) continue;
                    float late = Math.Max(_tank[a][n], _tank[b][n]), early = Math.Min(_tank[a][n], _tank[b][n]);
                    if (float.IsInfinity(late) || !(late < early * (1.10f + 0.08f * loose)) || late > 120 + 20 * loose) continue;
                    bool ours = true;
                    for (int o = 0; o < _count && ours; o++) ours = o == a || o == b || _tank[o][n] > late;
                    float cost = Math.Abs(late - 52) + 1.5f * (late - early) + 20 * Luck(n);
                    if (ours && cost < good) (good, best) = (cost, n);
                }
            if (best < 0) continue; // somewhere else then: what counts is what each one can hope for in the end
            Take([best]);
            Vents.Add(new([names[q]], [[best]]));
        }
        foreach (Fortress fort in Land.Forts)
        {
            int middle = M.Cell(fort.Middle), best = -1, near = 40;
            for (int dz = -16; dz <= 16; dz++) for (int dx = -16; dx <= 16; dx++) { int n = middle + dz * M.Wide + dx, off = M.Apart(n, middle); if (_yardFits[n] && off < near && !float.IsInfinity(_tank[0][n])) (near, best) = (off, n); }
            if (best < 0) { if (fort.Great) Bad($"no vent in {fort.Stamp.Name}", 3); continue; } // some batteries are too narrow
            Take([best]);
            bool other = fort.Great && Vents.Any(v => v.Names[0] == "Citadel Vent");
            Vents.Add(new([other ? "Fortress Vent" : fort.Great ? "Citadel Vent" : fort.Stamp.Name.Contains("-tower-") ? "Tower Vent" : fort.Stamp.Name.Contains("-battery-") ? "Battery Vent" : fort.Stamp.Name.Contains("-ruin-") ? "Ruin Vent" : "Fort Vent"], [[best]]));
        }

        // Then two more fields on the same beach, and in the second round wherever there is room for them.
        float[] wanted = [46, 54, 62, 38];
        for (int go = 0; go < 2 * wanted.Length && Salvage.Count < (go < wanted.Length ? 3 : 2); go++)
        {
            int k = go % wanted.Length, most = go >= wanted.Length ? 420 : k < 2 ? 175 : 260;
            if (Own(_smallFits, _tank, wanted[k], 24, go < wanted.Length ? 0.92f : 0.96f, 0.07f, (s, n) => _low.Length > 0 && M.Apart(n, _low[s]) is var off && (off > most || off < 34) ? 99 : Crow(s, n, 200)) is { } picks) Salvage.Add(new([], [picks]));
        }
        if (Salvage.Count < 2) Bad($"{Salvage.Count} own fields of salvage", 8);
        // On a long coast those in the middle have neighbours on both sides and are attacked from both. They get two fields more, close to home, or they win half as often as the others.
        if (rows)
            foreach (float seconds in (float[])[24, 32])
                if (Own(_nearFits, _tank, seconds, 24, 0.9f, 0.25f, null, [1, 2, 5, 6]) is { } more) Salvage.Add(new([], [more]));
        // And what is worth going out for: fields far out on the flats that two neighbours reach equally soon.
        var found = Enumerable.Range(0, _count).Select(_ => new List<int[]>()).ToArray();
        for (int go = 0; go < 2 * _count; go++)
        {
            // First one for each two neighbours, then the second ones the other way round.
            int q = ((go < _count ? go : 2 * _count - 1 - go) + turn) % _count, a = q, b = (q + 1) % _count, best = -1;
            float good = 1e9f;
            for (int n = 0; n < M.Count; n++)
            {
                if (!_smallFits[n] || _far[n] <= 28) continue;
                float late = Math.Max(_tank[a][n], _tank[b][n]), early = Math.Min(_tank[a][n], _tank[b][n]), cost = Math.Abs(late - 66) + (late - early) + 30 * Luck(n);
                if (cost < good) (good, best) = (cost, n);
            }
            if (best < 0) continue;
            Take([best]);
            found[q].Add([best]);
        }
        foreach (var fields in found) if (fields.Count > 0) Salvage.Add(new([], [.. fields]));
    }

    /// <summary>What each start can hope for of the vents that belong to nobody.</summary>
    private void Shares()
    {
        bool long_ = Land.Plan.Open != null && _count == 8;
        int[] open = [.. Vents.Where(v => v.Names.Length == 1).Select(v => v.Places[0][0])];
        if (open.Length == 0) return;
        Spread("tanks to the nearest vent of nobody", [.. Enumerable.Range(0, _count).Select(s => open.Min(n => _tank[s][n]))], long_ ? LongNear : Contested, OwnSlack);
        var part = new float[_count];
        foreach (int n in open)
        {
            float first = _tank.Min(t => t[n]), all = 0;
            float Weight(int s) { float late = (_tank[s][n] - first) / 12; return float.IsInfinity(late) ? 0 : 1 / (1 + late + late * late); }
            for (int s = 0; s < _count; s++) all += Weight(s);
            for (int s = 0; s < _count; s++) part[s] += Weight(s) / all;
        }
        // The ends of a long coast have a neighbour less, and so they are strong with fewer vents too.
        float most = long_ ? 2 : 1.7f, least = part.Select((p, s) => long_ && s is (0 or 3 or 4 or 7) ? 1.4f * p : p).Min();
        if (part.Max() > most * least) Bad($"vents of nobody within reach: {string.Join(" ", part.Select(p => $"{p:F1}"))}", 2 * (part.Max() / least - most) + 0.5f);
    }
}
