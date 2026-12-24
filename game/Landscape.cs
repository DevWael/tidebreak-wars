using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The ground as the player sees it: the map of the rules with natural edges, tide pools and rock, and an ocean
/// with islands around it. It stays close enough to the rules that what looks passable is passable; Check proves it.
/// </summary>
public sealed class Landscape
{
    /// <summary>How far the world goes on outside the map, in m.</summary>
    public const int Beyond = 320;
    public const int MapWide = Map.Width * 2, MapHigh = Map.Height * 2;
    public const int Wide = MapWide + 2 * Beyond, High = MapHigh + 2 * Beyond; // one point for each m
    /// <summary>Grass only grows above the highest water, so green means "never floods".</summary>
    public const float FloodLine = Tide.FloodLevel / 1000f;

    /// <summary>Land outside the map: middle, radius and height. Nobody can go there.</summary>
    public static readonly (float X, float Z, float Radius, float Height)[] Islands =
    [
        (-62, 26, 46, 7.5f), (-48, 236, 34, 6.5f), (228, -58, 38, 7f), (520, -44, 52, 8f), (512, 172, 36, 6.5f),
        (506, 372, 44, 7.5f), (214, 462, 40, 7f), (-66, 440, 50, 8f), (396, 474, 24, 5.5f), (-96, 136, 22, 5f),
        (92, -84, 26, 1.7f), (356, -92, 24, 1.4f), (536, 280, 24, 1.6f), (74, 478, 26, 1.5f), (-40, 322, 20, 1.3f),
    ];

    private static readonly object _door = new();
    private static readonly Dictionary<string, Landscape> _made = [];
    /// <summary>Every match on a map uses the same ground, so one landscape for each map is enough.</summary>
    public static Landscape Of(Map map) { lock (_door) return _made.TryGetValue(map.Title, out Landscape? land) ? land : _made[map.Title] = new Landscape(map); }

    private readonly float[] _height = new float[Wide * High];
    public readonly byte[] Layers = new byte[Wide * High * 4]; // texture patches; how much grass, rock and reef; the rest is sand
    public readonly Half[] Shape = new Half[Wide * High * 4];  // height, large colour patches, shade in hollows, slope

