using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

// The land of the plans that are no ring: see Sketch. Everything is drawn flat and bent at the end.
internal sealed partial class Raise
{
    /// <summary>Deep water in the flats and in the sea: its line, half its width, its bed.</summary>
    private readonly List<(P[] Line, float Half, float Bed)> _deep = [];
    /// <summary>Where tanks wade through it at Ebb, and how wide.</summary>
    private readonly List<(P From, P To, float Wide)> _fords = [];
    /// <summary>Hills from end to end, drawn flat.</summary>
    private Sketch Open => Plan.Open!;
    private P Laid(P flat) => Plan.Middle + Open.Bend(flat);
    private List<P> Laid(float gap, params P[] line) => Grid.Curve([.. line.Select(Laid)], gap);

    private void LayOpenRoads()
    {
        Sketch o = Open;
        Dice d = _dice.Part(9);
        float lean = d.One(-1, 1), wander = d.Between(0, Turn);
        // Where the deep water runs that the ships take, in metres from the axis.
        float Lane(float u) => o.Side(u) * o.Around(u) * (1 + Sketch.Shift / 180) + 24 * Sin(u / 72 + wander);
        P up = new(0, 1);
        for (int s = 0; s < Plan.Places; s++)
        {
            P b = o.Bases[s], back = up * -o.Face[s], face = up * o.Face[s];
            for (int k = -1; k <= 1; k += 2)
            {
                P side = new(k, 0);
                _ramps.Add(Laid(8, b + back * 38 + side * 24, b + back * 82 + side * 62, b + back * Math.Min(120, o.Back - 8) + side * 118, b + back * (o.Back + 1) + side * 186));
            }
            // A crooked cove from the harbour to deep water.
            float crook = o.Crook[s], slant = o.Band ? o.Face[s] * lean * d.Between(52, 84) : crook;
            P sea = o.Sea(s), mouth = o.Band ? new(b.X + slant, Lane(b.X + slant)) : new(b.X, sea.Z);
            float way = Math.Abs(mouth.Z - b.Z) - 101;
            _channels.Add(Laid(8, b + face * 101, b + face * (o.Band ? 148 : 101 + 0.35f * way) + new P(crook, 0), b + face * (101 + 0.7f * way) + new P(0.7f * slant - 0.4f * crook, 0), mouth));
        }
        float last = o.Last;
        if (o.Band)
        {
            const float axis = 0;
            {
                float road = o.B + o.Back, u0 = o.West == Sketch.End.Sea ? -last - 142 : -last - 60, u1 = last + 142;
                foreach (float side in (float[])[-1, 1])
                {
                    P On(float u, float v) => new(u, axis + side * v);
                    var line = new List<P>();
                    // Out to the bar at an open end, and at a closed one around the head of the water.
                    if (o.West == Sketch.End.Sea) line.AddRange([On(u0 + 4, o.Shore(u0) + 26), On(-last - 104, o.B + 60)]);
                    else if (o.West == Sketch.End.Land) line.AddRange(o.InRow ? [On(-last - 206, 0), On(-last - 190, 0.45f * road), On(-last - 110, 0.86f * road)] : [On(-last - 226, 0), On(-last - 214, 0.45f * road), On(-last - 130, 0.86f * road)]);
                    else if (o.Around(-last - 190) == 0) line.AddRange([On(-last - 206, 46), On(-last - 196, 0.5f * road), On(-last - 120, 0.88f * road)]);
                    else line.AddRange([On(-last - 60, o.B + 70)]);
                    int steps = o.InRow ? 13 : 5;
                    // In a row the road goes behind the hills between the two cells.
                    for (int n = 0; n < steps; n++) { float u = -last + 2 * last * n / (steps - 1); line.Add(On(u, road + Sway(11) + (o.InRow && Math.Abs(u) < 130 ? 96 : 0))); }
                    line.AddRange([On(last + 104, o.B + 60), On(u1 - 4, o.Shore(u1) + 26)]);
                    Roads.Add(Laid(8, [.. line]));
                    _down.Add(Laid(8, On(u1, o.Shore(u1) + 30), On(u1, 0)));
                    if (o.West != Sketch.End.Land) _down.Add(Laid(8, On(u0, o.Shore(u0) + 30), On(u0, 0)));
                }
                // The way of the ships.
                float from = o.West == Sketch.End.Sea ? -last - 700 : -last - (o.Around(-last - 190) > 0 ? 440 : 84), to = last + 760;
                {
                    int count = (int)((to - from) / 14);
                    _deep.Add(([.. Enumerable.Range(0, count + 1).Select(n => from + (to - from) * n / count).Select(u => Laid(new P(u, Lane(u))))], o.Story == Story.River ? 39 : 37, -4.2f));
                }
                // Over the bars, and to the islands.
                if (o.Around(last + 128) == 0) Ford(last + 128, Lane(last + 128), 44);
                if (o.West == Sketch.End.Sea) Ford(-last - 128, Lane(-last - 128), 44);
                if (o.InRow) Ford(0, Lane(0), 44);
                foreach (var (at, _) in o.Greats.Where(g => o.Around(g.At.X) > 0))
                {
                    Ford(at.X, Lane(at.X), 52);
                    _down.Add(Laid(8, at - new P(0, o.Shore(at.X) + 40), at + new P(0, o.Shore(at.X) + 40)));
                }
                if (o.Story == Story.River && !o.InRow) { Ford(0, Lane(0), 50); _down.Add(Laid(8, new P(0, axis - o.Half - 40), new P(0, axis + o.Half + 40))); }
                if (o.West == Sketch.End.River && o.Around(-last - 190) == 0)
                {
                    _rivers.Add((Laid(6, new P(-last - 760, axis - 40), new P(-last - 600, axis + 46), new P(-last - 470, axis - 40), new P(-last - 340, axis + 26), new P(-last - 206, axis), new P(-last - 110, axis - 8), new P(-last - 10, axis)), 13, 34, -0.5f, -1.0f));
                    _crossings.Add((new P(-last - 206, axis), new P(0, 1), 33));
                }
            }
        }
        if (!o.Band)
        {
            _deep.Add(([.. Laid(8, o.Loop())], o.InRow ? 40 : 46, -3.0f));
            if (o.Story == Story.Peninsula)
            {
                // One road along the spine, and over the neck to the mainland.
                Roads.Add(Laid(8, [.. Enumerable.Range(0, 9).Select(n => new P((n / 4f - 1) * o.Cape, n is 0 or 8 ? 0 : Sway(10)))]));
                if (!o.InRow)
                {
                    Roads.Add(Laid(8, new P(-last - 420, 0), new P(-last - 560, Sway(60))));
                    _down.Add(Laid(8, new P(-last - 200, 0), new P(-last - 430, 0)));
                    Ford(-last - 352, 0, 56);
                }
            }
            else foreach (P c in o.Cells) for (int k = -1; k <= 1; k++) _down.Add(Laid(8, new P(c.X + k * o.A, 60 - o.B), new P(c.X + k * o.A, o.B - 60)));
        }
        // From the road beside each small fort down to the flats.
        if (o.Band)
            for (int q = 0; q < Plan.Places; q += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    P f = o.Fort(q);
                    float face = o.Face[q];
                    _down.Add(Laid(8, f + new P(k * 88, -face * 98), f + new P(k * 92, face * 20), f + new P(k * 84, face * 150)));
                }
    }

