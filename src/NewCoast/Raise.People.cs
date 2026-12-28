using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

// What people have made of the land.
internal sealed partial class Raise
{
    /// <summary>High ground for each base, two ramps to the ring road, a harbour cut into its shore and the channel to deep water.</summary>
    private void MakeHomes()
    {
        Dice d = _dice.Part(5);
        float[] before = G.Blur(G.Fill((n, _, _) => Math.Max(0.4f, Height[n])), 7), ragged = G.Noise(9, _seed + 108, 3), wave = G.Noise(50, _seed + 110, 2);
        var onHill = new bool[G.Count]; // on the hill of a base
        for (int s = 0; s < Plan.Places; s++)
        {
            P home = Plan.Base(s), harbour = Plan.Harbour(s), look = harbour - home;
            look *= 1 / look.Long;
            float high = (Plan.Story is Story.Peninsula ? 8.6f : 7.0f) + d.Between(-0.3f, 0.3f), room = d.Between(104, 110), edge = d.Between(1.6f, 2.8f), lean = d.Between(0.90f, 0.97f);
            P[] water = [.. Grid.Curve([harbour, .. _channels[s].Skip(1)], 8)];
            // A cove: a round pool for the yard, a narrow neck, and a mouth that opens like a funnel.
            float neck = d.Between(0.38f, 0.55f), open = d.Between(36, 42);
            G.Along(water, 90, (n, far, t, _) =>
            {
                float half = Table([0, neck, 0.8f, 1], [28, 21, 30, open], t);
                Basin[n] = Math.Max(Basin[n], Step(half + 8, half - 3, far + 8 * wave[n] + 3 * ragged[n]));
            });
            G.Around(harbour, 60, (n, far) => Basin[n] = Math.Max(Basin[n], Step(39, 28, far + 7 * wave[n] + 3 * ragged[n])));
            if (Plan.Drawn != null) DrawnCove(s, harbour, look, wave, ragged);
            G.Around(home, 190, (n, _) =>
            {
                float x = _bx[n] - home.X, z = _bz[n] - home.Z, u = x * look.X + z * look.Z, v = z * look.X - x * look.Z;
                float p = room + 12 * Middle[n] - Hypot(u / lean, v * lean) + 12 * Step(78, 48, Hypot(u - harbour.To(home), v)); // it holds the harbour in its arms
                if (p <= Base[n]) return;
                Base[n] = p;
                float top = p + edge * ragged[n] > 0 ? 1 : 0;
                if (top > 0) onHill[n] = true; // a low cliff all around: tanks take the ramps
                Height[n] = Math.Min(Height[n], Mix(high - 3.3f, 99, Step(-14, -50, p)));
                Height[n] = Mix(Height[n], high + 0.22f * Large[n], top);
                if (p > -1) (Dry[n], Hill[n]) = (Math.Max(Dry[n], 20), Math.Min(Hill[n], -p));
            });
            for (int k = 0; k < 2; k++)
                G.Along(_ramps[2 * s + k], 44, (n, far, t, _) =>
                {
                    float tip = Plan.Story == Story.Chain ? 24 * Step(0.62f, 1, t) : 0, r = Step(37, 20, far + tip + (4 + 0.3f * tip) * wave[n]) * Step(1, 0.88f, t) * (1 - Basin[n]);
                    if (r <= Ramp[n]) return;
                    Ramp[n] = r;
                    float fall = Clamp((t - 0.06f) / 0.86f, 0, 1);
                    Height[n] = Mix(Height[n], Mix(high, Math.Max(before[n], 3.4f), fall), r);
                    if (r > 0.5f) (Dry[n], Hill[n]) = (Math.Max(Dry[n], 12), Math.Min(Hill[n], -4));
                });
        }
        G.Change(Height, (n, _, _) => Basin[n] <= 0 ? Height[n] : Mix(Height[n], Math.Min(Height[n], -2.7f + 0.3f * Middle[n]), Basin[n]));
        // A quay wall between the hill of a base and the flats beside its harbour: who comes from there takes the ramps too.
        G.Change(Height, (n, _, _) => onHill[n] && Basin[n] > 0 && Ramp[n] < 0.02f ? Basin[n] < 0.5f ? Math.Max(Height[n], 5.6f + 0.22f * Large[n]) : Math.Min(Height[n], -1.6f) : Height[n]);
        // A ring of deep water must reach the channels, and outer channels go on into the sea.
        for (int n = 0; n < G.Count; n++) if (Basin[n] > 0.5f) (Dry[n], Hill[n]) = (Math.Min(Dry[n], -4), Math.Min(Hill[n], -9));
    }

