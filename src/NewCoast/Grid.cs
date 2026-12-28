namespace TidebreakWars.NewCoast;

/// <summary>A place in metres: x goes east, z goes south, from the north-west corner of the map.</summary>
internal readonly record struct P(float X, float Z)
{
    public static P operator +(P a, P b) => new(a.X + b.X, a.Z + b.Z);
    public static P operator -(P a, P b) => new(a.X - b.X, a.Z - b.Z);
    public static P operator *(P a, float k) => new(a.X * k, a.Z * k);
    public float Long => Exact.Hypot(X, Z);
    public float To(P other) => (other - this).Long;
}

/// <summary>
/// The world of a coast: a point for every 2 m, in the middle of a cell of the rules, over the map and 320 m of land and sea around it. Fields of it are lists,
/// row by row. All work is cut into rows, and a row never asks what another one has just written: so it does not matter how many processors there are.
/// </summary>
internal sealed class Grid
{
    public const int Cell = 2, Beyond = 320, Edge = Beyond / Cell;
    /// <summary>The size of the map in m, and that of the whole world in points.</summary>
    public readonly int MapWide, MapHigh, Wide, High, Count;

    public Grid(int mapWide, int mapHigh)
    {
        (MapWide, MapHigh) = (mapWide, mapHigh);
        (Wide, High) = (mapWide / Cell + 2 * Edge, mapHigh / Cell + 2 * Edge);
        Count = Wide * High;
    }

    public float X(int column) => (column - Edge) * Cell + 1f;
    public float Z(int row) => (row - Edge) * Cell + 1f;
    public int Column(float x) => Math.Clamp(Exact.Floor(x / Cell) + Edge, 0, Wide - 1);
    public int Row(float z) => Math.Clamp(Exact.Floor(z / Cell) + Edge, 0, High - 1);
    public int At(P p) => Row(p.Z) * Wide + Column(p.X);
    public P Place(int n) => new(X(n % Wide), Z(n / Wide));

    public void Rows(Action<int> row) => Parallel.For(0, High, row);
    public delegate float Of(int n, float x, float z);

    /// <summary>A field worked out point by point.</summary>
    public float[] Fill(Of value)
    {
        var field = new float[Count];
        Rows(r => { for (int c = 0, n = r * Wide; c < Wide; c++, n++) field[n] = value(n, X(c), Z(r)); });
        return field;
    }

    public void Change(float[] field, Of value) => Rows(r => { for (int c = 0, n = r * Wide; c < Wide; c++, n++) field[n] = value(n, X(c), Z(r)); });

    /// <summary>Smooth hills from about -1 to 1 all over the world. Large ones are worked out on every fourth point only.</summary>
    public float[] Noise(float size, int seed, int octaves = 1, float rough = 0.5f, float stretch = 1, float turn = 0)
    {
        (float cos, float sin) = (Exact.Cos(turn), Exact.Sin(turn));
        return Fill((_, x, z) => stretch == 1 && turn == 0 ? NewCoast.Noise.At(x, z, size, seed, octaves, rough) : NewCoast.Noise.At((x * cos + z * sin) / stretch, z * cos - x * sin, size, seed, octaves, rough));
    }

    /// <summary>The average around each point, three times over a square: nearly a bell. reach in m.</summary>
    public float[] Blur(float[] from, float reach)
    {
        int k = Math.Max(1, Exact.Floor(reach / Cell + 0.5));
        float[] a = Box(from, k);
        return Box(Box(a, k), Math.Max(1, k - 1));
    }

    private float[] Box(float[] from, int k)
    {
        float[] half = new float[Count], done = new float[Count];
        double part = 1.0 / (2 * k + 1);
        Rows(r =>
        {
            int start = r * Wide;
            double sum = from[start] * (double)k;
            for (int d = 0; d <= k; d++) sum += from[start + Math.Min(d, Wide - 1)];
            for (int c = 0; c < Wide; c++)
            {
                half[start + c] = (float)(sum * part);
                sum += from[start + Math.Min(c + k + 1, Wide - 1)] - (double)from[start + Math.Max(c - k, 0)];
            }
        });
        const int strip = 32;
        Parallel.For(0, (Wide + strip - 1) / strip, s =>
        {
            int left = s * strip, wide = Math.Min(strip, Wide - left);
            Span<double> sum = stackalloc double[wide];
            for (int d = -k; d <= k; d++)
                for (int c = 0; c < wide; c++) sum[c] += half[Math.Clamp(d, 0, High - 1) * Wide + left + c];
            for (int r = 0; r < High; r++)
            {
                int first = Math.Max(r - k, 0) * Wide + left, next = Math.Min(r + k + 1, High - 1) * Wide + left;
                for (int c = 0; c < wide; c++)
                {
                    done[r * Wide + left + c] = (float)(sum[c] * part);
                    sum[c] += half[next + c] - (double)half[first + c];
                }
            }
        });
        return done;
    }

