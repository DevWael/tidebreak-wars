using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// How waves run over a map, and how its low ground drains. Worked out once for each map from the heights, beside the loading, for the eye only.
/// <para>
/// Waves: when a crest that comes from the open sea reaches each place, at four heights of the tide. In shallow water it is slower, so by
/// itself it turns towards the beach, runs around islands and into bays. And how much of its strength is left there: none in a lagoon.
/// </para>
/// <para>
/// Low ground: where the water that is left at low water runs to the sea, and in which hollows it stays.
/// </para>
/// </summary>
public sealed class SeaField
{
    /// <summary>Metres for one point of the waves.</summary>
    private const int Cell = 4;
    /// <summary>The longest way of a crest that the picture can hold, in seconds. The same number is in sea.gdshaderinc.</summary>
    private const float Longest = 1000;
    /// <summary>Seconds from one crest to the next. The same number is in sea.gdshaderinc.</summary>
    public const float Surge = 6;
    private const int Heights = 4; // the sea at 0, 1, 2 and 3 m

    private readonly int _wide, _high, _landWide, _landHigh, _fine;
    private readonly ushort[][] _waves = new ushort[Heights - 1][];
    private readonly byte[] _low;
    /// <summary>A place on a steep shore where spray flies up.</summary>
    /// <param name="Hit">How squarely the swell runs against it, 0 to 1.</param>
    /// <param name="Away">From the land to the sea.</param>
    public readonly record struct Shore(float X, float Z, float Height, Vector2 Away, float Hit, float Luck);
    public readonly Shore[] Steep;
    private Texture2D[]? _wavePictures, _wayPictures;
    private readonly byte[][] _ways = new byte[Heights - 1][];
    private Texture2D? _lowPicture, _shelfPicture;
    private readonly Half[] _shelf;
    /// <summary>How strong the swell is, for each height of the sea, one point for each 4 m.</summary>
    private readonly float[][] _strong = new float[Heights][];
    private readonly float[][] _late = new float[Heights][];

    /// <summary>Begins the work, or gives what is there: a second match on the same map does not wait. It goes when its landscape goes.</summary>
    public static Task<SeaField> Of(Landscape land) => land.Swell.Value;

    internal SeaField(Landscape land)
    {
        _ground = (column, row) => (float)land.Shape[(row * land.Wide + column) * 2];
        (_landWide, _landHigh, _wide, _high) = (land.Wide, land.High, land.Wide / Cell, land.High / Cell);
        _fine = (long)land.Wide * land.High > 3_000_000 ? 2 : 1; // m for a point of the low ground
        var ground = new float[_wide * _high];
        for (int row = 0; row < _high; row++)
            for (int column = 0; column < _wide; column++)
            {
                float sum = 0;
                for (int n = 0; n < 4; n++) sum += (float)land.Shape[((row * Cell + 1 + n / 2 * 2) * land.Wide + column * Cell + 1 + n % 2 * 2) * 2];
                ground[row * _wide + column] = sum / 4;
            }
        Vector2 way = WeatherView.FromTheSea(land);
        Parallel.For(0, Heights, height => (_late[height], _strong[height]) = (Arrivals(ground, height, way), Strengths(ground, height, way)));
        KeepTime();
        Parallel.For(0, Heights - 1, height =>
        {
            var picture = _waves[height] = new ushort[_wide * _high * 4];
            for (int n = 0; n < _wide * _high; n++)
                (picture[n * 4], picture[n * 4 + 1], picture[n * 4 + 2], picture[n * 4 + 3]) = (Pack(_late[height][n] / Longest), Pack(_strong[height][n]), Pack(_late[height + 1][n] / Longest), Pack(_strong[height + 1][n]));
        });
        for (int height = 0; height < Heights - 1; height++) _ways[height] = new byte[_wide * _high * 4];
        Parallel.For(0, Heights, height => Ways(_late[height], height));
        _low = Drain(land);
        Steep = FindSteep(land);
        _shelf = Shelves(land);

        static ushort Pack(float part) => (ushort)(Math.Clamp(part, 0, 1) * 65535);
    }

