using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

/// <summary>
/// Reads a drawing before there is any land: where the bases go when nobody has said it, to which water each harbour looks, where ramps and roads run. All of it on squares of 16 m, so it
/// costs a few thousandths of a second and hundreds of ideas can be tried.
/// </summary>
internal sealed class Layout
{
    public const int Square = 16, Around = 101 /* from the middle of a base to that of its harbour, in m */;
    private const float Shut = 1e9f;
    public readonly Drawing Drawing;
    public readonly Paper Paper;
    public readonly int Wide, High;
    public readonly Brush[] Kind;
    /// <summary>What a tank needs from each square to the sea that most ships can reach, and to any water at all.</summary>
    private readonly float[] _toSea, _toWater;
    private readonly int[] _seaward, _waterward;
    public readonly Dice Dice;

    public readonly P[] Bases;
    /// <summary>For each base: the way its harbour looks, a line from there to deep water, two ramps, and whether ships get out to the main sea.</summary>
    public readonly P[] Look;
    public readonly P[][] Channels;
    public readonly P[][] Ramps;
    public readonly bool[] AtSea;
    public readonly List<P[]> Roads = [];
    public readonly List<(P At, bool Great)> Forts = [];
    public readonly List<P> Villages = [];

    /// <param name="light">Only bases, harbours and ramps: enough to say how far it is from one to another.</param>
    public Layout(Drawing drawing, Paper? paper = null, bool light = false)
    {
        (Drawing, Paper) = (drawing, paper ?? new Paper(drawing));
        const int part = Square / Paper.Cell;
        (Wide, High) = (Paper.Wide / part, Paper.High / part);
        Kind = new Brush[Wide * High];
        Span<int> many = stackalloc int[8];
        for (int n = 0; n < Kind.Length; n++)
        {
            many.Clear();
            for (int k = 0; k < part * part; k++) many[Paper.Kind[(n / Wide * part + k / part) * Paper.Wide + n % Wide * part + k % part]]++;
            int most = 0;
            for (int k = 1; k < 6; k++) if (many[k] > many[most]) most = k;
            Kind[n] = (Brush)most;
        }
        Dice = new Dice((ulong)drawing.Luck * 977 + (ulong)drawing.Climate * 13 + 5);
        (_toSea, _seaward) = ToWater(Largest());
        (_toWater, _waterward) = ToWater(Waters(190)); // as much as the judge calls a sea
        Bases = Order(drawing.Starts is { } own ? [.. own.Select(Held)] : Seek(drawing.Places));
        int count = Bases.Length;
        (Look, Channels, Ramps, AtSea) = (new P[count], new P[count][], new P[count * 2][], new bool[count]);
        for (int s = 0; s < count; s++) FindHarbour(s);
        for (int s = 0; s < count; s++) FindRamps(s);
        if (light) return;
        FindForts();
        FindVillages();
        LayRoads();
    }

    public P Harbour(int s) => Bases[s] + Look[s] * Around;
    public P Sea(int s) => Channels[s][Math.Min(1, Channels[s].Length - 1)];

    // ---- Squares ----

    private int At(P p) => Math.Clamp(Floor(p.Z / Square), 0, High - 1) * Wide + Math.Clamp(Floor(p.X / Square), 0, Wide - 1);
    private P Place(int n) => new(n % Wide * Square + Square / 2, n / Wide * Square + Square / 2);
    private bool On(P p, float room) => p.X >= room && p.Z >= room && p.X <= Drawing.WideM - room && p.Z <= Drawing.HighM - room;
    /// <summary>A base must lie on the map with all of its hill.</summary>
    private P Held(Peg s) => Held(new P(s.X * Peg.Step, s.Y * Peg.Step), 150);
    private P Held(P p, float room) => new(Clamp(p.X, room, Drawing.WideM - room), Clamp(p.Z, room, Drawing.HighM - room));
    private static bool Wet(Brush b) => b is Brush.Sea or Brush.Ford;

