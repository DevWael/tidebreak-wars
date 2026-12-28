using static TidebreakWars.NewCoast.Exact;

namespace TidebreakWars.NewCoast;

/// <summary>
/// What the player sees of a coast: height, colour and materials for each metre of the world, and everything that stands on it. It is painted over the land of the rules and changes
/// nothing about it: between the middles of the cells the ground is only drawn finer.
/// </summary>
public sealed class View
{
    /// <summary>The size of the world in m, with 320 m around the map.</summary>
    public int Wide { get; }
    public int High { get; }
    /// <summary>In m.</summary>
    public float[] Height { get; }
    /// <summary>Red, green and blue for each metre, as web colours are.</summary>
    public byte[] Colour { get; }
    /// <summary>Two pictures with the shares of four materials each.</summary>
    public byte[][] Share { get; }
    /// <summary>Which of the sixteen materials the eight are.</summary>
    public byte[] Palette { get; }
    public Piece[] Pieces { get; }
    /// <summary>How much of the sea freezes, or null.</summary>
    public byte[]? Ice { get; }
    /// <summary>Light and air, as in a NAME.view.</summary>
    public string Look { get; }

    private readonly record struct Tone(float R, float G, float B)
    {
        public static Tone operator *(Tone a, float k) => new(a.R * k, a.G * k, a.B * k);
        public Tone To(Tone b, float t) { t = Clamp(t, 0, 1); return new(R + (b.R - R) * t, G + (b.G - G) * t, B + (b.B - B) * t); }
        /// <summary>From a web code to light. The curve is x^2.2, written with roots because of Exact.</summary>
        public static Tone Of(string code)
        {
            float One(int at) { float v = Convert.ToInt32(code.Substring(at, 2), 16) / 255f, root = Sqrt(Sqrt(v)); return v * v * Sqrt(root) * (0.93f + 0.07f * v); }
            return new(One(0), One(2), One(4));
        }
    }

    private static readonly byte[] _web = [.. Enumerable.Range(0, 4097).Select(n => (byte)(Root(n / 4096f) * 255 + 0.5f))];
    // The other way round: v^(1/2.2), found by halving.
    private static float Root(float light)
    {
        float low = 0, high = 1;
        for (int n = 0; n < 24; n++) { float v = (low + high) / 2; if (v * v * Sqrt(Sqrt(Sqrt(v))) * (0.93f + 0.07f * v) < light) low = v; else high = v; }
        return low;
    }

    private readonly Raise _land;
    private readonly Grid G;
    private readonly int _seed;

    internal View(Raise land)
    {
        (_land, G, _seed) = (land, land.G, land.Plan.Number % 100_000 * 7 + 13);
        (Wide, High) = (G.Wide * 2, G.High * 2);
        Climate climate = land.Climate;
        Look = climate.Look;
        Palette = [.. climate.Paints.Select(p => (byte)p)];
        (Height, Colour, Share) = (new float[Wide * High], new byte[Wide * High * 3], [new byte[Wide * High * 4], new byte[Wide * High * 4]]);
        if (climate.Ice) Ice = new byte[Wide * High];
        PaintAll();
        Pieces = [.. land.Forts.SelectMany(Furnish), .. land.Houses, .. Plants()];
    }

    private static IEnumerable<Piece> Furnish(Fortress fort)
    {
        foreach (Piece p in fort.Stamp.Pieces)
        {
            P at = fort.Place(p.X, p.Z);
            // A quarter clockwise on the map is a quarter back for a model, which turns from south to east.
            yield return p with { X = at.X, Z = at.Z, Turn = p.Turn - fort.Quarters * Pi / 2 };
        }
    }