    private static byte Side(float way) => (byte)Math.Clamp(MathF.Round(way * 127 + 128), 0, 255);

    /// <summary>Which way the swell runs at each place. Shorter than 1 where two waves meet behind an island, and 0 where they run against each other.</summary>
    private void Ways(float[] late, int height)
    {
        const int far = 2;
        // Each picture has two heights in it, and each height is in the picture above and the one below.
        byte[]? first = height < Heights - 1 ? _ways[height] : null, second = height > 0 ? _ways[height - 1] : null;
        for (int row = 0; row < _high; row++)
            for (int column = 0; column < _wide; column++)
            {
                int west = Math.Max(column - far, 0), east = Math.Min(column + far, _wide - 1), north = Math.Max(row - far, 0), south = Math.Min(row + far, _high - 1), n = row * _wide + column;
                float here = late[n];
                // Each side alone, so that a line where two waves meet stays narrow.
                Vector2 one = new(here - late[row * _wide + west], here - late[north * _wide + column]), two = new(late[row * _wide + east] - here, late[south * _wide + column] - here);
                Vector2 both = one.Normalized() + two.Normalized();
                (byte x, byte y) = (Side(both.X / 2), Side(both.Y / 2));
                if (first != null) (first[n * 4], first[n * 4 + 1]) = (x, y);
                if (second != null) (second[n * 4 + 2], second[n * 4 + 3]) = (x, y);
            }
    }

    /// <summary>When a crest of the swell reaches each place, in seconds.</summary>
    private float[] Arrivals(float[] ground, float level, Vector2 way)
    {
        const float none = 1e6f;
        int wide = _wide, high = _high;
        var late = new float[wide * high];
        var slow = new float[wide * high]; // seconds for one cell
        float deep = Speed(8), first = Math.Min(0, Math.Min(way.X * wide, Math.Min(way.Y * high, way.X * wide + way.Y * high))) * Cell / deep;
        for (int n = 0; n < late.Length; n++) (slow[n], late[n]) = (Cell / Speed(level - ground[n]), none);
        for (int column = 0; column < wide; column++) foreach (int row in (ReadOnlySpan<int>)[0, high - 1]) Begin(column, row);
        for (int row = 0; row < high; row++) foreach (int column in (ReadOnlySpan<int>)[0, wide - 1]) Begin(column, row);
        // It spreads over the map from each corner in turn, until nothing changes any more.
        for (int turn = 0; turn < 12; turn++)
        {
            bool right = turn % 4 is 0 or 3, down = turn % 4 is 0 or 1;
            float most = 0;
            for (int r = 0; r < high; r++)
            {
                int row = down ? r : high - 1 - r;
                for (int c = 0; c < wide; c++)
                {
                    int column = right ? c : wide - 1 - c, n = row * wide + column;
                    float a = Math.Min(column > 0 ? late[n - 1] : none, column < wide - 1 ? late[n + 1] : none), b = Math.Min(row > 0 ? late[n - wide] : none, row < high - 1 ? late[n + wide] : none);
                    if (a >= none && b >= none) continue;
                    float s = slow[n], gap = a - b, now = Math.Abs(gap) >= s ? Math.Min(a, b) + s : (a + b + MathF.Sqrt(2 * s * s - gap * gap)) / 2;
                    if (now >= late[n]) continue;
                    most = Math.Max(most, late[n] - now);
                    late[n] = now;
                }
            }
            if (turn >= 3 && most < 0.05f) break;
        }
        // A map without open sea at its border: the waves of the wind.
        for (int n = 0; n < late.Length; n++) if (late[n] >= none) late[n] = ((n % wide * way.X + n / wide * way.Y) * Cell / deep) - first;
        return Soften(late, 1, slow);

        void Begin(int column, int row)
        {
            int n = row * wide + column;
            if (level - ground[n] > 2) late[n] = (column * way.X + row * way.Y) * Cell / deep - first;
        }

        static float Speed(float depth) => MathF.Sqrt(9.8f * Math.Clamp(depth, 0.5f, 8));
    }

