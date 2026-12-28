using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

/// <summary>A bridge: where its road begins and ends, how wide it is and how high the road lies, in m.</summary>
internal sealed record Span(P From, P To, float Wide, float Deck);

/// <summary>A fortress that stands: its stamp, turned by quarters, with the height of its court.</summary>
internal sealed record Fortress(Stamp Stamp, P Middle, int Quarters, float Floor, bool Great, int Gap)
{
    public P Place(float x, float z) => Middle + Stamp.Turned(x, z, Quarters);
    /// <summary>The gap in the wall that only the tide opens: the one that looks away from the gate. A ruin has more, and they are as good as gates.</summary>
    public (bool Gap, P At, P Out) Weak { get { var gate = Holes.First(h => !h.Gap); return Holes.Where(h => h.Gap).MinBy(h => h.Out.X * gate.Out.X + h.Out.Z * gate.Out.Z); } }
    public IEnumerable<(bool Gap, P At, P Out)> Holes => Stamp.Holes.Select(h => (h.Gap, Place(h.X, h.Z), Stamp.Turned(Sin(h.Turn), Cos(h.Turn), Quarters)));
}

/// <summary>
/// Raises the land of a plan: first the shape that the story gives it, then hills and the rain on them, rivers and creeks, and at the end what people have made: bases,
/// roads, fields, fortresses, villages. Heights are in metres above the line of the Ebb, one for each cell of the rules. The Flood stands at 3 m; from 1.8 m up tanks
/// are safe at every tide, and from -1.1 m down ships are.
/// </summary>
internal sealed partial class Raise
{
    public const float Flood = 3, FordBed = -1.15f, Deck = 3.72f;
    public readonly Plan Plan;
    public readonly Grid G;
    public readonly Climate Climate;
    private readonly int _seed;
    private readonly Dice _dice;

    /// <summary>The ground, and what is known about each point: metres inside dry land (the sea outside is below 0), metres inside a hill, metres to a road, metres inside the high ground of a base.</summary>
    public readonly float[] Height, Dry, Hill, RoadFar, Base;
    /// <summary>From 0 to 1: ramps, harbours and channels, woods, and of the forts their ground, ways, fallen stones and gardens.</summary>
    public readonly float[] Ramp, Basin, Wood, Level, Way, Rubble, Garden;
    /// <summary>Hills from about -1 to 1, for everything that has to look uneven: 130, 42 and 11 m wide.</summary>
    public readonly float[] Large, Middle, Small;
    /// <summary>How much water runs off through each place of the flats, and how far it is from there to the next border of a field, and a number for each field.</summary>
    public readonly float[] Creek, Border, Parcel;
    /// <summary>Deep water that freezes, courts of forts, what the forts have built (1 to 3), fields, and deep channels in the flats.</summary>
    public readonly bool[] Ice, Court, Tilled, Channel;
    public readonly byte[] Built;
    public readonly Soil[] Kind;
    public readonly List<Fortress> Forts = [];
    public readonly List<Span> Bridges = [];
    public readonly List<List<P>> Roads = [];
    public readonly List<Piece> Houses = [];
    private readonly float[] _keep; // metres to whatever must stay free of hills
    private readonly float[] _bx, _bz;
    private readonly List<(List<P> Line, float[] High, float[] Half)> _hills = [];
    private readonly List<P> _villages = [];

    public Raise(Plan plan)
    {
        (Plan, G, Climate, _dice) = (plan, plan.G, plan.Climate, plan.Dice.Part(2));
        _seed = (int)(plan.Dice.Part(3).Next() % 1_000_000);
        int count = G.Count;
        (Height, Dry, Hill, RoadFar, Base) = (new float[count], new float[count], new float[count], new float[count], new float[count]);
        (Ramp, Basin, Wood, Level, Way, Rubble, Garden) = (new float[count], new float[count], new float[count], new float[count], new float[count], new float[count], new float[count]);
        (Border, Parcel) = (new float[count], new float[count]);
        (Ice, Court, Tilled, Channel, Built, Kind) = (new bool[count], new bool[count], new bool[count], new bool[count], new byte[count], new Soil[count]);
        Creek = new float[count];
        Array.Fill(Base, -999);
        Array.Fill(RoadFar, 999);
        Array.Fill(Hill, -999);
        (Large, Middle, Small) = (G.Noise(130, _seed + 1, 3), G.Noise(42, _seed + 2, 3), G.Noise(11, _seed + 3, 3));
        (_bx, _bz) = Bent(_seed + 10, (150, 24), (54, 18), (22, 8), (9, 3));
        _keep = new float[count];
        LayRoads();
        FindKeep();
        BaseLand();
        RaiseHills();
        CutRivers();
        CutCreeks();
        MakeHomes();
        SmoothRoads();
        TillFields();
        BuildForts();
        GrowWoods();
        BuildVillages();
        NameGround();
    }