    private void SmoothRoads()
    {
        float[] even = G.Blur(Height, 9), wave = G.Noise(24, _seed + 200, 2);
        foreach (List<P> road in Roads)
            G.Along(road, 40, (n, far, _, _) =>
            {
                RoadFar[n] = Math.Min(RoadFar[n], far + 1.6f * wave[n]);
                float k = Step(26, 11, far + 3 * wave[n]) * (1 - Ramp[n]) * Step(4, -4, Base[n]) * (1 - Basin[n]);
                bool wet = Dry[n] < -3 && Plan.Story is not (Story.Volcano or Story.Lagoon);
                if (wet || k <= 0) return;
                Height[n] = Mix(Height[n], Math.Max(even[n], 3.55f), k);
                if (k > 0.5f) (Dry[n], Hill[n]) = (Math.Max(Dry[n], 8), Math.Min(Hill[n], -3));
            });
        foreach (Span bridge in Bridges)
            G.Along([bridge.From, bridge.To], 26, (n, far, t, _) => { if (t is > 0.01f and < 0.99f && far < 20) RoadFar[n] = 99; });
        // Ground where a second base can stand: level, between two bases, on the land side of the road.
        foreach (P site in Plan.Sites)
            G.Around(site, 60, (n, far) =>
            {
                float k = Step(50, 36, far + 5 * wave[n]) * Step(0, 14, Dry[n]);
                Height[n] = Mix(Height[n], Math.Max(3.9f, even[n]), k);
            });
    }

    /// <summary>Fields of old times, each with its own shape. In a delta the low ones are rice: the Flood covers them, and the dykes between them stay dry.</summary>
    private void TillFields()
    {
        if (!Climate.Fields || Plan.Story is Story.Chain or Story.Volcano or Story.Fjord or Story.Lagoon) { Array.Fill(Border, 99); return; }
        const float size = 54;
        bool rice = Climate.Name == "delta";
        G.Rows(row =>
        {
            for (int c = 0, n = row * G.Wide; c < G.Wide; c++, n++)
            {
                float x = G.X(c) + 3 * Middle[n], z = G.Z(row) + 3 * Middle[n], first = 1e9f, second = 1e9f, luck = 0, ax = 0, az = 0, bx = 0, bz = 0;
                int gx = Exact.Floor(x / size), gz = Exact.Floor(z / size);
                for (int k = 0; k < 9; k++)
                {
                    int i = gx + k % 3 - 1, j = gz + k / 3 - 1;
                    float px = (i + 0.5f + 0.80f * (Noise.Luck(i, j, _seed + 300) - 0.5f)) * size, pz = (j + 0.5f + 0.80f * (Noise.Luck(i, j, _seed + 301) - 0.5f)) * size, d = (x - px) * (x - px) + (z - pz) * (z - pz);
                    if (d < first) { (second, bx, bz) = (first, ax, az); (first, ax, az, luck) = (d, px, pz, Noise.Luck(i, j, _seed + 302)); } else if (d < second) (second, bx, bz) = (d, px, pz);
                }
                Border[n] = (second - first) / (2 * Math.Max(1, Hypot(ax - bx, az - bz)));
                Parcel[n] = luck;
                bool free = (_grove.Length == 0 || _grove[n] < -6) && Dry[n] > 13 && Hill[n] < -7 && Base[n] < -11 && Ramp[n] < 0.02f && RoadFar[n] > 9 && Basin[n] < 0.01f && _keep[n] > -78;
                Tilled[n] = free && Large[n] + 0.5f * (luck - 0.5f) > -0.32f;
                if (!Tilled[n] || !rice || luck > 0.62f) continue;
                float edge = Math.Min(Math.Min(Border[n] - 3.4f, RoadFar[n] - 10), Math.Min(Dry[n] - 14, Math.Min(-Hill[n] - 8, -Base[n] - 12)));
                Height[n] = Mix(Height[n], 1.32f + 0.5f * (luck - 0.3f), Step(0, 6.5f, edge));
            }
        });
    }