    /// <summary>
    /// With less water a crest comes later, on a wide reef by more than a minute. When the sea falls that would make the waves stand still or
    /// run backwards. So what a wide surrounding has in common is taken away from the difference between two heights, and only the shape of
    /// the crests is left, a few seconds at most.
    /// </summary>
    private void KeepTime()
    {
        const float most = 6; // s; the sea needs 30 for a metre
        var plain = new float[Heights][];
        for (int height = 0; height < Heights; height++) plain[height] = _late[height];
        foreach ((int height, int from) in (ReadOnlySpan<(int, int)>)[(0, 1), (2, 1), (3, 2)])
        {
            var gap = new float[_wide * _high];
            for (int n = 0; n < gap.Length; n++) gap[n] = plain[height][n] - plain[from][n];
            float[] wide = Wide(gap, 9);
            var late = new float[gap.Length];
            for (int n = 0; n < gap.Length; n++) late[n] = Math.Max(0, _late[from][n] + most * MathF.Tanh((gap[n] - wide[n]) / most));
            _late[height] = Soften(late, 2, gap);
        }
    }

    // The average of a square around each point, along the rows and then along the columns.
    private float[] Wide(float[] from, int reach)
    {
        for (int way = 0; way < 2; way++)
        {
            (int lines, int length, int line, int step) = way == 0 ? (_high, _wide, _wide, 1) : (_wide, _high, 1, _wide);
            var to = new float[from.Length];
            for (int l = 0; l < lines; l++)
            {
                int start = l * line;
                double sum = from[start] * (double)reach;
                for (int d = 0; d <= reach; d++) sum += from[start + Math.Min(d, length - 1) * step];
                for (int n = 0; n < length; n++)
                {
                    to[start + n * step] = (float)(sum / (2 * reach + 1));
                    sum += from[start + Math.Min(n + reach + 1, length - 1) * step] - from[start + Math.Max(n - reach, 0) * step];
                }
            }
            from = to;
        }
        return from;
    }

    /// <summary>For the self-test: the largest time by which a crest comes later when the sea is one metre lower, in s.</summary>
    internal float LargestStep => Enumerable.Range(0, Heights - 1).Max(h => _late[h].Zip(_late[h + 1], (a, b) => Math.Abs(a - b)).Max());

    /// <summary>How much of the swell is left at each place, 0 to 1: how far the open water goes on each side, most of all where the wind comes from.</summary>
    private float[] Strengths(float[] ground, float level, Vector2 way)
    {
        int wide = _wide, high = _high;
        var sum = new float[wide * high];
        var open = new float[wide * high];
        var left = new float[wide * high];
        for (int n = 0; n < left.Length; n++)
        {
            float depth = level - ground[n];
            left[n] = depth <= 0.05f ? 0.25f : 1 - 0.10f * Mathf.SmoothStep(1.0f, 0.2f, depth); // shallow ground takes its strength
        }
        float all = 0;
        for (int side = 0; side < 8; side++)
        {
            (int dx, int dz) = side switch { 0 => (1, 0), 1 => (1, 1), 2 => (0, 1), 3 => (-1, 1), 4 => (-1, 0), 5 => (-1, -1), 6 => (0, -1), _ => (1, -1) };
            float part = Math.Max(0.06f, 0.35f + new Vector2(dx, dz).Normalized().Dot(way)), step = Cell * MathF.Sqrt(dx * dx + dz * dz);
            all += part;
            for (int r = 0; r < high; r++)
            {
                int row = dz < 0 ? high - 1 - r : r;
                for (int c = 0; c < wide; c++)
                {
                    int column = dx < 0 ? wide - 1 - c : c, n = row * wide + column, x = column - dx, z = row - dz;
                    float before = (uint)x < (uint)wide && (uint)z < (uint)high ? open[z * wide + x] : level - ground[n] > 1.5f ? 420 : 0;
                    open[n] = Math.Min(600, (before + step) * left[n]);
                    sum[n] += part * (1 - MathF.Exp(-open[n] / 190));
                }
            }
        }
        for (int n = 0; n < sum.Length; n++) sum[n] = Mathf.SmoothStep(0.08f, 0.90f, sum[n] / all);
        return Soften(sum, 2, left);
    }

