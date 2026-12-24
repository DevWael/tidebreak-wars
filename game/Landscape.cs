using System.Buffers.Binary;
using System.IO.Compression;
using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Light and air of a map. Colours are web codes.</summary>
/// <param name="Sun">How the sun stands: down and around, in degrees.</param>
/// <param name="Snow">How thick snow lies on trees and rocks, 0 to 1.</param>
/// <param name="Water">The colour of the sea is multiplied by this.</param>
public sealed record Air(float[]? Sun = null, string SunColour = "ffe9c8", float SunEnergy = 2, string SkyTop = "4f7396", string SkyHorizon = "c4d2d6", float Exposure = 0.95f, float Saturation = 1, float Snow = 0, float[]? Water = null)
{
    internal static readonly System.Text.Json.JsonSerializerOptions Names = new() { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower };
}

/// <summary>
/// The ground as the player sees it, one point for each metre, over the map and the land and sea around it. It comes from
/// maps/NAME.view, which tools/maps draws together with the ground of the rules; Check proves that both say the same.
/// </summary>
public sealed class Landscape
{
    /// <summary>How far the world goes on outside the map, in m.</summary>
    public const int Beyond = 320;
    public const int MapWide = Map.Width * 2, MapHigh = Map.Height * 2;
    public const int Wide = MapWide + 2 * Beyond, High = MapHigh + 2 * Beyond; // one point for each m, in the middle of its square
    public const int Materials = 8;
    /// <summary>Above the highest water. The grass of dry ground only grows here, so its green means "never floods".</summary>
    public const float FloodLine = Tide.FloodLevel / 1000f;

    /// <summary>Something that stands on the ground.</summary>
    /// <param name="Name">A model of assets/scenery, or "stone".</param>
    /// <param name="Sink">How deep it stands in the ground, in m.</param>
    public readonly record struct Thing(string Name, float X, float Z, float Size, float Turn, float Sink);

    private static readonly object _door = new();
    private static readonly Dictionary<string, Landscape> _made = [];
    /// <summary>Every match on a map uses the same ground, so one landscape for each map is enough. Only the last one is kept.</summary>
    public static Landscape Of(Map map)
    {
        lock (_door)
        {
            if (_made.TryGetValue(map.Title, out Landscape? land)) return land;
            _made.Clear();
            return _made[map.Title] = new Landscape(map.Plan.Id);
        }
    }

    private readonly float[] _height = new float[Wide * High];
    /// <summary>The colour of the ground from above, as a WebP picture.</summary>
    public readonly byte[] Colour;
    /// <summary>How much of each of the eight materials of this map lies at each point: two pictures with four of them each.</summary>
    public readonly byte[][] Share;
    /// <summary>Which of the sixteen materials of assets/terrain they are. 255: none.</summary>
    public readonly byte[] Palette;
    public readonly Half[] Shape = new Half[Wide * High * 2];  // height; the slope, wider and softer, for the shore
    public readonly Half[] Form = new Half[Wide * High * 4];   // for the ground itself: height, how it leans to the east and to the south, and its shade, less in hollows
    public readonly Thing[] Things;
    /// <summary>How much of the sea freezes at each point, or null on a map without ice.</summary>
    public readonly byte[]? Ice;
    public readonly Air Air;