    /// <summary>Coordinates pushed about by noise, so that a plain line gets the bays and spits of a real shore.</summary>
    private (float[], float[]) Bent(int seed, params (float Size, float Far)[] steps)
    {
        float[] bx = new float[G.Count], bz = new float[G.Count];
        G.Rows(r =>
        {
            float z = G.Z(r);
            for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++)
            {
                float x = G.X(c), dx = 0, dz = 0;
                for (int k = 0; k < steps.Length; k++)
                {
                    dx += steps[k].Far * Noise.At(x, z, steps[k].Size, seed + 2 * k);
                    dz += steps[k].Far * Noise.At(x, z, steps[k].Size, seed + 2 * k + 1);
                }
                (bx[n], bz[n]) = (x + dx, z + dz);
            }
        });
        return (bx, bz);
    }

    // ---- Lines on the plan ----

    private List<P> Line(float gap, params (float R, float A)[] points) => Grid.Curve([.. points.Select(p => Plan.At(p.R, p.A))], gap);

    /// <summary>A way through plan space that is not quite straight.</summary>
    private float Sway(float most) => _dice.Between(-most, most);

    private readonly List<List<P>> _down = [], _ramps = [], _channels = [];
    private readonly List<(List<P> Line, float Half, float HalfEnd, float Bed, float BedEnd)> _rivers = [];

    private void LayRoads()
    {
        int count = Plan.Places;
        float side = Plan.Land;
        for (int n = 0; n < count; n++)
        {
            float a = Plan.Start[n], r = Plan.StartR[n];
            for (int k = -1; k <= 1; k += 2)
                _ramps.Add(Line(8, (r + side * 38, a + k * 24 / r), (r + side * 82, a + k * 62 / r), (r + side * 120, a + k * 118 / r), (Plan.Road + side * 2, a + k * 186 / r)));
            _channels.Add(Plan.Inward ? Line(8, (r - 101, a), ((r - 101 + Plan.Inner) / 2, a + Sway(34) / Plan.Inner), (Plan.Inner + Plan.Arms[a], a)) : Line(8, (r + 101, a), (r + 170, a + Sway(14) / r), (r + 250, a + Sway(20) / r)));
            // The ring road, from this base to the next. Where a gap is closed by a hill or by water it ends there.
            float b = n + 1 < count ? Plan.Start[n + 1] : Plan.Start[0] + Turn, half = (b - a) / 2, g = a + half, road = Plan.Road;
            bool through = Plan.HasFort(n) || !Plan.Inward && Plan.Story == Story.Delta || Plan.Inward && n != Plan.Mouth;
            if (through) Roads.Add(Line(8, (road, a), (road + Sway(12), a + half * 0.35f), (road + Sway(16), a + half * 0.7f), (road, g), (road + Sway(16), g + half * 0.3f), (road + Sway(12), g + half * 0.65f), (road, b)));
            else
            {
                Roads.Add(Line(8, (road, a), (road + Sway(12), a + half * 0.35f), (road + Sway(10), a + half * 0.62f)));
                Roads.Add(Line(8, (road, b), (road + Sway(12), b - half * 0.35f), (road + Sway(10), b - half * 0.62f)));
            }
            if (Plan.HasFort(n)) Roads.Add(Line(8, (road, g), (road - side * 24, g + Sway(8) / road), (Plan.R + side * 34 + side * 42, g)));
            // Ways down to the flats: beside the forts, and on an outer coast also before each base.
            if (!Plan.Inward)
            {
                _down.Add(Line(8, (road, a), (Plan.Inner, a + Sway(20) / road)));
                if (Plan.HasFort(n) || Plan.Story == Story.Islands) _down.Add(Line(8, (road, g), (Plan.Inner, g + Sway(20) / road)));
            }
            else if (Plan.HasFort(n)) for (int k = -1; k <= 1; k += 2) _down.Add(Line(8, (road, g + k * 84 / road), (Plan.R + 30, g + k * 90 / Plan.R), (Plan.R - 84, g + k * 80 / Plan.R)));
        }
        if (Plan.Story == Story.Delta)
            for (int n = 1; n < count; n += 2)
            {
                float g = Plan.Gap[n], s = _dice.One(-1, 1) * _dice.Between(16, 38), t = _dice.One(-1, 1) * _dice.Between(16, 38);
                _rivers.Add((Line(6, (Plan.Inner - 40, g + Sway(30) / Plan.Inner), (Plan.Inner + 40, g + s / Plan.R), (Plan.Road, g), (Plan.R - 40, g + t / Plan.R), (Plan.R + 50, g - t / Plan.R), (Plan.R + 150, g + s / Plan.R), (Plan.R + 235, g)), 20, 36, -0.6f, -1.6f));
            }
        if (Plan.Inward)
        {
            float g = Plan.Gap[Plan.River], w = 30, far = Plan.R;
            _rivers.Add((Line(6, (far + 620, g + w / far), (far + 520, g - w / far), (far + 430, g + w / far), (far + 340, g - 0.8f * w / far), (far + 250, g + 0.8f * w / far), (far + 185, g - 0.3f * w / far), (Plan.Road, g), (far + 60, g + 0.4f * w / far), (far - 20, g - 0.4f * w / far), (far - 110, g + 0.2f * w / far), (Plan.Inner + 6, g)), 9, 22, -0.45f, -0.9f));
            float m = Plan.Gap[Plan.Mouth];
            _rivers.Add((Line(6, (Plan.Inner, m), (far - 120, m + Sway(20) / far), (far, m + Sway(20) / far), (far + 110, m + Sway(24) / far), (far + 230, m), (far + 420, m)), 30, 62, -3.2f, -5.5f));
        }
    }

    /// <summary>Metres to the nearest thing that hills have to leave free.</summary>
    private void FindKeep()
    {
        Array.Fill(_keep, 400);
        void Free(List<P> line, float wide) => G.Along(line, 140, (n, far, _, _) => _keep[n] = Math.Min(_keep[n], far - wide));
        foreach (List<P> road in Roads) Free(road, 24);
        foreach (List<P> ramp in _ramps) Free(ramp, 36);
        foreach (List<P> down in _down) Free(down, 22);
        foreach (List<P> channel in _channels) Free(channel, 50);
        foreach (var river in _rivers) Free(river.Line, Math.Max(river.Half, river.HalfEnd) + 12);
        for (int s = 0; s < Plan.Places; s++) G.Around(Plan.Base(s), 280, (n, far) => _keep[n] = Math.Min(_keep[n], far - 136));
        for (int q = 0; q < Plan.Places; q += 2) G.Around(Plan.Fort(q), 230, (n, far) => _keep[n] = Math.Min(_keep[n], far - 92));
        G.Around(Plan.Citadel, 330, (n, far) => _keep[n] = Math.Min(_keep[n], far - Plan.Inner * 0.62f));
    }

    // ---- The land that the story gives ----

    private float[] _mild = [], _shoreWays = [];

    /// <summary>The outer coast: between two harbours the land runs out into the sea or draws back in a bay, and no two of them alike.</summary>
    private Ring Headlands(Dice d, float wild)
    {
        Ring wave = Ring.Wave(d, 0, 17 * wild, 5, 15);
        float[] far = new float[Plan.Places * 2], at = new float[far.Length], wide = new float[far.Length];
        for (int n = 0; n < far.Length; n++)
        {
            float half = Turn / Plan.Places / 2, side = n % 2 == 0 ? -1 : 1;
            (far[n], at[n], wide[n]) = (wild * (d.Luck(0.62f) ? d.Between(22, 74) : -d.Between(10, 34)), Plan.Gap[n / 2] + side * half * d.Between(0.08f, 0.5f), half * d.Between(0.16f, 0.36f));
        }
        return new Ring(a =>
        {
            float v = wave[a];
            for (int n = 0; n < far.Length; n++) { float t = Plan.Off(at[n], a) / wide[n]; v += far[n] / (1 + t * t * t * t); }
            // The harbours themselves stay where the ships need them.
            for (int s = 0; s < Plan.Places; s++) { float t = Math.Abs(Plan.Off(Plan.Start[s], a)) * Plan.R; v *= Step(20, 90, t) * 0.8f + 0.2f; }
            return v;
        });
    }

    private void BaseLand()
    {
        // Where tanks go down to the flats no cliff stands in the way.
        _mild = new float[G.Count];
        Array.Fill(_mild, 1);
        foreach (List<P> down in _down) G.Along(down, 90, (n, far, _, _) => _mild[n] = Math.Min(_mild[n], Step(34, 80, far)));
        foreach (List<P> road in Roads) G.Along(road, 60, (n, far, _, _) => _mild[n] = Math.Min(_mild[n], Step(20, 56, far)));
        Story story = Plan.Story;
        int count = Plan.Places;
        Dice d = _dice.Part(1);
        float R = Plan.R, inner = Plan.Inner;
        Ring outer = Headlands(d, story is Story.Cliffs ? 1.2f : story is Story.Volcano ? 0.8f : 1), rim = Ring.Wave(d, 0, inner * 0.15f, 2, 8), far = Ring.Wave(d, 0, 30, 3, 9);
        float mouth = Plan.Mouth >= 0 ? Plan.Gap[Plan.Mouth] : 0;
        float sway = story is Story.Fjords ? 52 : story is Story.Cliffs ? 40 : 0;
        P mouthWay = new(Cos(mouth), Sin(mouth));
        // A mainland beyond the sea, on one side or on two: the ring lies before a coast and not in an empty ocean.
        var shores = Enumerable.Range(0, Plan.Inward ? 0 : d.One(0, 1, 1, 2)).Select(k => (Way: Plan.Gap[d.Of(count)] + d.Between(-0.2f, 0.2f), Far: R + d.Between(290, 325))).Select(m => (X: Cos(m.Way), Z: Sin(m.Way), m.Far)).ToArray();
        _shoreWays = [.. shores.Select(m => Atan2(m.Z, m.X))];
        // Small islands: where, how large, and whether they are only there to be looked at.
        var isles = new List<(P At, float Reach)>();
        void Isle(float r, float a, float reach) => isles.Add((Plan.At(r, a), reach));
        if (story == Story.Islands)
        {
            for (int n = 0; n < count; n++)
            {
                if (Plan.HasFort(n)) Isle(R - 34, Plan.Gap[n], 96); else Isle(R + d.Between(-10, 34), Plan.Gap[n] + Sway(14) / R, d.Between(26, 38));
                if (count > 4) Isle(inner + d.Between(8, 40), Plan.Gap[n] + Sway(26) / inner, d.Between(26, 42));
                if (count > 4) Isle(inner + d.Between(-26, 10), Plan.Start[n] + Sway(46) / inner, d.Between(16, 28));
            }
        }
        if (story == Story.Fjords)
            for (int n = 0; n < count; n++) Isle(inner * d.Between(0.86f, 1.0f), (n % 2 == 0 ? Plan.Start[n] : Plan.Gap[n]) + Sway(30) / inner, d.Between(15, 26));
        if (story is Story.Bay or Story.Estuary)
            for (int n = 0; n < count; n++) if (n != Plan.Mouth) { float at = (Plan.Start[n] + Plan.Gap[n]) / 2 + Sway(12) / inner; Isle(inner + Plan.Arms[at] + d.Between(66, 78), at, d.Between(12, 19)); }
        // Rocks and islets out at sea, beyond the ways of the ships.
        if (!Plan.Inward)
            for (int n = 0; n < count + 3; n++) Isle(R + d.Between(330, 470), Plan.Gap[n % count] + Sway(0.32f), d.Between(16, story == Story.Islands ? 62 : 44));

        G.Rows(row =>
        {
            for (int c = 0, n = row * G.Wide; c < G.Wide; c++, n++)
            {
                (float r, float a) = Plan.Of(_bx[n], _bz[n]);
                int s = 0, q = 0;
                float ds = 99, dg = 99;
                for (int k = 0; k < count; k++)
                {
                    float o = Plan.Off(Plan.Start[k], a), p = Plan.Off(Plan.Gap[k], a);
                    if (Math.Abs(o) < Math.Abs(ds)) (s, ds) = (k, o);
                    if (Math.Abs(p) < Math.Abs(dg)) (q, dg) = (k, p);
                }
                (ds, dg) = (ds * r, dg * r + sway * Large[n] + 0.25f * sway * Middle[n]);
                bool odd = q % 2 == 1;
                float large = Large[n], middle = Middle[n], small = Small[n], isle = -999, mild = _mild[n];
                foreach (var (at, reach) in isles) { float k = reach * (1 + 0.22f * middle) - Hypot(_bx[n] - at.X, _bz[n] - at.Z); if (k > isle) isle = k; }
                float bump(float wide) { float t = dg / wide; return Math.Max(0, 1 - t * t); }
                // dry: metres inside the land that stays dry. tidal: whether the sea leaves the ground beside it at Ebb. cliff: how steep the shore is.
                float dry, tidal, cliff = Clamp(0.35f + 0.9f * large, 0, 1) * mild, lift = 0, floor = 1.0f, sound = 0;
                switch (story)
                {
                    case Story.Volcano:
                        dry = Math.Min(R + 132 + outer[a] + (odd ? 26 * bump(90) : -26 * bump(70)) - r, r - inner - rim[a]);
                        tidal = r < R ? 1 : odd ? Step(150, 110, Math.Abs(dg)) * Step(R + 200, R + 160, r) : Step(70, 40, Math.Abs(dg)) * Step(R + 150, R + 120, r);
                        if (odd && r > R) dry = Math.Min(dry, Math.Max(R + 58 - r, (Math.Abs(dg) - 128) * 0.8f)); // the black beach at the foot of each ridge
                        lift = 2.4f * Step(R + 40, Plan.Road - 20, r);
                        floor = 1.02f;
                        break;
                    case Story.Islands:
                        dry = 150 + 0.5f * outer[a] + 10 * middle - Hypot((r - Plan.StartR[s] - 6) * 1.12f, ds * (count == 4 ? 0.80f : 0.86f));
                        tidal = Step(-0.16f, 0.10f, Noise.At(_bx[n], _bz[n], 170, _seed + 62, 2) + (R + 116 - r) / 90);
                        floor = 0.92f;
                        cliff *= 0.5f;
                        break;
                    case Story.Fjords:
                        dry = Math.Min(R + 138 + outer[a] - r, r - inner - 66 - rim[a]);
                        if (odd) dry = Math.Min(dry, Math.Abs(dg) - 34 - 9 * large);
                        tidal = r < R - 60 ? Step(-10, 6, r - inner - rim[a]) : 0;
                        sound = inner + rim[a] - r;
                        cliff = r > R - 40 ? mild : 0;
                        floor = 1.1f;
                        break;
                    case Story.Delta:
                        dry = Math.Min(R + 126 + outer[a] - r, r - inner - rim[a]);
                        tidal = r < R ? 1 : Step(R + 196, R + 150, r + outer[a]) * (0.6f + 0.4f * Step(-0.2f, 0.2f, middle));
                        cliff = 0;
                        floor = 0.95f;
                        break;
                    case Story.Cliffs:
                        dry = Math.Min(R + 140 + 1.2f * outer[a] - r, r - inner - rim[a]);
                        if (odd) dry = Math.Min(dry, Math.Abs(dg) - 48 - 16 * large - 0.10f * Math.Max(0, r - R));
                        tidal = r < R ? 1 : Step(R + 190, R + 140, r) * (odd ? 1 : 0.35f);
                        cliff = Step(R - 150, R - 60, r) * mild;
                        lift = 4.2f * Step(Plan.Road - 10, R - 20, r) * Step(0, 40, dry);
                        break;
                    default:
                        // A bay: the land goes on to the edge of the world, except where the sea is.
                        dry = r - (R - 78 + 0.7f * outer[a] - (q % 2 == 0 ? 10 * bump(80) : 0));
                        float sea = story == Story.Lagoon ? R + 196 + 0.8f * outer[a] - r + 900 * Step(1.45f, 2.0f, Math.Abs(Plan.Off(mouth, a)))
                            : R + 185 + 1.6f * far[a] - ((_bx[n] - Plan.Middle.X) * mouthWay.X + (_bz[n] - Plan.Middle.Z) * mouthWay.Z);
                        dry = Math.Min(dry, sea);
                        tidal = r < R ? 1 : Step(-70, -30, sea) * 0.8f;
                        cliff = story == Story.Bay && r > R ? 0.8f * cliff : story == Story.Lagoon ? 0 : 0.5f * cliff;
                        lift = 1.6f * Step(Plan.Road + 20, R + 260, r);
                        floor = story == Story.Lagoon ? 0.85f : 1.0f;
                        break;
                }
                foreach (var (sx, sz, out_) in shores)
                {
                    float k = (_bx[n] - Plan.Middle.X) * sx + (_bz[n] - Plan.Middle.Z) * sz - out_ - 1.5f * far[a];
                    k = Math.Min(k, r - R - 268);
                    if (k > dry) (dry, lift) = (k, 5 * Step(60, 240, k));
                }
                // Islets keep clear of the harbours, where ships have to pass.
                if (isle > dry) (dry, cliff, lift) = (isle, 0.7f * cliff + 0.3f, 0);
                Dry[n] = dry;
                float land = dry <= 0 ? 0 : Mix(Table([0, 14, 30, 70, 150], [1.6f, 3.15f, 3.8f, 4.3f, 4.9f], dry * (1 + 0.35f * middle)), Table([0, 4, 11, 24, 70], [1.6f, 2.2f, 5.6f, 6.6f, 7.2f], dry * (1 + 0.3f * middle)), cliff) + lift * Step(0, 46, dry) + 0.5f * large * Step(14, 50, dry);
                float sand = floor + 0.26f * large + 0.20f * middle + 0.05f * small, away = -dry;
                float flat = Table([0, 9, 26], [1.6f, 1.35f, 1], away) * (away < 26 ? Mix(1, sand, away / 26) : sand);
                float deep = Table([0, 7, 14, 30, 60, 100, 180, 320], [1.6f, 0.7f, -0.3f, -1.7f, -3.4f, -5.4f, -7.4f, -9.5f], away * (1 + 0.25f * middle)) - 0.7f * large * Step(20, 60, away);
                Height[n] = dry > 0 ? land : Mix(deep, flat, tidal);
                if (dry <= 0) Pools(n, r, a, ds, dg, odd, tidal, middle, large, sound);
                // The way of the ships around the ring stays deep, whatever the coast does.
                if (!Plan.Inward && Math.Abs(r - R - 236) is var lane && lane < 60) Height[n] = Math.Min(Height[n], Table([24, 60], [-2.8f, 1], lane + 8 * middle));
            }
        });
    }

    /// <summary>What is deep among the flats: lagoons between the reefs, the frozen sound, the ring of deep water in a bay. Each leaves the ways of the Ebb open.</summary>
    private void Pools(int n, float r, float a, float ds, float dg, bool odd, float tidal, float middle, float large, float sound)
    {
        float R = Plan.R, inner = Plan.Inner, most = Height[n];
        switch (Plan.Story)
        {
            case Story.Islands:
            {
                // Blue holes in the reef, but none on the ring of sand that joins the islands, nor on the ways to the middle.
                float bar = Math.Min(Math.Abs(r - (R - 52)) - 26, Math.Min(Math.Abs(ds), Math.Abs(dg)) - 24), hole = Noise.At(_bx[n], _bz[n], 120, _seed + 60, 2) + 0.12f * middle;
                float ring = r > inner * 0.52f ? 1 : 0;
                Down(-4.6f * Step(0.02f, 0.30f, hole) * Step(0, 22, bar) * ring + 0.9f * (1 - Step(0.02f, 0.12f, hole) * Step(0, 14, bar) * ring));
                break;
            }
            case Story.Fjords:
            {
                float strait = odd && r > inner - 40 && r < R + 130 ? 34 - Math.Abs(dg) : -99;
                float k = Math.Max(sound, strait);
                if (k > -8 && Dry[n] < 0) Down(Table([-8, 0, 10, 26], [1.1f, 0.4f, -1.8f, -3.6f], k + 4 * middle));
                break;
            }
            case Story.Volcano or Story.Delta or Story.Cliffs:
            {
                // A few pools in the bowl that never fall dry.
                if (r > inner || r < inner * 0.55f) break;
                float hole = Noise.At(_bx[n], _bz[n], 74, _seed + 61, 2);
                Down(1.2f - 5.4f * Step(0.34f, 0.62f, hole) * Step(8, 26, Math.Min(Math.Abs(ds), Math.Abs(dg))) * Step(4, 18, -Dry[n]));
                break;
            }
            case Story.Estuary or Story.Lagoon or Story.Bay:
            {
                // Two arms of deep water hold the sands in the middle between them. Where the river comes in they end.
                float end = Math.Abs(Plan.Off(Plan.Gap[Plan.River], a)) * inner, off = Math.Max(34, 36 + 24 * large + 6 * middle) - Math.Abs(r - inner - Plan.Arms[a]) - 60 * Step(0.30f, 0.12f, end / (Turn / Plan.Places * inner)), ford = Step(50, 36, Math.Abs(dg) + 6 * middle);
                float bed = Table([-9, 0, 8, 20], [1.0f, 0.2f, -1.8f, -4.2f], off);
                if (off > -9)
                {
                    Down(Mix(bed, Math.Max(bed, FordBed), ford));
                    if (off > 2) Channel[n] = true;
                }
                break;
            }
        }

        void Down(float to) { if (to < most) Height[n] = Mix(most, to, tidal); }
    }

    // ---- Hills ----

    private void AddHill(List<P> line, float high, float highEnd, float half, float halfEnd)
    {
        float[] up = new float[line.Count], wide = new float[line.Count];
        for (int k = 0; k < line.Count; k++) { float t = line.Count == 1 ? 0 : k / (line.Count - 1f); (up[k], wide[k]) = (Mix(high, highEnd, t), Mix(half, halfEnd, t)); }
        _hills.Add((line, up, wide));
    }

    private void RaiseHills()
    {
        Dice d = _dice.Part(4);
        float R = Plan.R, inner = Plan.Inner, road = Plan.Road;
        int count = Plan.Places;
        float size = count == 8 ? 1 : count == 6 ? 0.9f : 0.8f;
        for (int n = 0; n < count; n++)
        {
            float g = Plan.Gap[n], a = Plan.Start[n], step = Turn / count;
            bool odd = n % 2 == 1;
            switch (Plan.Story)
            {
                case Story.Volcano:
                {
                    // The wall of the crater from one pass to the next, and a ridge of lava from it to the beach.
                    float wall = (inner + road) / 2, room = Math.Min(54, (road - inner) / 2 - 12), open = 74 / wall;
                    if (!odd) break;
                    AddHill(Line(12, (wall, g - step + open), (wall + d.Between(-8, 8), g - step * 0.55f), (wall + d.Between(-6, 6), g)), 13, 24, room * 0.6f, room);
                    AddHill(Line(12, (wall, g), (wall + d.Between(-8, 8), g + step * 0.55f), (wall, g + step - open)), 24, 13, room, room * 0.6f);
                    AddHill(Line(12, (wall, g), (road, g + d.Between(-14, 14) / R), (R - 60, g + d.Between(-26, 26) / R), (R + 10, g + d.Between(-26, 26) / R), (R + 74, g + d.Between(-16, 16) / R)), 23, 9, 54 * size, 20);
                    AddHill(Line(12, (R - 70, g), (R - 40, g + 44 / R), (R - 8, g + 76 / R)), 14, 6, 32, 12);
                    AddHill(Line(12, (R - 20, g), (R + 6, g - 40 / R), (R + 34, g - 70 / R)), 13, 6, 30, 12);
                    break;
                }
                case Story.Islands:
                    for (int k = -1; k <= 1; k += 2) AddHill(Line(10, (R - 10 + d.Between(-16, 16), a + k * 150 / R), (R + 36, a + k * 142 / R), (R + 84, a + k * 112 / R)), d.Between(12, 20), d.Between(9, 15), 46, 34);
                    break;
                case Story.Fjords:
                    if (odd) for (int k = -1; k <= 1; k += 2) AddHill(Line(12, (inner + 90, g + k * 84 / R), (R - 50, g + k * 92 / R), (R + 30, g + k * 96 / R), (R + 106, g + k * 92 / R)), 15, 25, 38, 50);
                    else AddHill(Line(12, (R + 92, g - 70 / R), (R + 104, g), (R + 92, g + 70 / R)), 14, 14, 24, 24);
                    break;
                case Story.Cliffs:
                    if (odd) for (int k = -1; k <= 1; k += 2) AddHill(Line(12, (road + 40, g + k * 96 / R), (R, g + k * 104 / R), (R + 60, g + k * 100 / R)), d.Between(12, 15), d.Between(13, 19), 26, 36);
                    break;
                case Story.Delta:
                    AddHill(Line(12, (R + d.Between(10, 40), g + (odd ? 80 : 96) / R), (R + d.Between(50, 80), g + (odd ? 90 : 60) / R)), d.Between(12, 20), 10, 30, 20);
                    break;
                default:
                    if (odd && n != Plan.Mouth && n != Plan.River)
                    {
                        AddHill(Line(12, (R - 50, g), (R + 10, g + d.Between(-20, 20) / R), (R + 84, g + d.Between(-24, 24) / R)), 10, 19, 26, 46);
                        AddHill(Line(12, (R + 4, g), (R + 34, g + 56 / R), (R + 60, g + 90 / R)), 14, 8, 30, 14);
                    }
                    break;
            }
        }
        if (Plan.Inward)
        {
            // Behind the bases the land climbs into mountains, with passes where second bases can stand.
            for (int n = 0; n < count * 3; n++)
            {
                float a = Plan.Start[n / 3] + (n % 3) * Turn / count / 3 + d.Between(-0.06f, 0.06f), r = R + d.Between(226, 300);
                AddHill(Line(14, (r, a), (r + d.Between(60, 90), a + d.Between(-60, 60) / r), (r + d.Between(130, 210), a + d.Between(-110, 110) / r), (r + 330, a + d.Between(-150, 150) / r)), d.Between(9, 15), d.Between(20, 27), 34, 74);
            }
        }
        foreach (float way in _shoreWays)
            for (int n = 0; n < 9; n++)
            {
                float a = way + (n - 4) * 0.13f + d.Between(-0.04f, 0.04f), r = R + d.Between(330, 370);
                AddHill(Line(14, (r, a), (r + 90, a + Sway(0.05f)), (r + 240, a + Sway(0.09f))), d.Between(9, 14), d.Between(18, 26), 30, 66);
            }
        // Lone hills wherever there is room for them.
        for (int n = 0, left = Plan.Story is Story.Islands ? 0 : count * 2; n < 400 && left > 0; n++)
        {
            P at = G.Place(d.Of(G.Count));
            int spot = G.At(at);
            if (_keep[spot] < 26 || Dry[spot] < 34 || Hill[spot] > -900) continue;
            left--;
            float turn = d.Between(0, Turn), far = d.Between(16, 40);
            P way = new(Cos(turn) * far, Sin(turn) * far);
            AddHill([at - way, at, at + way], d.Between(8, 16), d.Between(6, 12), d.Between(20, 34), 16);
        }

        // The hills as they would be without rain, on every fourth cell; then the rain.
        float[] top = new float[G.Count], spur = G.Noise(40, _seed + 31, 3);
        foreach (var (line, high, half) in _hills)
            G.Along(line, half.Max() * 1.5f + 6, (n, far, t, _) =>
            {
                float k = t * (line.Count - 1);
                int i = Math.Min((int)k, line.Count - 2);
                float wide = Mix(half[i], half[i + 1], k - i) * (1 + 0.42f * spur[n]), inside = Math.Min(Math.Min(wide - far, _keep[n]), Dry[n] - 5 + 4 * spur[n]);
                if (inside < -900) return;
                float up = Clamp(inside / Math.Max(wide, 8), 0, 1);
                top[n] = Math.Max(top[n], Mix(high[i], high[i + 1], k - i) * (0.45f * up + 0.55f * up * Sqrt(up)) * Step(0, 4, inside));
                Hill[n] = Math.Max(Hill[n], inside);
            });
        const int step4 = 4;
        int wideC = G.Wide / step4, highC = G.High / step4;
        float[] coarse = new float[wideC * highC], soft = new float[coarse.Length];
        for (int n = 0; n < coarse.Length; n++)
        {
            int at = (n / wideC * step4 + 2) * G.Wide + n % wideC * step4 + 2;
            float t = top[at] * (0.76f + 0.42f * Noise.Ridges(_bx[at], _bz[at], 46, _seed + 41));
            (coarse[n], soft[n]) = (Dry[at] > 0 ? 3 + t : -1, Hill[at] > 0 ? 1 : 0.1f);
        }
        Rain.Cut(coarse, wideC, highC, 9, soft, 0.055f);
        float[] worn = new float[G.Count];
        G.Rows(r =>
        {
            float fy = Clamp((r + 0.5f) / step4 - 0.625f, 0, highC - 1.001f);
            int y = (int)fy;
            fy -= y;
            for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++)
            {
                if (top[n] <= 0) continue;
                float fx = Clamp((c + 0.5f) / step4 - 0.625f, 0, wideC - 1.001f);
                int x = (int)fx, at = y * wideC + x;
                fx -= x;
                worn[n] = Math.Max(0, Mix(Mix(coarse[at], coarse[at + 1], fx), Mix(coarse[at + wideC], coarse[at + wideC + 1], fx), fy) - 3);
            }
        });
        float[] foot = G.ToEdge(n => Hill[n] + 1.2f * Small[n] + 1.4f * Middle[n] > 0 && Dry[n] > 3, 60);
        G.Rows(r =>
        {
            for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++)
            {
                Hill[n] = foot[n];
                if (foot[n] <= -1) continue;
                float x = G.X(c), z = G.Z(r);
                // Crags at the foot and gullies on the flanks; nobody drives up there.
                float h = Height[n] + Math.Max(worn[n], 0.35f * top[n]) * Step(-1, 5, foot[n]) + (3.6f + Large[n]) * Step(-0.5f, 3.2f + Small[n], foot[n]) + Step(2, 12, foot[n]) * (3.0f * (Noise.Ridges(x, z, 22, _seed + 35) - 0.6f) + 0.5f * Small[n]);
                Height[n] = Under(h, 17, 27);
            }
        });
    }

    // ---- Water that runs ----

    private void CutRivers()
    {
        float[] sway = G.Noise(26, _seed + 70, 3);
        for (int k = 0; k < _rivers.Count; k++)
        {
            var river = _rivers[k];
            bool mouth = Plan.Inward && k == 1;
            float long_ = 0;
            for (int n = 1; n < river.Line.Count; n++) long_ += river.Line[n].To(river.Line[n - 1]);
            G.Along(river.Line, 110, (n, far, t, _) =>
            {
                float half = Mix(river.Half, river.HalfEnd, t) + 3.5f * sway[n], bed = Mix(river.Bed, river.BedEnd, t) + 0.15f * Middle[n], inside = half - far;
                // The way in from the sea is deep, but where the ring of the bases crosses it the Ebb leaves a bar that tanks wade over.
                if (mouth)
                {
                    float r = Hypot(G.X(n % G.Wide) - Plan.Middle.X, G.Z(n / G.Wide) - Plan.Middle.Z), bar = Step(64, 44, Math.Abs(Plan.Of(G.X(n % G.Wide), G.Z(n / G.Wide)).R - Plan.R + 10));
                    _ = r;
                    bed = Mix(bed, FordBed, bar);
                    float shore = Table([-46, -16, -6, 3, 14], [4, 2.4f, 1.1f, -0.4f, bed], inside);
                    if (inside > -46) Height[n] = Math.Min(Height[n], bar > 0.99f && inside > 12 ? FordBed : shore);
                    if (inside > 6) Channel[n] = true;
                    if (inside > -46) Dry[n] = Math.Min(Dry[n], -inside - 10);
                    return;
                }
                float lean = 13 + 10 * Clamp(Middle[n] + 0.4f, 0, 1), most = Table([-lean, -4, 3, 10], [4.2f, 1.7f, 0.2f, bed], inside);
                if (inside > -lean) { Height[n] = Math.Min(Height[n], most); Dry[n] = Math.Min(Dry[n], -inside - 5); }
            });
        }
        // Where a road crosses a river stands a bridge, straight across, with level land at both ends.
        for (int k = 0; k < _rivers.Count; k++)
        {
            if (Plan.Inward && k == 1) continue;
            int gap = Plan.Inward ? Plan.River : 2 * k + 1;
            float g = Plan.Gap[gap], reach = Plan.Inward ? 31 : 40;
            P middle = Plan.At(Plan.Road, g), along = Plan.At(Plan.Road, g + 40 / Plan.Road) - Plan.At(Plan.Road, g - 40 / Plan.Road);
            P way = along * (1 / along.Long);
            Bridges.Add(new Span(middle - way * reach, middle + way * reach, 16, Deck));
        }
        foreach (Span bridge in Bridges)
        {
            P way = (bridge.To - bridge.From) * (1 / bridge.To.To(bridge.From));
            foreach ((P end, float s) in new[] { (bridge.From, -1f), (bridge.To, 1f) })
            {
                P mid = end + way * (s * 17);
                G.Around(mid, 64, (n, _) =>
                {
                    float x = G.X(n % G.Wide) - end.X, z = G.Z(n / G.Wide) - end.Z, u = (x * way.X + z * way.Z) * s, v = Math.Abs(z * way.X - x * way.Z);
                    float k = Step(-7, -1, u) * Step(48, 26, u) * Step(24, 12, v);
                    Height[n] = Mix(Height[n], Deck, k);
                    if (k > 0.5f) Dry[n] = Math.Max(Dry[n], 6);
                });
            }
        }
    }

    private void CutCreeks()
    {
        bool open(int n) => Dry[n] < -2 && Height[n] > 0.02f && Height[n] < 1.7f;
        float[] rough = G.Fill((_, x, z) => { float v = 1.3f + Noise.At(x, z, 24, _seed + 80, 4, 0.62f); return 0.25f + v * v * v; });
        float[] water = Rain.Creeks(G, open, n => Height[n] <= 0.02f, rough);
        float[] cut = new float[G.Count];
        float least = Plan.Story is Story.Islands ? 420 : Plan.Story is Story.Lagoon ? 300 : 130;
        G.Rows(r => { for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++) cut[n] = water[n] > least ? Math.Min(1.5f, 0.32f * Sqrt(Sqrt(water[n] / least))) : 0; });
        // Wide ones are more than one cell wide.
        float[] wide = new float[G.Count];
        G.Rows(r =>
        {
            if (r < 2 || r > G.High - 3) return;
            for (int c = 2, n = r * G.Wide + 2; c < G.Wide - 2; c++, n++)
            {
                float v = cut[n];
                for (int k = 0; k < 9; k++) { float o = cut[n + (k / 3 - 1) * G.Wide + k % 3 - 1]; v = Math.Max(v, o - (k % 2 == 0 ? 0.24f : 0.17f)); }
                for (int k = -2; k <= 2; k += 4) v = Math.Max(v, Math.Max(cut[n + k], cut[n + k * G.Wide]) - 0.5f);
                wide[n] = v;
            }
        });
        G.Rows(r =>
        {
            for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++)
            {
                Creek[n] = wide[n];
                if (wide[n] > 0) Height[n] = Math.Max(Math.Min(Height[n], -0.75f), Height[n] - 0.9f * wide[n]);
            }
        });
    }
}