    private readonly List<(P At, P Way, float Reach)> _crossings = [];

    /// <summary>A bar from bank to bank, straight across the way of the ships.</summary>
    private void Ford(float u, float v, float wide) => _fords.Add(Open.Band ? (Laid(new P(u, v - 128)), Laid(new P(u, v + 128)), wide) : (Laid(new P(u - 84, v)), Laid(new P(u + 84, v)), wide));

    private void OpenLand()
    {
        FindMild();
        Sketch o = Open;
        Dice d = _dice.Part(1);
        float last = o.Last;
        // Shores that swing far out and back, but not where harbours and forts need them.
        float[] coast = G.Noise(210, _seed + 90, 3), lane = new float[G.Count], bed = new float[G.Count], ford = new float[G.Count];
        Array.Fill(lane, -99);
        foreach (var (line, half, deep) in _deep)
            G.Along(line, half + 70, (n, far, _, _) => { float inside = Math.Max(half, half + 6 + 26 * Large[n] + 7 * Middle[n]) - far; if (inside > lane[n]) (lane[n], bed[n]) = (inside, deep); });
        foreach (var (from, to, wide) in _fords) G.Along([from, to], wide + 84, (n, far, _, _) => ford[n] = Math.Max(ford[n], Step(wide + 46, wide - 8, far + 26 * Middle[n] + 9 * Small[n])));
        var isles = new List<(P At, float Reach)>();
        void Isle(float u, float v, float reach) => isles.Add((Laid(new P(u, v)), reach));
        foreach (var (at, _) in o.Greats) if (o.Story != Story.Peninsula) Isle(at.X, at.Z, o.Isle);
        if (o.Band)
            {
                // Islets of many sizes in the flats and before the mouth.
                for (int k = 0; k < (o.InRow ? 9 : 5); k++) { float u = d.Between(-last - 60, last + 80), side = d.One(-1, 1), reach = d.Between(10, 24), v = o.Around(u) > 0 ? o.Around(u) - side * 0 : 0; if (o.Bases.All(b => Math.Abs(b.X - u) > 84) && o.Around(u) == 0) Isle(u, side * (v + 36 + 40 + reach), reach); }
                foreach (float end in o.West == Sketch.End.Sea ? (float[])[-1, 1] : [1]) for (int k = 0; k < 4; k++) Isle(end * (last + d.Between(330, 480)), d.One(-1, 1) * d.Between(110, 300), d.Between(16, 56));
            }
        else
        {
            if (o.Story == Story.Chain)
            {
                for (int q = 0; q < Plan.Places; q += 2) { P f = o.Fort(q); Isle(f.X, f.Z, d.Between(88, 100)); }
                foreach (P c in o.Cells)
                    for (int k = 0; k < 6; k++) Isle(c.X + d.One(-1, 1) * d.Between(150, 240) * (k % 2 == 0 ? 1 : 0.55f), c.Z + d.One(-1, 1) * d.Between(20, 70), d.Between(12, 34));
            }
            for (int k = 0; k < 8; k++)
            {
                float a = d.Between(0, Turn), r = d.Between(1.16f, 1.5f);
                P at = new((last + 280) * r * Cos(a), (o.B + 290) * r * Sin(a));
                if (o.Story != Story.Peninsula || at.X > -last - 150) Isle(at.X, at.Z, d.Between(18, 70));
            }
        }
        // The islands of the bases in a chain have their own size and shape.
        var shape = o.Bases.Select(_ => (Long: d.Between(140, 172), Wide: d.Between(118, 134), Lean: d.Between(-0.4f, 0.4f))).ToArray();
        float mainland = o.InRow ? 9999 : last + 440;
        G.Rows(row =>
        {
            for (int c = 0, n = row * G.Wide; c < G.Wide; c++, n++)
            {
                P at = new(_bx[n], _bz[n]), flat = o.Flat(at - Plan.Middle);
                float u = flat.X, v = flat.Z, large = Large[n], middle = Middle[n], swing = coast[n], isle = -999, mild = _mild[n];
                float near = 999, side = 999; // to the nearest base along u, to the nearest harbour
                foreach (P b in o.Bases) { near = Math.Min(near, Math.Abs(u - b.X)); side = Math.Min(side, Math.Max(Math.Abs(u - b.X), 0.6f * Math.Abs(v - b.Z))); }
                float calm = 0.3f + 0.7f * Step(70, 150, near);
                foreach (var (mid, reach) in isles) { float k = reach * (1 + 0.24f * middle * Step(110, 60, reach)) - at.To(mid); if (k > isle) isle = k; }
                float dry, tidal, cliff = Clamp(0.35f + 0.9f * large, 0, 1) * mild, lift = 0, floor = 1.0f;
                if (o.Band)
                {
                    float off = Math.Abs(v), half = o.Shore(u) + (o.Story == Story.Fjord ? 40 : 52) * swing * calm + 12 * middle, water = half - off;
                    if (o.West == Sketch.End.Land && u < -last - 30) water = half - Hypot(off, 1.25f * (u + last + 30));
                    float open = u - last - 286 - 110 * swing;
                    if (o.West == Sketch.End.Sea) open = Math.Max(open, -u - last - 286 - 110 * swing);
                    // The coast runs out in capes on both sides of the mouth.
                    open -= 70 * Step(330, 170, off - half + 120) * Step(-20, 40, off - half);
                    dry = -Math.Max(water, open);
                    tidal = water > open ? Step(last + 320, last + 230, Math.Abs(u) + 50 * large) : Step(95, 45, open + 40 * middle) * 0.9f;
                    if (o.Around(last + 128) > 0 && u > 0) tidal = Math.Max(tidal, Step(last + 400, last + 320, u + 40 * large) * Step(250, 190, off));
                    lift = 1.6f * Step(o.B + o.Back + 20, o.B + 300, off);
                    if (o.Story == Story.Fjord) { cliff = Math.Max(cliff, 0.7f * mild); floor = Mix(1.0f, -1.5f, Step(48, 78, -dry + 14 * middle) * Step(last + 84, last + 44, u)); }
                    if (o.Story == Story.River) { cliff *= 0.35f; floor = 0.95f; }
                    if (o.Story == Story.Bay) cliff *= 0.6f;
                }
                else if (o.Story == Story.Peninsula)
                {
                    float off = Math.Abs(v), end = o.Cape, waist = Math.Max(0, 1 - u * u / (170 * 170)), half = o.B + 116 + 62 * swing * calm - (o.InRow ? 120 * waist * waist : 74 * Step(last + 60, last + 190, Math.Abs(u)));
                    dry = half - (Math.Abs(u) > end ? Hypot(off, 2.6f * (Math.Abs(u) - end)) : off);
                    float main = -u - mainland - 60 * swing * Step(60, 200, off);
                    tidal = Step(92, 40, -dry + 60 * large + 26 * middle);
                    if (u < -end && off < 230) tidal = Math.Max(tidal, Step(230, 150, off));
                    tidal = Math.Max(tidal, Step(-60, -20, main));
                    cliff = 0.9f * mild;
                    lift = 3.4f * Step(20, 70, dry);
                    if (main > dry) (dry, lift) = (main, 4 * Step(60, 240, main));
                }
                else
                {
                    dry = -999;
                    for (int s = 0; s < o.Bases.Length; s++)
                    {
                        P b = o.Bases[s];
                        var (long_, wide, lean) = shape[s];
                        float x = u - b.X, z = v - b.Z - lean * x * 0.5f, k = (1 - Hypot(x / long_, z / wide)) * wide + 16 * middle + 26 * swing * calm;
                        dry = Math.Max(dry, k);
                    }
                    // The reef: a frame of sand through all islands of a cell, with blue holes in it.
                    P cell = o.Cells[0];
                    foreach (P one in o.Cells) if (Math.Abs(u - one.X) < Math.Abs(u - cell.X)) cell = one;
                    float x1 = Math.Abs(u - cell.X), z1 = Math.Abs(v), reef = Math.Max(x1 - o.A - 60, z1 - o.B - 44) + 80 * large + 30 * middle;
                    tidal = Step(40, 0, reef);
                    if (o.InRow) tidal = Math.Max(tidal, Step(110, 70, z1 + 30 * middle) * Step(310, 260, Math.Abs(u)));
                    float bar = Math.Min(Math.Min(Math.Abs(x1 - o.A), x1), Math.Min(Math.Abs(z1 - o.B), Math.Abs(u) < 330 ? z1 : 999)) - 28, hole = Noise.At(_bx[n], _bz[n], 120, _seed + 60, 2) + 0.12f * middle;
                    foreach (var (g, _) in o.Greats) bar = Math.Min(bar, flat.To(g) - o.Isle - 34);
                    if (dry < 0 && isle < 0) lane[n] = Math.Max(lane[n], Math.Min(80 * (hole - 0.10f), bar) * tidal);
                    if (bed[n] == 0) bed[n] = -4.4f;
                    floor = 0.92f;
                    cliff *= 0.5f;
                }
                if (isle > dry) (dry, cliff, lift) = (isle, isle > -20 && o.Greats.Any(g => flat.To(g.At) < o.Isle + 30) ? 0 : 0.7f * cliff + 0.3f, 0);
                Dry[n] = dry;
                Height[n] = Form(n, dry, tidal, cliff, lift, floor);
                // At a ford the bank is a beach that tanks get up.
                if (ford[n] > 0 && lane[n] is < 0 and > -60) Height[n] = Mix(Height[n], Math.Min(Height[n], Table([0, 14, 46], [0.2f, 1.2f, 5.4f], -lane[n])), ford[n]);
                if (lane[n] > -10 && (dry < 4 || ford[n] > 0.5f && lane[n] > 0))
                {
                    float deep = Table([-10, 0, 8, 20], [1.0f, 0.2f, -1.8f, bed[n]], lane[n]);
                    if (Height[n] > -6) { float to = Mix(deep, Math.Max(deep, FordBed), ford[n]); if (to < Height[n]) Height[n] = to; else if (ford[n] > 0.5f && Height[n] < FordBed) Height[n] = FordBed; }
                    if (lane[n] > 2) Channel[n] = true;
                }
                else if (ford[n] > 0.5f && dry < 0 && Height[n] < FordBed) Height[n] = FordBed;
            }
        });
    }

