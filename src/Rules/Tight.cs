using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TidebreakWars.Rules;

/// <summary>
/// Packs the numbers of a map, which lie side by side like the points of a picture, without losing any of them: a little more than half as
/// large as gzip. For each point it guesses what comes from the points beside and above it, and writes how wrong the guess was. What is
/// usual there takes few bits, and what is usual follows from how wrong the guesses around it were.
/// Writing and reading go through the same lines, so they always fit together. Only whole numbers are used: it is the same on every computer.
/// A block is cut into strips of rows that are read side by side. src/MapPress turns the files of tools/maps into this form: docs/download-parts.md
/// </summary>
public static class Tight
{
    /// <summary>The first letter of a block. A block of gzip begins with 31.</summary>
    private const byte Numbers = (byte)'N', Shares = (byte)'S', Kinds = (byte)'K';
    private const int Head = 24, RowsOfStrip = 160, MostStrips = 16;

    public static bool Is(ReadOnlySpan<byte> block) => block.Length > Head && block[0] is Numbers or Shares or Kinds;

    // ---- What the game reads ----

    /// <summary>Heights, or anything else that is smooth.</summary>
    public static short[] ReadNumbers(byte[] block, int wide, int high)
    {
        var into = GC.AllocateUninitializedArray<short>(wide * high);
        int[] guess = [.. Enumerable.Range(0, 5).Select(n => (int)BinaryPrimitives.ReadInt16LittleEndian(block.AsSpan(6 + n * 2)))];
        Read(block, Numbers, wide, high, (from, to, bits) => NumberRows(ref bits, into, wide, from, to, guess));
        return into;
    }

    /// <summary>How much of each of eight materials lies at each point, in steps of 8 from 0 to 248: two pictures with four of them in each point.</summary>
    public static byte[][] ReadShares(byte[] block, int wide, int high)
    {
        byte[][] into = [GC.AllocateUninitializedArray<byte>(wide * high * 4), GC.AllocateUninitializedArray<byte>(wide * high * 4)];
        Read(block, Shares, wide, high, (from, to, bits) => ShareRows(ref bits, into, wide, from, to));
        return into;
    }

    /// <summary>Kinds of ground: large areas of the same number.</summary>
    public static byte[] ReadKinds(byte[] block, int wide, int high)
    {
        var into = GC.AllocateUninitializedArray<byte>(wide * high);
        Read(block, Kinds, wide, high, (from, to, bits) => KindRows(ref bits, into, wide, from, to));
        return into;
    }

