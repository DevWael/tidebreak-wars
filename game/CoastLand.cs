using System.Text.Json;
using Godot;
using TidebreakWars.Conquest;

namespace TidebreakWars.Game;

/// <summary>The land of the coast as tools/coast/land.py made it: heights, colours, lamps, and what stands there. It is read once and kept.</summary>
public sealed class CoastLand
{
    private const float Low = -20, Span = 100;      // as in the script
    private const int Coarse = 4;                   // m: the net on which ships look for their way
    public readonly int Wide, High;                 // of the heights, in points
    private readonly float[] _height;
    private readonly byte[] _region;
    public readonly ImageTexture Heights, Regions, Colours, Marks, Lamps, Sea;
    public readonly Dictionary<string, float[][]> Things;
    public readonly ArrayMesh Ground;

    private static CoastLand? _made;
    private static readonly object _door = new();
    public static CoastLand Get() { lock (_door) return _made ??= new CoastLand(); }

    private CoastLand()
    {
        byte[] file = Godot.FileAccess.GetFileAsBytes("res://maps/conquest.view");
        int at = 0;
        byte[] Part() { int size = BitConverter.ToInt32(file, at); at += 4 + size; return file[(at - size)..at]; }
        static Image Read(byte[] webp) { var image = new Image(); image.LoadWebpFromBuffer(webp); image.Convert(Image.Format.Rgb8); return image; }
        using Image form = Read(Part()), colour = Read(Part()), marks = Read(Part());
        Things = JsonSerializer.Deserialize<Dictionary<string, float[][]>>(Part())!;
        (Wide, High) = (form.GetWidth(), form.GetHeight());
        byte[] pixels = form.GetData();
        (_height, _region) = (new float[Wide * High], new byte[Wide * High]);
        for (int n = 0; n < _height.Length; n++) (_height[n], _region[n]) = (Low + Span * (pixels[n * 3] * 256 + pixels[n * 3 + 1]) / 65535f, pixels[n * 3 + 2]);
        Heights = ImageTexture.CreateFromImage(Image.CreateFromData(Wide, High, false, Image.Format.Rf, System.Runtime.InteropServices.MemoryMarshal.AsBytes(_height.AsSpan())));
        Regions = ImageTexture.CreateFromImage(Image.CreateFromData(Wide, High, false, Image.Format.R8, _region));
        colour.GenerateMipmaps();
        Colours = ImageTexture.CreateFromImage(colour);
        Marks = ImageTexture.CreateFromImage(marks);
        // The lamps once more as warm light in a square, which is what night.gdshaderinc looks at.
        const int side = 1024;
        byte[] lit = marks.GetData(), light = new byte[side * side * 3];
        for (int y = 0; y < side * Coast.High / Coast.Wide; y++)
            for (int x = 0; x < side; x++)
            {
                int strong = lit[(y * marks.GetWidth() / side * marks.GetWidth() + x * marks.GetWidth() / side) * 3], to = (y * side + x) * 3;
                (light[to], light[to + 1], light[to + 2]) = ((byte)strong, (byte)(strong * 0.66f), (byte)(strong * 0.32f));
            }
        Lamps = ImageTexture.CreateFromImage(Image.CreateFromData(side, side, false, Image.Format.Rgb8, light));
        // What the sea asks of each point, together in one picture, so that it looks once and not seven times: height, how steep, ice, border.
        var sea = new Half[Wide * High * 4];
        marks.Resize(Wide, High, Image.Interpolation.Bilinear);
        byte[] mark = marks.GetData();
        float wide = (float)Coast.Wide / Wide, high = (float)Coast.High / High;
        System.Threading.Tasks.Parallel.For(0, High, y =>
        {
            for (int x = 0; x < Wide; x++)
            {
                float px = (x + 0.5f) * wide, pz = (y + 0.5f) * high;
                int to = (y * Wide + x) * 4, from = (y * Wide + x) * 3;
                sea[to] = (Half)_height[to / 4];
                sea[to + 1] = (Half)(new Vector2(At(px + 1, pz) - At(px - 1, pz), At(px, pz + 1) - At(px, pz - 1)).Length() / 2);
                (sea[to + 2], sea[to + 3]) = ((Half)(mark[from + 1] / 255f), (Half)(mark[from + 2] / 255f));
            }
        });
        Sea = ImageTexture.CreateFromImage(Image.CreateFromData(Wide, High, false, Image.Format.Rgbah, System.Runtime.InteropServices.MemoryMarshal.AsBytes(sea.AsSpan())));
        Ground = MakeGround();
    }

    /// <summary>The height of the ground at a place, in m. The sea is about 0.</summary>
    public float At(float x, float z)
    {
        float u = Mathf.Clamp(x * Wide / Coast.Wide - 0.5f, 0, Wide - 1.01f), v = Mathf.Clamp(z * High / Coast.High - 0.5f, 0, High - 1.01f);
        int i = (int)v * Wide + (int)u;
        float a = u - (int)u, b = v - (int)v;
        return Mathf.Lerp(Mathf.Lerp(_height[i], _height[i + 1], a), Mathf.Lerp(_height[i + Wide], _height[i + Wide + 1], a), b);
    }