    private List<List<int>> Lakes()
    {
        var all = new List<List<int>>();
        var seen = new bool[Kind.Length];
        for (int from = 0; from < Kind.Length; from++)
        {
            if (seen[from] || !Wet(Kind[from])) continue;
            var lake = new List<int> { from };
            seen[from] = true;
            for (int k = 0; k < lake.Count; k++)
            {
                int n = lake[k], c = n % Wide, r = n / Wide;
                foreach (var (dc, dr) in _four)
                    if ((uint)(c + dc) < (uint)Wide && (uint)(r + dr) < (uint)High && n + dr * Wide + dc is var to && !seen[to] && Wet(Kind[to])) { seen[to] = true; lake.Add(to); }
            }
            all.Add(lake);
        }
        return all;
    }
    private static readonly (int, int)[] _four = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    private bool[] Largest() { var is_ = new bool[Kind.Length]; if (Lakes().MaxBy(l => l.Count) is { Count: >= 14 } sea) foreach (int n in sea) is_[n] = true; return is_; }
    private bool[] Waters(int least) { var is_ = new bool[Kind.Length]; foreach (var lake in Lakes().Where(l => l.Count >= least)) foreach (int n in lake) is_[n] = true; return is_; }

    /// <summary>What it costs to dig from each square to this water, and the next square on the way.</summary>
    private (float[], int[]) ToWater(bool[] water) => Ways(Enumerable.Range(0, Kind.Length).Where(n => water[n]), n => water[n] ? 0.02f : Kind[n] switch { Brush.Sea or Brush.Ford => 0.3f, Brush.Flats => 1, Brush.Cliff => 5, _ => 2.2f });

    /// <summary>The cheapest way from some squares to every other one (Dijkstra), and for each the square before it.</summary>
    public (float[] Cost, int[] Before) Ways(IEnumerable<int> from, Func<int, float> price)
    {
        var cost = new float[Kind.Length];
        var before = new int[Kind.Length];
        Array.Fill(cost, Shut);
        Array.Fill(before, -1);
        var pile = new Rain.Pile(1024);
        foreach (int n in from) { cost[n] = 0; pile.Add(0, n); }
        while (pile.Count > 0)
        {
            (float now, int n) = pile.Take();
            if (now > cost[n]) continue;
            int c = n % Wide, r = n / Wide;
            for (int k = 0; k < 9; k++)
            {
                int cc = c + k % 3 - 1, rr = r + k / 3 - 1, to = rr * Wide + cc;
                if (k == 4 || (uint)cc >= (uint)Wide || (uint)rr >= (uint)High) continue;
                float step = price(to);
                if (step >= Shut) continue;
                float then = now + step * (k % 2 == 0 ? 1.41421f : 1);
                if (then < cost[to]) { (cost[to], before[to]) = (then, n); pile.Add(then, to); }
            }
        }
        return (cost, before);
    }

    // ---- Where the bases go ----

    /// <summary>Around the middle, clockwise from the north: the next one in the list is the neighbour.</summary>
    private static P[] Order(P[] bases)
    {
        P middle = new(bases.Average(b => b.X), bases.Average(b => b.Z));
        return [.. bases.OrderBy(b => { float a = Atan2(b.X - middle.X, middle.Z - b.Z); return a < 0 ? a + Turn : a; })];
    }

    /// <summary>The starts in the order in which the land counts them, and what belongs to each goes along: so the page shows the numbers of the match.</summary>
    public static Drawing Round(Drawing d)
    {
        if (d.Starts is not { } starts) return d;
        P[] held = [.. starts.Select(s => new P(Clamp(s.X * Peg.Step, 150, d.WideM - 150), Clamp(s.Y * Peg.Step, 150, d.HighM - 150)))], round = Order(held);
        var from = new List<int>();
        foreach (P p in round) from.Add(Enumerable.Range(0, held.Length).First(n => held[n] == p && !from.Contains(n)));
        return d with { Starts = [.. from.Select(n => starts[n])], Vents = d.Vents?.Select(v => v.At.Length == from.Count ? v with { At = [.. from.Select(n => v.At[n])] } : v).ToArray() };
    }

    /// <summary>How good a square is for a base, 0 to 1: dry ground with room around it, and deep water about 150 m away.</summary>
    private float[] Worth()
    {
        float[] inside = Distance.To(Wide, High, n => Kind[n] is Brush.Sea or Brush.Ford or Brush.Flats, 20, Square), cliff = Distance.To(Wide, High, n => Kind[n] == Brush.Cliff, 20, Square);
        var worth = new float[Kind.Length];
        for (int n = 0; n < worth.Length; n++)
        {
            P p = Place(n);
            if (!On(p, 168)) continue;
            float sea = Math.Min(60, Math.Min(_toSea[n], _toWater[n] + 5)); // a bay that has no way out is good too, only less
            worth[n] = 0.05f + (0.15f + 0.8f * Step(10, 90, inside[n])) * (0.35f + 0.65f * Step(40, 120, cliff[n])) * (sea < 12 ? Step(2, 8, sea) * 0.4f + 0.6f : Mix(1, 0.08f, Step(17, 30, sea)));
        }
        return worth;
    }

