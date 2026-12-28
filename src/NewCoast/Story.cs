using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

/// <summary>What happened to a coast before anybody came. docs/new-coast.md tells each of them.</summary>
public enum Story { Volcano, Strait, Bay, Chain, River, Peninsula, Fjord, Lagoon }

/// <summary>
/// The plan of a coast, before there is any land: where the bases lie on their ring, where the fortresses and roads go. It is drawn around a middle, in metres from it
/// and in angles, and then the whole drawing is leaned and bent, so that no two halves look alike. Two shapes: the harbours look out to a sea around the ring, or in to
/// a bay in its middle. Between two bases there is by turns a dry neck of land with a small fort, and something that only the tide opens or a bridge crosses.
/// </summary>
internal sealed class Plan
{
    public readonly int Number, Places;
    public readonly Dice Dice;
    public readonly Story Story;
    public readonly Climate Climate;
    public readonly Grid G;
    public readonly P Middle;
    /// <summary>The harbours look to the middle.</summary>
    public readonly bool Inward;
    /// <summary>Metres from the middle: the ring of the bases, the road that joins them, where the flats around the great fortress end or the ring of deep water lies.</summary>
    public readonly float R, Road, Inner;
    /// <summary>1: the land side of a base lies further out than the base. -1: further in.</summary>
    public readonly int Land;
    public readonly float[] Start, Gap, StartR;
    /// <summary>The gap through which the sea comes into a bay, and the one through which a river comes, or -1.</summary>
    public readonly int Mouth = -1, River = -1;
    /// <summary>By how many quarters the great fortress is turned.</summary>
    public readonly int Quarters;

    /// <summary>The ring is no circle: how far out it lies in each direction, as a part of its mean.</summary>
    private readonly Ring _wide;
    /// <summary>In a bay: how far the arms of deep water lie outside or inside their circle, in m.</summary>
    public readonly Ring Arms;
    /// <summary>The middle of the great fortress: where all bases are about equally far away.</summary>
    public readonly P Citadel;
    /// <summary>All great fortresses: where, how many corners, and by how many quarters they are turned.</summary>
    public readonly (P At, int Corners, int Quarters)[] Greats;
    /// <summary>Level ground where a second base can stand.</summary>
    public readonly P[] Sites;
    private readonly float _sx, _sz, _a1, _l1, _f1, _a2, _l2, _f2, _a3, _l3, _f3, _a4, _l4, _f4;

    /// <summary>Which stories there are, each with the climates that suit it.</summary>
    public static readonly (Story Story, string[] Climates)[] Stories =
    [
        (Story.Volcano, ["ash", "coral", "ash"]), (Story.Strait, ["storm", "autumn", "north"]), (Story.Bay, ["coral", "storm", "ash"]), (Story.Chain, ["coral", "delta", "coral"]),
        (Story.River, ["delta", "desert", "autumn"]), (Story.Peninsula, ["autumn", "storm", "desert"]), (Story.Fjord, ["north"]), (Story.Lagoon, ["desert", "coral", "desert"]),
    ];

    /// <summary>The drawing, when this coast is no ring.</summary>
    public readonly Sketch? Open;