    // Each point takes a part of its neighbours.
    /// <param name="to">Another list that nobody needs any more: the two are filled in turn.</param>
    private float[] Soften(float[] from, int times, float[] to)
    {
        int wide = _wide, high = _high;
        for (; times > 0; times--)
        {
            for (int row = 0; row < high; row++)
                for (int column = 0; column < wide; column++)
                {
                    int n = row * wide + column, west = column > 0 ? -1 : 0, east = column < wide - 1 ? 1 : 0, north = row > 0 ? -wide : 0, south = row < high - 1 ? wide : 0;
                    to[n] = (4 * from[n] + 2 * (from[n + west] + from[n + east] + from[n + north] + from[n + south]) + from[n + north + west] + from[n + north + east] + from[n + south + west] + from[n + south + east]) / 16;
                }
            (from, to) = (to, from);
        }
        return from;
    }

    /// <summary>Every place on steep ground that the edge of the sea can touch and that the swell runs against.</summary>
    private Shore[] FindSteep(Landscape land)
    {
        const int step = 2, most = 12000;
        var found = new List<Shore>();
        for (int row = 8; row < land.High - 8; row += step)
            for (int column = 8; column < land.Wide - 8; column += step)
            {
                int n = row * land.Wide + column;
                float height = (float)land.Shape[n * 2];
                if (height is < -0.6f or > 3.7f || (float)land.Shape[n * 2 + 1] < 0.45f) continue;
                float x = (float)land.Shape[(n + 3) * 2] - (float)land.Shape[(n - 3) * 2], z = (float)land.Shape[(n + 3 * land.Wide) * 2] - (float)land.Shape[(n - 3 * land.Wide) * 2];
                var up = new Vector2(x, z);
                if (up.Length() < 1.6f) continue;
                up = up.Normalized();
                int cell = row / Cell * _wide + column / Cell, level = Math.Clamp((int)MathF.Round(height), 0, Heights - 1);
                float strong = Math.Max(_strong[level][cell], _strong[level][Math.Clamp(cell - (int)MathF.Round(up.X * 2) - (int)MathF.Round(up.Y * 2) * _wide, 0, _wide * _high - 1)]);
                if (strong < 0.12f) continue;
                int west = Math.Max(cell - 2, 0), north = Math.Max(cell - 2 * _wide, 0), east = Math.Min(cell + 2, _wide * _high - 1), south = Math.Min(cell + 2 * _wide, _wide * _high - 1);
                var runs = new Vector2(_late[level][east] - _late[level][west], _late[level][south] - _late[level][north]);
                float hit = runs.Length() < 0.01f ? 0 : Mathf.SmoothStep(-0.1f, 0.7f, runs.Normalized().Dot(up));
                if (hit <= 0.1f) continue;
                for (int k = 0; k < 2; k++) found.Add(new Shore(column + 0.5f + k - Landscape.Beyond, row + 0.5f + k - Landscape.Beyond, height, -up, hit, (column * 0.618f + row * 0.377f + k * 0.29f) % 1));
            }
        // In an order without a pattern, so that a part of them is still everywhere.
        var dice = new Random(7);
        Shore[] all = [.. found];
        dice.Shuffle(all);
        return all.Length > most ? all[..most] : all;
    }