    /// <summary>Metres to the nearest point where the mask is set, exact, and never more than `most`.</summary>
    public float[] Far(Func<int, bool> mask, float most = 400) => Distance.To(Wide, High, mask, most / Cell, Cell);

    /// <summary>Metres to the edge of a mask: above 0 inside, below 0 outside.</summary>
    public float[] ToEdge(Func<int, bool> mask, float most = 400)
    {
        float[] inside = Far(n => !mask(n), most), outside = Far(mask, most);
        for (int n = 0; n < Count; n++) inside[n] -= outside[n];
        return inside;
    }

    /// <summary>How steep the ground is: metres up for each metre.</summary>
    public float[] Slope(float[] height) => Fill((n, _, _) =>
    {
        int c = n % Wide, r = n / Wide;
        float dx = (height[c < Wide - 1 ? n + 1 : n] - height[c > 0 ? n - 1 : n]) / (2 * Cell), dz = (height[r < High - 1 ? n + Wide : n] - height[r > 0 ? n - Wide : n]) / (2 * Cell);
        return Exact.Hypot(dx, dz);
    });

    /// <summary>
    /// Everything within `reach` metres of a line, one point after the other: how far it is from the line, how far along it (0 to 1 over the whole line) and on which side (1 or -1).
    /// Each point is asked once, for the nearest piece.
    /// </summary>
    public void Along(IReadOnlyList<P> line, float reach, Action<int, float, float, float> point)
    {
        float x0 = line.Min(p => p.X) - reach, x1 = line.Max(p => p.X) + reach, z0 = line.Min(p => p.Z) - reach, z1 = line.Max(p => p.Z) + reach;
        int c0 = Column(x0), c1 = Column(x1);
        var before = new float[line.Count];
        for (int k = 1; k < line.Count; k++) before[k] = before[k - 1] + line[k].To(line[k - 1]);
        float all = Math.Max(before[^1], 0.001f);
        Parallel.For(Row(z0), Row(z1) + 1, r =>
        {
            float z = Z(r);
            Span<int> near = stackalloc int[line.Count];
            int some = 0;
            for (int k = 0; k + 1 < line.Count; k++)
                if (Math.Min(line[k].Z, line[k + 1].Z) - reach <= z && Math.Max(line[k].Z, line[k + 1].Z) + reach >= z) near[some++] = k;
            if (some == 0) return;
            for (int c = c0; c <= c1; c++)
            {
                float x = X(c), best = reach * reach, at = 0, side = 1;
                bool found = false;
                for (int q = 0; q < some; q++)
                {
                    int k = near[q];
                    P a = line[k], b = line[k + 1];
                    if (Math.Min(a.X, b.X) - reach > x || Math.Max(a.X, b.X) + reach < x) continue;
                    float bx = b.X - a.X, bz = b.Z - a.Z, px = x - a.X, pz = z - a.Z, t = Exact.Clamp((px * bx + pz * bz) / (bx * bx + bz * bz + 1e-6f), 0, 1);
                    float dx = px - bx * t, dz = pz - bz * t, d = dx * dx + dz * dz;
                    if (d < best) (best, at, side, found) = (d, before[k] + (before[k + 1] - before[k]) * t, bx * pz - bz * px > 0 ? 1 : -1, true);
                }
                if (found) point(r * Wide + c, Exact.Sqrt(best), at / all, side);
            }
        });
    }

    /// <summary>Everything within a circle, row by row on one processor or more.</summary>
    public void Around(P middle, float reach, Action<int, float> point)
    {
        int c0 = Column(middle.X - reach), c1 = Column(middle.X + reach);
        Parallel.For(Row(middle.Z - reach), Row(middle.Z + reach) + 1, r =>
        {
            for (int c = c0; c <= c1; c++)
            {
                float far = Exact.Hypot(X(c) - middle.X, Z(r) - middle.Z);
                if (far < reach) point(r * Wide + c, far);
            }
        });
    }

    /// <summary>A soft line through the points (Catmull-Rom), with a point about every `gap` metres.</summary>
    public static List<P> Curve(IReadOnlyList<P> points, float gap = 8)
    {
        if (points.Count < 3) return [.. points];
        var line = new List<P>();
        for (int k = 0; k + 1 < points.Count; k++)
        {
            P a = k == 0 ? points[0] * 2 - points[1] : points[k - 1], b = points[k], c = points[k + 1], d = k + 2 < points.Count ? points[k + 2] : points[^1] * 2 - points[^2];
            int count = Math.Max(1, Exact.Floor(b.To(c) / gap));
            for (int n = 0; n < count; n++)
            {
                float t = (float)n / count;
                line.Add((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t)) * 0.5f);
            }
        }
        line.Add(points[^1]);
        return line;
    }

    public float Read(float[] field, P p) => field[At(p)];
}