    // ---- Fortresses ----

    private void BuildForts()
    {
        Dice d = _dice.Part(6);
        string style = Climate.Fort;
        float[] wave = G.Noise(15, _seed + 220, 3);
        foreach (var (at, corners, quarters) in Plan.Greats) Lay(new Fortress(Stamp.Of($"{style}-great-{corners}"), Snap(at), quarters, Climate.Name == "delta" || Plan.Story == Story.Lagoon ? 5.4f : 6.6f, true, -1), 15);
        string[] kinds = ["walls", "tower", "battery", "ruin"];
        int begin = d.Of(4);
        for (int q = 0; q < Plan.Places; q += 2)
        {
            // The gate looks to the ring road and the gap in the wall to the water, as well as twelve directions allow.
            P road = Plan.FromFort(q, 90) - Plan.Fort(q);
            int turn = (int)MathF.Floor(Atan2(road.Z, road.X) / Turn * 12 + 0.5f) % 12;
            if (turn < 0) turn += 12;
            Stamp stamp = Stamp.Of($"{style}-{kinds[(begin + q / 2) % 4]}-{turn % 3}");
            P middle = Snap(Plan.Fort(q));
            float floor = Clamp(Height[G.At(middle)] + 1.6f, 5.2f, 7.4f);
            Fortress fort = new(stamp, middle, turn / 3, floor, false, q);
            // Before the gap the ground lies low, down to the flats, so that only the Ebb opens it.
            {
                var (_, at, way) = fort.Weak;
                var line = new List<P> { at, at + way * 30, Plan.FromFort(q, -100), Plan.FromFort(q, -156) };
                G.Along(line, 110, (n, far, t, _) =>
                {
                    float k = far - 26 * t + 14 * Middle[n] + 3 * wave[n], most = Table([24, 40, 62], [0.95f, 1.35f, 5.2f], k) + 0.1f * Small[n];
                    if (Base[n] > -8 || Ramp[n] > 0 || k > 62) return;
                    if (Height[n] > most) Height[n] = most;
                    if (k < 42) (Dry[n], Hill[n]) = (Math.Min(Dry[n], -4), Math.Min(Hill[n], -8));
                });
            }
            Lay(fort, 11);
        }
    }

    private static P Snap(P p) => new(2 * Exact.Floor(p.X / 2), 2 * Exact.Floor(p.Z / 2));