    /// <summary>
    /// Red: rills, green: how deep a pool is that stays, blue and alpha: how far its water runs to the sea, as the cosine and sine of a turn for each 9 m. The sea rises over the ground in thought, one centimetre after the other: every
    /// place drains to the neighbour from which the water reached it, and what it had to fill first is a pool.
    /// </summary>
    private byte[] Drain(Landscape land)
    {
        const float lowest = -0.4f, highest = 3.4f;
        const int bins = 420;
        int fine = _fine, wide = _landWide / fine, high = _landHigh / fine, all = wide * high;
        var picture = new byte[all * 4];
        var height = new short[all]; // in cm above the lowest; -1 sea, short.MaxValue dry land
        Parallel.For(0, high, row =>
        {
            for (int column = 0; column < wide; column++)
            {
                float h = (float)land.Shape[(row * fine * land.Wide + column * fine) * 2];
                if (h >= highest || h < lowest) { height[row * wide + column] = h < lowest ? (short)-1 : short.MaxValue; continue; }
                // Sand is never quite even. Without this all rills would be straight.
                float x = column * fine, z = row * fine, rough = 0.10f * Landscape.Noise(x, z, 23, 5) + 0.07f * Landscape.Noise(x, z, 8.7f, 6) + 0.035f * Landscape.Noise(x, z, 3.1f, 7);
                height[row * wide + column] = (short)Math.Clamp((h - lowest + rough + 0.15f) * 100, 0, bins - 1);
            }
        });
        var from = new int[all];      // where its water goes; -1 not reached yet, -2 into the sea
        var next = new int[all];      // the lists of places that wait at each height
        var filled = new short[all];
        var order = new int[all];
        int[] heads = [.. Enumerable.Repeat(-1, bins)], tails = new int[bins];
        int count = 0;
        Array.Fill(from, -1);
        Span<int> besides = [-1, 1, -wide, wide, -wide - 1, -wide + 1, wide - 1, wide + 1];
        for (int row = 1; row < high - 1; row++)
            for (int column = 1; column < wide - 1; column++)
            {
                int n = row * wide + column;
                if (height[n] != -1) continue;
                foreach (int beside in besides) if (height[n + beside] is >= 0 and < bins && from[n + beside] == -1) Reach(n + beside, -2, 0);
            }
        for (int bin = 0; bin < bins; bin++)
            while (heads[bin] >= 0)
            {
                int n = heads[bin], column = n % wide, row = n / wide;
                heads[bin] = next[n];
                order[count++] = n;
                if (column == 0 || row == 0 || column == wide - 1 || row == high - 1) continue;
                foreach (int beside in besides) if (height[n + beside] is >= 0 and < bins && from[n + beside] == -1) Reach(n + beside, n, bin);
            }
        // The water of all places runs down, from the highest to the lowest.
        Array.Clear(next); // nobody waits any more: the same room is for the water
        Span<float> flows = System.Runtime.InteropServices.MemoryMarshal.Cast<int, float>(next.AsSpan());
        for (int k = count - 1; k >= 0; k--)
        {
            int n = order[k];
            flows[n] += fine * fine;
            if (from[n] >= 0) flows[from[n]] += flows[n];
        }
        var runs = new float[all]; // m to the sea, along the channel
        for (int k = 0; k < count; k++) if (from[order[k]] is >= 0 and var to) runs[order[k]] = runs[to] + fine * (order[k] % wide != to % wide && order[k] / wide != to / wide ? 1.414f : 1);
        Parallel.For(1, high - 1, row =>
        {
            ReadOnlySpan<float> water = System.Runtime.InteropServices.MemoryMarshal.Cast<int, float>(next.AsSpan());
            for (int column = 1; column < wide - 1; column++)
            {
                int n = row * wide + column;
                (picture[n * 4 + 2], picture[n * 4 + 3]) = (128, 128);
                if (height[n] is < 0 or >= bins) continue;
                (float sine, float cosine) = MathF.SinCos(runs[n] / 9 * MathF.Tau);
                (picture[n * 4 + 2], picture[n * 4 + 3]) = ((byte)(128 + 127 * cosine), (byte)(128 + 127 * sine));
                float here = Strong(water[n]), around = Strong(water[n - 1]) + Strong(water[n + 1]) + Strong(water[n - wide]) + Strong(water[n + wide]), corner = Strong(water[n - wide - 1]) + Strong(water[n - wide + 1]) + Strong(water[n + wide - 1]) + Strong(water[n + wide + 1]);
                // A low field is no pool, or it would look like a lake while tanks can drive there: only what is as shallow as a puddle keeps its water.
                float rill = Math.Min(1, 0.55f * here + 0.20f * around + 0.09f * corner), deep = from[n] == -1 ? 0 : (filled[n] - height[n]) / 100f;
                (picture[n * 4], picture[n * 4 + 1]) = ((byte)(255 * rill), (byte)(255 * Math.Clamp(deep / 0.25f, 0, 1) * Mathf.SmoothStep(0.40f, 0.24f, deep)));
            }
        });
        return picture;

        void Reach(int n, int to, int level)
        {
            int bin = Math.Max(level, height[n]);
            (from[n], filled[n], next[n]) = (to, (short)bin, -1);
            if (heads[bin] < 0) heads[bin] = n; else next[tails[bin]] = n;
            tails[bin] = n;
        }

        static float Strong(float area) => area < 45 ? 0 : Mathf.SmoothStep(3.8f, 7.5f, MathF.Log(area)) * 0.85f + 0.15f;
    }

