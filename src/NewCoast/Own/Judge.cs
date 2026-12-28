using static TidebreakWars.NewCoast.Measure;

namespace TidebreakWars.NewCoast;

/// <summary>What is wrong with a drawn coast.</summary>
public enum Fault : byte
{
    /// <summary>Tanks never get from here to there, at no tide. The two places are the ends of the gap.</summary>
    NoWay,
    /// <summary>The ships of this start never leave their harbour.</summary>
    NoSea,
    /// <summary>This start has an enemy much nearer than others have.</summary>
    Close,
    /// <summary>This start is much further from everything than others, or has much less land.</summary>
    Poor,
}

/// <summary>A fault with the place of it in m. Start is the number in the list of start places, from 0 on.</summary>
public readonly record struct Mark(Fault Fault, int Start, float X, float Z, float ToX, float ToZ);

/// <summary>
/// Looks at a drawn coast as the judge of the new coasts does, with the same measures. But it throws nothing away: it lays vents and salvage as evenly as the land allows, says what is
/// unfair and what nobody can reach, and knows how to put it right.
/// </summary>
internal sealed class Judge
{
    /// <summary>What a group of vents is called. The names are those of the other maps, so there are words for them in every language. The last one is salvage.</summary>
    public static readonly string[] Names = ["Home", "Field", "Mud", "Sea", "Valley", "Headland", "Quarry", "Sedge", "Old Shore", "Fell", "Farm", "Narrow Sound", "Citadel", "Fortress", "Fort", "Salvage"];
    private const int MostVents = 48; // as the rules have it: MapFile.MostVents
    public const int Home = 0, Field = 1, Mud = 2, SeaVent = 3, Between = 4, Citadel = 12, OtherGreat = 13, SmallFort = 14, Salvage = 15;

    public readonly Raise Land;
    public readonly Layout Layout;
    public readonly Measure M;
    public readonly int[] Homes, Seas, Harbours, Fronts;
    /// <summary>Kind and cells: one for each start, or one alone.</summary>
    public readonly List<(int Kind, int[] Cells)> Groups = [];
    public readonly List<Mark> Marks = [];
    /// <summary>Somebody is shut in for good: nothing that drives gets to him, not even over water.</summary>
    public bool Shut => Enumerable.Range(1, _count - 1).Any(s => float.IsInfinity(_hover[0][Homes[s]]) && float.IsInfinity(_tank[0][Homes[s]]));
    /// <summary>How uneven it is, all together, for whoever compares two drawings.</summary>
    public float Miss { get; private set; }

    private readonly int _count;
    private readonly float[][] _tank, _rising, _ship, _ebbShip, _hover;
    private readonly int[][] _trail;
    private readonly float[] _far;
    private readonly bool[] _free, _seaFits, _fieldFits, _flatFits, _smallFits, _nearFits, _homeFits, _yardFits;