    private P[] Seek(int count)
    {
        float[] worth = Worth();
        // What was drawn fair gets fair places: one is looked for, and the others are its copies.
        Fair fair = Drawing.Strokes.Count > 0 && Drawing.Strokes.All(s => s.Fair == Drawing.Strokes[0].Fair) && Drawing.Under == 0 ? Drawing.Strokes[0].Fair : Fair.None;
        if (count % Drawing.Parts(fair) != 0) fair = count % 2 == 0 && fair == Fair.Quarters ? Fair.Half : Fair.None;
        int parts = Drawing.Parts(fair), some = count / parts;
        int[] places = [.. Enumerable.Range(0, worth.Length).Where(n => worth[n] > 0 && (n % Wide + n / Wide) % 2 == 0)];
        float side = Sqrt((float)Drawing.WideM * Drawing.HighM), ideal = side * (count <= 2 ? 0.62f : count <= 4 ? 0.5f : count <= 6 ? 0.4f : 0.34f);
        P[] Whole(P one)
        {
            const int fine = 8; // copies in whole metres
            return [.. Drawing.Copies(new((int)(one.X * fine), (int)(one.Z * fine)), fair, Drawing.WideM * fine, Drawing.HighM * fine).Select(s => new P((float)s.X / fine, (float)s.Y / fine))];
        }
        P[][] sets = [.. places.Select(n => Whole(Place(n)))];
        float[] values = [.. places.Select(n => worth[n])];
        float Value(int[] picks)
        {
            float near = 1e9f, all = 0, value = 0, less = 1;
            int bases = 0;
            int whole = 0;
            float shortest = 1e9f, longest = 0;
            for (int a = 0; a < picks.Length; a++)
            {
                if (picks[a] < 0) continue;
                whole++;
                value += values[picks[a]];
                less = Math.Min(less, values[picks[a]]);
                foreach (P p in sets[picks[a]].AsSpan(0, 1))
                {
                    float own = 1e9f, sum = 0;
                    for (int b = 0; b < picks.Length; b++)
                        if (picks[b] >= 0) foreach (P q in sets[picks[b]]) if (a != b || q != p) { float far = p.To(q); sum += far; if (far < own) own = far; }
                    (shortest, longest) = (Math.Min(shortest, sum), Math.Max(longest, sum));
                    if (own > ideal) own = ideal;
                    near = Math.Min(near, own);
                    all += own;
                    bases++;
                }
            }
            // Never so near that two hills touch.
            return 1.2f * near / ideal + 0.5f * all / bases / ideal + 0.6f * value / bases + 1.7f * less - (whole == picks.Length && shortest > 0 ? 0.5f * (longest / shortest - 1) : 0) - (near < 300 ? (300 - near) / 60 : 0);
        }
        var best = new int[some];
        float good = float.MinValue;
        // Some beginnings, each walked uphill until nothing helps any more.
        for (int go = 0; go < 6 && places.Length > 0; go++)
        {
            var picks = new int[some];
            Array.Fill(picks, -1);
            float value = 0;
            if (go > 1)
            {
                // Around the middle, as wide as the paper allows.
                for (int a = 0; a < some; a++)
                {
                    float turn = (a + 0.25f * (go - 2)) * Turn / (some * parts);
                    P at = new(Drawing.WideM * (0.5f + 0.37f * Cos(turn)), Drawing.HighM * (0.5f + 0.37f * Sin(turn)));
                    picks[a] = Enumerable.Range(0, places.Length).MinBy(k => Place(places[k]).To(at));
                }
                value = Value(picks);
            }
            for (int round = 0; round < 6; round++)
            {
                bool moved = false;
                for (int a = 0; a < some; a++)
                {
                    int was = picks[a], choice = was;
                    float most = was < 0 ? float.MinValue : value;
                    if (go == 1 && round == 0 && a == 0) { picks[0] = Dice.Of(places.Length); moved = true; value = Value(picks); continue; }
                    for (int k = 0; k < places.Length; k++) { picks[a] = k; float v = Value(picks); if (v > most + 0.0001f) (most, choice) = (v, k); }
                    (picks[a], value) = (choice, most);
                    moved |= choice != was;
                }
                if (!moved) break;
            }
            if (value > good) (good, best) = (value, picks);
        }
        return [.. best.SelectMany(k => sets[k])];
    }