    private Landscape(Map map)
    {
        float[] calm = Calm(map);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++) _height[row * Wide + column] = Build(map, calm, column - Beyond, row - Beyond);
        });
        // Cliffs fall away steeply in one place and as a broken slope in another.
        float[] steep = Blur(Blur(_height, 1), 1), broad = Blur(Blur(_height, 2), 2);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++) _height[row * Wide + column] = Roughen(steep, broad, column, row);
        });
        float[] near = Blur(_height, 4), wide = Blur(_height, 7);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++) Paint(column, row, near, wide);
        });
    }

    /// <summary>Height of the ground at a place, in m.</summary>
    public float HeightAt(float x, float z)
    {
        float fx = Math.Clamp(x + Beyond, 0, Wide - 1.001f), fz = Math.Clamp(z + Beyond, 0, High - 1.001f);
        int column = (int)fx, row = (int)fz, at = row * Wide + column;
        fx -= column;
        fz -= row;
        return Mathf.Lerp(Mathf.Lerp(_height[at], _height[at + 1], fx), Mathf.Lerp(_height[at + Wide], _height[at + Wide + 1], fx), fz);
    }

    /// <summary>How much of the ground is bare rock here, from 0 to 1.</summary>
    public float RockAt(float x, float z) => Layers[(Math.Clamp((int)z + Beyond, 0, High - 1) * Wide + Math.Clamp((int)x + Beyond, 0, Wide - 1)) * 4 + 2] / 255f;

    public Vector3 NormalAt(float x, float z, float reach = 1) => new Vector3(
        HeightAt(x - reach, z) - HeightAt(x + reach, z), 2 * reach, HeightAt(x, z - reach) - HeightAt(x, z + reach)).Normalized();

    // ---- Shape ----

    // The rules give every cell a random bump. Average it away, but keep the edges of cliffs.
    private static float[] Calm(Map map)
    {
        var calm = new float[Map.Cells];
        for (int y = 0; y < Map.Height; y++)
            for (int x = 0; x < Map.Width; x++)
            {
                int middle = map.Ground[y * Map.Width + x], sum = 0, count = 0;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int cx = Math.Clamp(x + dx, 0, Map.Width - 1), cy = Math.Clamp(y + dy, 0, Map.Height - 1), ground = map.Ground[cy * Map.Width + cx];
                        if (Math.Abs(ground - middle) > 900) continue;
                        sum += ground;
                        count++;
                    }
                calm[y * Map.Width + x] = sum / 1000f / count;
            }
        return calm;
    }

    private static float Sample(float[] calm, float x, float z)
    {
        float fx = Math.Clamp(x / 2 - 0.5f, 0, Map.Width - 1.001f), fz = Math.Clamp(z / 2 - 0.5f, 0, Map.Height - 1.001f);
        int cx = (int)fx, cz = (int)fz, at = cz * Map.Width + cx;
        fx -= cx;
        fz -= cz;
        return Mathf.Lerp(Mathf.Lerp(calm[at], calm[at + 1], fx), Mathf.Lerp(calm[at + Map.Width], calm[at + Map.Width + 1], fx), fz);
    }

    private static float Build(Map map, float[] calm, float x, float z)
    {
        // Bend the drawn circles of the map into a natural coast. Around the plateaus by about one cell, because a cliff
        // stops tanks; further out by more, because nothing stops at the edge of the beach or at the line of the Ebb.
        float free = Mathf.SmoothStep(87, 103, FromBase(x, z));
        float far = 2.7f + 3.7f * free, close = 1 - 0.3f * free;
        float bendX = far * Noise(x, z, 19 + 12 * free, 1) + close * Noise(x, z, 7, 2), bendZ = far * Noise(x, z, 19 + 12 * free, 3) + close * Noise(x, z, 7, 4);
        float height = Sample(calm, x + bendX, z + bendZ);
        float roll = Noise(x, z, 34, 5), small = Noise(x, z, 11, 6);
        if (height > 5) height += 0.28f * roll + 0.10f * small;                              // plateau
        else if (height > 1.35f) height -= 0.10f * (1 + roll);                               // high beach
        else
        {
            // Inlets and sandbanks along the line of the Ebb. Ships need 1.1 m of water, so below that it stays exact.
            float tideLine = Mathf.SmoothStep(-1.1f, -0.1f, height) * Mathf.SmoothStep(1.3f, 0.5f, height);
            height += tideLine * (0.10f * small + 0.14f * roll);
            height = Mathf.Lerp(height, Math.Min(height, -0.42f), Pool(map, x, z, height));
            height += (1.1f * roll + 0.3f * small) * Mathf.SmoothStep(-1.5f, -3.2f, height);                  // deep basin
        }

        float outside = Math.Max(Math.Max(-x, x - MapWide), Math.Max(-z, z - MapHigh));
        if (outside > -6)
        {
            float bottom = -8.5f + 1.6f * Noise(x, z, 60, 7);
            height = Mathf.Lerp(height, bottom, Mathf.SmoothStep(4, 22, outside - 6 + (22 * Noise(x, z, 46, 8) + 7 * Noise(x, z, 14, 16)) * Mathf.SmoothStep(0, 6, outside)));
            foreach ((float ix, float iz, float radius, float top) in Islands)
            {
                float away = new Vector2(x - ix, z - iz).Length();
                if (away > radius * 1.9f) continue;
                away += radius * (0.30f * Noise(x, z, radius * 0.7f, 9) + 0.10f * Noise(x, z, 9, 10));
                float shore = Mathf.Lerp(-8.5f, 1.3f, Mathf.SmoothStep(radius * 1.55f, radius * 0.95f, away));
                float land = top > 3 ? Mathf.Lerp(shore, top + 0.5f * roll, Mathf.SmoothStep(radius * 0.86f, radius * 0.68f, away)) : Mathf.Lerp(shore, top + 0.2f * small, Mathf.SmoothStep(radius, radius * 0.5f, away));
                height = Math.Max(height, Mathf.Lerp(height, land, Mathf.SmoothStep(15, 30, outside)));
            }
        }
        return height;
    }

    /// <summary>Distance to the middle of the nearer plateau, in m.</summary>
    private static float FromBase(float x, float z)
    {
        const float middleX = 101, middleZ = 91; // Map.Home in m; the other side is the same, turned around
        float dx = x - middleX, dz = z - middleZ, ox = MapWide - x - middleX, oz = MapHigh - z - middleZ;
        return MathF.Sqrt(Math.Min(dx * dx + dz * dz, ox * ox + oz * oz));
    }

    /// <summary>1 in the tide pools of the flats: they hold a little water at Ebb. Tanks drive through them.</summary>
    private static float Pool(Map map, float x, float z, float height)
    {
        // More and wider pools near the sea, where they join into inlets.
        float place = Mathf.SmoothStep(-0.9f, 0.1f, height) * Mathf.SmoothStep(1.0f, 0.62f, height);
        if (place <= 0) return 0;
        float pool = Mathf.SmoothStep(0.26f, 0.60f, Noise(x, z, 27, 11) + 0.28f * Noise(x, z, 8, 12) + 0.16f * Mathf.SmoothStep(0.5f, 0.1f, height));
        foreach ((_, int cell, _, _) in map.Vents)
            pool *= Mathf.SmoothStep(13, 22, new Vector2(x - Map.CentreX(cell) / 1000f, z - Map.CentreY(cell) / 1000f).Length());
        return pool * place;
    }

    /// <summary>1 on dark, stony patches of the flats. Bigger towards the water.</summary>
    public static float Reef(float x, float z, float height)
    {
        if (height is > 1.3f or < -3) return 0;
        float reef = Noise(x, z, 33, 23) + 0.35f * Noise(x, z, 9, 21) + 0.32f * Noise(x, z, 3.5f, 22) + 0.12f * Mathf.SmoothStep(0.5f, 0, height);
        return 0.8f * Mathf.SmoothStep(0.30f, 0.60f, reef) * Mathf.SmoothStep(1.3f, 0.9f, height) * Mathf.SmoothStep(-3, -1.5f, height);
    }

    /// <summary>1 on the worn way from the middle of a base down both ramps. See Map.Shape for the numbers.</summary>
    public static float Road(float x, float z)
    {
        if (z > MapHigh / 2f) (x, z) = (MapWide - x, MapHigh - z);
        if (x < 60 || z < 60 || x > 230 || z > 220) return 0;
        float bend = 5 * Noise(x, z, 26, 30), wide = 9 + 3 * Noise(x, z, 12, 31);
        float east = x > 101 ? Mathf.SmoothStep(wide + 4, wide - 3, Math.Abs(z - 91 + bend)) * Mathf.SmoothStep(222, 206, x) : 0;
        float south = z > 91 ? Mathf.SmoothStep(wide + 4, wide - 3, Math.Abs(x - 101 + bend)) * Mathf.SmoothStep(212, 196, z) : 0;
        float yard = Mathf.SmoothStep(27, 17, new Vector2(x - 101, z - 91).Length() + 9 * Noise(x, z, 14, 32));
        return Math.Max(yard, Math.Max(east, south));
    }

    // The average of a square around each point. A running sum makes a wide one as quick as a narrow one.
    private static float[] Blur(float[] from, int reach)
    {
        var half = new float[from.Length];
        var done = new float[from.Length];
        float part = 1f / (2 * reach + 1);
        Parallel.For(0, High, row =>
        {
            int start = row * Wide;
            double sum = from[start] * (double)reach;
            for (int d = 0; d <= reach; d++) sum += from[start + d];
            for (int column = 0; column < Wide; column++)
            {
                half[start + column] = (float)sum * part;
                sum += from[start + Math.Min(column + reach + 1, Wide - 1)] - from[start + Math.Max(column - reach, 0)];
            }
        });
        const int strip = 64;
        Parallel.For(0, (Wide + strip - 1) / strip, n =>
        {
            int left = n * strip, wide = Math.Min(strip, Wide - left);
            Span<double> sum = stackalloc double[wide];
            for (int d = -reach; d <= reach; d++)
                for (int c = 0; c < wide; c++) sum[c] += half[Math.Max(d, 0) * Wide + left + c];
            for (int row = 0; row < High; row++)
            {
                int first = Math.Max(row - reach, 0) * Wide + left, next = Math.Min(row + reach + 1, High - 1) * Wide + left;
                for (int c = 0; c < wide; c++)
                {
                    done[row * Wide + left + c] = (float)sum[c] * part;
                    sum[c] += half[next + c] - half[first + c];
                }
            }
        });
        return done;
    }

    private static float SlopeOf(float[] height, int column, int row)
    {
        int left = Math.Max(column - 1, 0), right = Math.Min(column + 1, Wide - 1), up = Math.Max(row - 1, 0), down = Math.Min(row + 1, High - 1);
        float dx = (height[row * Wide + right] - height[row * Wide + left]) / 2, dz = (height[down * Wide + column] - height[up * Wide + column]) / 2;
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Broken rock on steep ground: gullies, ledges and loose blocks.</summary>
    private static float Roughen(float[] steep, float[] broad, int column, int row)
    {
        int at = row * Wide + column;
        float x = column - Beyond, z = row - Beyond, height = steep[at];
        // Only cliffs: the beaches and pools below keep their shape.
        float cliff = Mathf.SmoothStep(1.75f, 2.4f, broad[at]) * Mathf.SmoothStep(0.05f, 0.5f, Math.Max(SlopeOf(broad, column, row), SlopeOf(steep, column, row)));
        if (cliff <= 0) return height;
        height = Mathf.Lerp(height, broad[at], cliff * Mathf.SmoothStep(-0.35f, 0.25f, Noise(x, z, 24, 15)));
        float broken = Mathf.SmoothStep(0.5f, 1.1f, SlopeOf(broad, column, row));
        return height + cliff * broken * (0.75f * Noise(x, z, 6, 13) + 0.5f * Noise(x, z, 2.6f, 14));
    }

    // ---- Paint ----

    private void Paint(int column, int row, float[] near, float[] wide)
    {
        int at = row * Wide + column;
        float x = column - Beyond, z = row - Beyond, height = _height[at], slope = SlopeOf(_height, column, row);
        float patch = Noise(x, z, 41, 20), detail = Noise(x, z, 9, 21), fine = Noise(x, z, 3.5f, 22);
        float ragged = 0.5f * patch + 0.35f * detail + 0.25f * fine;

        // Rubble lies around the foot of a cliff, bare earth along its top edge.
        float above = height - wide[at], middle = height > 1.25f ? FromBase(x, z) : 999;
        float rock = Mathf.SmoothStep(0.45f, 0.85f, slope + 0.25f * fine);
        float loose = 0.7f * Noise(x, z, 21, 25) + 0.5f * detail + 0.35f * fine; // where the rubble has rolled far
        if (middle < 98 && height < 2.2f) rock = Math.Max(rock, 0.9f * Mathf.SmoothStep(-1.5f, 1.5f, 85 + 17 * loose - middle));
        float grass = 0;
        if (height > FloodLine)
        {
            float edge = height > 5 ? Mathf.SmoothStep(67, 81, middle) : 0;
            float bare = Mathf.SmoothStep(0.18f, 0.54f, 0.75f * Noise(x, z, 29, 24) + 0.35f * detail + 0.2f * fine + 0.42f * Road(x, z) + 0.5f * edge);
            grass = Mathf.SmoothStep(FloodLine + 0.1f, FloodLine + 1.1f, height + 0.6f * ragged) * Mathf.SmoothStep(FloodLine, FloodLine + 0.4f, height) * (1 - rock) * (1 - bare);
        }
        float reef = Reef(x, z, height) * (1 - rock);
        Layers[at * 4] = (byte)Math.Clamp(128 + 127 * Noise(x, z, 15, 26), 0, 255);
        Layers[at * 4 + 1] = (byte)(255 * grass);
        Layers[at * 4 + 2] = (byte)(255 * rock);
        Layers[at * 4 + 3] = (byte)(255 * reef);

        Shape[at * 4] = (Half)height;
        Shape[at * 4 + 1] = (Half)(0.6f * patch + 0.4f * detail);
        Shape[at * 4 + 2] = (Half)Mathf.Clamp(1 - 0.28f * (near[at] - height), 0.5f, 1.08f);
        // The sea reads the slope to find the distance to its shore. A pool pretends to be flat, so it gets no surf.
        float still = Mathf.SmoothStep(0.2f, 0, height) * Mathf.SmoothStep(-0.15f, 0.12f, wide[at]);
        Shape[at * 4 + 3] = (Half)(SlopeOf(near, column, row) * (1 - 0.75f * still));
    }

    /// <summary>Smooth noise from about -1 to 1.</summary>
    public static float Noise(float x, float z, float size, int seed)
    {
        x = x / size + seed * 37.31f;
        z = z / size - seed * 19.77f;
        int cx = (int)MathF.Floor(x), cz = (int)MathF.Floor(z);
        float fx = x - cx, fz = z - cz;
        float sx = fx * fx * fx * (fx * (fx * 6 - 15) + 10), sz = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        return 1.5f * Mathf.Lerp(
            Mathf.Lerp(Lean(cx, cz, fx, fz), Lean(cx + 1, cz, fx - 1, fz), sx),
            Mathf.Lerp(Lean(cx, cz + 1, fx, fz - 1), Lean(cx + 1, cz + 1, fx - 1, fz - 1), sx), sz);
    }

    private static float Lean(int cx, int cz, float dx, float dz)
    {
        uint hash = (uint)(cx * 374761393 + cz * 668265263);
        hash = (hash ^ hash >> 13) * 1274126177;
        (float sin, float cos) = MathF.SinCos((hash ^ hash >> 16) % 6283 / 1000f);
        return cos * dx + sin * dz;
    }

    // ---- Proof ----

    /// <summary>Compares the picture with the rules, cell by cell. Gives a list of what a player would misread.</summary>
    public List<string> Check(Map map)
    {
        int dryButFloods = 0, wetButSafe = 0, grassFloods = 0, off = 0, level = 0, sail = 0;
        float worst = 0;
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            float x = Map.CentreX(cell) / 1000f, z = Map.CentreY(cell) / 1000f, seen = HeightAt(x, z), real = map.Ground[cell] / 1000f;
            bool safe = map.NeverCloses(Mover.Tank, cell);
            // Along a cliff the picture may be one cell off: a tank is three cells long. So only count what no neighbour explains.
            if (seen > FloodLine && !Around(cell, c => map.NeverCloses(Mover.Tank, c))) dryButFloods++;
            if (real > FloodLine && seen < FloodLine - 0.4f && !Around(cell, c => !map.NeverCloses(Mover.Tank, c))) wetButSafe++;
            int at = ((int)z + Beyond) * Wide + (int)x + Beyond;
            if (!safe && Layers[at * 4 + 1] > 90) grassFloods++;
            // At Ebb the colour of the water shows where ships fit.
            bool deep = map.IsClosed(Mover.Ship, cell, 0) == false;
            if (deep != seen < -Map.ShipDraft / 1000f && !Around(cell, c => map.IsClosed(Mover.Ship, c, 0) == deep, 2)) sail++;
            if (!map.CanPark(Mover.Tank, cell)) continue;
            level++;
            float gap = Math.Max(seen - Highest(map, cell), -seen - Highest(map, cell, -1));
            worst = Math.Max(worst, gap);
            if (gap > 1) off++;
        }
        var wrong = new List<string>();
        if (_height.Any(h => !float.IsFinite(h)) || Shape.Any(s => !Half.IsFinite(s))) wrong.Add("the landscape has broken numbers");
        if (dryButFloods > 5) wrong.Add($"{dryButFloods} cells look dry but flood");
        if (wetButSafe > 5) wrong.Add($"{wetButSafe} cells look flooded but are safe");
        if (grassFloods > 20) wrong.Add($"{grassFloods} cells have grass but flood");
        if (sail > 60) wrong.Add($"{sail} cells show the wrong depth for ships");
        if (off > level / 800) wrong.Add($"{off} of {level} level cells are more than 1 m off, worst {worst:F1} m");
        GD.Print($"     landscape: look dry but flood {dryButFloods}, look flooded but safe {wetButSafe}, grass that floods {grassFloods}, wrong depth for ships {sail}, more than 1 m off {off} of {level}, worst {worst:F1} m");
        return wrong;
    }

    // The highest ground of a cell and the eight around it, in m. With -1 the lowest, as a negative number.
    private static float Highest(Map map, int cell, int sign = 1)
    {
        int best = int.MinValue;
        Around(cell, c => { best = Math.Max(best, sign * map.Ground[c]); return false; });
        return best / 1000f;
    }

    /// <summary>Whether a cell close by is like this.</summary>
    private static bool Around(int cell, Func<int, bool> like, int reach = 1)
    {
        int x = cell % Map.Width, y = cell / Map.Width;
        for (int cy = Math.Max(0, y - reach); cy <= Math.Min(Map.Height - 1, y + reach); cy++)
            for (int cx = Math.Max(0, x - reach); cx <= Math.Min(Map.Width - 1, x + reach); cx++)
                if (like(cy * Map.Width + cx)) return true;
        return false;
    }
}
