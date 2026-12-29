using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace TidebreakWars.Pictures;

/// <summary>
/// Writes a BPTC picture anew so that a .zip packs it better. It stays the same kind of picture with the same size in the graphics card. A .zip finds bytes
/// that came shortly before, so a block may take over the second half of an earlier block (where each point lies between its two colours) and gets the two colours
/// that suit it best, or take over the two colours and say anew where each point lies, or take over a whole one. It only does so when the points change less than what is saved is worth.
/// </summary>
/// <param name="counts">How much a change of each of the four numbers matters. A change of a normal shows in the light, one of the roughness hardly.</param>
/// <param name="smooth">What a bit is worth in a smooth place, as a part of the price: a fault shows there first.</param>
/// <param name="shines">The third number is the roughness. Where it is low, light shows every fault, so a bit is worth less there too.</param>
public sealed class Rewriter(int[] counts, float smooth, bool shines)
{
    private readonly Vector128<float> _counts = Vector128.Create((float)counts[0], counts[1], counts[2], counts[3]);
    private readonly Vector256<int> _whole = Vector256.Create(counts[0], counts[1], counts[2], counts[3], counts[0], counts[1], counts[2], counts[3]);

    private const int Window = 2000, Best = 6, Pairs = 96; // blocks to look back: a .zip knows the last 32 KB
    private const float Plain = 7.4f;              // bits that a byte takes when it is found nowhere

    private readonly byte[] _points = new byte[Window * 64];       // what the last blocks look like
    private readonly ulong[] _head = new ulong[Window], _tail = new ulong[Window];
    private readonly bool[] _takes = new bool[Window];             // the second half can be taken over
    private readonly float[] _weights = new float[Window * 16];
    private readonly Fit[] _fits = new Fit[Window];
    private readonly Vector128<float>[] _want = new Vector128<float>[16];

    // The last different pairs of colours: the first half of a block.
    private readonly ulong[] _pair = new ulong[Pairs];
    private readonly int[] _pairAt = new int[Pairs];
    private readonly Vector128<float>[] _start = new Vector128<float>[Pairs], _way = new Vector128<float>[Pairs];
    private int _pairs;

    private struct Fit { public float Aa, Ab, Bb, Over; }

    /// <summary>What it did, for the report: the sum of the squares of all changes for each of the four numbers, and of how many points.</summary>
    public readonly double[] Changed = new double[4];
    public long Points;
    public int Most;

    private static float Match(int blocks) => 9 + Math.Max(0, BitOperations.Log2((uint)(blocks * 16)) - 1);