    private void PaintAll()
    {
        Raise l = _land;
        Climate climate = l.Climate;
        Tone[] wet = [.. climate.Wet.Select(Tone.Of)], green = [.. climate.Green.Select(Tone.Of)], stone = [.. climate.Stone.Select(Tone.Of)], yard = [.. climate.Yard.Select(Tone.Of)], track = [.. climate.Track.Select(Tone.Of)], floor = [.. climate.Floor.Select(Tone.Of)];
        Tone foam = Tone.Of("c9c4b4"), snow = Tone.Of("e6ecf2"), blue = Tone.Of("a8bccb"), slab = Tone.Of(climate.Fort is "desert" ? "bfa27c" : climate.Fort is "ash" ? "6e6a64" : climate.Fort is "coral" ? "c9bd9c" : "8c867a"), salt = Tone.Of("f0ebe0"), marsh = Tone.Of("96413c"), sulphur = Tone.Of("a89a52"), rust = Tone.Of("8e5a3a"), corn = Tone.Of("b09a4a"), rice = Tone.Of("7f9a3c"), young = Tone.Of("5c8a30"), plough = Tone.Of("7d6444"), lava = Tone.Of("2b2b2f");
        string name = climate.Name;
        Story story = l.Plan.Story;
        bool ash = name == "ash", desert = name == "desert", autumn = name == "autumn", coral = name == "coral", delta = name == "delta";
        float[] lean = G.Slope(l.Height), hollow = G.Blur(l.Height, 7);
        Paint[] paints = climate.Paints;
        int Slot(Paint p) => Array.IndexOf(paints, p);
        int sand = 0, land = 1, rock = 2, soil = 3, extra = 4, ripples = Slot(Paint.Ripples), under = desert ? 6 : name == "coral" ? 4 : 6, paving = Slot(Paint.Paving), gravel = Slot(Paint.Gravel), snowSlot = Slot(Paint.Snow), saltSlot = Slot(Paint.Salt);

        Parallel.For(0, High, row =>
        {
            Span<float> share = stackalloc float[8];
            float gz = (row + 0.5f) / 2 - 0.5f, z = row + 0.5f - Grid.Beyond;
            int r0 = Math.Clamp((int)MathF.Floor(gz), 0, G.High - 2);
            float fz = Clamp(gz - r0, 0, 1);
            for (int column = 0, at = row * Wide; column < Wide; column++, at++)
            {
                float gx = (column + 0.5f) / 2 - 0.5f, x = column + 0.5f - Grid.Beyond;
                int c0 = Math.Clamp((int)MathF.Floor(gx), 0, G.Wide - 2);
                float fx = Clamp(gx - c0, 0, 1);
                int n0 = r0 * G.Wide + c0, n1 = n0 + 1, n2 = n0 + G.Wide, n3 = n2 + 1, near = (fx < 0.5f ? n0 : n1) + (fz < 0.5f ? 0 : G.Wide);
                float w0 = (1 - fx) * (1 - fz), w1 = fx * (1 - fz), w2 = (1 - fx) * fz, w3 = fx * fz;
                float Get(float[] f) => f[n0] * w0 + f[n1] * w1 + f[n2] * w2 + f[n3] * w3;

                float h = Get(l.Height), large = Get(l.Large), middle = Get(l.Middle), small = Get(l.Small), slope = Get(lean), hill = Get(l.Hill), home = Get(l.Base), dry = Get(l.Dry);
                float fine = Noise.At(x, z, 3.4f, _seed + 1, 2), grain = Noise.At(x, z, 8.5f, _seed + 2, 3), patch = Noise.At(x, z, 24, _seed + 3, 3), run = Noise.At((x * 0.94f + z * 0.34f) / 3.5f, z * 0.94f - x * 0.34f, 24, _seed + 4, 3);
                float level = Get(l.Level), way = Get(l.Way), wood = Get(l.Wood), far = Get(l.RoadFar), creek = Get(l.Creek), ramp = Get(l.Ramp);
                byte built = l.Built[near];
                bool court = l.Court[near];
                float rough = hill > 0 && built == 0 && level < 0.01f ? Step(0, 6, hill) : 0;
                h += rough * (0.55f * fine + 0.5f * grain) + (built == 0 && level < 0.5f ? 0.03f * fine : 0);
                Height[at] = h;
                share.Clear();
                share[sand] = 1;

                // The flats: dark where they are wet, with runnels and what the sea has left.
                float high = h + 0.35f * middle + 0.12f * grain;
                Tone t = wet[0].To(wet[1], Step(-1.4f, 0.5f, high)).To(wet[2], Step(0.6f, 1.7f, high));
                t = t.To(wet[1] * 0.86f, 0.55f * Step(0.05f, 0.5f, run) * Step(1.8f, 0.9f, h));
                t = t.To(wet[3], 0.6f * Step(0.16f, 0.5f, patch + 0.3f * fine) * Step(1.9f, 1.0f, h));
                t = t.To(foam, 0.35f * Step(0.22f, 0.03f, Math.Abs(h - 1.72f - 0.22f * small)) * Step(-0.2f, 0.4f, grain));
                t = t.To(wet[0], 0.6f * Step(0.1f, 0.9f, creek));
                float rippled = Step(1.35f, 0.7f, h);
                Lay(share, ripples, 0.65f * rippled * Step(-0.3f, 0.2f, middle));
                if (saltSlot >= 0 && story == Story.Lagoon) { float s = Step(-0.05f, 0.22f, large + 0.5f * patch) * Step(0.35f, 0.75f, h) * Step(1.9f, 1.3f, h); t = t.To(salt, 0.88f * s); Lay(share, saltSlot, 0.9f * s); }
                if (ash) { float s = Step(0.12f, 0.45f, patch) * Step(0.3f, 0.8f, h) * Step(1.8f, 1.2f, h); t = t.To(sulphur, 0.4f * s).To(rust, 0.4f * Step(0.2f, 0.5f, middle) * s); }
                if (coral) { t = t.To(Tone.Of("8fa58a"), 0.5f * Step(0.2f, 0.45f, grain + 0.6f * middle) * Step(0.9f, 0.3f, h)); Lay(share, 6, 0.35f * Step(0.1f, 0.4f, patch) * Step(1, 0.5f, h)); }

                // The land above the highest water.
                float cover = Step(2.45f, 3.25f, h + 0.35f * small + 0.2f * fine);
                if (autumn || story == Story.Bay && !ash) { float m = Step(1.5f, 1.9f, h + 0.25f * small) * Step(3.1f, 2.6f, h) * Step(-0.3f, 0.1f, patch); t = t.To(autumn ? marsh : Tone.Of("70783f"), 0.8f * m); Lay(share, land, 0.7f * m); }
                Tone g = green[0].To(green[1], Step(-0.3f, 0.4f, middle + 0.4f * small + 0.45f * grain + 0.25f * fine)).To(green[2], 0.75f * Step(0.1f, 0.4f, large + 0.45f * patch + 0.3f * grain + 0.2f * fine)).To(green[3], 0.7f * Step(0.24f, 0.44f, patch - 0.4f * large + 0.35f * grain + 0.22f * fine));
                g *= 1 + 0.16f * grain + 0.09f * fine;
                if (ash)
                {
                    // Old lava between the moss, in long tongues.
                    float flow = Step(0.02f, 0.16f, Noise.At((x * 0.8f + z * 0.6f) / 2.4f, z * 0.8f - x * 0.6f, 50, _seed + 9, 4) + 0.5f * large);
                    g = g.To(lava.To(stone[1], Step(-0.3f, 0.5f, grain)).To(rust, 0.4f * Step(0.1f, 0.5f, patch)), 0.9f * flow);
                    Lay(share, rock, 0.6f * flow * cover);
                }
                if (desert) g *= 1 + 0.10f * Sin((x * 0.5f + z * 0.86f) * 0.42f + 5 * middle + 2 * patch) * Step(0, 0.3f, large);
                t = t.To(g, cover);
                Lay(share, land, cover);
                if (delta || name == "storm" || autumn) Lay(share, delta || name == "storm" ? extra : land, 0.45f * cover * Step(0, 0.4f, patch));

                if (l.Tilled[near])
                {
                    float luck = l.Parcel[near], border = Get(l.Border), turn = luck * 97, lines = Sin((x * Cos(turn) + z * Sin(turn)) * 1.55f);
                    Tone field = luck < 0.2f ? corn : luck < 0.36f ? plough : luck < 0.55f ? young : luck < 0.75f ? green[1] : green[0].To(green[2], 0.5f);
                    if (delta) field = luck < 0.24f ? rice : luck < 0.4f ? young : luck < 0.62f ? Tone.Of("6a7f46") : field;
                    field *= 1 + (luck < 0.55f ? 0.11f : 0.03f) * lines + 0.10f * grain;
                    float inside = Step(0.8f, 2.6f, border + 0.5f * fine);
                    t = t.To(field, 0.85f * inside);
                    t = t.To(delta ? track[0] : green[0] * 0.7f, 0.75f * (1 - inside));
                    Lay(share, luck < 0.36f ? soil : extra, 0.6f * inside);
                }

                // Hills: bands of stone, and green or snow on what looks up.
                float cliff = built == 0 ? Math.Max(Step(-1.5f, 3, hill + 1.5f * fine), Step(0.55f, 0.95f, slope + 0.12f * fine) * Step(0.8f, 1.6f, h) * (1 - Step(0.1f, 0.5f, ramp)) * (1 - Step(0.2f, 0.7f, level))) : 0;
                if (cliff > 0)
                {
                    float band = Noise.At(h * (desert ? 5.5f : 3.2f) + 1.5f * middle, 0.02f * x, 3, _seed + 11, 2);
                    Tone s = stone[0].To(stone[1], 0.5f + 0.55f * grain + 0.4f * band).To(stone[2], 0.8f * Step(0.0f, 0.4f, desert ? band + 0.4f * large : patch + 0.3f * large));
                    float top = Step(1.0f, 0.5f, slope + 0.25f * grain);
                    s = s.To(stone[3], (desert ? 0.75f : 0.85f) * top * Step(ash ? 0.05f : -0.35f, ash ? 0.35f : 0.1f, middle + 0.3f * patch));
                    if (wood > 0.05f && hill > 0) s = s.To(floor[1], 0.7f * wood);
                    s *= 1 + 0.12f * fine;
                    t = t.To(s, 0.94f * cliff);
                    Lay(share, rock, cliff * (1 - 0.5f * top));
                }
                if (climate.Snow > 0)
                {
                    float white = Get2(n => l.Snow(n), n0, n1, n2, n3, w0, w1, w2, w3);
                    white = Step(0.35f, 0.65f, white + 0.22f * grain + 0.12f * fine + (hill > 0 ? 0.35f * Step(9, 17, h) : 0)) * Step(1.5f, 0.75f, slope) * cover * (1 - 0.8f * Step(0, 9, home)) * (1 - 0.7f * wood) * Step(3, 6, far);
                    t = t.To(snow.To(blue, 0.4f * Step(0, 0.6f, middle)), 0.94f * white);
                    Lay(share, snowSlot, 0.95f * white);
                }
                if (wood > 0.02f && hill < 1) { t = t.To(floor[0].To(floor[1], 0.5f + 0.7f * small), 0.8f * wood); Lay(share, under, 0.8f * wood); }

                // Bases: trodden ground whose edge runs out into the land.
                float trod = home < -7 ? 0 : (0.45f * Step(4, 24, home + 34 * patch + 22 * grain + 12 * fine) + 0.55f * Step(42, 68, home + 40 * patch + 14 * middle + 26 * grain + 16 * fine)) * Step(-7, 0, home);
                if (trod > 0)
                {
                    Tone y = yard[0].To(yard[1], Step(-0.22f, 0.22f, patch + 0.4f * grain + 0.2f * fine)).To(green[0], 0.65f * Step(0.1f, 0.34f, middle + 0.5f * grain + 0.3f * fine)).To(green[3], 0.4f * Step(0.1f, 0.5f, small));
                    t = t.To(y * (1 + 0.08f * fine), 0.85f * trod);
                    Lay(share, soil, 0.7f * trod);
                }

                // Roads with two ruts, ramps, and the ground of forts.
                float road = Step(4.6f, 3.2f, far + 0.7f * fine) * Step(1.2f, 2.4f, h) * Step(16, -2, home + 8 * middle);
                road = Math.Max(road, 0.62f * Step(0.5f, 0.95f, ramp + 0.25f * patch) * Step(0.06f, 0.34f, patch + 0.5f * grain + 0.3f * fine + Step(16, 4, far) * 0.35f) * Step(14, -2, home));
                if (!court) road = Math.Max(road, Step(0.35f, 0.9f, way + 0.2f * grain) * Step(0.9f, 2, h));
                if (road > 0)
                {
                    t = t.To(track[0] * (1 + 0.1f * grain), 0.88f * road);
                    if (far < 5) t = t.To(track[1], 0.5f * road * Step(0.8f, 0.2f, Math.Abs(far - 1.6f)));
                    Lay(share, gravel >= 0 ? gravel : soil, 0.7f * road);
                }
                if (level > 0.05f)
                {
                    float garden = Get(l.Garden), rubble = Get(l.Rubble), paved = court || built != 0 ? 1 : 0.4f * Step(0.6f, 1, level);
                    Tone s = slab * (0.94f + 0.12f * grain + 0.06f * fine);
                    s = s.To(track[0], court ? 0.55f * way : 0).To(green[0].To(green[1], 0.5f + grain), 0.85f * garden).To(stone[1], 0.7f * rubble);
                    t = t.To(s, paved * (1 - 0.6f * road * (court ? 0 : 1)));
                    Lay(share, paving, 0.8f * paved * (1 - garden));
                }

                // Light that never changes: a little darker in hollows.
                t *= Clamp(1 - 0.05f * (Get(hollow) - h), 0.72f, 1.12f) * (1 + 0.05f * middle + 0.04f * fine);
                (Colour[at * 3], Colour[at * 3 + 1], Colour[at * 3 + 2]) = (Web(t.R), Web(t.G), Web(t.B));
                float sum = 0;
                for (int k = 0; k < 8; k++) sum += share[k];
                for (int k = 0; k < 8; k++) Share[k / 4][at * 4 + k % 4] = (byte)(share[k] / sum * 255 + 0.5f);
                if (Ice != null) Ice[at] = (byte)(255 * Get2(n => l.Ice[n] ? 1 : 0, n0, n1, n2, n3, w0, w1, w2, w3));
            }
        });

        static float Get2(Func<int, float> f, int a, int b, int c, int d, float wa, float wb, float wc, float wd) => f(a) * wa + f(b) * wb + f(c) * wc + f(d) * wd;
        static byte Web(float v) => _web[(int)(Clamp(v, 0, 1) * 4096)];
        static void Lay(Span<float> share, int slot, float how)
        {
            if (how <= 0 || slot < 0) return;
            for (int k = 0; k < share.Length; k++) share[k] *= 1 - how;
            share[slot] += how;
        }
    }