    // ---- Harbours and ramps ----

    private void FindHarbour(int s)
    {
        P b = Bases[s];
        bool taken(int n) { P p = Place(n); for (int o = 0; o < Bases.Length; o++) if (o != s && p.To(Bases[o]) < 140) return true; return false; }
        const int ways = 32;
        float Cost(float[] far, int k)
        {
            P way = new(Cos(k * Turn / ways), Sin(k * Turn / ways)), h = b + way * (Around + 24);
            if (!On(b + way * (Around + 44), 8)) return Shut;
            int n = At(h);
            if (taken(n)) return Shut;
            float cost = far[n];
            // Where two directions are as good, the one that looks at more water.
            for (int d = 0; d < 3 && cost < Shut; d++) for (int side = -1; side <= 1; side++) { P q = b + new P(Cos((k + 2 * side) * Turn / ways), Sin((k + 2 * side) * Turn / ways)) * (120 + 40 * d); cost += On(q, 0) ? Math.Min(far[At(q)], 30) * 0.06f : 0.3f; }
            return cost;
        }
        float[] sea = [.. Enumerable.Range(0, ways).Select(k => Cost(_toSea, k))], water = [.. Enumerable.Range(0, ways).Select(k => Cost(_toWater, k))];
        int best = Enumerable.Range(0, ways).MinBy(k => sea[k]);
        float[] far = _toSea;
        int[] next = _seaward;
        // A long ditch across the land is not what he has drawn. Then a lake nearby will do, or a pond.
        const float most = 26;
        AtSea[s] = sea[best] < most;
        if (!AtSea[s])
        {
            int other = Enumerable.Range(0, ways).MinBy(k => water[k]);
            if (water[other] < most) (best, far, next) = (other, _toWater, _waterward); else (best, far) = (sea[best] < Shut ? best : FarFromOthers(b), []);
        }
        P look = Look[s] = new(Cos(best * Turn / ways), Sin(best * Turn / ways));
        P h0 = b + look * Around, out_ = b + look * (Around + 46);
        if (far.Length == 0) { Channels[s] = [h0, out_]; return; }
        var line = new List<P> { h0, out_ };
        int at = At(out_), steps = 0;
        // To deep water, and a little further, so that the channel ends where ships can turn.
        for (int n = at, wet = 0; n >= 0 && wet < 3 && steps < 60; n = next[n], steps++)
        {
            wet = far[n] < 0.05f ? wet + 1 : 0;
            if (steps % 3 == 2 && Place(n) is var p && p.To(line[^1]) > 30 && p.To(b) > Around + 40) line.Add(p);
        }
        if (line.Count == 2) { P more = b + look * (Around + 100); line.Add(On(more, 10) ? more : (h0 + out_ * 3) * 0.25f); }
        Channels[s] = [.. line];
    }

    /// <summary>A ditch from the harbour of a start to the largest sea, or null when there is none at all.</summary>
    public Peg[]? ToSea(int s)
    {
        int at = At(Bases[s] + Look[s] * (Around + 30));
        if (_toSea[at] >= Shut) return null;
        // Around the bases of others and their harbours, and not through forts.
        var (cost, before) = Ways([at], n =>
        {
            P p = Place(n);
            float dig = _toSea[n] < 0.05f ? 0.05f : Kind[n] switch { Brush.Sea or Brush.Ford => 0.3f, Brush.Flats => 1, Brush.Cliff => 5, _ => 2.2f };
            for (int o = 0; o < Bases.Length; o++) if (p.To(Bases[o]) < 190) dig += o == s ? 8 : 20;
            foreach (var (f, great) in Forts) if (p.To(f) < (great ? 170 : 130)) dig += 10;
            return dig;
        });
        int end = Enumerable.Range(0, Kind.Length).Where(n => _toSea[n] < 0.05f && Place(n) is var p && Bases.All(b => b.To(p) > 190)).DefaultIfEmpty(-1).MinBy(n => n < 0 ? Shut : cost[n]);
        if (end < 0) return null;
        var way = new List<int>();
        for (int n = end; n >= 0; n = before[n]) way.Add(n);
        way.Reverse();
        return [.. way.Where((_, i) => i % 3 == 0 || i == way.Count - 1).Select(n => Peg.At(Place(n).X, Place(n).Z))];
    }

