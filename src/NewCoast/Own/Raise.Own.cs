using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

// The plan of a coast that a player has drawn: everything that a story decides elsewhere comes from his strokes.
internal sealed partial class Plan
{
    public readonly Layout? Drawn;
    /// <summary>Looked at between the steps: whoever draws on does not wait for land that nobody will see. It throws.</summary>
    public readonly Action Pause = () => { };

    public Plan(Layout layout, Action? pause = null)
    {
        Drawing d = layout.Drawing;
        (Drawn, Number, Places, Story, Climate, Dice) = (layout, d.Luck, layout.Bases.Length, Story.Drawn, Climate.Of(Drawing.Climates[d.Climate]), layout.Dice.Part(100));
        G = new Grid(d.WideM, d.HighM);
        Middle = new(d.WideM / 2f, d.HighM / 2f);
        (Start, Gap, StartR, Greats, Sites) = ([], [], [], [], []);
        _wide = Arms = new Ring(_ => 1);
        if (pause != null) Pause = pause;
    }
}

// And the land of such a plan.
internal sealed partial class Raise
{
    /// <summary>Metres inside what falls dry or stays dry, below 0 out in deep water; metres inside the hills and the woods of the drawing.</summary>
    private float[] _shoal = [], _crag = [], _grove = [];
    private Layout Drawn => Plan.Drawn!;

    private void DrawnLand()
    {
        foreach (P[] road in Drawn.Roads) Roads.Add(Grid.Curve(road, 8));
        foreach (P[] ramp in Drawn.Ramps) _ramps.Add(Grid.Curve(ramp, 8));
        foreach (P[] channel in Drawn.Channels) _channels.Add(Grid.Curve(channel, 8));
        DrawnKeep();
        DrawnGround();
        Plan.Pause();
        RaiseHills();
        Plan.Pause();
        CutCreeks();
        Plan.Pause();
        MakeHomes();
        SmoothRoads();
        TillFields();
        Plan.Pause();
        DrawnForts();
        GrowWoods();
        DrawnLights();
        BuildVillages();
        NameGround();
        Plan.Pause();
        (_shoal, _crag, _grove) = ([], [], []);
    }

    private void DrawnKeep()
    {
        Array.Fill(_keep, 400);
        void Free(List<P> line, float wide) => G.Along(line, 140, (n, far, _, _) => _keep[n] = Math.Min(_keep[n], far - wide));
        foreach (List<P> road in Roads) Free(road, 20);
        foreach (List<P> ramp in _ramps) Free(ramp, 34);
        foreach (List<P> channel in _channels) Free(channel, 46);
        foreach (P b in Drawn.Bases) G.Around(b, 280, (n, far) => _keep[n] = Math.Min(_keep[n], far - 130));
        foreach (var (at, great) in Drawn.Forts) G.Around(at, 330, (n, far) => _keep[n] = Math.Min(_keep[n], far - (great ? 122 : 86)));
        foreach (P at in Drawn.Villages) G.Around(at, 200, (n, far) => _keep[n] = Math.Min(_keep[n], far - 34));
    }

    private void DrawnGround()
    {
        Paper paper = Drawn.Paper;
        float[] dry = new float[G.Count], shoal = new float[G.Count], crag = new float[G.Count], grove = new float[G.Count], ford = new float[G.Count];
        // The rough edge of the brush becomes a shore: every place asks the paper a little beside itself. Beyond the paper its edge goes on.
        G.Rows(r =>
        {
            for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++)
            {
                int x = Math.Clamp(Floor(_bx[n] / Paper.Cell), 0, paper.Wide - 1), y = Math.Clamp(Floor(_bz[n] / Paper.Cell), 0, paper.High - 1);
                var kind = (Brush)paper.Kind[y * paper.Wide + x];
                if (kind is Brush.Land or Brush.Cliff or Brush.Wood) dry[n] = shoal[n] = 1; else if (kind == Brush.Flats) shoal[n] = 1; else if (kind == Brush.Ford) ford[n] = 1;
                if (kind == Brush.Cliff) crag[n] = 1; else if (kind == Brush.Wood) grove[n] = 1;
            }
        });
        // Whatever stands somewhere has ground under it, with a beach around it when that is the open sea.
        void Under(P at, float reach, float beach) => G.Around(at, reach + beach + 40, (n, _) =>
        {
            float inside = reach + 16 * Middle[n] + 5 * Small[n] - Hypot(_bx[n] - at.X, _bz[n] - at.Z);
            if (inside > 0) (dry[n], shoal[n], ford[n]) = (1, 1, 0); else if (inside > -beach) shoal[n] = 1;
        });
        foreach (P b in Drawn.Bases) Under(b, 132, 34);
        foreach (var (at, great) in Drawn.Forts) Under(at, great ? 118 : 80, 44);
        foreach (P at in Drawn.Villages) Under(at, 52, 26);