    /// <param name="easy">The story is a strait, whatever the number says: that one nearly always has room for everything.</param>
    public Plan(int number, int places, int attempt, bool easy = false)
    {
        (Number, Places) = (number, places);
        var first = new Dice((ulong)number * 16 + (ulong)places);
        // The story and the climate belong to the number. Another attempt only draws the same story anew.
        (Story, string[] climates) = Stories[easy ? (int)Story.Strait : number % Stories.Length];
        Climate = Climate.Of(climates[first.Of(climates.Length)]);
        Dice = first.Part(100 + attempt);
        Dice d = Dice.Part(1);
        if (Story is not (Story.Volcano or Story.Lagoon))
        {
            // As large as what must lie on it.
            Open = new Sketch(d, Story, places);
            (Start, Gap, StartR) = ([], [], []);
            _wide = Arms = new Ring(_ => 1);
            float w = 0, e = 0, n0 = 0, s0 = 0;
            foreach (var (at, room) in Open.Extent()) { P p = Open.Bend(at); (w, e, n0, s0) = (Math.Min(w, p.X - room), Math.Max(e, p.X + room), Math.Min(n0, p.Z - room), Math.Max(s0, p.Z + room)); }
            G = new Grid(Math.Min(2000, (int)(e - w)) / 4 * 4, Math.Min(2000, (int)(s0 - n0)) / 4 * 4);
            Middle = new(-w - Math.Max(0, e - w - 2000) / 2, -n0 - Math.Max(0, s0 - n0 - 2000) / 2);
            Greats = [.. Open.Greats.Select(g => (Middle + Open.Bend(g.At), g.Corners, 0))];
            for (int n = 0; n < Greats.Length; n++) Greats[n].Quarters = Turned(n);
            Citadel = Greats[0].At;
            Sites = Open.Band ? [.. Enumerable.Range(0, places / 2).Select(k => Middle + Open.Bend(Open.Fort(2 * k) + new P(0, -Open.Face[2 * k] * (Open.Back + 34))))] : [];
            return;
        }
        Inward = Story is Story.Lagoon;
        Land = Inward ? 1 : -1;
        R = (places, Inward) switch { (8, false) => 632, (6, false) => 500, (_, false) => 380, (8, true) => 640, (6, true) => 510, _ => 322 };
        Road = R + Land * (places == 4 && !Inward ? 122 : 132);
        Inner = Inward ? R - (places == 8 ? 232 : places == 6 ? 216 : 182) : (places == 8 ? 268 : places == 6 ? 212 : 158) + (Story == Story.Fjord ? places * 3 : 0);
        float step = Turn / places;
        Quarters = d.Of(4);
        float begin = Quarters * Pi / 2 - step / 2;
        Start = new float[places];
        Gap = new float[places];
        StartR = new float[places];
        for (int n = 0; n < places; n++) (Start[n], StartR[n]) = (begin + step * n, R + d.Between(-16, 16));
        // A bean, an egg, a blunt triangle. The bases move along it until all have the same way to their neighbours.
        float w2 = d.Between(0.055f, 0.11f), w3 = d.Between(0.03f, 0.065f), w5 = d.Between(0.012f, 0.03f), p2 = d.Between(0, Turn), p3 = d.Between(0, Turn), p5 = d.Between(0, Turn);
        Arms = Ring.Wave(Dice.Part(20), 0, places == 4 ? 20 : 40, 2, 7);
        _wide = new Ring(a => 1 + w2 * Sin(2 * a + p2) + w3 * Sin(3 * a + p3) + w5 * Sin(5 * a + p5));
        for (int go = 0; go < 60; go++)
            for (int n = 0; n < places; n++)
            {
                float a = Start[(n + places - 1) % places], b = Start[n], c = Start[(n + 1) % places];
                float before = Ground(a, b), after = Ground(b, c);
                Start[n] += 0.22f * (after - before) / R + 0.02f * Off(b, begin + step * n);
            }
        for (int n = 0; n < places; n++) Start[n] += step * d.Between(-0.03f, 0.03f);
        for (int n = 0; n < places; n++) Gap[n] = (Start[n] + (n + 1 < places ? Start[n + 1] : Start[0] + Turn)) / 2;
        if (Inward)
        {
            Mouth = d.Of(places / 2) * 2 + 1;
            River = (Mouth + places / 2) % places;
            if (River % 2 == 0) River = (River + 1) % places == Mouth ? (River + places - 1) % places : (River + 1) % places;
        }
        (_sx, _sz) = (1 + d.Between(-0.05f, 0.05f), 1 + d.Between(-0.05f, 0.05f));
        float bend = places == 8 ? 1 : places == 6 ? 0.8f : 0.62f;
        (_a1, _l1, _f1, _a2, _l2, _f2) = (bend * d.Between(40, 66), bend * d.Between(380, 480), d.Between(0, Turn), bend * d.Between(40, 66), bend * d.Between(380, 480), d.Between(0, Turn));
        (_a3, _l3, _f3, _a4, _l4, _f4) = (bend * d.Between(16, 27), bend * d.Between(170, 230), d.Between(0, Turn), bend * d.Between(16, 27), bend * d.Between(170, 230), d.Between(0, Turn));
        // The map is as large as this land: all around the ring there is room for the ships, or for the mountains behind the bases.
        float west = 0, east = 0, north = 0, south = 0, reach = R + (Inward ? 214 : 276);
        for (int go = 0; go < 3; go++)
        {
            (west, east, north, south) = (0, 0, 0, 0);
            for (int k = 0; k < 128; k++) { P p = At(reach, k * Turn / 128); (west, east, north, south) = (Math.Min(west, p.X), Math.Max(east, p.X), Math.Min(north, p.Z), Math.Max(south, p.Z)); }
            (_sx, _sz) = (_sx * Math.Max(1, (east - west + 24) / 2000), _sz * Math.Max(1, (south - north + 24) / 2000));
        }
        int wide = Math.Min(2000, (int)(east - west + 24)) / 4 * 4, high = Math.Min(2000, (int)(south - north + 24)) / 4 * 4;
        G = new Grid(wide, high);
        Middle = new(12 - west, 12 - north);
        P best = At(0, 0), begun = best;
        float least = float.MaxValue;
        int most = (int)(Inner * 0.24f) / 6;
        for (int k = 0; k < (2 * most + 1) * (2 * most + 1); k++)
        {
            P at = begun + new P(6 * (k % (2 * most + 1) - most), 6 * (k / (2 * most + 1) - most));
            float near = float.MaxValue, far = 0;
            for (int s = 0; s < places; s++) { float way = at.To(Base(s)); (near, far) = (Math.Min(near, way), Math.Max(far, way)); }
            float bad = far / near + 0.0004f * at.To(begun);
            if (bad < least) (least, best) = (bad, at);
        }
        Citadel = best;
        Greats = [(Citadel, places / 2, Quarters)];
        Sites = [.. Enumerable.Range(0, places / 2).Select(k => At(Road + Land * (Inward ? 62 : 46), Gap[2 * k]))];
    }