    /// <summary>When a crest comes and how strong it is, for the sea between a height and one metre above it.</summary>
    public Texture2D Waves(int height)
    {
        _wavePictures ??= [.. _waves.Select(w => Handed.Texture(Image.CreateFromData(_wide, _high, false, Image.Format.Rgba16, System.Runtime.InteropServices.MemoryMarshal.AsBytes(w.AsSpan()))))];
        return _wavePictures[Math.Clamp(height, 0, Heights - 2)];
    }

    /// <summary>Which way the swell runs, for the sea at a height and one metre above it.</summary>
    public Texture2D WaysAt(int height)
    {
        _wayPictures ??= [.. _ways.Select(w => Handed.Texture(Image.CreateFromData(_wide, _high, false, Image.Format.Rgba8, w)))];
        return _wayPictures[Math.Clamp(height, 0, Heights - 2)];
    }

    /// <summary>Rills and pools of the low ground.</summary>
    public Texture2D Low => _lowPicture ??= Handed.Texture(Image.CreateFromData(_landWide / _fine, _landHigh / _fine, false, Image.Format.Rgba8, _low));

    /// <summary>For the colour of the water: how high the ground looks, with shelves that wind, and how high the highest ground within a few metres is.</summary>
    public Texture2D Shelf => _shelfPicture ??= Handed.Texture(Image.CreateFromData(_landWide / 2, _landHigh / 2, false, Image.Format.Rgh, System.Runtime.InteropServices.MemoryMarshal.AsBytes(_shelf.AsSpan())));

    /// <summary>For the self-test: cells that look too deep for a tank at some height of the sea, although it can go there and in all cells around; and cells whose colour differs from the ground.</summary>
    internal (int Wrong, int Wound) ShelvesWrong()
    {
        int wide = _landWide / 2, high = _landHigh / 2, wrong = 0, wound = 0;
        const float tank = TidebreakWars.Rules.Map.WadeDepth / 1000f;
        float Mean(int column, int row) => (_ground(column * 2, row * 2) + _ground(column * 2 + 1, row * 2) + _ground(column * 2, row * 2 + 1) + _ground(column * 2 + 1, row * 2 + 1)) / 4;
        for (int row = 1; row < high - 1; row++)
            for (int column = 1; column < wide - 1; column++)
            {
                float seen = (float)_shelf[(row * wide + column) * 2], own = Mean(column, row);
                if (own < -9 || own > 5) continue;
                if (Math.Abs(seen - own) > 0.2f) wound++;
                float least = own;
                for (int n = 0; n < 9; n++) least = Math.Min(least, Mean(column + n % 3 - 1, row + n / 3 - 1));
                for (int level = 0; level < Heights; level++) if (least > level - tank && seen < level - tank - 0.02f) { wrong++; break; }
            }
        return (wrong, wound);
    }