        float[] Edge(float[] mask, float soft, float most) { float[] even = G.Blur(mask, soft); return G.ToEdge(n => even[n] > 0.5f, most); }
        float[] inland = Edge(dry, 7, 330);
        _shoal = Edge(shoal, 7, 330);
        _crag = Edge(crag, 5, 120);
        _grove = Edge(grove, 6, 60);
        G.Change(_grove, (n, _, _) => _grove[n] > -59 ? _grove[n] + 15 * Large[n] + 15 * Middle[n] : _grove[n]); // clearings and tongues instead of the round brush
        float[] wade = ford.Any(f => f > 0) ? G.Blur(ford, 6) : [];
        _mild = new float[G.Count];
        Array.Fill(_mild, 1);
        foreach (List<P> road in Roads) G.Along(road, 60, (n, far, _, _) => _mild[n] = Math.Min(_mild[n], Step(20, 56, far)));

        G.Rows(row =>
        {
            for (int c = 0, n = row * G.Wide; c < G.Wide; c++, n++)
            {
                float large = Large[n], middle = Middle[n], small = Small[n], land = inland[n], rim = _shoal[n], h;
                if (land > 0)
                {
                    // Where the sea leaves the ground before it the land comes down as a beach, and where deep water comes near it is steep.
                    float beach = Step(6, 44, rim - land), cliff = Clamp(0.35f + 0.9f * large, 0, 1) * _mild[n] * (1 - 0.75f * beach);
                    h = Form(n, land, 1, cliff, 2.6f * Step(70, 230, land) * Clamp(0.5f + 0.8f * large + 0.3f * middle, 0, 1.4f), 1);
                }
                else if (rim > 0)
                {
                    float away = -land, sand = 1.0f + 0.26f * large + 0.20f * middle + 0.05f * small;
                    h = Table([0, 9, 26], [1.6f, 1.35f, 1], away) * (away < 26 ? Mix(1, sand, away / 26) : sand);
                    h = Math.Min(h, Table([0, 10, 34], [0.12f, 0.62f, 1.6f], rim + 5 * middle));
                }
                else
                {
                    float off = -rim, away = -land;
                    h = Math.Max(Table([0, 5, 9, 14, 24, 50, 100, 200, 320], [1.6f, 0.4f, -0.9f, -2.0f, -3.0f, -4.8f, -6.8f, -8.8f, -10], away * (1 + 0.2f * middle)), Table([0, 6, 16, 40, 90, 180], [0.12f, -0.9f, -2.3f, -4.2f, -6.6f, -8.8f], off * (1 + 0.2f * middle))) - 0.7f * large * Step(20, 60, off);
                    if (wade.Length > 0 && wade[n] > 0.02f && h < FordBed) h = Mix(h, FordBed, Step(0.05f, 0.45f, wade[n]));
                }
                (Dry[n], Height[n]) = (land, h);
            }
        });
        if (wade.Length > 0) for (int n = 0; n < wade.Length; n++) if (wade[n] >= 0.45f && Dry[n] < 0 && Height[n] < FordBed) Height[n] = FordBed;
    }

    /// <summary>No two harbours are alike: small arms and bights beside the pool, each with a creek that runs out into the land.</summary>
    private void DrawnCove(int s, P harbour, P look, float[] wave, float[] ragged)
    {
        Dice d = Plan.Dice.Part(700 + s);
        P side = new(-look.Z, look.X);
        int first = d.Of(2) * 2 - 1;
        for (int k = 0; k < 3; k++)
        {
            // One to each side, and one more along the way out. None towards the base: it needs its yard.
            float turn = k == 2 ? d.Between(-0.5f, 0.5f) : (k == 0 ? first : -first) * d.Between(0.75f, 1.35f), wide = k == 0 ? d.Between(19, 25) : d.Between(12, 19), away = d.Between(26, 38);
            P way = look * Cos(turn) + side * Sin(turn), mouth = harbour + way * away, end = mouth + (way * 0.8f + look * d.Between(0, 0.7f)) * d.Between(10, 34);
            G.Along(Grid.Curve([harbour, mouth, end], 6), 60, (n, far, t, _) => Basin[n] = Math.Max(Basin[n], Step(6, -5, far - wide * Table([0, 0.5f, 1], [1, 0.95f, 0.62f], t) + 9 * wave[n] + 5 * ragged[n])));
        }
    }

    /// <summary>The hills of the drawing: a narrow stroke gives a ridge, a wide one a mountain.</summary>
    private void DrawnHills(float[] top, float[] spur)
    {
        float[] torn = G.Noise(74, _seed + 33, 3);
        G.Rows(row =>
    {
        for (int c = 0, n = row * G.Wide; c < G.Wide; c++, n++)
        {
            if (_crag[n] < -40) continue;
            // The round edge of the brush breaks into spurs and gullies. At the water the rock stands as a cliff, without a slope before it.
            float inside = Math.Min(Math.Min(_crag[n] + 5 * spur[n] + 34 * torn[n], _keep[n]), Math.Min(3.2f * (Dry[n] - 4), Dry[n] + 40) + 4 * spur[n]);
            if (inside < -900) continue;
            float up = Clamp(inside / (46 * (1 + 0.35f * spur[n])), 0, 1);
            top[n] = Math.Max(top[n], (24 + 7 * Large[n] + 5 * Middle[n]) * (0.55f * up + 0.45f * up * Sqrt(up)) * Step(0, 4, inside));
            Hill[n] = Math.Max(Hill[n], inside);
        }
    });
    }

    private void DrawnForts()
    {
        Dice d = _dice.Part(6);
        float[] wave = G.Noise(15, _seed + 220, 3);
        string[] kinds = ["walls", "tower", "battery", "ruin"];
        int begin = d.Of(4), small = 0;
        foreach (var (at, great) in Drawn.Forts)
        {
            P middle = Snap(at), road = Entrance(at), wet = LowGround(at, great ? 260 : 210) ?? at - (road - at);
            // The gate looks to where people come from and the gap in the wall to the low ground, as well as the stamps allow.
            string name = $"{Climate.Fort}-{(great ? $"great-{(Plan.Places > 4 ? 3 : 2)}" : kinds[(begin + small++) % 4])}";
            Fortress best = null!;
            float least = float.MaxValue;
            for (int turn = 0; turn < (great ? 4 : 12); turn++)
            {
                var one = new Fortress(Stamp.Of(great ? name : $"{name}-{turn % 3}"), middle, great ? turn : turn / 3, great ? Climate.Name == "delta" ? 5.4f : 6.6f : Clamp(Height[G.At(middle)] + 1.6f, 5.2f, 7.4f), great, -1);
                float Lean(P way, P to) { P l = to - middle; return 1 - (way.X * l.X + way.Z * l.Z) / Math.Max(1, l.Long); }
                float cost = one.Holes.Where(h => !h.Gap).Min(h => Lean(h.Out, road)) + 0.8f * Lean(one.Weak.Out, wet);
                if (cost < least) (least, best) = (cost, one);
            }
            var (_, gap, way) = best.Weak;
            if (LowGround(gap + way * 40, 190) is { } low)
            {
                List<P> line = Grid.Curve([gap, gap + way * 30, (gap + way * 74 + low) * 0.5f, low], 8);
                G.Along(line, 110, (n, far, t, _) =>
                {
                    float k = far - 26 * t + 14 * Middle[n] + 3 * wave[n], most = Table([24, 40, 62], [0.95f, 1.35f, 5.2f], k) + 0.1f * Small[n];
                    if (Base[n] > -8 || Ramp[n] > 0 || k > 62) return;
                    if (Height[n] > most) Height[n] = most;
                    if (k < 42) (Dry[n], Hill[n]) = (Math.Min(Dry[n], -4), Math.Min(Hill[n], -8));
                });
            }
            Lay(best, great ? 15 : 11);
        }
    }

    /// <summary>From where one comes to a fort: along its road, or from the nearest base.</summary>
    private P Entrance(P fort)
    {
        foreach (List<P> road in Roads) if (road[^1].To(fort) < 30) for (int k = road.Count - 1; k >= 0; k--) if (road[k].To(fort) > 110) return road[k];
        return Drawn.Bases.MinBy(b => b.To(fort));
    }

    /// <summary>The nearest place that falls dry at low water.</summary>
    private P? LowGround(P from, float most)
    {
        for (float far = 0; far < most; far += 12)
            for (int k = 0; k < 24; k++)
            {
                P p = from + new P(Cos(k * Turn / 24), Sin(k * Turn / 24)) * far;
                if (p.X > 8 && p.Z > 8 && p.X < G.MapWide - 8 && p.Z < G.MapHigh - 8 && G.At(p) is var n && Dry[n] < -6 && Height[n] is > 0.2f and < 1.5f) return p;
                if (far == 0) break;
            }
        return null;
    }

    /// <summary>One or two lighthouses, where the land runs out furthest into the sea.</summary>
    private void DrawnLights()
    {
        for (int go = 0; go < 2; go++)
        {
            P best = default;
            float good = 0.62f;
            for (float z = 40; z < G.MapHigh - 40; z += 24)
                for (float x = 40; x < G.MapWide - 40; x += 24)
                {
                    P p = new(x, z);
                    if (Dry[G.At(p)] is < 8 or > 40 || Drawn.Bases.Any(b => b.To(p) < 190) || Drawn.Forts.Any(f => f.At.To(p) < 170) || _lights.Any(l => l.To(p) < 500)) continue;
                    int sea = 0;
                    for (int k = 0; k < 24; k++) if (_shoal[G.At(p + new P(Cos(k * Turn / 24), Sin(k * Turn / 24)) * (k % 2 == 0 ? 90 : 150))] < 0) sea++;
                    if (sea / 24f > good) (good, best) = (sea / 24f, p);
                }
            if (good <= 0.62f) return;
            _lights.Add(best);
        }
    }
}