    /// <param name="data">The blocks of one size of a picture, row after row. They are changed in place.</param>
    /// <param name="price">How much error (the square of the difference, of all 64 numbers together) one bit is worth.</param>
    public void Write(Span<byte> data, float price)
    {
        _pairs = 0;
        int blocks = data.Length / 16, last = 0; // how far back the block before was taken from as a whole
        Span<byte> wanted = stackalloc byte[64], made = stackalloc byte[64], now = stackalloc byte[16];
        Span<float> cost = stackalloc float[Best];
        Span<int> from = stackalloc int[Best];
        for (int n = 0; n < blocks; n++)
        {
            Span<byte> block = data.Slice(n * 16, 16);
            Block.Read(block, wanted);
            Vector128<float> sum = default, squares = default;
            Vector128<float> low = Vector128.Create(255f), high = default;
            for (int p = 0; p < 16; p++)
            {
                Vector128<float> v = Vector128.Create((float)wanted[p * 4], wanted[p * 4 + 1], wanted[p * 4 + 2], wanted[p * 4 + 3]);
                _want[p] = v;
                sum += v; squares += v * v; low = Vector128.Min(low, v); high = Vector128.Max(high, v);
            }
            // Smooth places show a fault first: there a bit is worth less.
            Vector128<float> span = high - low;
            float rough = Math.Max(Math.Max(span[0], span[1]), Math.Max(span[2], span[3]));
            float bit = price * Math.Clamp(rough / 32, smooth, 1.5f) * (shines ? Math.Clamp(sum[2] / 16 / 140, 0.2f, 1) : 1);
            float all = Vector128.Sum(squares * _counts), least = Plain * 16 * bit; // as it is
            int first = Math.Max(0, n - Window + 1), whole = 0, half = 0;
            float worst = float.MaxValue; int have = 0;
            Vector256<short> w0 = Vector256.WidenLower(Vector256.Create((ReadOnlySpan<byte>)wanted)).AsInt16(), w1 = Vector256.WidenUpper(Vector256.Create((ReadOnlySpan<byte>)wanted)).AsInt16();
            Vector256<short> w2 = Vector256.WidenLower(Vector256.Create((ReadOnlySpan<byte>)wanted[32..])).AsInt16(), w3 = Vector256.WidenUpper(Vector256.Create((ReadOnlySpan<byte>)wanted[32..])).AsInt16();
            ulong seen = 0;
            for (int k = n - 1; k >= first; k--)
            {
                int at = k % Window, back = n - k;
                float bits = back == last ? 2 : Match(back);
                // the whole block
                ref byte old = ref _points[at * 64];
                Vector256<byte> o0 = Vector256.LoadUnsafe(ref old), o1 = Vector256.LoadUnsafe(ref old, 32);
                Vector256<short> d0 = w0 - Vector256.WidenLower(o0).AsInt16(), d1 = w1 - Vector256.WidenUpper(o0).AsInt16(), d2 = w2 - Vector256.WidenLower(o1).AsInt16(), d3 = w3 - Vector256.WidenUpper(o1).AsInt16();
                float off = Vector256.Sum((Squares(d0) + Squares(d1) + Squares(d2) + Squares(d3)) * _whole) + bits * bit;
                if (off < least) { least = off; whole = back; }
                if (!_takes[at] || _tail[at] == seen) continue;
                seen = _tail[at];
                // only its second half, with colours of our own: the best two colours follow from a sum
                ref float weight = ref _weights[at * 16];
                ref Vector128<float> want = ref _want[0];
                Vector128<float> y = Vector128<float>.Zero;
                for (int p = 0; p < 16; p++) y = Vector128.MultiplyAddEstimate(Unsafe.Add(ref want, p), Vector128.Create(Unsafe.Add(ref weight, p)), y);
                ref Fit fit = ref _fits[at];
                Vector128<float> x = sum - y;
                Vector128<float> parts = (x * x * fit.Bb - x * y * (2 * fit.Ab) + y * y * fit.Aa) * fit.Over;
                float guess = Math.Max(0, all - Vector128.Sum(parts * _counts)) + (Plain * 8 + Match(back)) * bit;
                if (guess >= worst || guess >= least) continue;
                int put = have < Best ? have++ : Best - 1;
                while (put > 0 && cost[put - 1] > guess) { cost[put] = cost[put - 1]; from[put] = from[put - 1]; put--; }
                (cost[put], from[put]) = (guess, k);
                if (have == Best) worst = cost[Best - 1];
            }
            ulong head = 0, tail = 0;
            for (int c = 0; c < have; c++)
            {
                if (cost[c] >= least) break;
                int at = from[c] % Window;
                float real = Colours(at, sum, out ulong mine) + (Plain * 8 + Match(n - from[c])) * bit;
                if (real < least) (least, whole, half, head, tail) = (real, 0, n - from[c], mine, _tail[at]);
            }
            // The two colours of an earlier block, and where our points lie between them.
            float open = Plain * 8 * bit;
            for (int k = 0, many = Math.Min(_pairs, Pairs); k < many; k++)
            {
                int back = n - _pairAt[k];
                if (back >= Window) continue;
                float spare = least - open - Match(back) * bit;
                if (spare <= 0) continue;
                Vector128<float> start = _start[k], way = _way[k], counted = way * _counts;
                float long_ = Vector128.Sum(counted * way), over = long_ > 0 ? 1 / long_ : 0, off = 0;
                for (int p = 0; p < 16 && off < spare; p++)
                {
                    Vector128<float> d = _want[p] - start;
                    float t = Math.Clamp(Vector128.Sum(d * counted) * over, 0, p == 0 ? 0.48f : 1);
                    Vector128<float> e = d - way * t;
                    off += Vector128.Sum(e * e * _counts);
                }
                if (off >= spare) continue;
                float real = Places(k, out ulong mine) + open + Match(back) * bit;
                if (real < least) (least, whole, half, head, tail) = (real, 0, back, _pair[k], mine);
            }
            if (half > 0) { MemoryMarshal.Write(block, head); MemoryMarshal.Write(block[8..], tail); last = 0; }
            else if (whole > 0) { int at = (n - whole) % Window; MemoryMarshal.Write(block, _head[at]); MemoryMarshal.Write(block[8..], _tail[at]); last = whole; }
            else last = 0;
            Block.Read(block, made);
            for (int p = 0; p < 64; p++) { int d = made[p] - wanted[p]; Changed[p & 3] += d * d; Most = Math.Max(Most, Math.Abs(d)); }
            Points += 16;
            _now = n;
            Remember(n % Window, block, made);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector256<int> Squares(Vector256<short> d)
    {
        (Vector256<int> a, Vector256<int> b) = Vector256.Widen(d);
        return a * a + b * b;
    }

    private void Remember(int at, ReadOnlySpan<byte> block, ReadOnlySpan<byte> made)
    {
        made.CopyTo(_points.AsSpan(at * 64));
        (_head[at], _tail[at]) = (MemoryMarshal.Read<ulong>(block), MemoryMarshal.Read<ulong>(block[8..]));
        _takes[at] = false;
        if (Block.ModeOf(block) != 6) return;
        KeepPair(at, block);
        ulong places = _tail[at];
        float aa = 0, ab = 0, bb = 0;
        for (int p = 0, down = 1; p < 16; p++)
        {
            int wide = p == 0 ? 3 : 4;
            float w = Block.Four[(int)(places >> down) & ((1 << wide) - 1)] / 64f;
            down += wide;
            _weights[at * 16 + p] = w;
            aa += (1 - w) * (1 - w); ab += w * (1 - w); bb += w * w;
        }
        float over = aa * bb - ab * ab;
        if (over < 0.01f) return; // all points at one place of the line
        _fits[at] = new Fit { Aa = aa, Ab = ab, Bb = bb, Over = 1 / over };
        _takes[at] = true;
    }

    /// <summary>The two colours that come nearest with these places on the line, as the format can hold them, and how far off the points are.</summary>
    private int Colours(int at, Vector128<float> sum, out ulong head)
    {
        Vector128<float> y = default;
        for (int p = 0; p < 16; p++) y += _want[p] * _weights[at * 16 + p];
        Fit fit = _fits[at];
        Vector128<float> x = sum - y, a = (x * fit.Bb - y * fit.Ab) * fit.Over, b = (y * fit.Aa - x * fit.Ab) * fit.Over;
        int lastBit = (int)(_tail[at] & 1), least = int.MaxValue;
        head = 0;
        for (int bit = 0; bit < 2; bit++)
        {
            Vector128<int> qa = Vector128.ConvertToInt32(Vector128.Clamp((a - Vector128.Create((float)bit)) * 0.5f + Vector128.Create(0.5f), default, Vector128.Create(127f)));
            Vector128<int> qb = Vector128.ConvertToInt32(Vector128.Clamp((b - Vector128.Create((float)lastBit)) * 0.5f + Vector128.Create(0.5f), default, Vector128.Create(127f)));
            Vector128<int> ea = qa * 2 + Vector128.Create(bit), eb = qb * 2 + Vector128.Create(lastBit), off = default;
            for (int p = 0; p < 16; p++)
            {
                int w = (int)(_weights[at * 16 + p] * 64);
                Vector128<int> d = Vector128.ConvertToInt32(_want[p]) - ((ea * (64 - w) + eb * w + Vector128.Create(32)) >> 6);
                off += d * d;
            }
            int sumOff = Vector128.Sum(off * _whole.GetLower());
            if (sumOff >= least) continue;
            least = sumOff;
            head = 64;
            for (int c = 0; c < 4; c++) head |= (ulong)qa[c] << (7 + c * 14) | (ulong)qb[c] << (14 + c * 14);
            head |= (ulong)bit << 63;
        }
        return least;
    }

    private int _now; // the block that is written, counted from the first of this size
    private void KeepPair(int at, ReadOnlySpan<byte> block)
    {
        ulong head = _head[at];
        int k = Array.IndexOf(_pair, head, 0, Math.Min(_pairs, Pairs));
        if (k < 0)
        {
            k = _pairs++ % Pairs;
            Vector128<int> a = default, b = default;
            int last = (int)(_tail[at] & 1);
            for (int c = 0; c < 4; c++) (a, b) = (a.WithElement(c, (int)(head >> (7 + c * 14) & 127) * 2 + (int)(head >> 63)), b.WithElement(c, (int)(head >> (14 + c * 14) & 127) * 2 + last));
            (_pair[k], _start[k], _way[k]) = (head, Vector128.ConvertToSingle(a), Vector128.ConvertToSingle(b - a));
        }
        _pairAt[k] = _now;
    }

    /// <summary>Says for each point where between two known colours it lies, and how far off the points are then.</summary>
    private int Places(int k, out ulong tail)
    {
        Vector128<int> a = Vector128.ConvertToInt32(_start[k]), b = a + Vector128.ConvertToInt32(_way[k]);
        int sum = 0;
        tail = (ulong)(b[0] & 1);
        for (int p = 0, up = 1; p < 16; p++)
        {
            Vector128<int> want = Vector128.ConvertToInt32(_want[p]);
            int least = int.MaxValue, best = 0;
            for (int n = 0; n < (p == 0 ? 8 : 16); n++)
            {
                int w = Block.Four[n];
                Vector128<int> d = want - ((a * (64 - w) + b * w + Vector128.Create(32)) >> 6);
                int off = Vector128.Sum(d * d * _whole.GetLower());
                if (off < least) (least, best) = (off, n);
            }
            sum += least;
            tail |= (ulong)best << up;
            up += p == 0 ? 3 : 4;
        }
        return sum;
    }
}