    private Landscape(string id)
    {
        byte[] file = Godot.FileAccess.GetFileAsBytes($"res://maps/{id}.view");
        if (file.Length < 16 || !file.AsSpan(0, 4).SequenceEqual("VIEW"u8) || BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(4)) != Wide || BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(6)) != High)
            throw new FormatException($"maps/{id}.view is missing or has another size");
        Palette = file[8..16];
        int at = 16;
        byte[] Next()
        {
            int length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at));
            at += 4 + length;
            return file[(at - length)..at];
        }
        byte[] heights = Unpack(Next(), Wide * High * 2);
        Colour = Next();
        Share = [Unpack(Next(), Wide * High * 4), Unpack(Next(), Wide * High * 4)];
        Things = ReadThings(Unpack(Next()));
        Air = at < file.Length ? System.Text.Json.JsonSerializer.Deserialize<Air>(Next(), Air.Names)! : new Air();
        byte[] ice = at < file.Length ? Next() : [];
        if (ice.Length > 0)
        {
            Ice = Unpack(ice, Wide * High);
            for (int row = 0; row < High; row++) for (int n = row * Wide + 1; n < (row + 1) * Wide; n++) Ice[n] += Ice[n - 1];
        }
        Parallel.For(0, High, row =>
        {
            // Every number is the difference to the one on its left.
            short so = 0;
            for (int column = 0, n = row * Wide; column < Wide; column++, n++) _height[n] = (so += BinaryPrimitives.ReadInt16LittleEndian(heights.AsSpan(n * 2))) / 100f;
        });
        Share = [Woven(Share[0]), Woven(Share[1])];
        float[] near = Blur(_height, 4), wide = Blur(_height, 7);
        Parallel.For(0, High, row =>
        {
            for (int column = 0; column < Wide; column++)
            {
                int n = row * Wide + column;
                float height = _height[n];
                Shape[n * 2] = (Half)height;
                // The sea reads the slope to find the distance to its shore. A pool pretends to be flat, so it gets no surf.
                float still = Mathf.SmoothStep(0.2f, 0, height) * Mathf.SmoothStep(-0.15f, 0.12f, wide[n]);
                Shape[n * 2 + 1] = (Half)(SlopeOf(near, column, row) * (1 - 0.75f * still));
                Vector3 lean = NormalAt(column + 0.5f - Beyond, row + 0.5f - Beyond);
                (Form[n * 4], Form[n * 4 + 1], Form[n * 4 + 2], Form[n * 4 + 3]) = ((Half)height, (Half)lean.X, (Half)lean.Z, (Half)Mathf.Clamp(1 - 0.28f * (near[n] - height), 0.5f, 1.08f));
            }
        });
    }

    private static byte[] Unpack(byte[] packed, int length = 0)
    {
        using var stream = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
        using var all = new MemoryStream(length);
        stream.CopyTo(all);
        return all.ToArray();
    }

    // Each row of the picture is four rows in the file, one for each material, as differences.
    private static byte[] Woven(byte[] rows)
    {
        var picture = new byte[Wide * High * 4];
        Parallel.For(0, High * 4, line =>
        {
            byte so = 0;
            for (int column = 0, to = line / 4 * Wide * 4 + line % 4; column < Wide; column++, to += 4) picture[to] = so += rows[line * Wide + column];
        });
        return picture;
    }

    private static Thing[] ReadThings(byte[] data)
    {
        using var reader = new BinaryReader(new MemoryStream(data));
        var names = new string[reader.ReadByte()];
        for (int n = 0; n < names.Length; n++) names[n] = reader.ReadString();
        var things = new Thing[reader.ReadInt32()];
        for (int n = 0; n < things.Length; n++) things[n] = new Thing(names[reader.ReadByte()], reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        return things;
    }

    /// <summary>Height of the ground at a place, in m.</summary>
    public float HeightAt(float x, float z)
    {
        float fx = Math.Clamp(x + Beyond - 0.5f, 0, Wide - 1.001f), fz = Math.Clamp(z + Beyond - 0.5f, 0, High - 1.001f);
        int column = (int)fx, row = (int)fz, at = row * Wide + column;
        fx -= column;
        fz -= row;
        return Mathf.Lerp(Mathf.Lerp(_height[at], _height[at + 1], fx), Mathf.Lerp(_height[at + Wide], _height[at + Wide + 1], fx), fz);
    }

    public Vector3 NormalAt(float x, float z, float reach = 1) => new Vector3(
        HeightAt(x - reach, z) - HeightAt(x + reach, z), 2 * reach, HeightAt(x, z - reach) - HeightAt(x, z + reach)).Normalized();

    // ---- Numbers ----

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
        int dryButFloods = 0, wetButSafe = 0, off = 0, level = 0, sail = 0;
        float worst = 0;
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            if (!map.Has(cell)) continue;
            float x = Map.CentreX(cell) / 1000f, z = Map.CentreY(cell) / 1000f, seen = HeightAt(x, z), real = map.Ground[cell] / 1000f;
            // Along a cliff the picture may be one cell off: a tank is three cells long. So only count what no neighbour explains.
            if (seen > FloodLine && !Around(cell, c => map.NeverCloses(Mover.Tank, c))) dryButFloods++;
            if (real > FloodLine && seen < FloodLine - 0.4f && !Around(cell, c => !map.NeverCloses(Mover.Tank, c))) wetButSafe++;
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
        if (sail > 60) wrong.Add($"{sail} cells show the wrong depth for ships");
        if (off > level / 800) wrong.Add($"{off} of {level} level cells are more than 1 m off, worst {worst:F1} m");
        GD.Print($"     landscape: look dry but flood {dryButFloods}, look flooded but safe {wetButSafe}, wrong depth for ships {sail}, more than 1 m off {off} of {level}, worst {worst:F1} m");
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