    /// <summary>The region at a place, or -1 beside the coast.</summary>
    public int RegionAt(float x, float z) => x < 0 || z < 0 || x >= Coast.Wide || z >= Coast.High ? -1 : _region[(int)(z * High / Coast.High) * Wide + (int)(x * Wide / Coast.Wide)];

    /// <summary>A net of triangles with cut sides, like a piece of the world on a table. In COLOR.r: 1 on top, 0 on a side.</summary>
    private ArrayMesh MakeGround()
    {
        const int step = 2, deep = -15;
        int across = Coast.Wide / step + 1, down = Coast.High / step + 1;
        var points = new List<Vector3>(across * down);
        var colours = new List<Color>(across * down);
        var corners = new List<int>(across * down * 6);
        for (int y = 0; y < down; y++) for (int x = 0; x < across; x++) { points.Add(new Vector3(x * step, At(x * step, y * step), y * step)); colours.Add(Colors.White); }
        for (int y = 0; y < down - 1; y++)
            for (int x = 0; x < across - 1; x++)
            {
                int a = y * across + x;
                corners.AddRange((x + y) % 2 == 0 ? [a, a + 1, a + across, a + 1, a + across + 1, a + across] : [a, a + 1, a + across + 1, a, a + across + 1, a + across]);
            }
        void Side(IEnumerable<int> edge)
        {
            int before = -1;
            foreach (int top in edge)
            {
                points.Add(points[top]); points.Add(points[top] with { Y = deep });
                colours.Add(Colors.Black); colours.Add(Colors.Black);
                int now = points.Count - 2;
                if (before >= 0) corners.AddRange([before, now, before + 1, now, now + 1, before + 1]);
                before = now;
            }
        }
        Side(Enumerable.Range(0, across).Select(x => (down - 1) * across + x));
        Side(Enumerable.Range(0, down).Select(y => y * across));
        Side(Enumerable.Range(0, down).Select(y => (down - 1 - y) * across + across - 1));
        Side(Enumerable.Range(0, across).Select(x => across - 1 - x));
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = colours.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Up, points.Count).ToArray();
        arrays[(int)Mesh.ArrayType.Index] = corners.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    // ---- Places ----

    /// <summary>The nearest place to another that is good, looked for in rings.</summary>
    public Vector2? Near(Vector2 from, float least, float most, Func<Vector2, bool> good, float begin = 1.5f)
    {
        for (float far = least; far < most; far += 2)
            for (int n = 0; n < 24; n++)
            {
                Vector2 at = from + Vector2.FromAngle(begin + (n % 2 == 0 ? 1 : -1) * n * 0.131f) * far;
                if (at.X > 6 && at.Y > 6 && at.X < Coast.Wide - 6 && at.Y < Coast.High - 6 && good(at)) return at;
            }
        return null;
    }

    /// <summary>Whether the ground around a place is dry and nearly level.</summary>
    public bool IsLevel(Vector2 at, float wide, float most = 1.6f)
    {
        float low = 99, high = -99;
        for (int n = 0; n < 9; n++) { float h = At(at.X + (n % 3 - 1) * wide, at.Y + (n / 3 - 1) * wide); (low, high) = (Math.Min(low, h), Math.Max(high, h)); }
        return low > 0.5f && high - low < most;
    }

    /// <summary>The way of a ship from one place to another over deep water, or null. It keeps away from the shore where it can.</summary>
    public Vector2[]? Seaway(Vector2 from, Vector2 to)
    {
        int wide = Coast.Wide / Coarse, high = Coast.High / Coarse;
        int CellOf(Vector2 at) => Near(at, 0, 60, p => At(p.X, p.Y) < -4.5f) is { } sea ? (int)(sea.Y / Coarse) * wide + (int)(sea.X / Coarse) : -1;
        int start = CellOf(from), end = CellOf(to);
        if (start < 0 || end < 0 || start == end) return null;
        var cost = new Dictionary<int, float> { [start] = 0 };
        var came = new Dictionary<int, int>();
        var open = new PriorityQueue<int, float>([(start, 0f)]);
        while (open.TryDequeue(out int cell, out _) && cell != end)
            for (int n = 0; n < 9; n++)
            {
                int x = cell % wide + n % 3 - 1, y = cell / wide + n / 3 - 1, next = y * wide + x;
                if (n == 4 || x < 2 || y < 2 || x >= wide - 2 || y >= high - 2) continue;
                float depth = -At(x * Coarse + 2, y * Coarse + 2);
                if (depth < 3) continue;
                float all = cost[cell] + (n % 2 == 0 ? 1.414f : 1) * (depth < 6 ? 2.5f : 1);
                if (cost.TryGetValue(next, out float known) && known <= all) continue;
                (cost[next], came[next]) = (all, cell);
                open.Enqueue(next, all + new Vector2(x - end % wide, y - end / wide).Length());
            }
        if (!came.ContainsKey(end)) return null;
        var way = new List<Vector2>();
        for (int cell = end; ; cell = came[cell]) { way.Add(new Vector2(cell % wide, cell / wide) * Coarse + Vector2.One * 2); if (cell == start) break; }
        way.Reverse();
        Vector2[] line = [.. way];
        for (int round = 0; round < 6; round++) for (int n = 1; n < line.Length - 1; n++) line[n] = (line[n - 1] + 2 * line[n] + line[n + 1]) / 4;
        return line;
    }
}