    public Judge(Raise land)
    {
        (Land, Layout) = (land, land.Plan.Drawn!);
        M = new Measure(land);
        land.Plan.Pause();
        _count = land.Plan.Places;
        bool[] lanes = M.Whole(M.Deep, 8), yards = M.Whole(M.Deep, 15), command = M.Whole(n => M.Level[n] && M.Safe(n) && M.Ground[n] > 3000 && M.Kind[n] != Soil.Ice, 13);
        Homes = [.. Enumerable.Range(0, _count).Select(s => Nearest(command, M.Cell(Layout.Bases[s]), 60) ?? M.Cell(Layout.Bases[s]))];
        Harbours = [.. Enumerable.Range(0, _count).Select(s => Nearest(yards, M.Cell(Layout.Harbour(s)), 40) ?? Nearest(lanes, M.Cell(Layout.Harbour(s)), 60) ?? M.Cell(Layout.Harbour(s)))];
        Seas = [.. Enumerable.Range(0, _count).Select(s => Nearest(lanes, M.Cell(Layout.Sea(s)), 90) ?? Harbours[s])];
        Fronts = [.. Homes];
        (_tank, _rising, _ship, _ebbShip, _hover, _trail) = (new float[_count][], new float[_count][], new float[_count][], new float[_count][], new float[_count][], new int[_count][]);
        foreach ((int mover, int phase) in ((int, int)[])[(Tank, Ebb), (Tank, Rising), (Ship, High), (Ship, Ebb), (Hover, High)]) M.Costs(mover, phase);
        Parallel.For(0, _count * 5, k =>
        {
            int s = k / 5;
            static float[] Times(int[] ticks) { var t = new float[ticks.Length]; for (int n = 0; n < t.Length; n++) t[n] = Seconds(ticks[n]); return t; }
            switch (k % 5)
            {
                case 0: _trail[s] = new int[M.Count]; _tank[s] = Times(M.Drive(Tank, Ebb, Homes[s], _trail[s])); break;
                case 1: _rising[s] = Times(M.Drive(Tank, Rising, Homes[s])); break;
                case 2: _ship[s] = Times(M.Drive(Ship, High, Seas[s])); break;
                case 3: _ebbShip[s] = Times(M.Drive(Ship, Ebb, Harbours[s])); break;
                default: _hover[s] = Times(M.Drive(Hover, High, Homes[s])); break;
            }
        });
        land.Plan.Pause();

        Grid g = land.G;
        int At(int n) => (n / M.Wide + Grid.Edge) * g.Wide + n % M.Wide + Grid.Edge;
        static bool Tall(Soil k) => k is Soil.Forest or Soil.Jungle or Soil.Grove or Soil.Mangrove or Soil.Reeds or Soil.Hedge or Soil.Block or Soil.House or Soil.Wall or Soil.Quicksand;
        bool[] calm = M.Whole(n => !M.Slope[n], 9);
        // Not at the edge of the map, where nobody builds.
        bool Inside(int n) => n % M.Wide is var c && n / M.Wide is var r && c > 9 && r > 9 && c < M.Wide - 10 && r < M.High_ - 10;
        _free = new bool[M.Count];
        for (int n = 0; n < M.Count; n++) _free[n] = M.Level[n] && !M.Deck[n] && !Tall(M.Kind[n]) && M.Kind[n] != Soil.Ice && calm[n] && Inside(n);
        bool Flat(int n) => _free[n] && M.Ground[n] is > 150 and < 1600 && land.Level[At(n)] < 0.02f && land.Basin[At(n)] < 0.05f;
        _seaFits = M.Whole(n => M.Deep(n) && land.Basin[At(n)] < 0.05f && Inside(n), 17);
        _fieldFits = M.Whole(n => _free[n] && M.Safe(n) && M.Ground[n] > 3000 && land.Base[At(n)] < -3 && land.Level[At(n)] < 0.02f, 13);
        _flatFits = M.Whole(Flat, 11);
        _smallFits = M.Whole(Flat, 5);
        _nearFits = M.Whole(n => _free[n] && M.Ground[n] > 150 && land.Base[At(n)] < -3 && land.Level[At(n)] < 0.02f, 7);
        _homeFits = M.Whole(n => _free[n] && M.Safe(n) && land.Base[At(n)] > 5, 11);
        _yardFits = M.Whole(n => _free[n] && land.Court[At(n)], 11);
        _far = new float[M.Count];
        Array.Fill(_far, 9999);

        FindFronts();
        Take([.. Homes, .. Harbours, .. Fronts]);
        if (land.Plan.Drawn!.Drawing.Vents is { } own) LayOwn(own); else LayAll();
        land.Plan.Pause();
        Look();
    }