    /// <summary>Lays a stamp on the land. Outside it a bank meets the ground, and a road leads from each gate down or up to it.</summary>
    private void Lay(Fortress fort, float skirt)
    {
        Forts.Add(fort);
        Stamp stamp = fort.Stamp;
        int left = G.Column(fort.Middle.X + 1) - stamp.Half, top = G.Row(fort.Middle.Z + 1) - stamp.Half, wide = 2 * stamp.Half;
        const int pad = 70;
        int size = wide + 2 * pad;
        byte Flag(int c, int r) => (uint)(c - pad) < (uint)wide && (uint)(r - pad) < (uint)wide ? stamp.Flags[stamp.Cell(c - pad, r - pad, fort.Quarters)] : (byte)0;
        float[] off = Distance.To(size, size, i => (Flag(i % size, i / size) & 8) != 0, 120, 2);
        var land = new float[size * size];
        for (int i = 0; i < land.Length; i++) land[i] = Height[Math.Clamp(top - pad + i / size, 0, G.High - 1) * G.Wide + Math.Clamp(left - pad + i % size, 0, G.Wide - 1)];
        int World(int i) => (top - pad + i / size) * G.Wide + left - pad + i % size;
        var holes = fort.Holes.ToArray();
        Parallel.For(0, size * size, i =>
        {
            int n = World(i);
            float bank = skirt * (1 + 0.25f * Middle[n]), k = Step(bank, 0, off[i]), h = Mix(land[i], fort.Floor, k);
            byte flag = Flag(i % size, i / size);
            Level[n] = Math.Max(Level[n], Step(bank * 0.8f, 0, off[i]));
            float x = G.X(n % G.Wide), z = G.Z(n / G.Wide);
            foreach (var (_, at, way) in holes)
            {
                float u = (x - at.X) * way.X + (z - at.Z) * way.Z, v = Math.Abs((z - at.Z) * way.X - (x - at.X) * way.Z) + 0.9f * Small[n];
                if (u < 0 || u > 90 || v > 30) continue;
                // The road begins where the wall ends and climbs a fifth of a metre for each metre.
                float begin = 7, grade = 0.17f, reach = grade * Math.Max(0, u - begin), road = fort.Floor + Clamp(land[i] - fort.Floor, -reach, reach), lane = Step(17, 7.5f, v - 0.05f * u);
                h = Mix(h, road, lane);
                if (Math.Abs(road - land[i]) > 0.1f || off[i] <= 0) Way[n] = Math.Max(Way[n], Step(8.5f, 6, v - 0.05f * u));
            }
            if ((flag & 8) != 0)
            {
                int cell = stamp.Cell(i % size - pad, i / size - pad, fort.Quarters);
                h = fort.Floor + stamp.Up[cell] / 100f;
                Built[n] = (byte)(flag & 3);
                Court[n] = (flag & 4) != 0;
                Way[n] = Court[n] ? stamp.Shares[0][cell] / 15f : Way[n];
                (Rubble[n], Garden[n]) = (stamp.Shares[1][cell] / 15f, stamp.Shares[2][cell] / 15f);
            }
            if (off[i] < bank + 2) { if (off[i] < bank * 0.7f) Dry[n] = Math.Max(Dry[n], 3); Hill[n] = Math.Min(Hill[n], -4); RoadFar[n] = Math.Max(RoadFar[n], 9); }
            Height[n] = h;
        });
    }

    // ---- Woods and villages ----

    private void GrowWoods()
    {
        Dice d = _dice.Part(7);
        float R = Plan.R, road = Plan.Road;
        var woods = new List<(P At, float Reach)>();
        if (Plan.Open != null) OpenPlaces(woods, d);
        for (int s = 0; Plan.Open == null && Plan.Drawn == null && s < Plan.Places; s++)
            foreach (int k in (int[])[-1, 1])
            {
                // Everybody gets woods of the same size at about the same places, so that nobody has an army in the trees beside the door.
                float half = Turn / Plan.Places / 2;
                woods.Add((Plan.At(road + Plan.Land * d.Between(34, 52), Plan.Start[s] + k * half * d.Between(0.50f, 0.66f)), d.Between(24, 33)));
                woods.Add((Plan.At(R - Plan.Land * d.Between(-10, 30), Plan.Start[s] + k * half * d.Between(0.66f, 0.76f)), d.Between(24, 34)));
                if (Plan.Inward) woods.Add((Plan.At(R + d.Between(200, 330), Plan.Start[s] + k * half * d.Between(0.2f, 0.9f)), d.Between(36, 60)));
            }
        float[] wave = G.Noise(30, _seed + 230, 3), field = new float[G.Count];
        Array.Fill(field, -99);
        if (Plan.Drawn != null) G.Change(field, (n, _, _) => _grove[n] + 7 * wave[n] + 2 * Small[n]);
        foreach (var (at, reach) in woods)
            G.Around(at, reach * 1.9f, (n, _) => field[n] = Math.Max(field[n], reach * 1.12f - Hypot(_bx[n] - at.X, _bz[n] - at.Z) + 13 * wave[n] + 4 * Small[n]));
        // On green hills trees climb the flanks. That is only to be seen: nobody gets up there anyway.
        bool green = Climate.Name is "coral" or "delta" or "storm" or "autumn";
        G.Change(Wood, (n, _, _) =>
        {
            float free = Step(10, 22, Dry[n]) * Step(-8, -14, Base[n]) * (1 - Step(0, 0.3f, Ramp[n])) * Step(8, 14, RoadFar[n]) * (1 - Step(0, 0.05f, Level[n])) * Step(2.7f, 3.1f, Height[n]) * (1 - Basin[n]);
            float hill = green && Hill[n] > 0 ? Step(-0.05f, 0.25f, wave[n] + 0.4f * Large[n]) * 0.9f : 0;
            return free * Math.Max(Step(-2, 5, field[n]) * (Hill[n] < -3 ? 1 : 0.8f), hill) * (Tilled[n] && Border[n] < 5 && Climate.Name == "delta" ? 0 : 1);
        });
    }