    /// <summary>Plants, stones, boats: one try in each square of a net, so that nothing stands too close.</summary>
    private IEnumerable<Piece> Plants()
    {
        Raise l = _land;
        Climate climate = l.Climate;
        var all = new List<Piece>();
        float[] lean = G.Slope(l.Height);
        var taken = new HashSet<(int, int)>();
        foreach (Piece h in l.Houses) for (int k = 0; k < 9; k++) taken.Add((Exact.Floor(h.X / 9) + k % 3 - 1, Exact.Floor(h.Z / 9) + k / 3 - 1));

        void Net(float gap, int salt, Func<int, float> chance, Func<Dice, float, Piece> make)
        {
            int count = Exact.Floor((G.MapHigh + 2 * Grid.Beyond - 8) / gap), wide = Exact.Floor((G.MapWide + 2 * Grid.Beyond - 8) / gap);
            var rows = new List<Piece>[count];
            Parallel.For(0, count, r =>
            {
                var dice = new Dice((ulong)(_seed + salt) * 100_003 + (ulong)r);
                rows[r] = [];
                for (int c = 0; c < wide; c++)
                {
                    float x = (c + dice.Between(0.12f, 0.88f)) * gap - Grid.Beyond + 4, z = (r + dice.Between(0.12f, 0.88f)) * gap - Grid.Beyond + 4, luck = dice.Share();
                    int n = G.At(new P(x, z));
                    if (luck >= chance(n) || l.Built[n] != 0 || taken.Contains((Exact.Floor(x / 9), Exact.Floor(z / 9)))) continue;
                    rows[r].Add(make(dice, luck) with { X = x, Z = z });
                }
            });
            foreach (var row in rows) all.AddRange(row);
        }

        bool Open(int n) => l.RoadFar[n] > 6.5f && l.Base[n] < -4 && l.Ramp[n] < 0.05f && l.Level[n] < 0.05f && l.Basin[n] < 0.05f;
        Piece Of((string Name, float Least, float Most) p, Dice d, float sink = 0.12f) { float s = d.Share(); return new(p.Name, 0, 0, Mix(p.Least, p.Most, s * s * 0.6f + s * 0.4f), d.Between(0, Turn), sink); }
        int parts = climate.Trees.Sum(t => t.Part);
        Net(climate.WoodGap, 1, n => l.Wood[n] > 0.25f && Open(n) && lean[n] < 0.9f ? 0.96f * l.Wood[n] : 0, (d, _) =>
        {
            int k = d.Of(parts), t = 0;
            while (k >= climate.Trees[t].Part) k -= climate.Trees[t++].Part;
            return Of((climate.Trees[t].Name, climate.Trees[t].Least, climate.Trees[t].Most), d);
        });
        // Bushes and lone trees on open land, thicker along the hedges and at the feet of hills.
        Net(5.2f, 2, n => l.Dry[n] > 9 && l.Height[n] > 2.9f && l.Wood[n] < 0.3f && Open(n) && l.Kind[n] is not (Soil.Field or Soil.Hedge or Soil.Farm) && l.Hill[n] < 5 ? (l.Tilled[n] ? 0.02f : 0.05f + 0.42f * Step(0.08f, 0.42f, l.Middle[n])) * (climate.Snow > 0 ? 1 - 0.8f * l.Snow(n) : 1) : 0, (d, _) => Of(climate.Bushes[d.Of(climate.Bushes.Length)], d, 0.05f));
        Net(17, 3, n => l.Dry[n] > 14 && l.Wood[n] < 0.3f && Open(n) && l.Hill[n] < -4 && !l.Tilled[n] ? 0.16f : 0, (d, _) => Of((climate.Trees[0].Name, climate.Trees[0].Least, climate.Trees[0].Most), d));
        Net(2.9f, 4, n => l.Kind[n] == Soil.Hedge ? 0.92f : 0, (d, _) => new("hedge", 0, 0, d.Between(0.75f, 1.1f), d.Between(0, Turn), 0.05f));
        // Stones: boulders under the hills and on cliffs, small ones on the flats, rocks in the surf.
        Net(5, 5, n => l.Hill[n] > -6 && l.Hill[n] < 1.5f && l.Dry[n] > 4 && Open(n) ? 0.22f : lean[n] > 0.55f && l.Height[n] > 1 && l.Ramp[n] < 0.02f && l.Base[n] < -2 && l.Level[n] < 0.02f && l.Hill[n] < 6 ? 0.07f : 0, (d, _) => new("boulder", 0, 0, 0.35f + 0.8f * d.Share() * d.Share(), d.Between(0, Turn), 0.3f));
        Net(4, 6, n => l.Height[n] > 0.15f && l.Height[n] < 2.2f && l.Level[n] < 0.05f && l.Basin[n] < 0.05f ? 0.10f * Step(0.05f, 0.4f, l.Small[n]) : 0, (d, _) => new("stone", 0, 0, 0.2f + 0.4f * d.Share() * d.Share(), d.Between(0, Turn), 0.05f));
        Net(9, 7, n => l.Dry[n] < -3 && l.Dry[n] > -22 && l.Height[n] < 0.3f && l.Height[n] > -2.4f && l.Basin[n] < 0.02f && !l.Channel[n] && l.Level[n] < 0.02f && (l.Plan.Open != null || l.Plan.Drawn != null || G.Place(n) is var p && l.Plan.Of(p.X, p.Z).R > l.Plan.R) ? 0.22f * Step(-0.1f, 0.3f, l.Middle[n]) : 0, (d, _) => new("rocks", 0, 0, d.Between(0.5f, 1.2f), d.Between(0, Turn), 0.3f));
        if (climate.Name == "coral") Net(4.4f, 8, n => l.Height[n] < 0.5f && l.Height[n] > -2.4f && l.Basin[n] < 0.02f && l.Dry[n] < -8 ? 0.55f * Step(-0.05f, 0.35f, l.Small[n] + 0.5f * l.Middle[n]) : 0, (d, _) => new("coral", 0, 0, d.Between(0.5f, 1.3f), d.Between(0, Turn), 0.1f));
        if (climate.Name is "coral" or "delta") Net(4.6f, 9, n => l.Kind[n] == Soil.Mangrove ? 0.85f : 0, (d, _) => new("mangrove", 0, 0, d.Between(0.7f, 1.25f), d.Between(0, Turn), 0.1f));
        if (climate.Name is "storm" or "delta" or "autumn") Net(2.6f, 10, n => l.Kind[n] == Soil.Reeds ? 0.8f : 0, (d, _) => new("reeds", 0, 0, d.Between(0.7f, 1.2f), d.Between(0, Turn), 0.05f));
        if (climate.Name == "storm") Net(11, 11, n => l.Tilled[n] && l.Parcel[n] > 0.75f && l.Kind[n] == Soil.Grass && l.Border[n] > 6 ? 0.28f * Step(-0.1f, 0.3f, l.Large[n]) : 0, (d, _) => new("sheep", 0, 0, d.Between(0.9f, 1.1f), d.Between(0, Turn), 0.02f));
        if (climate.Name == "ash") Net(15, 12, n => l.Hill[n] > 0.5f && l.Hill[n] < 4 && l.Height[n] > 3 && l.RoadFar[n] > 14 ? 0.35f : 0, (d, _) => new("ash-columns", 0, 0, d.Between(0.6f, 1.1f), d.Between(0, Turn), 1.2f));
        Net(64, 13, n => l.Height[n] < -0.4f && l.Height[n] > -4.5f && l.Dry[n] > -60 && l.Basin[n] < 0.05f && !l.Channel[n] && !l.Ice[n] ? 0.13f : 0, (d, _) => new(climate.Boats[d.Of(climate.Boats.Length)], 0, 0, d.Between(0.7f, 1), d.Between(0, Turn), 0.1f));
        Net(150, 14, n => l.Height[n] is > 0.2f and < 1.3f && l.Level[n] == 0 && l.Basin[n] < 0.02f && l.Dry[n] < -20 ? 0.10f : 0, (d, _) => new("shipwreck", 0, 0, d.Between(0.8f, 1.05f), d.Between(0, Turn), 0.8f));
        return all;
    }
}