    /// <summary>How uneven the ring is before any land is made: the longest way from a base to its neighbours, its fort and the great fortress, as a part of the shortest. A plan that is far off is not worth drawing.</summary>
    public float Uneven()
    {
        P[] middles = Open is { Band: true } open ? [.. open.Greats.Select(g => Laid(new P(g.At.X, 0)))] : [.. Greats.Select(g => g.At)];
        float Most(Func<int, float> way) { var all = Enumerable.Range(0, Places).Select(way).ToArray(); return all.Max() / all.Min(); }
        // The two ways slantwise across a cell of four must be alike too: whoever sits at the blunt corners is near to everybody and is attacked by all of them.
        float slant = 1;
        void Across(int one, int two, int three, int four) { float way = Base(one).To(Base(three)), other = Base(two).To(Base(four)); slant = Math.Max(slant, 1 + 2.2f * (Math.Max(way, other) / Math.Min(way, other) - 1)); }
        if (Places == 4) Across(0, 1, 2, 3);
        else if (Open != null) { Across(0, 1, 6, 7); Across(2, 3, 4, 5); }
        if (slant > 1.13f) return slant;
        return Math.Max(Most(s => middles.Min(g => Base(s).To(g))), Math.Max(Most(s => Enumerable.Range(0, Places).Where(o => o != s).Min(o => Base(s).To(Base(o)))), Most(s => Base(s).To(Fort(s % 2 == 0 ? s : (s + Places - 1) % Places)))));
    }

    public bool HasFort(int gap) => gap % 2 == 0;

    /// <summary>A place on the map: metres from the middle, and the angle, clockwise from the east.</summary>
    public P At(float r, float a)
    {
        r *= _wide[a];
        float u = r * Cos(a), v = r * Sin(a);
        v -= _a4 * Sin(u / _l4 + _f4);
        u -= _a3 * Sin(v / _l3 + _f3);
        v -= _a2 * Sin(u / _l2 + _f2);
        u -= _a1 * Sin(v / _l1 + _f1);
        return new(Middle.X + u / _sx, Middle.Z + v / _sz);
    }