    private void BuildVillages()
    {
        Dice d = _dice.Part(8);
        float[] lean = G.Slope(G.Blur(Height, 3)), soft = G.Blur(Height, 9);
        float half = Turn / Plan.Places / 2;
        if (Plan.Drawn != null) _villages.AddRange(Plan.Drawn.Villages);
        for (int s = 0; Plan.Open == null && Plan.Drawn == null && s < Plan.Places; s++)
            foreach (int k in (int[])[-1, 1]) _villages.Add(Plan.At(Plan.Road + Plan.Land * 30, Plan.Start[s] + k * half * 0.80f));
        for (int v = 0; v < _villages.Count; v++)
        {
            P middle = _villages[v];
            int want = Plan.Drawn != null ? 7 : 4;
            for (int go = 0; go < 260 && want > 0; go++)
            {
                P at = new(2 * Exact.Floor((middle.X + 21 * d.Bell()) / 2), 2 * Exact.Floor((middle.Z + 21 * d.Bell()) / 2));
                int n = G.At(at);
                if (at.X < 24 || at.Z < 24 || at.X > G.MapWide - 24 || at.Z > G.MapHigh - 24) continue;
                if (Dry[n] < 12 || Hill[n] > -8 || Base[n] > -18 || Ramp[n] > 0.01f || RoadFar[n] < 9 || Level[n] > 0 || lean[n] > 0.16f || Height[n] < 3.3f || Way[n] > 0) continue;
                if (Houses.Exists(h => Hypot(h.X - at.X, h.Z - at.Z) < 16)) continue;
                string name = Climate.Houses[Math.Abs(4 - want) % Climate.Houses.Length];
                float turn = Atan2(soft[n - 3] - soft[n + 3], soft[n - 3 * G.Wide] - soft[n + 3 * G.Wide]) + (d.Luck(0.35f) ? Pi / 2 : 0) + d.Between(-0.12f, 0.12f);
                Houses.Add(new(name, at.X, at.Z, name == "farmhouse" ? 0.8f : name.StartsWith("house") ? 0.8f : d.Between(0.95f, 1.15f), turn, 0.15f));
                want--;
            }
        }
        // A lighthouse where the land looks out to sea, on every second headland.
        for (int q = 1; Plan.Open == null && Plan.Drawn == null && q < Plan.Places; q += 2)
            if (!Plan.Inward || q == Plan.Mouth) foreach (int k in Plan.Inward ? (int[])[-1, 1] : [1]) _lights.Add(Plan.At(Plan.R + (Plan.Inward ? 150 : 112), Plan.Gap[q] + k * (Plan.Inward ? 100 : 60) / Plan.R));
        foreach (P seek in _lights)
            {
                int best = -1;
                float good = 0;
                for (int dz = -46; dz <= 46; dz += 2)
                    for (int dx = -46; dx <= 46; dx += 2)
                    {
                        P at = new(2 * Exact.Floor((seek.X + dx) / 2), 2 * Exact.Floor((seek.Z + dz) / 2));
                        int n = G.At(at);
                        if (at.X < 16 || at.Z < 16 || at.X > G.MapWide - 16 || at.Z > G.MapHigh - 16 || Dry[n] < 5 || Hill[n] > -5 || lean[n] > 0.3f || Base[n] > -10 || RoadFar[n] < 12 || Ramp[n] > 0) continue;
                        float value = 60 - Math.Abs(Dry[n] - 14) - 0.2f * Hypot(dx, dz);
                        if (value > good) (good, best) = (value, n);
                    }
                if (best >= 0) Houses.Add(new("lighthouse", G.X(best % G.Wide) - 1, G.Z(best / G.Wide) - 1, 1.3f, 0.4f, 0.3f));
            }
    }