    // The ground of a map is cut in cells of 2 m, and where the bottom falls like a wall, the edge of the shallows ran straight, in small steps. The rules
    // stay as they are; only the colour follows a softer edge. It winds up to 3.4 m out over the deep, where no tank can go, but never more than 1 m,
    // half a cell, over ground that carries one. Corners get round. And from the edge the bottom seems to fall over some metres instead of at once, so the
    // green fades into the blue: with 2.5 m and no slope a long shelf still looked cut with a ruler from 205 m, and with 5 m it was a painted stripe.
    private Half[] Shelves(Landscape land)
    {
        const float over = 3.4f, back = 0.6f, fall = 9, step = 1.3f, slope = 1.2f; // fall: how fast ground counts less that lies further away than that, m for each m. step, slope: how the bottom seems to fall beyond the edge: first so far that no tank would go there, at every height of the sea
        int wide = _landWide / 2, high = _landHigh / 2;
        var wound = new float[wide * high];
        var top = new float[wide * high];
        var plain = new float[wide * high];
        Parallel.For(0, high, row =>
        {
            for (int column = 0; column < wide; column++)
            {
                int x = column * 2, y = row * 2, n = row * wide + column;
                float here = Math.Max(Math.Max(_ground(x, y), _ground(x + 1, y)), Math.Max(_ground(x, y + 1), _ground(x + 1, y + 1))), mean = (_ground(x, y) + _ground(x + 1, y) + _ground(x, y + 1) + _ground(x + 1, y + 1)) / 4;
                (top[n], wound[n], plain[n]) = (here, mean, mean);
                if ((float)land.Shape[(y * land.Wide + x) * 2 + 1] < 0.08f && (float)land.Shape[(Math.Min(y + 3, land.High - 1) * land.Wide + Math.Min(x + 3, land.Wide - 1)) * 2 + 1] < 0.08f && (float)land.Shape[(Math.Max(y - 3, 0) * land.Wide + Math.Max(x - 3, 0)) * 2 + 1] < 0.08f) continue; // even ground
                if (mean is < -9 or > 5) continue;
                float bend = Math.Clamp(0.45f + 0.80f * Landscape.Noise(x, y, 27, 11) + 0.45f * Landscape.Noise(x, y, 9, 12), 0, 1), way = Mathf.Lerp(-back, over, bend);
                float highest = -99, bank = -99;
                for (int k = 0; k < 9; k++) bank = Math.Max(bank, _ground(Math.Clamp(x + (k % 3 - 1) * 8, 0, land.Wide - 1), Math.Clamp(y + (k / 3 - 1) * 8, 0, land.High - 1)));
                if (bank > 3.4f) way = Math.Min(way, 1.8f); // below a dry bank there is only a narrow rim, and no slope: the bank itself would look like a shelf
                for (int k = 0; k < 9; k++) highest = Math.Max(highest, _ground(Math.Clamp(x + (k % 3 - 1) * 4, 0, land.Wide - 1), Math.Clamp(y + (k / 3 - 1) * 4, 0, land.High - 1)));
                if (highest > 3.4f && mean < highest - 4) way = Math.Min(way, 0); // a cliff that stands dry has no shelf: it would get a bright rim
                float found = way > 0 ? -99 : 99;
                for (int dy = -4; dy <= 4; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        int px = x + dx * 2, py = y + dy * 2;
                        if ((uint)px >= land.Wide - 1 || (uint)py >= land.High - 1) continue;
                        float far = Math.Max(0, 2 * MathF.Sqrt(dx * dx + dy * dy) - 0.9f), after = Math.Max(0, far - Math.Abs(way)), beyond = fall * after, ground = (_ground(px, py) + _ground(px + 1, py) + _ground(px, py + 1) + _ground(px + 1, py + 1)) / 4;
                        found = way > 0 ? Math.Max(found, ground - (bank > 3.4f || ground > 2.4f ? beyond : Math.Min(beyond, step + slope * after))) : Math.Min(found, ground + beyond);
                    }
                wound[n] = found;
            }
        });
        var picture = new Half[wide * high * 2];
        Parallel.For(0, high, row =>
        {
            for (int column = 0; column < wide; column++)
            {
                float sum = 0, most = -99, least = 99;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int n = Math.Clamp(row + dy, 0, high - 1) * wide + Math.Clamp(column + dx, 0, wide - 1);
                        most = Math.Max(most, top[n]);
                        if (Math.Abs(dx) == 2 || Math.Abs(dy) == 2) continue;
                        least = Math.Min(least, plain[n]); // where a tank can go in all cells around, the colour says so
                        sum += Math.Max(wound[n], -8) * (2 - Math.Abs(dx)) * (2 - Math.Abs(dy)) / 16;
                    }
                (picture[(row * wide + column) * 2], picture[(row * wide + column) * 2 + 1]) = ((Half)Math.Max(sum, Math.Max(least, -8)), (Half)most);
            }
        });
        return picture;
    }

    /// <summary>How strong the swell is at a place, and when its crest comes there, in s.</summary>
    public (float Strong, float Late) At(float x, float z, float level)
    {
        int n = Math.Clamp((int)(z + Landscape.Beyond) / Cell, 0, _high - 1) * _wide + Math.Clamp((int)(x + Landscape.Beyond) / Cell, 0, _wide - 1), low = Math.Clamp((int)level, 0, Heights - 2);
        float part = Math.Clamp(level - low, 0, 1);
        return (Mathf.Lerp(_strong[low][n], _strong[low + 1][n], part), Mathf.Lerp(_late[low][n], _late[low + 1][n], part));
    }

    /// <summary>Which way the swell runs at a place, see <see cref="Ways"/>.</summary>
    public Vector2 WayAt(float x, float z, float level)
    {
        int n = Math.Clamp((int)(z + Landscape.Beyond) / Cell, 0, _high - 1) * _wide + Math.Clamp((int)(x + Landscape.Beyond) / Cell, 0, _wide - 1);
        byte[] ways = _ways[Math.Clamp((int)level, 0, Heights - 2)];
        return new Vector2(ways[n * 4] - 128, ways[n * 4 + 1] - 128) / 127;
    }

    /// <summary>For the self-test: how many pools lie on ground above a height, where the sea never comes.</summary>
    internal int PoolsAbove(float height)
    {
        int wide = _landWide / _fine, count = 0;
        for (int n = 0; n < _low.Length / 4; n++) if (_low[n * 4 + 1] > 0 && _ground(n % wide * _fine, n / wide * _fine) > height) count++;
        return count;
    }

    private readonly Func<int, int, float> _ground;

    /// <summary>Development only: saves what it knows as pictures.</summary>
    public void Save(string folder)
    {
        for (int height = 0; height < Heights; height++)
        {
            Image picture = Image.CreateEmpty(_wide, _high, false, Image.Format.Rgb8);
            for (int n = 0; n < _wide * _high; n++) picture.SetPixel(n % _wide, n / _wide, new Color(_strong[height][n], _strong[height][n] * (0.5f + 0.5f * MathF.Sin(_late[height][n] * Mathf.Tau / 6)), _late[height][n] / 400));
            picture.SavePng($"{folder}/waves{height}.png");
        }
        GD.Print($"steep places: {Steep.Length}, hit hard {Steep.Count(s => s.Hit > 0.6f)}, for each height {string.Join(" ", Steep.GroupBy(s => (int)MathF.Round(s.Height)).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}"))}");
        using Image low = Image.CreateFromData(_landWide / _fine, _landHigh / _fine, false, Image.Format.Rgba8, _low);
        low.Convert(Image.Format.Rgb8);
        low.SavePng($"{folder}/low.png");
    }
}