    /// <summary>The same the other way round: where a place of the map lies in the drawing.</summary>
    public (float R, float A) Of(float x, float z)
    {
        float u = (x - Middle.X) * _sx, v = (z - Middle.Z) * _sz;
        u += _a1 * Sin(v / _l1 + _f1);
        v += _a2 * Sin(u / _l2 + _f2);
        u += _a3 * Sin(v / _l3 + _f3);
        v += _a4 * Sin(u / _l4 + _f4);
        float a = Atan2(v, u);
        return (Hypot(u, v) / _wide[a], a);
    }

    /// <summary>From one angle to another the short way, -pi to pi.</summary>
    public static float Off(float from, float to)
    {
        float d = to - from;
        d -= Turn * Exact.Floor(d / Turn + 0.5);
        return d;
    }

    /// <summary>How far two places of the ring are apart in the drawing, in m.</summary>
    private float Ground(float a, float b)
    {
        float ra = R * _wide[a], rb = R * _wide[b];
        return Hypot(ra * Cos(a) - rb * Cos(b), ra * Sin(a) - rb * Sin(b));
    }

    /// <summary>The fortress is turned so that those who live around it have about the same way to a gate.</summary>
    private int Turned(int great)
    {
        var (at, corners, _) = Greats[great];
        Stamp stamp = Stamp.Of($"{Climate.Fort}-great-{corners}");
        P[] around = [.. Enumerable.Range(0, Places).Select(Base).Where(b => Greats.All(g => b.To(at) <= b.To(g.At)))];
        float Off(int quarters)
        {
            float[] ways = [.. around.Select(b => stamp.Holes.Min(h => b.To(at + Stamp.Turned(h.X, h.Z, quarters))))];
            return ways.Max() / ways.Min();
        }
        return around.Length == 0 ? 0 : Enumerable.Range(0, 4).MinBy(Off);
    }

    private P Laid(P flat) => Middle + Open!.Bend(flat);
    /// <summary>Straight back from a small fort to the road, and straight on to the water.</summary>
    public P FromFort(int gap, float back) => Open != null ? Laid(Open.Fort(gap) + new P(0, -Open.Face[gap] * back)) : At(R + Land * (34 + back), Gap[gap]);
    public P Base(int start) => Open != null ? Laid(Open.Bases[start]) : At(StartR[start], Start[start]);
    public P Harbour(int start) => Open != null ? Laid(Open.Harbour(start)) : At(StartR[start] - Land * 101, Start[start]);
    public P Sea(int start) => Open != null ? Laid(Open.Sea(start)) : Inward ? At(Inner + Arms[Start[start]], Start[start]) : At(StartR[start] + 236, Start[start]);
    public P Fort(int gap) => Open != null ? Laid(Open.Fort(gap)) : At(R + Land * 34, Gap[gap]);
}

/// <summary>A value for each direction, soft and without a seam.</summary>
internal sealed class Ring
{
    private const int Points = 1024;
    private readonly float[] _value = new float[Points + 1];

    public Ring(Func<float, float> of) { for (int n = 0; n <= Points; n++) _value[n] = of(n % Points * (Turn / Points)); }

    /// <summary>A mean with waves on it: `wild` metres up and down, with `least` to `most` waves around the ring.</summary>
    public static Ring Wave(Dice dice, float mean, float wild, int least, int most)
    {
        var waves = Enumerable.Range(least, most - least + 1).Select(k => (K: k, High: wild * dice.Between(0.4f, 1) / Sqrt(most - least + 1) * 1.5f, At: dice.Between(0, Turn))).ToArray();
        return new Ring(a => { float v = mean; foreach (var w in waves) v += w.High * Sin(w.K * a + w.At); return v; });
    }

    public float this[float a]
    {
        get
        {
            float t = a / Turn;
            t = (t - Exact.Floor(t)) * Points;
            int n = Math.Min((int)t, Points - 1);
            return _value[n] + (_value[n + 1] - _value[n]) * (t - n);
        }
    }
}
