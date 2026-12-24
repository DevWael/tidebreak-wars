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

    private static Landscape? _shared;
    /// <summary>Every match uses the same map, so one landscape is enough.</summary>
    public static Landscape Of(Map map) => _shared ??= new Landscape(map);

    private readonly float[] _height = new float[Wide * High];
    public readonly byte[] Layers = new byte[Wide * High * 4]; // how much sand, grass, rock and wet sand
    public readonly Half[] Shape = new Half[Wide * High * 4];  // height, large colour patches, shade in hollows, slope

    private Landscape(Map map)
    {
        float[] calm = Calm(map);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++) _height[row * Wide + column] = Build(calm, column - Beyond, row - Beyond);
        });
        float[] soft = Blur(Blur(_height, 1), 1);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++) _height[row * Wide + column] = Roughen(soft, column, row);
        });
        float[] wide = Blur(_height, 4);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++) Paint(column, row, wide);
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

    private static float Build(float[] calm, float x, float z)
    {
        // Bend the drawn circles of the map into a natural coast, by less than one cell.
        float bendX = 1.9f * Noise(x, z, 17, 1) + 0.8f * Noise(x, z, 6, 2), bendZ = 1.9f * Noise(x, z, 17, 3) + 0.8f * Noise(x, z, 6, 4);
        float height = Sample(calm, x + bendX, z + bendZ);
        float roll = Noise(x, z, 34, 5), small = Noise(x, z, 11, 6);
        if (height > 5) height += 0.28f * roll + 0.10f * small;                              // plateau
        else if (height > 1.35f) height -= 0.10f * (1 + roll);                               // high beach
        else if (height > 0.2f) height += 0.07f * small - Pool(x, z) * Mathf.SmoothStep(0.25f, 0.42f, height); // flats
        else height += 0.35f * roll * Mathf.SmoothStep(0.5f, -2.5f, height);                 // deep basin

        float outside = Math.Max(Math.Max(-x, x - MapWide), Math.Max(-z, z - MapHigh));
        if (outside > -6)
        {
            float bottom = -8.5f + 1.6f * Noise(x, z, 60, 7);
            height = Mathf.Lerp(height, bottom, Mathf.SmoothStep(2, 34, outside + 9 * Noise(x, z, 26, 8) * Mathf.SmoothStep(0, 10, outside)));
            foreach ((float ix, float iz, float radius, float top) in Islands)
            {
                float away = new Vector2(x - ix, z - iz).Length();
                if (away > radius * 1.9f) continue;
                away += radius * (0.30f * Noise(x, z, radius * 0.7f, 9) + 0.10f * Noise(x, z, 9, 10));
                float shore = Mathf.Lerp(-8.5f, 1.3f, Mathf.SmoothStep(radius * 1.55f, radius * 0.95f, away));
                float land = top > 3 ? Mathf.Lerp(shore, top + 0.5f * roll, Mathf.SmoothStep(radius * 0.86f, radius * 0.68f, away)) : Mathf.Lerp(shore, top + 0.2f * small, Mathf.SmoothStep(radius, radius * 0.5f, away));
                height = Math.Max(height, Mathf.Lerp(height, land, Mathf.SmoothStep(-2, 12, outside)));
            }
        }
        return height;
    }

    /// <summary>Depth of the tide pools in the flats: they hold a little water at Ebb. Tanks drive through them.</summary>
    private static float Pool(float x, float z)
    {
        float pool = Mathf.SmoothStep(0.24f, 0.62f, Noise(x, z, 27, 11) + 0.25f * Noise(x, z, 8, 12));
        foreach (int cell in Match.VentCell)
            pool *= Mathf.SmoothStep(13, 22, new Vector2(x - Map.CentreX(cell) / 1000f, z - Map.CentreY(cell) / 1000f).Length());
        return 0.92f * pool;
    }

    private static float[] Blur(float[] from, int reach)
    {
        var half = new float[from.Length];
        var done = new float[from.Length];
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++)
            {
                float sum = 0;
                for (int d = -reach; d <= reach; d++) sum += from[row * Wide + Math.Clamp(column + d, 0, Wide - 1)];
                half[row * Wide + column] = sum / (2 * reach + 1);
            }
        });
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++)
            {
                float sum = 0;
                for (int d = -reach; d <= reach; d++) sum += half[Math.Clamp(row + d, 0, High - 1) * Wide + column];
                done[row * Wide + column] = sum / (2 * reach + 1);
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

    /// <summary>Broken rock on steep ground.</summary>
    private static float Roughen(float[] soft, int column, int row)
    {
        float x = column - Beyond, z = row - Beyond, height = soft[row * Wide + column], steep = Mathf.SmoothStep(0.6f, 1.3f, SlopeOf(soft, column, row));
        return steep <= 0 ? height : height + steep * (0.55f * Noise(x, z, 5, 13) + 0.35f * Noise(x, z, 2.3f, 14));
    }

    // ---- Paint ----

    private void Paint(int column, int row, float[] wide)
    {
        int at = row * Wide + column;
        float x = column - Beyond, z = row - Beyond, height = _height[at], slope = SlopeOf(_height, column, row);
        float patch = Noise(x, z, 41, 20), detail = Noise(x, z, 9, 21), fine = Noise(x, z, 3.5f, 22);
        float ragged = 0.5f * patch + 0.35f * detail + 0.25f * fine;

        float rock = Mathf.SmoothStep(0.52f, 0.95f, slope + 0.2f * fine);
        if (height < 1.3f) rock = Math.Max(rock, 0.9f * Mathf.SmoothStep(0.34f, 0.52f, Noise(x, z, 31, 23) + 0.4f * detail + 0.25f * fine)); // reefs in the flats
        float grass = Mathf.SmoothStep(FloodLine + 0.1f, FloodLine + 1.1f, height + 0.6f * ragged) * (1 - rock);
        grass *= 1 - 0.85f * Mathf.SmoothStep(0.36f, 0.62f, ragged + 0.12f);            // bare, sandy patches
        float wet = Mathf.SmoothStep(1.15f, 0.35f, height + 0.35f * ragged) * (0.55f + 0.45f * Mathf.SmoothStep(-0.3f, 0.3f, detail));
        float sand = 1;
        wet *= 1 - rock;
        sand = Math.Max(0, 1 - rock - grass - wet);
        float total = sand + grass + rock + wet;
        Layers[at * 4] = (byte)(255 * sand / total);
        Layers[at * 4 + 1] = (byte)(255 * grass / total);
        Layers[at * 4 + 2] = (byte)(255 * rock / total);
        Layers[at * 4 + 3] = (byte)(255 * wet / total);

        Shape[at * 4] = (Half)height;
        Shape[at * 4 + 1] = (Half)(0.6f * patch + 0.4f * detail);
        Shape[at * 4 + 2] = (Half)Mathf.Clamp(1 - 0.28f * (wide[at] - height), 0.35f, 1.08f);
        Shape[at * 4 + 3] = (Half)SlopeOf(wide, column, row);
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
        int dryButFloods = 0, wetButSafe = 0, grassFloods = 0, off = 0, level = 0;
        float worst = 0;
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            float x = Map.CentreX(cell) / 1000f, z = Map.CentreY(cell) / 1000f, seen = HeightAt(x, z), real = map.Ground[cell] / 1000f;
            bool safe = map.NeverCloses(Mover.Tank, cell);
            if (!safe && seen > FloodLine) dryButFloods++;
            if (safe && real > FloodLine && seen < FloodLine - 0.4f) wetButSafe++;
            int at = ((int)z + Beyond) * Wide + (int)x + Beyond;
            if (!safe && Layers[at * 4 + 1] > 90) grassFloods++;
            if (!map.CanPark(Mover.Tank, cell)) continue;
            level++;
            float gap = Math.Abs(seen - real);
            worst = Math.Max(worst, gap);
            if (gap > 1.1f) off++;
        }
        var wrong = new List<string>();
        // Along the edge of a cliff one cell either way cannot be avoided: allow half of the ring around both plateaus.
        if (dryButFloods > 260) wrong.Add($"{dryButFloods} cells look dry but flood");
        if (wetButSafe > 260) wrong.Add($"{wetButSafe} cells look flooded but are safe");
        if (grassFloods > 60) wrong.Add($"{grassFloods} cells have grass but flood");
        if (off > level / 200) wrong.Add($"{off} of {level} level cells are more than 1.1 m off, worst {worst:F1} m");
        GD.Print($"     landscape: look dry but flood {dryButFloods}, look flooded but safe {wetButSafe}, grass that floods {grassFloods}, more than 1.1 m off {off} of {level}");
        return wrong;
    }
}
