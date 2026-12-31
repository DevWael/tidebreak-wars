using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The ground as triangles: fine where it bends and coarse where it is flat. With one point for each metre the ground was four
/// fifths of all triangles in the picture. Its light comes from a picture of the slopes (Landscape.FormPicture), so it looks the same
/// however coarse the triangles are.
/// <para>
/// Every triangle is half a square and can be cut in two at the middle of its longest side. Bend holds for each point how
/// wrong the ground would be without it, never less than what depends on it. Both sides of an edge read the same number, so
/// they always agree and there are no gaps.
/// </para>
/// </summary>
public sealed class GroundShape
{
    /// <summary>Squares along a side of one piece. The graphics card skips a piece that is not in view.</summary>
    public const int Piece = 64;
    private const int Outside = 96; // lines on each side of the map
    private readonly Landscape _land;
    private readonly float[] _across, _along, _height;
    public int PiecesAcross => (_across.Length - 1) / Piece;
    public int PiecesAlong => (_along.Length - 1) / Piece;

    public GroundShape(Landscape land)
    {
        _land = land;
        (_across, _along) = (Lines(land.MapWide), Lines(land.MapHigh));
        _height = new float[_across.Length * _along.Length];
        Parallel.For(0, _along.Length, row => { for (int column = 0; column < _across.Length; column++) _height[row * _across.Length + column] = _land.HeightAt(_across[column], _along[row]); });
    }

    // One line for each metre on the map, fewer outside. After the map there may be some more, so that all together fill whole pieces.
    private static float[] Lines(int size)
    {
        int over = (size + 2 * Outside) % Piece;
        return [.. Lines(Outside).Select(o => -o).Reverse(), .. Enumerable.Range(0, size + 1).Select(o => (float)o), .. Lines(Outside + (over == 0 ? 0 : Piece - over)).Select(o => size + o)];

        static float[] Lines(int count)
        {
            var steps = new float[count];
            for (int n = 0; n < count; n++) steps[n] = n < 24 ? 1 : Math.Min(MathF.Pow(1.06f, n - 24), 5);
            float stretch = (Landscape.Beyond - 1 - 24) / steps[24..].Sum(), at = 0;
            var outside = new float[count];
            for (int n = 0; n < count; n++) outside[n] = at += n < 24 ? 1 : steps[n] * stretch;
            return outside;
        }
    }

    /// <summary>How wrong the ground may be at a height, in m. Where the sea comes and goes the water lies on it, so there it is finer.</summary>
    public static float Allowed(float height) => height is > -0.6f and < Landscape.FloodLine + 0.4f ? 0.05f : 0.10f;

    /// <summary>The same for the ground that only throws shadows. It lies as far below, or it would throw them onto itself.</summary>
    public static float ForShadows(float height) => 0.4f;

    /// <summary>How far the triangles lie below the real ground at a height, so that they do not stand above the edge of the sea. Elsewhere nothing may float.</summary>
    public static float Sink(float height) => height is > -0.6f and < Landscape.FloodLine + 0.4f ? 0.05f : 0;

    /// <summary>For each point: how wrong the ground would be without it, as a part of what is allowed.</summary>
    /// <param name="into">A list from before that nobody needs any more.</param>
    public float[] Bend(Func<float, float> allowed, float[]? into = null)
    {
        int wide = _across.Length, high = _along.Length;
        float[] bend = into ?? new float[_height.Length];
        if (into != null) Array.Clear(bend);
        // From the smallest triangles to the largest. First the points in the middle of the sides of a square, then in its middle.
        for (int s = 1; s <= Piece / 2; s *= 2)
        {
            Parallel.For(0, (high - 1) / s + 1, n =>
            {
                int y = n * s;
                for (int x = n % 2 == 0 ? s : 0; x < wide; x += 2 * s)
                {
                    float worst = n % 2 == 0 ? Off(x, y, x - s, y, x + s, y) : Off(x, y, x, y - s, x, y + s);
                    if (s > 1) for (int side = 0; side < 4; side++) worst = Math.Max(worst, At(x + (side % 2 * 2 - 1) * s / 2, y + (side / 2 * 2 - 1) * s / 2));
                    bend[y * wide + x] = worst;
                }
            });
            Parallel.For(0, (high - 1) / (2 * s), n =>
            {
                int y = (2 * n + 1) * s;
                for (int x = s; x < wide; x += 2 * s)
                {
                    (int px, int py) = Corner(x, y, s);
                    bend[y * wide + x] = Math.Max(Off(x, y, px, py, 2 * x - px, 2 * y - py), Math.Max(Math.Max(At(x - s, y), At(x + s, y)), Math.Max(At(x, y - s), At(x, y + s))));
                }
            });
        }
        return bend;

        float At(int x, int y) => (uint)x < wide && (uint)y < high ? bend[y * wide + x] : 0;
        float Off(int x, int y, int ax, int ay, int bx, int by)
        {
            float here = _height[y * wide + x];
            return Math.Abs(here - (_height[ay * wide + ax] + _height[by * wide + bx]) / 2) / allowed(here);
        }
    }