    /// <summary>The nearest cell that is good, at most so many m away.</summary>
    private int? Nearest(bool[] good, int from, float most)
    {
        int best = -1, least = int.MaxValue, reach = (int)(most / 2), c = from % M.Wide, r = from / M.Wide;
        for (int rr = Math.Max(0, r - reach); rr <= Math.Min(M.High_ - 1, r + reach); rr++)
            for (int cc = Math.Max(0, c - reach); cc <= Math.Min(M.Wide - 1, c + reach); cc++)
                if (good[rr * M.Wide + cc] && (rr - r) * (rr - r) + (cc - c) * (cc - c) is var off && off < least) (least, best) = (off, rr * M.Wide + cc);
        return best < 0 ? null : best;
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

    /// <summary>The front of each base goes where a turret sees every way in.</summary>
    private void FindFronts()
    {
        bool[] turret = M.Whole(n => _free[n] && M.Safe(n) && M.Ground[n] > 3000, 3);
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
            // Nobody can come by land: then where a ramp begins.
            if (trails.Count == 0) trails.Add([M.Cell(Layout.Ramps[2 * s][1])]);
            float best = 1e9f;
            for (int dz = -46; dz <= 46; dz++)
                for (int dx = -46; dx <= 46; dx++)
                {
                    int n = home + dz * M.Wide + dx, off = Root(4L * (dx * dx + dz * dz));
                    if (off is < 48 or > 92 || (uint)n >= (uint)M.Count || !turret[n] || M.Apart(n, Harbours[s]) < 44) continue;
                    float most = 0;
                    foreach (var trail in trails) { int least = int.MaxValue; foreach (int cell in trail) least = Math.Min(least, M.Apart(cell, n)); most = Math.Max(most, least); }
                    float cost = Math.Max(most, 40) - 0.3f * Math.Min(off, 64);
                    if (cost < best) (best, Fronts[s]) = (cost, n);
                }
        });
    }

    // ---- Vents and salvage ----

    private float Rough(int n) => Noise.Luck(n, 7, 5 + Layout.Drawing.Luck) * 0.10f;

    /// <summary>One place for each start, all as equally many seconds away as the land allows.</summary>
    /// <param name="lead">Nobody else may be there sooner than this part of his time.</param>
    /// <param name="most">So far from the wanted time it may be, as a part of it.</param>
    private int[]? Own(bool[] fits, float[][] time, float wanted, float gap, float lead, float most, Func<int, int, float>? like = null)
    {
        var cand = new List<(int Cell, float Time, float Like)>[_count];
        Parallel.For(0, _count, s =>
        {
            var list = cand[s] = [];
            for (int n = 0; n < M.Count; n++)
            {
                float t = time[s][n];
                if (!fits[n] || !(t < wanted * (1 + 2 * most)) || t < wanted * (1 - most) || _far[n] <= gap) continue;
                bool ahead = true;
                for (int o = 0; o < _count && ahead; o++) ahead = o == s || t < time[o][n] * lead;
                if (ahead && (like?.Invoke(s, n) ?? 0) is var more && more < 50) list.Add((n, t, more + Rough(n)));
            }
        });
        if (cand.Any(c => c.Count == 0)) return null;
        int[]? found = null;
        float least = 1e9f;
        for (int k = 0; k < 40; k++)
        {
            // First the wanted time, then a little less and a little more. What counts is that it is the same for all.
            float t = wanted * (1 + 0.04f * ((k + 1) / 2) * (k % 2 == 0 ? 1 : -1)), worst = 0, sum = 0;
            if (t < wanted * (1 - most) || t > wanted * (1 + 2 * most)) continue;
            var picks = new int[_count];
            for (int s = 0; s < _count; s++)
            {
                float best = 1e9f, off = 0;
                foreach (var (cell, seconds, more) in cand[s])
                {
                    float apart = Math.Abs(seconds - t) / t;
                    if (3 * apart + more >= best) continue;
                    bool clear = true;
                    for (int o = 0; o < s && clear; o++) clear = M.Apart(cell, picks[o]) > gap;
                    if (clear) (best, off, picks[s]) = (3 * apart + more, apart, cell);
                }
                if (best >= 1e9f) { worst = 1e9f; break; }
                (worst, sum) = (Math.Max(worst, off), sum + best);
            }
            float cost = 6 * Math.Max(0, worst - 0.03f) + sum / _count + 0.4f * Math.Abs(t - wanted) / wanted;
            if (cost < least) (least, found) = (cost, picks);
        }
        if (found != null) Take(found);
        return found;
    }

    /// <summary>It lies on the side of its start, as the crow flies.</summary>
    private float Crow(int s, int n, float wanted)
    {
        int own = M.Apart(n, Homes[s]);
        for (int o = 0; o < _count; o++) if (o != s && own > M.Apart(n, Homes[o])) return 99;
        return Math.Abs(own - wanted) / 400;
    }

    private bool Lay(int kind, bool[] fits, float[][] time, float wanted, float gap, float lead, float most, Func<int, int, float>? like = null)
    {
        if (Own(fits, time, wanted, gap, lead, most, like) is not { } picks) return false;
        Groups.Add((kind, picks));
        return true;
    }

    private void LayAll()
    {
        // The low ones first: everybody races to them, so they are the hardest to lay evenly.
        float Even(int s, int n) => 0.5f * Math.Clamp(_rising[s][n] / Math.Max(1, _tank[s][n]) - 1.1f, 0, 1) + Crow(s, n, 185);
        bool low = Lay(Mud, _flatFits, _tank, 42, 42, 0.92f, 0.45f, Even) || Lay(Mud, _flatFits, _tank, 52, 42, 1.05f, 0.7f, Even) || Lay(Mud, _nearFits, _tank, 42, 42, 1.0f, 0.6f);
        int[] mud = low ? Groups[^1].Cells : [];
        if (!Lay(SeaVent, _seaFits, _ship, 16, 44, 0.9f, 0.6f)) Lay(SeaVent, _seaFits, _ship, 26, 44, 1.6f, 0.8f);
        float Sight(int s, int n) => mud.Length == 0 ? 0 : M.Apart(n, mud[s]) is var off && (off is < 34 or > 170) ? 99 : off / 400f + Crow(s, n, 170);
        if (!Lay(Salvage, _smallFits, _tank, 38, 24, 0.94f, 0.3f, Sight)) Lay(Salvage, _nearFits, _tank, 38, 24, 1.05f, 0.5f);
        Lay(Home, _homeFits, _tank, 9.5f, 38, 0.85f, 0.4f, (s, n) => Math.Max(Math.Abs(n % M.Wide - Homes[s] % M.Wide), Math.Abs(n / M.Wide - Homes[s] / M.Wide)) * 2 < 34 ? 99 : mud.Length == 0 ? 0 : M.Apart(n, mud[s]) / 300f);
        if (!Lay(Field, _fieldFits, _tank, 27, 40, 0.90f, 0.4f)) Lay(Field, _nearFits, _tank, 30, 40, 1.0f, 0.5f);

        // Those that belong to nobody: between each two neighbours, and in the forts.
        int turn = Layout.Drawing.Luck % _count;
        for (int go = 0; go < _count; go++)
        {
            int q = (go + turn) % _count, a = q, b = (q + 1) % _count, best = -1;
            float good = 1e9f;
            for (int loose = 0; loose < 3 && best < 0; loose++)
                for (int n = 0; n < M.Count; n++)
                {
                    if (!_fieldFits[n] && !_flatFits[n] || _far[n] <= 40) continue;
                    float late = Math.Max(_tank[a][n], _tank[b][n]), early = Math.Min(_tank[a][n], _tank[b][n]);
                    if (float.IsInfinity(late) || !(late < early * (1.10f + 0.10f * loose)) || late > 120 + 30 * loose) continue;
                    bool ours = true;
                    for (int o = 0; o < _count && ours; o++) ours = o == a || o == b || _tank[o][n] > late;
                    float cost = Math.Abs(late - 52) + 1.5f * (late - early) + 20 * Rough(n);
                    if (ours && cost < good) (good, best) = (cost, n);
                }
            if (best < 0) continue;
            Take([best]);
            Groups.Add((Between + q, [best]));
        }
        bool great = false;
        foreach (Fortress fort in Land.Forts)
        {
            int middle = M.Cell(fort.Middle), best = -1, near = 40;
            for (int dz = -16; dz <= 16; dz++) for (int dx = -16; dx <= 16; dx++) { int n = middle + dz * M.Wide + dx; if ((uint)n < (uint)M.Count && _yardFits[n] && M.Apart(n, middle) is var off && off < near && _hover.Any(t => !float.IsInfinity(t[n]))) (near, best) = (off, n); }
            if (best < 0) continue;
            Take([best]);
            Groups.Add((!fort.Great ? SmallFort : great ? OtherGreat : Citadel, [best]));
            great |= fort.Great;
        }
        foreach ((float wanted, float lead) in ((float, float)[])[(50, 0.94f), (60, 0.98f), (30, 0.98f)])
            if (Groups.Count(k => k.Kind == Salvage) < 3) Lay(Salvage, _nearFits, _tank, wanted, 26, lead, 0.35f, (s, n) => Crow(s, n, 200));
        // And what is worth going out for: fields that two neighbours reach equally soon.
        for (int go = 0; go < 2 * _count; go++)
        {
            int q = ((go < _count ? go : 2 * _count - 1 - go) + turn) % _count, a = q, b = (q + 1) % _count, best = -1;
            float good = 1e8f;
            for (int n = 0; n < M.Count; n++)
            {
                if (!_smallFits[n] && !_nearFits[n] || _far[n] <= 30) continue;
                float late = Math.Max(_tank[a][n], _tank[b][n]), early = Math.Min(_tank[a][n], _tank[b][n]), cost = Math.Abs(late - 66) + (late - early) + 30 * Rough(n) + (_smallFits[n] ? 0 : 12);
                if (cost < good) (good, best) = (cost, n);
            }
            if (best < 0) continue;
            Take([best]);
            Groups.Add((Salvage, [best]));
        }
    }

    /// <summary>The player has moved some. Each goes where he wants it, or to the nearest place where it can stand.</summary>
    private void LayOwn(IReadOnlyList<Veins> own)
    {
        foreach (Veins group in own)
        {
            bool[] fits = group.Kind == SeaVent ? _seaFits : group.Kind == Salvage ? M.Whole(n => _free[n] && M.Ground[n] > 150, 5) : M.Whole(n => _free[n] && M.Ground[n] > 150, 11);
            if (group.At.Length != 1 && group.At.Length != _count) continue; // drawn for other starts
            var cells = new List<int>();
            foreach (Peg spot in group.At)
            {
                int from = M.Cell(new P(spot.X * Peg.Step, spot.Y * Peg.Step));
                int? at = null;
                foreach (float reach in (float[])[60, 300, 1500]) if (at == null) at = Nearest(Clear(fits, group.Kind == Salvage ? 22 : 34), from, reach);
                if (at is not { } cell) break;
                cells.Add(cell);
                Take([cell]);
            }
            if (cells.Count == group.At.Length && (group.Kind == Salvage || Groups.Where(g => g.Kind != Salvage).Sum(g => g.Cells.Length) + cells.Count <= MostVents)) Groups.Add((group.Kind, [.. cells]));
        }
        // They were laid for other starts: then the game lays them anew.
        if (Groups.All(g => g.Kind == Salvage)) { Groups.Clear(); LayAll(); }
        bool[] Clear(bool[] fits, float gap) { var clear = new bool[fits.Length]; for (int n = 0; n < clear.Length; n++) clear[n] = fits[n] && _far[n] > gap; return clear; }
    }

    // ---- What is wrong ----

    private void Look()
    {
        P Place(int n) => new(n % M.Wide * 2 + 1, n / M.Wide * 2 + 1);
        void Add(Fault fault, int s, P at, P to, float how) { Marks.Add(new(fault, s, at.X, at.Z, to.X, to.Z)); Miss += how; }
        // Who gets to whom. The first of each group speaks for it.
        int[] part = [.. Enumerable.Range(0, _count).Select(s => Enumerable.Range(0, s + 1).First(o => o == s || !float.IsInfinity(_tank[o][Homes[s]])))];
        foreach (int s in part.Distinct().Skip(1))
        {
            var (from, to) = Gap(part[0], s);
            Add(Fault.NoWay, s, Place(from), Place(to), 100);
        }
        int[] water = [.. Enumerable.Range(0, _count).Select(Water)];
        // Where nobody has a sea it is the same for all.
        for (int s = 0; s < _count; s++)
            if (water[s] < 12_000 && water.Max() > 3 * water[s]) Add(Fault.NoSea, s, Place(Harbours[s]), Place(Harbours[s]), 60);

        float[] nearest = [.. Enumerable.Range(0, _count).Select(s => Others(s).Min())], mean = [.. Enumerable.Range(0, _count).Select(s => Others(s).Average())];
        float[] land = new float[_count];
        for (int n = 0; n < M.Count; n += 3)
        {
            int who = -1;
            float best = 110;
            for (int s = 0; s < _count; s++) if (_tank[s][n] < best) (best, who) = (_tank[s][n], s);
            if (who >= 0) land[who]++;
        }
        float all = Math.Max(1, land.Sum() / _count);
        float middle = nearest.Order().ElementAt(_count / 2), away = mean.Order().ElementAt(_count / 2);
        for (int s = 0; s < _count; s++)
        {
            P home = Place(Homes[s]);
            float share = land[s] / all;
            // The limits are wider than those of a new coast: a player may want it a little wild.
            if (nearest[s] < 40 || nearest[s] < 0.68f * middle) Add(Fault.Close, s, home, home, 10 * Math.Max(40 / nearest[s], middle / nearest[s]) - 10);
            else if (share < 0.55f || mean[s] > 1.5f * away) Add(Fault.Poor, s, home, home, 8 * Math.Max(0.55f - share, 0) + 5 * Math.Max(0, mean[s] / away - 1.5f) + 2);
        }
        // Where nobody drives, the hovercraft say how far it is.
        IEnumerable<float> Others(int s) => Enumerable.Range(0, _count).Where(o => o != s).Select(o => float.IsInfinity(_tank[s][Homes[o]]) ? float.IsInfinity(_hover[s][Homes[o]]) ? 240 : _hover[s][Homes[o]] * 1.6f : _tank[s][Homes[o]]);
    }

    /// <summary>How many cells ships from here reach at some time. A pond has about 2000. That the low water shuts a fleet in is a part of the game.</summary>
    private int Water(int s) { int water = 0; for (int n = 0; n < M.Count; n++) if (!float.IsInfinity(_ebbShip[s][n]) || !float.IsInfinity(_ship[s][n])) water++; return water; }

    /// <summary>The two nearest cells of two starts that tanks do not get between.</summary>
    private (int, int) Gap(int one, int other)
    {
        // Each square of 16 m that a start reaches, and then the nearest two.
        List<int> Reach(int s) { var all = new List<int>(); for (int r = 4; r < M.High_; r += 8) for (int c = 4; c < M.Wide; c += 8) if (!float.IsInfinity(_tank[s][r * M.Wide + c])) all.Add(r * M.Wide + c); all.Add(Homes[s]); return all; }
        List<int> a = Reach(one), b = Reach(other);
        (int, int) best = (Homes[one], Homes[other]);
        long least = long.MaxValue;
        foreach (int n in a)
            foreach (int m in b) { long dx = n % M.Wide - m % M.Wide, dz = n / M.Wide - m / M.Wide, d = dx * dx + dz * dz; if (d < least) (least, best) = (d, (n, m)); }
        return best;
    }

    // ---- Putting it right ----

    /// <summary>The drawing with what is wrong put right as far as this look at it can say: ways through water and hills, water for shut harbours, starts moved. The strokes stand at the end, like any others.</summary>
    /// <param name="round">Which look this is. What did not help the first time is tried another way: harbours without a sea get water, or their starts move to it.</param>
    public Drawing Repaired(int round)
    {
        Drawing d = Layout.Drawing;
        var more = new List<Stroke>();
        foreach (Mark mark in Marks.Where(m => m.Fault == Fault.NoWay)) more.AddRange(Way(mark.Start));
        if (more.Count > 0 || round % 2 == (d.Starts == null ? 1 : 0)) foreach (Mark mark in Marks.Where(m => m.Fault == Fault.NoSea)) if (Ditch(mark.Start) is { } ditch) more.Add(ditch);
        // Moving a little did not help: then the places that he has chosen go, and the game looks for others on the whole coast.
        if (round == 2 && more.Count == 0 && d.Starts != null) return d with { Starts = null, Vents = null };
        // No better place for a start: then it gets land around it, all around or only on the side of the middle.
        if (more.Count == 0 && round > 2 && Marks.All(m => m.Fault is Fault.Poor or Fault.Close)) more.AddRange(Marks.Where(m => m.Fault == Fault.Poor).Select(m => Room(m.Start, round % 2 == 0)));
        if (more.Count > 0) d = d with { Strokes = [.. d.Strokes, .. more], Starts = Kept() };
        // Better places only when everybody can get everywhere: before that nobody knows how far it is.
        else if (Marks.Count > 0) d = d with { Starts = Better() };
        return d;
    }

    private Peg[] Kept() => [.. Layout.Bases.Select(b => Peg.At(b.X, b.Z))];

    /// <summary>From one group of starts to another: a ford through deep water, a pass through hills.</summary>
    private IEnumerable<Stroke> Way(int to)
    {
        int wide = Layout.Wide, high = Layout.High;
        const int cells = Layout.Square / 2;
        // Whether a tank of either side gets through this square now.
        var open = new bool[wide * high];
        for (int n = 0; n < open.Length; n++)
        {
            int some = 0;
            for (int k = 0; k < cells * cells; k += 3) { int at = (n / wide * cells + k / cells) * M.Wide + n % wide * cells + k % cells; if (_tank.Any(t => !float.IsInfinity(t[at]))) some++; }
            open[n] = some > cells * cells / 6;
        }
        int At(P p) => Math.Clamp(Exact.Floor(p.Z / Layout.Square), 0, high - 1) * wide + Math.Clamp(Exact.Floor(p.X / Layout.Square), 0, wide - 1);
        int from = At(Layout.Bases[to]);
        int[] ends = [.. Enumerable.Range(0, _count).Where(o => float.IsInfinity(_tank[to][Homes[o]])).Select(o => At(Layout.Bases[o]))];
        var (cost, before) = Layout.Ways([from], n => Layout.Kind[n] == Brush.Cliff && !open[n] ? 5 : open[n] ? 0.2f : 3);
        int end = ends.MinBy(n => cost[n]);
        var way = new List<int>();
        for (int n = end; n >= 0; n = before[n]) way.Add(n);
        for (int k = 0; k < way.Count; k++)
        {
            if (open[way[k]]) continue;
            int first = k;
            while (k + 1 < way.Count && !open[way[k + 1]]) k++;
            // A little into the open ground on both sides.
            int[] piece = [.. way[Math.Max(0, first - 2)..Math.Min(way.Count, k + 3)]];
            Peg[] line = [.. piece.Where((_, i) => i % 3 == 0 || i == piece.Length - 1).Select(n => new Peg((n % wide * Layout.Square + 8) / Peg.Step, (n / wide * Layout.Square + 8) / Peg.Step))];
            bool wet = piece.Count(n => Layout.Kind[n] is Brush.Sea or Brush.Ford or Brush.Flats) * 2 > piece.Length;
            // Through hills a pass of plain ground; through water first flats at the banks, where the brush finds no deep water, and the ford between them.
            if (piece.Any(n => Layout.Kind[n] == Brush.Cliff)) yield return new Stroke(Brush.Land, 2, Fair.None, line);
            if (wet) yield return new Stroke(Brush.Ford, 2, Fair.None, line);
        }
    }

    private Stroke Room(int s, bool all)
    {
        P at = Layout.Bases[s];
        (float x, float z) = (Layout.Drawing.WideM / 2f - at.X, Layout.Drawing.HighM / 2f - at.Z);
        float far = Exact.Sqrt(Math.Max(1, x * x + z * z));
        (x, z) = (x / far * 110, z / far * 110);
        const float slant = 0.7071f;
        (float X, float Z)[] ring = [(-z, x), ((x - z) * slant, (x + z) * slant), (x, z), ((x + z) * slant, (z - x) * slant), (z, -x), ((z - x) * slant, (-x - z) * slant), (-x, -z), ((-x - z) * slant, (x - z) * slant), (-z, x)];
        return new Stroke(Brush.Land, 5, Fair.None, [.. ring[..(all ? 9 : 5)].Select(r => new Peg(Exact.Floor(Math.Clamp(at.X + r.X, 0, Layout.Drawing.WideM) / Peg.Step), Exact.Floor(Math.Clamp(at.Z + r.Z, 0, Layout.Drawing.HighM) / Peg.Step)))]);
    }

    private Stroke? Ditch(int s)
    {
        return Layout.ToSea(s) is { } line ? new Stroke(Brush.Sea, 2, Fair.None, line) : null;
    }

    /// <summary>Other places for the starts, a few steps away, as long as each step makes the ways more alike. It asks only the drawing, so it can try hundreds.</summary>
    private Peg[] Better()
    {
        Drawing d = Layout.Drawing;
        Peg[] now = Kept();
        float Value(Peg[] starts)
        {
            for (int a = 0; a < starts.Length; a++) for (int b = 0; b < a; b++) if ((starts[a].X - starts[b].X) * (starts[a].X - starts[b].X) + (starts[a].Y - starts[b].Y) * (starts[a].Y - starts[b].Y) < 42 * 42) return 1e9f;
            var l = new Layout(d with { Starts = starts }, Layout.Paper, light: true);
            float[] near = new float[starts.Length], mean = new float[starts.Length];
            float shut = 0;
            for (int s = 0; s < starts.Length; s++)
            {
                float least = 1e9f, sum = 0;
                for (int o = 0; o < starts.Length; o++) if (o != s) { float way = l.Between(s, o); if (way > 1e8f) { way = 200; shut += 10; } least = Math.Min(least, way); sum += way; }
                (near[s], mean[s]) = (least, sum / (starts.Length - 1));
                if (!l.AtSea[s]) shut += 5;
            }
            float middle = near.Order().ElementAt(near.Length / 2), away = mean.Order().ElementAt(near.Length / 2), value = shut + 20 / near.Min();
            for (int s = 0; s < near.Length; s++) value += Math.Max(0, middle / Math.Max(1, near[s]) - 1.1f) * 3 + Math.Max(0, mean[s] / away - 1.2f) * 2 + 0.3f * Math.Abs(near[s] - middle) / middle;
            int[] land = l.Shares();
            float all = Math.Max(1, land.Sum() / (float)land.Length);
            foreach (int own in land) value += 4 * Math.Max(0, 0.72f - own / all);
            return value;
        }
        float value = Value(now);
        foreach (int far in (int[])[24, 12, 6])
            for (int round = 0; round < 3; round++)
            {
                // The one that stands worst is asked first.
                bool moved = false;
                foreach (int s in Marks.Where(m => m.Fault is not Fault.NoWay).Select(m => m.Start).Concat(Enumerable.Range(0, _count)).Distinct())
                {
                    var tries = new (float Value, Peg At)[8];
                    Peg[] here = now;
                    Parallel.For(0, 8, k =>
                    {
                        Peg at = new(here[s].X + far * ((k < 4 ? k : k + 1) % 3 - 1), here[s].Y + far * ((k < 4 ? k : k + 1) / 3 - 1));
                        bool on = at.X >= 19 && at.Y >= 19 && at.X <= d.Wide - 19 && at.Y <= d.High - 19;
                        tries[k] = (on ? Value([.. here.Select((p, n) => n == s ? at : p)]) : 1e9f, at);
                    });
                    var best = tries.MinBy(t => t.Value);
                    if (best.Value >= value - 0.01f) continue;
                    (value, now, moved) = (best.Value, [.. now.Select((p, n) => n == s ? best.At : p)], true);
                    Land.Plan.Pause();
                }
                if (!moved) break;
            }
        return now;
    }
}