    private static void Read(byte[] block, byte what, int wide, int high, Action<int, int, Reader> read)
    {
        if (block.Length <= Head || BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(20)) != SumOf(block)) throw new FormatException("A packed block of a map is damaged");
        int count = block[1], tables = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(16)), at = Head + count * 4 + tables;
        if (block[0] != what || count == 0 || BinaryPrimitives.ReadUInt16LittleEndian(block.AsSpan(2)) != wide || BinaryPrimitives.ReadUInt16LittleEndian(block.AsSpan(4)) != high) throw new FormatException("A packed block of a map does not fit its map");
        Usual usual = Usual.Read(new MemoryStream(block, Head + count * 4, tables));
        var starts = new int[count];
        for (int n = 0; n < count; n++) { starts[n] = at; at += BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(Head + n * 4)); }
        Parallel.For(0, count, n => read(high * n / count, high * (n + 1) / count, new Reader(block, starts[n], usual)));
    }

    private static uint SumOf(ReadOnlySpan<byte> block)
    {
        uint sum = BitOperations.Crc32C(0, BinaryPrimitives.ReadUInt32LittleEndian(block)); // the head up to the sum itself, then all behind it
        for (int n = 4; n < 20; n += 4) sum = BitOperations.Crc32C(sum, BinaryPrimitives.ReadUInt32LittleEndian(block[n..]));
        block = block[Head..];
        for (; block.Length >= 8; block = block[8..]) sum = BitOperations.Crc32C(sum, BinaryPrimitives.ReadUInt64LittleEndian(block));
        foreach (byte b in block) sum = BitOperations.Crc32C(sum, b);
        return sum;
    }

    // ---- What the tool writes ----

    public static byte[] WriteNumbers(short[] from, int wide, int high)
    {
        int[] guess = Fit(from, wide, high);
        byte[] block = Write(Numbers, wide, high, (first, last, bits) => NumberRows(ref bits, from, wide, first, last, guess));
        for (int n = 0; n < 5; n++) BinaryPrimitives.WriteInt16LittleEndian(block.AsSpan(6 + n * 2), (short)guess[n]);
        BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(20), SumOf(block));
        return block;
    }

    public static byte[] WriteShares(byte[][] from, int wide, int high)
    {
        if (from.Any(f => f.Any(v => v % 8 != 0))) throw new FormatException("The shares of the materials must go in steps of 8");
        return Write(Shares, wide, high, (first, last, bits) => ShareRows(ref bits, from, wide, first, last));
    }

    public static byte[] WriteKinds(byte[] from, int wide, int high)
    {
        if (from.Any(k => k > 31)) throw new FormatException("There can be 32 kinds of ground");
        return Write(Kinds, wide, high, (first, last, bits) => KindRows(ref bits, from, wide, first, last));
    }

    private static byte[] Write(byte what, int wide, int high, Action<int, int, Writer> tell)
    {
        int count = Math.Clamp(high / RowsOfStrip, 1, MostStrips);
        Writer[] told = [.. Enumerable.Range(0, count).Select(_ => new Writer())];
        Parallel.For(0, count, n => tell(high * n / count, high * (n + 1) / count, told[n]));
        Usual usual = Usual.Of(told.SelectMany(t => t.Told));
        byte[] tables = usual.Write();
        byte[][] strips = [.. told.AsParallel().AsOrdered().Select(t => t.Pack(usual))];
        var head = new byte[Head + count * 4];
        (head[0], head[1]) = (what, (byte)count);
        BinaryPrimitives.WriteUInt16LittleEndian(head.AsSpan(2), (ushort)wide);
        BinaryPrimitives.WriteUInt16LittleEndian(head.AsSpan(4), (ushort)high);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(16), tables.Length);
        for (int n = 0; n < count; n++) BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(Head + n * 4), strips[n].Length);
        byte[] block = [.. head, .. tables, .. strips.SelectMany(s => s), 0, 0]; // two bytes that a reader may look at behind the end
        BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(20), SumOf(block));
        return block;
    }

    /// <summary>How much the five points around a point say about it, in 4096ths, for this map. Level ground counts most, because it can be guessed best.</summary>
    private static int[] Fit(short[] from, int wide, int high)
    {
        // The least squares, in whole numbers as everything in the rules.
        var sum = new long[5, 6];
        var near = new int[6];
        for (int y = 2; y < high; y++)
            for (int x = 2; x < wide - 1; x++)
            {
                int n = y * wide + x, left = from[n - 1];
                (near[0], near[1], near[2], near[3], near[4], near[5]) = (from[n - wide] - left, from[n - wide - 1] - left, from[n - wide + 1] - left, from[n - 2] - left, from[n - 2 * wide] - left, from[n] - left);
                long rough = 1 + Math.Abs(near[0]) + Math.Abs(near[1]) + Math.Abs(near[2]) + Math.Abs(near[3]) + Math.Abs(near[4]), weight = (1 << 24) / (rough * rough);
                for (int i = 0; i < 5; i++) for (int j = 0; j < 6; j++) sum[i, j] += weight * near[i] * near[j];
            }
        var row = new BigInteger[5, 6];
        for (int i = 0; i < 5; i++) for (int j = 0; j < 6; j++) row[i, j] = sum[i, j] + (i == j ? 1 : 0);
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                BigInteger times = row[j, i];
                if (j != i) for (int k = 0; k < 6; k++) row[j, k] = row[j, k] * row[i, i] - times * row[i, k];
            }
        return [.. Enumerable.Range(0, 5).Select(i => row[i, i].IsZero ? 0 : (int)BigInteger.Clamp(row[i, 5] * 4096 / row[i, i], -32000, 32000))];
    }

    // ---- Signs of few bits: "range asymmetric numeral systems" by Jarek Duda, with 32 bits and two bytes at a time ----

    private const int OfFlag = 14, OfSign = 11, Flags = 4096, Places = 128, Signs = 128;

    /// <summary>How often each sign comes at each place, and each flag. It stands once at the beginning of a block.</summary>
    private sealed class Usual
    {
        public readonly ushort[] Flag = new ushort[Flags];              // of 16384
        public readonly ushort[] Often = new ushort[Places * Signs];    // of 2048
        /// <summary>For each place and each of 2048 numbers: the sign in 8 bits, how often it comes in 12, and how far the number is from its first in 12. Behind them the flags once more.</summary>
        public readonly uint[] Table = new uint[(Places << OfSign) + Flags];

        public static Usual Of(IEnumerable<Said> all)
        {
            long[] flags = new long[Flags * 2], signs = new long[Places * Signs];
            foreach (Said s in all) if (s.Bits == OfFlag) flags[s.Place * 2 + s.Sign]++; else if (s.Bits == OfSign) signs[s.Place * Signs + s.Sign]++;
            var usual = new Usual();
            for (int n = 0; n < Flags; n++)
                if (flags[n * 2] + flags[n * 2 + 1] is > 0 and var both) usual.Flag[n] = (ushort)Math.Clamp((flags[n * 2 + 1] * (1 << OfFlag) + both / 2) / both, 1, (1 << OfFlag) - 1);
            for (int place = 0; place < Places; place++)
            {
                Span<long> found = signs.AsSpan(place * Signs, Signs);
                long sum = 0;
                foreach (long f in found) sum += f;
                if (sum == 0) continue;
                int given = 0;
                for (int s = 0; s < Signs; s++) if (found[s] > 0) given += usual.Often[place * Signs + s] = (ushort)Math.Max(1, (found[s] * (1 << OfSign) + sum / 2) / sum);
                // All together must be 2048: what is too much or missing goes where it costs least.
                while (given != 1 << OfSign)
                {
                    int step = given < 1 << OfSign ? 1 : -1, best = -1;
                    long least = long.MaxValue;
                    for (int s = 0; s < Signs; s++)
                    {
                        int often = usual.Often[place * Signs + s];
                        if (found[s] == 0 || often + step < 1) continue;
                        long costs = -step * (found[s] << 20) / (often + Math.Min(step, 0));
                        if (costs < least) (least, best) = (costs, s);
                    }
                    usual.Often[place * Signs + best] = (ushort)(usual.Often[place * Signs + best] + step);
                    given += step;
                }
            }
            return usual;
        }

        public byte[] Write()
        {
            var packed = new MemoryStream();
            using (var zip = new BinaryWriter(new DeflateStream(packed, CompressionLevel.SmallestSize)))
                foreach (ushort[] table in (ushort[][])[Flag, Often]) { foreach (ushort n in table) zip.Write((byte)n); foreach (ushort n in table) zip.Write((byte)(n >> 8)); }
            return packed.ToArray();
        }

        public static Usual Read(Stream packed)
        {
            var usual = new Usual();
            using var zip = new DeflateStream(packed, CompressionMode.Decompress);
            var bytes = new byte[(Flags + Places * Signs) * 2];
            zip.ReadExactly(bytes);
            for (int n = 0; n < Flags; n++) usual.Table[(Places << OfSign) + n] = (uint)(bytes[n] | bytes[Flags + n] << 8);
            for (int place = 0, at = Flags * 2; place < Places; place++)
            {
                int first = place << OfSign, end = first + (1 << OfSign);
                for (int s = 0; s < Signs; s++, at++)
                {
                    uint often = (uint)(bytes[at] | bytes[at + Places * Signs] << 8);
                    for (uint n = 0; n < often && first < end; n++) usual.Table[first++] = (uint)s | often << 8 | n << 20;
                }
            }
            return usual;
        }
    }

    /// <summary>One sign at one place, and with how many bits its likelihood is known. Plain: a number of so many bits.</summary>
    private readonly record struct Said(ushort Place, ushort Sign, byte Bits);

    private interface IBits
    {
        /// <summary>These three write what they are given, or pay no heed to it and give back what they read.</summary>
        bool Flag(int place, bool is_);
        int Sign(int place, int is_);
        /// <param name="count">10 at most.</param>
        int Plain(int count, int is_);
        static abstract bool Reads { get; }
    }

    /// <summary>It is packed from the end to the beginning, so it has to be told everything first.</summary>
    private struct Writer() : IBits
    {
        public readonly List<Said> Told = [];
        public static bool Reads => false;
        public readonly bool Flag(int place, bool is_) { Told.Add(new Said((ushort)place, is_ ? (ushort)1 : (ushort)0, OfFlag)); return is_; }
        public readonly int Sign(int place, int is_) { Told.Add(new Said((ushort)place, (ushort)is_, OfSign)); return is_; }
        public readonly int Plain(int count, int is_) { Told.Add(new Said((ushort)count, (ushort)is_, 0)); return is_; }

        public readonly byte[] Pack(Usual usual)
        {
            var words = new List<ushort>();
            uint state = 1 << 16;
            for (int n = Told.Count - 1; n >= 0; n--)
            {
                (ushort place, ushort sign, byte bits) = Told[n];
                uint often = 1, first = sign;
                if (bits == 0) bits = (byte)place;
                else if (bits == OfFlag) (often, first) = sign == 1 ? ((uint)usual.Flag[place], 0u) : ((1u << OfFlag) - usual.Flag[place], (uint)usual.Flag[place]);
                else
                {
                    (often, first) = (usual.Often[place * Signs + sign], 0);
                    for (int s = 0; s < sign; s++) first += usual.Often[place * Signs + s];
                }
                if (state >= (ulong)often << 32 - bits) { words.Add((ushort)state); state >>= 16; }
                state = (state / often << bits) + state % often + first;
            }
            words.Add((ushort)state);
            words.Add((ushort)(state >> 16));
            words.Reverse();
            return [.. words.SelectMany(w => (byte[])[(byte)w, (byte)(w >> 8)])];
        }
    }

    private struct Reader : IBits
    {
        private readonly byte[] _from;
        private readonly uint[] _table;
        private int _at;
        private uint _state;
        public static bool Reads => true;
        public Reader(byte[] from, int at, Usual usual)
        {
            (_from, _table) = (from, usual.Table);
            _state = (uint)BinaryPrimitives.ReadUInt16LittleEndian(from.AsSpan(at)) << 16 | BinaryPrimitives.ReadUInt16LittleEndian(from.AsSpan(at + 2));
            _at = at + 4;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Fill()
        {
            // Without a branch: whether it is time for two more bytes cannot be guessed, and a wrong guess costs more than reading them for nothing.
            uint state = _state, more = state << 16 | Unsafe.ReadUnaligned<ushort>(ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_from), _at));
            _at += state < 1 << 16 ? 2 : 0;
            _state = state < 1 << 16 ? more : state;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Flag(int place, bool is_)
        {
            uint often = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_table), (Places << OfSign) + place), rest = _state & (1 << OfFlag) - 1, whole = _state >> OfFlag;
            is_ = rest < often;
            _state = is_ ? often * whole + rest : _state - often * whole - often;
            Fill();
            return is_;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Sign(int place, int is_)
        {
            uint found = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_table), place << OfSign | (int)(_state & (1 << OfSign) - 1));
            _state = (found >> 8 & 0xFFF) * (_state >> OfSign) + (found >> 20);
            Fill();
            return (int)(found & 255);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Plain(int count, int is_)
        {
            int read = (int)(_state & (1u << count) - 1);
            _state >>= count;
            Fill();
            return read;
        }
    }

    // ---- Numbers ----

    /// <summary>In half steps of twice as much: 0, 1, 2, 3, 5, 7, 11, 15 ...</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Step(int size)
    {
        int two = BitOperations.Log2((uint)++size);
        return 2 * two - 1 + (size >> two - 1 & 1) & ~(two - 1 >> 31);
    }

    // Translated well at once: it runs for a long time, but only a few times.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void NumberRows<T>(ref T coder, short[] all, int wide, int from, int to, int[] guess) where T : struct, IBits
    {
        T bits = coder; // in a place of its own it can stay in the registers of the processor
        // For each point of a row: its height, and how wrong its guess was.
        int[] row = new int[wide + 3], above = new int[wide + 3], higher = new int[wide + 3], wrong = new int[wide + 3], wrongAbove = new int[wide + 3];
        (int g0, int g1, int g2, int g3, int g4) = (guess[0], guess[1], guess[2], guess[3], guess[4]);
        for (int y = from; y < to; y++)
        {
            (higher, above, row) = (above, row, higher);
            (wrongAbove, wrong) = (wrong, wrongAbove);
            int left = y == from ? 0 : above[1], second = left, off = 0, before = 0, upLeft = above[0], up = above[1], offUpLeft = wrongAbove[0], offUp = wrongAbove[1];
            Span<short> line = all.AsSpan(y * wide, wide);
            Span<int> next = above.AsSpan(2, wide), over = higher.AsSpan(1, wide), offNext = wrongAbove.AsSpan(2, wide), made = row.AsSpan(1, wide), madeOff = wrong.AsSpan(1, wide);
            for (int x = 0; x < line.Length; x++)
            {
                int upRight = next[x], offUpRight = offNext[x];
                int guessed = left + ((up - left) * g0 + (upLeft - left) * g1 + (upRight - left) * g2 + (second - left) * g3 + (over[x] - left) * g4 + 2048 >> 12);
                int place = Math.Min(Step(2 * (before + offUp) + offUpLeft + offUpRight), Places - 1);
                int number = Number(ref bits, place, line[x] - guessed);
                before = off;
                off = Math.Abs(number);
                second = left;
                left = guessed + number;
                line[x] = (short)left;
                (made[x], madeOff[x]) = (left, off);
                (upLeft, up, offUpLeft, offUp) = (up, upRight, offUp, offUpRight);
            }
            (row[0], row[wide + 1]) = (row[1], left);
            if (y == from) Array.Copy(row, above, row.Length);
        }
        coder = bits;
    }

    /// <summary>0, -1, 1, -2, 2 ...: the first 48 have a sign each, the others one for their two highest bits, and the rest of the bits as they are.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Number<T>(ref T bits, int place, int number) where T : struct, IBits
    {
        int size = number << 1 ^ number >> 31, sign = size;
        if (!T.Reads && size >= 48) sign = 48 + (BitOperations.Log2((uint)size - 32) - 4) * 2 + (size - 32 >> BitOperations.Log2((uint)size - 32) - 1 & 1);
        sign = bits.Sign(place, sign);
        if (sign < 48) return sign >> 1 ^ -(sign & 1);
        T copy = bits; // whatever is handed on to another method by its place has to lie in the memory, and is slower everywhere
        number = Large(ref copy, sign, size);
        bits = copy;
        return number;
    }

    private static int Large<T>(ref T bits, int sign, int size) where T : struct, IBits
    {
        int count = (sign - 48 >> 1) + 3, read = 2 + (sign & 1), low = Math.Min(count, 10);
        size -= 32;
        if (count > 10) read = read << count - 10 | bits.Plain(count - 10, size >> 10 & (1 << count - 10) - 1);
        read = (read << low | bits.Plain(low, size & (1 << low) - 1)) + 32;
        return read >> 1 ^ -(read & 1);
    }

    // ---- Shares of the materials ----

    // Eight numbers from 0 to 31 in the eight bytes of one long number, so that a point like its neighbour is found with one look.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void ShareRows<T>(ref T coder, byte[][] all, int wide, int from, int to) where T : struct, IBits
    {
        T bits = coder;
        ulong[] row = new ulong[wide + 3], above = new ulong[wide + 3], higher = new ulong[wide + 3];
        int lately = 0;
        for (int y = from; y < to; y++)
        {
            (higher, above, row) = (above, row, higher);
            ulong left = above[0], corner = left, up = left, next = above[1];
            Span<uint> first = MemoryMarshal.Cast<byte, uint>(all[0].AsSpan(y * wide * 4, wide * 4)), second = MemoryMarshal.Cast<byte, uint>(all[1].AsSpan(y * wide * 4, wide * 4));
            Span<ulong> made = row.AsSpan(0, wide), fars = above.AsSpan(2, wide), overs = higher.AsSpan(0, wide);
            for (int x = 0; x < made.Length; x++)
            {
                if ((lately & 255) == 255 && x + Run <= made.Length && above.AsSpan(x, Run + 1).IndexOfAnyExcept(left) < 0)
                {
                    // In the middle of one material: one question for sixteen points.
                    (uint one, uint two) = ((uint)left << 3, (uint)(left >> 32) << 3);
                    if (bits.Flag(3072 + 1023, !T.Reads && first.Slice(x, Run).IndexOfAnyExcept(one) < 0 && second.Slice(x, Run).IndexOfAnyExcept(two) < 0))
                    {
                        first.Slice(x, Run).Fill(one);
                        second.Slice(x, Run).Fill(two);
                        made.Slice(x, Run).Fill(left);
                        x += Run - 1;
                        (corner, up, next) = (left, left, above[x + 2]);
                        continue;
                    }
                }
                ulong far = fars[x], now = T.Reads ? 0 : (first[x] | (ulong)second[x] << 32) >> 3;
                int around = (left == up ? 1 : 0) | (left == corner ? 2 : 0) | (up == next ? 4 : 0) | (up == corner ? 8 : 0) | (next == far ? 16 : 0) | (up == overs[x] ? 32 : 0);
                bool like = bits.Flag(around | (lately & 31) << 6, now == left);
                lately = lately << 1 | (like ? 1 : 0);
                if (like) now = left;
                else if (up != left && bits.Flag(2048 | around | (lately & 14) << 5, now == up)) now = up;
                else now = Point(ref bits, now, left, up, corner, next, around);
                first[x] = (uint)now << 3;
                second[x] = (uint)(now >> 32) << 3;
                (corner, left, up, next) = (up, now, next, far);
                made[x] = now;
            }
            row[wide] = row[wide + 1] = row[wide - 1];
        }
        coder = bits;
    }

    private const int Run = 16;
    private const ulong Each = 0x0101010101010101;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Point<T>(ref T bits, ulong now, ulong left, ulong up, ulong corner, ulong next, int around) where T : struct, IBits
    {
        // Materials that none of the four neighbours has are nearly always missing here too: one question for all of them.
        ulong seen = left | up | corner | next;
        seen = (seen | seen >> 1 | seen >> 2 | seen >> 3 | seen >> 4) & Each;
        if (seen != Each && bits.Flag(3072 | BitOperations.PopCount(seen) << 6 | around, (now & ~(seen * 255)) != 0)) seen = Each;
        ulong made = 0;
        int rest = 31, changed = 0; // all together are 31, or nearly
        while (seen != 0)
        {
            int at = BitOperations.TrailingZeroCount(seen);
            seen &= seen - 1;
            int l = (int)(left >> at) & 255, u = (int)(up >> at) & 255, c = (int)(corner >> at) & 255, r = (int)(next >> at) & 255;
            int low = Math.Min(l, u), high = Math.Max(l, u), guessed = Math.Clamp(l + u - c, low, high), place;
            if (seen == 0) (guessed, place) = (Math.Max(rest, 0), changed); // the last one gets what is left
            else
            {
                int spread = Math.Min(Step(high - low + Math.Abs(l - c) + Math.Abs(u - r)), 9), room = rest <= 0 ? 0 : rest < guessed ? 1 : rest == guessed ? 2 : 3;
                place = 2 + ((room * 10 + spread) * 2 + changed) + (guessed == 0 && room == 3 && rest < 4 ? 40 : 0);
                guessed = Math.Min(guessed, Math.Max(rest, 0));
            }
            int off = bits.Sign(place, (int)(now >> at) - guessed & 31);
            int is_ = guessed + off & 31;
            if (off != 0) changed = 1;
            made |= (ulong)is_ << at;
            rest -= is_;
        }
        return made;
    }

    // ---- Kinds of ground ----

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void KindRows<T>(ref T coder, byte[] all, int wide, int from, int to) where T : struct, IBits
    {
        T bits = coder;
        byte[] none = new byte[wide];
        for (int y = from; y < to; y++)
        {
            Span<byte> row = all.AsSpan(y * wide, wide), above = y > from ? all.AsSpan((y - 1) * wide, wide) : none, higher = y > from + 1 ? all.AsSpan((y - 2) * wide, wide) : above;
            int left = above[0], second = left, corner = left, lately = 0;
            for (int x = 0; x < wide; x++)
            {
                if (lately >= 8 && x + Run < wide && above.Slice(x, Run + 1).IndexOfAnyExcept((byte)left) < 0)
                {
                    if (bits.Flag(4095 - left, !T.Reads && row.Slice(x, Run).IndexOfAnyExcept((byte)left) < 0)) { row.Slice(x, Run).Fill((byte)left); x += Run - 1; continue; }
                }
                int up = above[x], next = x + 1 < wide ? above[x + 1] : up, far = x + 2 < wide ? above[x + 2] : next, now = row[x];
                int around = (left == up ? 1 : 0) | (left == corner ? 2 : 0) | (up == next ? 4 : 0) | (left == second ? 8 : 0) | (up == higher[x] ? 16 : 0) | (next == far ? 32 : 0);
                if (bits.Flag(around * 32 + left, now == left)) now = left;
                else if (up != left && bits.Flag(2048 + around, now == up)) now = up;
                else if (next != left && next != up && bits.Flag(2048 + 64 + around, now == next)) now = next;
                else now = bits.Sign(left, now);
                row[x] = (byte)now;
                lately = now == left ? lately + 1 : 0;
                (second, left, corner) = (left, now, up);
            }
        }
        coder = bits;
    }
}