    /// <summary>What the rules call each cell.</summary>
    private void NameGround()
    {
        float[] lean = G.Slope(Height);
        bool dunes = Plan.Story == Story.Lagoon || Plan.Drawn != null && Climate.Name == "desert";
        G.Rows(r =>
        {
            for (int c = 0, n = r * G.Wide; c < G.Wide; c++, n++)
            {
                float h = Height[n];
                Soil kind = Climate.Shore;
                if (Climate.Shore == Soil.Reef && (h > 0.95f || h < -2)) kind = Soil.Sand;
                if (h < 1.25f && Climate.Shore == Soil.Sand && Middle[n] + 0.3f * Small[n] > 0.42f) kind = Climate.Name == "storm" ? Soil.Mud : Soil.Gravel;
                if (Story.Bay == Plan.Story && h is > 0.3f and < 1.3f && Large[n] > 0.36f && Small[n] > -0.1f && Creek[n] == 0) kind = Soil.Meadow;
                if (h > 2.6f + 0.2f * Small[n]) kind = Climate.Land;
                if (Climate.Snow > 0 && h > 3.1f && Snow(n) > 0.55f) kind = Soil.Snow;
                if (dunes && h > 3.2f && Large[n] > 0.16f) kind = Soil.Dune;
                if (Tilled[n]) kind = h < 2.2f ? Soil.Farm : Border[n] < 1.3f && Climate.Name == "storm" && Noise.Luck((int)(Parcel[n] * 9999), 3, _seed) < 0.75f && Middle[n] < 0.35f ? Soil.Hedge : Parcel[n] < 0.55f ? Soil.Field : kind;
                if (lean[n] > 0.62f && h > 1) kind = Soil.Rock;
                if (Base[n] > 3) kind = Soil.Packed;
                if (Wood[n] > 0.5f) kind = Climate.Wood;
                if (RoadFar[n] < 4 && h > 2.4f && Base[n] < 12 || Ramp[n] > 0.5f && Base[n] < 4 && h > 2) kind = Soil.Road;
                if (Level[n] > 0.6f && h > 1.5f) kind = Way[n] > 0.5f ? Soil.Road : Court[n] ? Soil.Packed : kind is Soil.Rock ? Soil.Rock : Climate.Land;
                if (Hill[n] > 4) kind = Soil.Block;
                if (Built[n] != 0) kind = Built[n] == 1 ? Soil.Wall : Built[n] == 3 ? Soil.House : Soil.Block;
                if (Climate.Ice && h < -0.05f && Frozen(n)) (kind, Ice[n]) = (Soil.Ice, true);
                Kind[n] = kind;
            }
        });
        foreach (Piece house in Houses)
        {
            int c = G.Column(house.X + 1), r = G.Row(house.Z + 1), half = house.Name is "farmhouse" or "norman-b" || house.Name.StartsWith("house") ? 3 : 2;
            for (int dr = -half; dr < half; dr++)
                for (int dc = -half; dc < half; dc++) Kind[(r + dr) * G.Wide + c + dc] = house.Name == "lighthouse" ? Soil.Block : Soil.House;
        }
    }

    /// <summary>How much snow lies on a place, 0 to 1: more on high ground and in the shade, little near the sea.</summary>
    public float Snow(int n) => Climate.Snow * Step(0.02f, 0.30f, 0.055f * (Height[n] - 4.5f) + 0.5f * Large[n] + 0.25f * Middle[n] + 0.05f * Small[n]) * Step(8, 24, Dry[n]);

    /// <summary>The sheltered water freezes at Ebb: the sound in the middle and the straits. The fjords of the harbours and the open sea never do.</summary>
    public bool Frozen(int n)
    {
        if (Basin[n] > 0 || Channel[n]) return false;
        if (Plan.Drawn != null) return _shoal[n] > -16 - 14 * Large[n]; // a shelf around the flats
        if (Plan.Open is { } open) return open.Flat(new P(_bx[n], _bz[n]) - Plan.Middle).X < open.Last + 60 + 40 * Large[n];
        return false;
    }
}