    private void OpenHills(Dice d)
    {
        Sketch o = Open;
        float last = o.Last, road = o.B + o.Back;
        void Flat(float high, float highEnd, float half, float halfEnd, params P[] line) => AddHill(Laid(12, line), high, highEnd, half, halfEnd);
        if (o.Band)
            foreach (float side in (float[])[-1, 1])
                {
                    P On(float u, float v) => new(u, side * v);
                        // Behind the bases the land climbs into mountains, with room between them for second bases.
                        for (float u = -last - 330; u < last + 330; u += d.Between(84, 190))
                        {
                            float v = road + d.Between(96, 160) + (o.InRow && Math.Abs(u) < 150 ? 90 : 0), w = u + Sway(60);
                            // No two stand alike: some run back from the coast and lean far to one side, some lie along it, some are lone tops.
                            float lie = d.Between(-1, 1);
                            int kind = d.Of(5);
                            if (kind < 3) Flat(d.Between(8, 15), d.Between(18, 28), d.Between(26, 42), d.Between(50, 86), On(u, v), On(w + 60 * lie, v + d.Between(50, 90)), On(w + 170 * lie, v + d.Between(120, 200)), On(w + 300 * lie, v + d.Between(220, 360)));
                            else if (kind == 3) Flat(d.Between(9, 16), d.Between(12, 22), 30, d.Between(40, 62), On(u - 90, v + d.Between(30, 70)), On(u, v + d.Between(60, 120)), On(u + 110, v + d.Between(40, 150)));
                            else Flat(d.Between(14, 24), 9, d.Between(50, 72), 26, On(u, v + d.Between(50, 90)), On(u + 60 * lie, v + d.Between(110, 170)));
                            // Behind them the high mountains.
                            Flat(d.Between(14, 22), d.Between(20, 29), 60, 90, On(w - 80, v + d.Between(280, 340)), On(w + 90, v + d.Between(320, 420)));
                        }
                    if (o.InRow)
                    {
                        Flat(10, 19, 24, 42, On(Sway(10), o.B - 60), On(Sway(20), o.B + 30), On(Sway(20), o.B + 110), On(Sway(20), road + 46));
                        Flat(13, 8, 26, 14, On(10, o.B - 10), On(56, o.B + 24), On(92, o.B + 50));
                    }
                    // The capes at the mouth.
                    foreach (float end in o.West == Sketch.End.Sea ? (float[])[-1, 1] : [1])
                    {
                        Flat(d.Between(12, 20), 9, 38, 24, On(end * (last + 170), o.B + 40), On(end * (last + 214), o.B + 6), On(end * (last + 262), o.B - 6));
                        Flat(16, 26, 36, 70, On(end * (last + 176), o.B + 130), On(end * (last + 210), o.B + 220), On(end * (last + 190), o.B + 330));
                    }
                }
        else if (o.Story == Story.Peninsula)
        {
            foreach (float side in (float[])[-1, 1])
                foreach (float end in (float[])[-1, 1])
                {
                    // Crags stand on the coast, with a beach below that only the Ebb opens.
                    foreach (P c in o.Cells) Flat(d.Between(12, 17), d.Between(9, 13), 32, 22, new P(c.X + end * 98, side * (o.B + 40)), new P(c.X + end * 112, side * (o.B + 78)), new P(c.X + end * 124, side * (o.B + 104)));
                    if (o.InRow) Flat(d.Between(14, 20), 11, 34, 26, new P(end * Sway(20), side * (o.B - 90)), new P(end * 40, side * (o.B - 30)), new P(end * 120, side * (o.B + 30)));
                    else Flat(d.Between(14, 20), 10, 34, 22, new P(end * (last + 134), side * (o.B - 20)), new P(end * (last + 168), side * (o.B - 64)), new P(end * (last + 214), side * (o.B - 78)));
                }
            for (int k = 0; k < 5 && !o.InRow; k++) { float v = (k - 2) * 150 + Sway(30), u = -last - 520; if (Math.Abs(v) < 50) v += 90; Flat(12, 26, 36, 80, new P(u, v), new P(u - 90, v + Sway(40)), new P(u - 280, v + Sway(60))); }
        }
        else
            for (int s = 0; s < o.Bases.Length; s++)
                for (int k = -1; k <= 1; k += 2) { P b = o.Bases[s]; float f = o.Face[s]; Flat(d.Between(12, 20), d.Between(9, 15), 40, 28, b + new P(k * 142, f * -20), b + new P(k * 134, f * 26), b + new P(k * 108, f * 76)); }
    }