    private int FarFromOthers(P b)
    {
        // The pond lies behind the base.
        P others = new(Bases.Average(o => o.X), Bases.Average(o => o.Z));
        float a = Atan2(b.Z - others.Z, b.X - others.X);
        for (int k = 0; k < 16; k++)
            foreach (int side in (int[])[1, -1])
            {
                int way = (Floor(a / Turn * 32 + 0.5f) + side * k + 64) % 32;
                if (On(b + new P(Cos(way * Turn / 32), Sin(way * Turn / 32)) * (Around + 50), 8)) return way;
            }
        return 0;
    }

    private void FindRamps(int s)
    {
        P b = Bases[s];
        float look = Atan2(Look[s].Z, Look[s].X);
        const int ways = 36;
        var cost = new float[ways];
        for (int k = 0; k < ways; k++)
        {
            float a = k * Turn / ways;
            if (Math.Abs(Plan.Off(look, a)) < 1.05f) { cost[k] = Shut; continue; }
            foreach (float far in (float[])[118, 138, 158, 178, 200, 224])
            {
                P p = b + new P(Cos(a), Sin(a)) * far;
                cost[k] += !On(p, 12) ? 30 : Kind[At(p)] switch { Brush.Land => 0, Brush.Wood => 0.7f, Brush.Flats => 1.2f, Brush.Cliff => 5, Brush.Ford => 6, _ => 9 };
                // Not through the harbour of somebody else, and not into his base.
                for (int o = 0; o < Bases.Length; o++) if (o != s && (p.To(Bases[o]) < 130 || p.To(Harbour(o)) < 60)) cost[k] += 12;
                foreach (P q in Channels[s]) if (p.To(q) < 52) cost[k] += 12;
            }
            // A little towards the others.
            float near = Enumerable.Range(0, Bases.Length).Where(o => o != s).Min(o => Math.Abs(Plan.Off(Atan2(Bases[o].Z - b.Z, Bases[o].X - b.X), a)));
            cost[k] += 1.1f * near;
        }
        (int One, int Two) best = (0, ways / 2);
        float least = float.MaxValue;
        for (int one = 0; one < ways; one++)
            for (int two = one + 1; two < ways; two++)
            {
                float apart = Math.Abs(Plan.Off(one * Turn / ways, two * Turn / ways));
                if (apart < 1.25f || cost[one] >= Shut || cost[two] >= Shut) continue;
                float both = Math.Max(cost[one], cost[two]) + 0.6f * Math.Min(cost[one], cost[two]) + 1.5f * Step(2.0f, 1.25f, apart);
                if (both < least) (least, best) = (both, (one, two));
            }
        for (int k = 0; k < 2; k++)
        {
            float a = (k == 0 ? best.One : best.Two) * Turn / ways, bend = Dice.Between(-0.16f, 0.16f);
            P On(float far, float more) => b + new P(Cos(a + more), Sin(a + more)) * far;
            Ramps[2 * s + k] = [On(44, 0), On(100, 0.3f * bend), On(148, bend), On(206, 2 * bend)];
        }
    }

    // ---- What stands between them ----

    private float Drive(int n) => Kind[n] switch { Brush.Land => 1, Brush.Wood => 1.5f, Brush.Flats => 1.35f, Brush.Ford => 2.5f, _ => Shut };
    /// <summary>Seconds, more or less, from each base to every square, as the drawing has it.</summary>
    private float[][]? _drive;
    private float[][] Drives => _drive ??= [.. Enumerable.Range(0, Bases.Length).Select(s => Ways([At(Ramps[2 * s][^1]), At(Ramps[2 * s + 1][^1]), At(Bases[s])], n => Place(n).To(Bases[s]) < 190 ? 1 : Drive(n)).Cost)];