    // A square is cut from the middle of the square around it to the far corner. This is the first of the two.
    private static (int X, int Y) Corner(int x, int y, int s) => ((x + s) / (2 * s) % 2 == 1 ? x + s : x - s, (y + s) / (2 * s) % 2 == 1 ? y + s : y - s);

    /// <summary>How many triangles the whole ground has.</summary>
    /// <param name="coarser">So many times more than allowed may the ground be wrong.</param>
    public int Triangles(float[] bend, float coarser = 1)
    {
        int all = 0, wide = _across.Length;
        Parallel.For(0, PiecesAlong, top =>
        {
            int row = 0;
            for (int left = 0; left < PiecesAcross; left++)
            {
                (int px, int py, int qx, int qy) = Ends(left, top);
                row += Count(px, py, qx, qy, px, qy) + Count(px, py, qx, qy, qx, py);
            }
            Interlocked.Add(ref all, row);
        });
        return all;

        int Count(int ax, int ay, int bx, int by, int cx, int cy)
        {
            int mx = (ax + bx) / 2, my = (ay + by) / 2;
            return (ax + bx) % 2 == 0 && (ay + by) % 2 == 0 && bend[my * wide + mx] > coarser ? Count(cx, cy, ax, ay, mx, my) + Count(bx, by, cx, cy, mx, my) : 1;
        }
    }

    /// <summary>
    /// How much coarser than allowed the ground has to be, so that it has no more triangles than the budget has. 1 on the maps
    /// of 640 m; a map of 2 km has thirteen times as much land.
    /// </summary>
    public float Fit(float[] bend, int most)
    {
        float coarser = 1;
        while (coarser < MostCoarse && Triangles(bend, coarser) > most) coarser *= 1.12f;
        return coarser;
    }

    /// <summary>More than this would be seen: the budget says that such a map needs less rough land.</summary>
    public const float MostCoarse = 6;

    // The first and the last corner of a piece: the longest side of its two halves.
    private static (int, int, int, int) Ends(int left, int top)
    {
        int x = left * Piece + Piece / 2, y = top * Piece + Piece / 2;
        (int px, int py) = Corner(x, y, Piece / 2);
        return (px, py, 2 * x - px, 2 * y - py);
    }

    /// <summary>One piece of the ground, before it is a mesh.</summary>
    public readonly record struct Part(Vector3[] Points, Vector3[] Normals, int[] Corners);

    /// <summary>All pieces, row by row.</summary>
    /// <param name="sink">How far below the real ground each point lies, by its height. The sea ends where the picture of the heights says, so the triangles must never stand above it.</param>
    public Part[] Parts(float[] bend, Func<float, float> sink, float coarser = 1)
    {
        var parts = new Part[PiecesAcross * PiecesAlong];
        // Each thread fills its own lists again and again.
        Parallel.For(0, parts.Length, () => new Lists([], [], [], []), (n, _, lists) => { parts[n] = Build(n % PiecesAcross, n / PiecesAcross, bend, sink, coarser, lists); return lists; }, _ => { });
        return parts;
    }

    public static ArrayMesh Mesh(Part part)
    {
        var data = new Godot.Collections.Array();
        data.Resize((int)Godot.Mesh.ArrayType.Max);
        data[(int)Godot.Mesh.ArrayType.Vertex] = part.Points;
        data[(int)Godot.Mesh.ArrayType.Normal] = part.Normals;
        data[(int)Godot.Mesh.ArrayType.Index] = part.Corners;
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        return mesh;
    }

    private readonly record struct Lists(List<Vector3> Points, List<Vector3> Normals, List<int> Corners, Dictionary<int, int> Known);

    private Part Build(int left, int top, float[] bend, Func<float, float> sink, float coarser, Lists lists)
    {
        int wide = _across.Length;
        (List<Vector3> points, List<Vector3> normals, List<int> corners, Dictionary<int, int> known) = lists;
        points.Clear();
        normals.Clear();
        corners.Clear();
        known.Clear();
        (int px, int py, int qx, int qy) = Ends(left, top);
        Cut(px, py, qx, qy, px, qy);
        Cut(px, py, qx, qy, qx, py);
        return new Part([.. points], [.. normals], [.. corners]);

        // The longest side goes from a to b.
        void Cut(int ax, int ay, int bx, int by, int cx, int cy)
        {
            int mx = (ax + bx) / 2, my = (ay + by) / 2;
            if ((ax + bx) % 2 == 0 && (ay + by) % 2 == 0 && bend[my * wide + mx] > coarser)
            {
                Cut(cx, cy, ax, ay, mx, my);
                Cut(bx, by, cx, cy, mx, my);
                return;
            }
            bool turns = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax) < 0;
            corners.Add(Point(ax, ay));
            corners.Add(turns ? Point(cx, cy) : Point(bx, by));
            corners.Add(turns ? Point(bx, by) : Point(cx, cy));
        }

        int Point(int column, int row)
        {
            int at = row * wide + column;
            if (known.TryGetValue(at, out int number)) return number;
            points.Add(new Vector3(_across[column], _height[at] - sink(_height[at]), _along[row]));
            normals.Add(_land.NormalAt(_across[column], _along[row]));
            return known[at] = points.Count - 1;
        }
    }
}