internal static class Noise
{
    // Sixteen directions around each corner of the lattice.
    private static readonly float[] _x = [.. Enumerable.Range(0, 16).Select(n => Exact.Cos((n + 0.35) * Math.PI / 8))], _z = [.. Enumerable.Range(0, 16).Select(n => Exact.Sin((n + 0.35) * Math.PI / 8))];

    private static uint Hash(int x, int z, int seed)
    {
        uint h = (uint)x * 374761393u + (uint)z * 668265263u + (uint)seed * 1442695041u;
        h = (h ^ (h >> 13)) * 1274126177u;
        h = (h ^ (h >> 16)) * 2246822519u;
        return h ^ (h >> 13);
    }

    /// <summary>0 up to 1 for each cell of a lattice.</summary>
    public static float Luck(int x, int z, int seed) => (Hash(x, z, seed) >> 8) / 16777216f;

    private static float One(float x, float z, int seed)
    {
        float cx = MathF.Floor(x), cz = MathF.Floor(z);
        float fx = x - cx, fz = z - cz, sx = fx * fx * fx * (fx * (fx * 6 - 15) + 10), sz = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        int ix = (int)cx, iz = (int)cz;
        uint a = Hash(ix, iz, seed) & 15, b = Hash(ix + 1, iz, seed) & 15, c = Hash(ix, iz + 1, seed) & 15, d = Hash(ix + 1, iz + 1, seed) & 15;
        float v0 = _x[a] * fx + _z[a] * fz, v1 = _x[b] * (fx - 1) + _z[b] * fz, v2 = _x[c] * fx + _z[c] * (fz - 1), v3 = _x[d] * (fx - 1) + _z[d] * (fz - 1);
        return 1.5f * ((v0 * (1 - sx) + v1 * sx) * (1 - sz) + (v2 * (1 - sx) + v3 * sx) * sz);
    }

    public static float At(float x, float z, float size, int seed, int octaves = 1, float rough = 0.5f)
    {
        if (octaves == 1) return One(x / size, z / size, seed);
        float total = 0, part = 1, sum = 0;
        for (int o = 0; o < octaves; o++)
        {
            total += part * One(x / size + 13.7f * o, z / size - 7.3f * o, seed + 101 * o);
            sum += part;
            part *= rough;
            size *= 0.4926f;
        }
        // Many octaves cancel each other out, so they are a little louder than their mean.
        return total * (1 + 0.13f * (octaves - 1)) / sum;
    }

    /// <summary>Sharp crests with round valleys, 0 to 1.</summary>
    public static float Ridges(float x, float z, float size, int seed, int octaves = 3) => 1 - Math.Min(1, Math.Abs(At(x, z, size, seed, octaves) * 1.4f));
}

internal static class Distance
{
    /// <summary>The exact distance to the nearest point of a mask (Felzenszwalb and Huttenlocher), in whole numbers up to the root.</summary>
    public static float[] To(int wide, int high, Func<int, bool> mask, float most, float cell)
    {
        const int far = 20_000;
        var rows = new int[wide * high];
        Parallel.For(0, high, r =>
        {
            int since = far;
            for (int c = 0, n = r * wide; c < wide; c++, n++) rows[n] = since = mask(n) ? 0 : Math.Min(far, since + 1);
            since = far;
            for (int c = wide - 1, n = r * wide + c; c >= 0; c--, n--) { since = rows[n] == 0 ? 0 : Math.Min(far, since + 1); rows[n] = Math.Min(rows[n], since); }
        });
        var done = new float[wide * high];
        float limit = most * cell;
        Parallel.For(0, wide, c =>
        {
            var at = new int[high];
            var from = new long[high + 1];
            int k = -1;
            long F(int r) { long v = rows[r * wide + c]; return v * v; }
            for (int r = 0; r < high; r++)
            {
                if (rows[r * wide + c] >= far) continue;
                long begin = long.MinValue;
                while (k >= 0)
                {
                    int q = at[k];
                    // The first row from which on r is nearer than q.
                    long above = F(r) + (long)r * r - F(q) - (long)q * q, below = 2L * (r - q);
                    begin = above >= 0 ? above / below + 1 : -((-above) / below);
                    if (begin > from[k]) break;
                    k--;
                    begin = long.MinValue;
                }
                k++;
                (at[k], from[k]) = (r, k == 0 ? long.MinValue : begin);
            }
            if (k < 0) { for (int r = 0; r < high; r++) done[r * wide + c] = limit; return; }
            for (int r = 0, now = 0; r < high; r++)
            {
                while (now < k && from[now + 1] <= r) now++;
                long d = r - at[now];
                done[r * wide + c] = Math.Min(limit, Exact.Sqrt(F(at[now]) + d * d) * cell);
            }
        });
        return done;
    }
}