    private void FindForts()
    {
        if (Drawing.Forts is { } own)
        {
            foreach (Keep k in own)
            {
                // Not on top of a base: there it moves aside.
                P at = Held(new P(k.At.X * Peg.Step, k.At.Y * Peg.Step), k.Great ? 90 : 60);
                float off = k.Great ? 236 : 196;
                for (int go = 0; go < 3; go++) foreach (P b in Bases) if (at.To(b) is var far && far < off) at = Held(b + (far < 1 ? new P(1, 0) : (at - b) * (1 / far)) * (off + 2), k.Great ? 90 : 60);
                Forts.Add((at, k.Great));
            }
            return;
        }
        float[] room = Distance.To(Wide, High, n => Kind[n] is Brush.Sea or Brush.Ford or Brush.Cliff, 12, Square);
        float size = Sqrt((float)Drawing.WideM * Drawing.HighM);
        // The great one where everybody is equally soon.
        int Best(Func<int, float> cost) { int best = -1; float least = 1e8f; for (int n = 0; n < Kind.Length; n++) if (cost(n) is var c && c < least) (least, best) = (c, n); return best; }
        // On narrow land they come a little nearer to everything, before there is none.
        bool Clear(P p, float far, int tight) => On(p, 130 - 12 * tight) && Bases.All(b => b.To(p) > far - 11 * tight) && Forts.All(f => f.At.To(p) > 260 - 20 * tight) && Enumerable.Range(0, Bases.Length).All(s => Channels[s].All(c => c.To(p) > 130 - 12 * tight) && Ramps[2 * s].Concat(Ramps[2 * s + 1]).All(r => r.To(p) > 110 - 14 * tight));
        if (size > 1100)
        {
            int great = -1;
            for (int tight = 0; tight < 3 && great < 0; tight++) great = Best(n =>
            {
                if (room[n] < 40 - 6 * tight || !Clear(Place(n), 262, tight)) return Shut;
                float near = 1e9f, far = 0;
                foreach (float[] drive in Drives) { near = Math.Min(near, drive[n]); far = Math.Max(far, drive[n]); }
                return far >= Shut ? Shut : far - near + 0.35f * far + 8 * Step(100, 50, room[n]);
            });
            // Where not everybody can drive, the crow says what is the middle.
            if (great < 0) great = Best(n =>
            {
                if (room[n] < 34 || !Clear(Place(n), 262, 1)) return Shut;
                float near = 1e9f, far = 0;
                foreach (P b in Bases) { float way = b.To(Place(n)); (near, far) = (Math.Min(near, way), Math.Max(far, way)); }
                return far > 1.4f * near ? Shut : far - near + 0.2f * far;
            });
            if (great >= 0) Forts.Add((Place(great), true));
        }
        // Small ones by turns between two neighbours.
        for (int q = 0; q < Bases.Length && Forts.Count < 1 + (Bases.Length + 1) / 2; q += 2)
        {
            int a = q, b = (q + 1) % Bases.Length;
            int small = -1;
            for (int tight = 0; tight < 3 && small < 0 && a != b; tight++) small = Best(n =>
            {
                if (room[n] < 34 - 4 * tight || !Clear(Place(n), 216, Math.Min(tight, 1))) return Shut;
                float one = Drives[a][n], two = Drives[b][n];
                return Math.Max(one, two) >= Shut ? Shut : 1.4f * Math.Abs(one - two) + 0.5f * Math.Max(one, two);
            });
            if (small >= 0) Forts.Add((Place(small), false));
        }
    }

    private void FindVillages()
    {
        if (Drawing.Villages is { } own) { Villages.AddRange(own.Select(v => Held(new P(v.X * Peg.Step, v.Y * Peg.Step), 40))); return; }
        float[] room = Distance.To(Wide, High, n => Kind[n] != Brush.Land, 8, Square);
        for (int go = 0; go < Bases.Length + 1; go++)
        {
            int best = -1;
            float good = 0;
            for (int n = 0; n < Kind.Length; n++)
            {
                P p = Place(n);
                if (room[n] < 34 || !On(p, 60)) continue;
                float near = 400;
                foreach (P b in Bases) near = Math.Min(near, p.To(b) - 40);
                foreach (var (f, great) in Forts) near = Math.Min(near, p.To(f) + 30 - (great ? 40 : 0));
                foreach (P v in Villages) near = Math.Min(near, 0.6f * p.To(v));
                if (near < 140) continue;
                float value = near + 90 * Noise.Luck(n % Wide, n / Wide, 77 + Drawing.Luck);
                if (value > good) (good, best) = (value, n);
            }
            if (best < 0) break;
            Villages.Add(Place(best));
        }
    }