    private void OpenPlaces(List<(P At, float Reach)> woods, Dice d)
    {
        Sketch o = Open;
        for (int s = 0; s < Plan.Places; s++)
            foreach (int k in (int[])[-1, 1])
            {
                P b = o.Bases[s];
                float f = o.Face[s], far = o.Band ? o.Back + d.Between(40, 60) : o.Story == Story.Peninsula ? o.Back - 46 : 100;
                woods.Add((Laid(b + new P(k * d.Between(136, 176), -f * far)), d.Between(26, 36)));
                woods.Add((Laid(b + new P(k * d.Between(150, 178), f * d.Between(-14, 26))), d.Between(24, 34)));
                if (o.Band) woods.Add((Laid(b + new P(k * d.Between(20, 200), -f * d.Between(240, 360))), d.Between(38, 62)));
                _villages.Add(Laid(b + new P(k * 206, -f * (o.Band ? o.Back + 30 : o.Back - 40))));
            }
        if (o.Story == Story.Chain) return;
        foreach (float side in (float[])[-1, 1])
            foreach (float end in o.West == Sketch.End.Sea ? (float[])[-1, 1] : [1])
                _lights.Add(Laid(o.Band ? new P(end * (o.Last + 236), side * (o.Shore(o.Last + 236) + 24)) : new P(end * (o.Cape + 40), side * 70)));
    }
    private readonly List<P> _lights = [];
}