    private void LayRoads()
    {
        var road = new bool[Kind.Length];
        // Hills leave a road some room, and it keeps away from the water.
        float[] shore = Distance.To(Wide, High, n => Kind[n] is Brush.Sea or Brush.Ford or Brush.Cliff, 4, Square);
        float Price(int n, params int[] ends)
        {
            float step = Drive(n);
            if (step >= Shut) return Shut;
            P p = Place(n);
            for (int s = 0; s < Bases.Length; s++) if (p.To(Bases[s]) < 148 && !ends.Contains(n)) step += 14;
            foreach (var (f, great) in Forts) if (p.To(f) < (great ? 84 : 52)) step += 10;
            return road[n] ? 0.45f : step + 1.2f * Step(44, 14, shore[n]) + 0.9f * (1 + Noise.At(p.X, p.Z, 120, 31 + Drawing.Luck, 2));
        }
        void Lay(int[] from, int[] to, P[] first, P[] last)
        {
            var (cost, before) = Ways(from, n => Price(n, [.. from, .. to]));
            int end = to.MinBy(n => cost[n]);
            if (cost[end] >= 160) return;
            var way = new List<int>();
            for (int n = end; n >= 0; n = before[n]) way.Add(n);
            way.Reverse();
            foreach (int n in way) road[n] = true;
            if (way.Count < 3) return;
            var line = new List<P>();
            if (first.Length > 0) line.Add(first[Array.IndexOf(from, way[0]) is >= 0 and var f && f < first.Length ? f : 0]);
            // The way over squares has corners. A road swings around them.
            P[] soft = [.. way.Select(Place)];
            for (int round = 0; round < 5; round++) { P[] was = [.. soft]; for (int k = 1; k < soft.Length - 1; k++) soft[k] = (was[k - 1] + was[k] * 2 + was[k + 1]) * 0.25f; }
            for (int k = 2; k < way.Count - 2; k += 3) line.Add(soft[k] + new P(Noise.At(soft[k].X, soft[k].Z, 90, 41 + Drawing.Luck), Noise.At(soft[k].X, soft[k].Z, 90, 42 + Drawing.Luck)) * 14);
            line.Add(last.Length > 0 ? last[Array.IndexOf(to, end) is >= 0 and var l && l < last.Length ? l : 0] : Place(end));
            // It goes on up the ramps, into the yards.
            if (first.Length > 0) line.InsertRange(0, Up(line[0]).Reverse());
            if (last.Length > 0) line.AddRange(Up(line[^1]));
            Roads.Add([.. line]);
        }
        P[] Up(P tip) { int at = Array.FindIndex(Ramps, r => r[^1] == tip); if (at < 0) return []; P home = Bases[at / 2], edge = Ramps[at][1]; return [Ramps[at][2], edge, home + (edge - home) * 0.8f]; }
        int[] Ends(int s) => [At(Ramps[2 * s][^1]), At(Ramps[2 * s + 1][^1])];
        P[] Tips(int s) => [Ramps[2 * s][^1], Ramps[2 * s + 1][^1]];
        for (int s = 0; s < Bases.Length && (Bases.Length > 2 || s == 0); s++) Lay(Ends(s), Ends((s + 1) % Bases.Length), Tips(s), Tips((s + 1) % Bases.Length));
        int[] net() => [.. Enumerable.Range(0, road.Length).Where(n => road[n]), .. Enumerable.Range(0, Bases.Length).SelectMany(Ends)];
        foreach (var (f, great) in Forts)
        {
            // It ends before the gate, wherever that will be.
            int[] all = net();
            Lay(all, [At(f)], [], [f]);
        }
        foreach (P v in Villages) Lay(net(), [At(v)], [], [v]);
    }

    /// <summary>How soon each base is at each other one, for whoever looks for better places. More than 1e8: never.</summary>
    public float Between(int a, int b) => Drives[a][At(Bases[b])];

    /// <summary>How many squares each base reaches first, of those that are not too far.</summary>
    public int[] Shares()
    {
        var many = new int[Bases.Length];
        for (int n = 0; n < Kind.Length; n++)
        {
            int who = -1;
            float best = 42; // about 110 s for a tank
            for (int s = 0; s < many.Length; s++) if (Drives[s][n] < best) (best, who) = (Drives[s][n], s);
            if (who >= 0) many[who]++;
        }
        return many;
    }
}
