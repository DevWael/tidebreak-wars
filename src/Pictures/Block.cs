namespace TidebreakWars.Pictures;

/// <summary>Reads a block of a BPTC picture (also called BC7): 16 bytes for 4 x 4 points of four numbers. All eight modes, as the standard of Khronos and Microsoft says.</summary>
public static class Block
{
    // To which part each of the 16 points belongs, two bits for each: first the 64 shapes with two parts, then those with three.
    private static readonly uint[] Shapes =
    [
        0x50505050, 0x40404040, 0x54545454, 0x54505040, 0x50404000, 0x55545450, 0x55545040, 0x54504000,
        0x50400000, 0x55555450, 0x55544000, 0x54400000, 0x55555440, 0x55550000, 0x55555500, 0x55000000,
        0x55150100, 0x00004054, 0x15010000, 0x00405054, 0x00004050, 0x15050100, 0x05010000, 0x40505054,
        0x00404050, 0x05010100, 0x14141414, 0x05141450, 0x01155440, 0x00555500, 0x15014054, 0x05414150,
        0x44444444, 0x55005500, 0x11441144, 0x05055050, 0x05500550, 0x11114444, 0x41144114, 0x44111144,
        0x15055054, 0x01055040, 0x05041050, 0x05455150, 0x14414114, 0x50050550, 0x41411414, 0x00141400,
        0x00041504, 0x00105410, 0x10541000, 0x04150400, 0x50410514, 0x41051450, 0x05415014, 0x14054150,
        0x41050514, 0x41505014, 0x40011554, 0x54150140, 0x50505500, 0x00555050, 0x15151010, 0x54540404,
        0xaa685050, 0x6a5a5040, 0x5a5a4200, 0x5450a0a8, 0xa5a50000, 0xa0a05050, 0x5555a0a0, 0x5a5a5050,
        0xaa550000, 0xaa555500, 0xaaaa5500, 0x90909090, 0x94949494, 0xa4a4a4a4, 0xa9a59450, 0x2a0a4250,
        0xa5945040, 0x0a425054, 0xa5a5a500, 0x55a0a0a0, 0xa8a85454, 0x6a6a4040, 0xa4a45000, 0x1a1a0500,
        0x0050a4a4, 0xaaa59090, 0x14696914, 0x69691400, 0xa08585a0, 0xaa821414, 0x50a4a450, 0x6a5a0200,
        0xa9a58000, 0x5090a0a8, 0xa8a09050, 0x24242424, 0x00aa5500, 0x24924924, 0x24499224, 0x50a50a50,
        0x500aa550, 0xaaaa4444, 0x66660000, 0xa5a0a5a0, 0x50a050a0, 0x69286928, 0x44aaaa44, 0x66666600,
        0xaa444444, 0x54a854a8, 0x95809580, 0x96969600, 0xa85454a8, 0x80959580, 0xaa141414, 0x96960000,
        0xaaaa1414, 0xa05050a0, 0xa0a5a5a0, 0x96000000, 0x40804080, 0xa9a8a9a8, 0xaaaaaa44, 0x2a4a5254
    ];
    // The point of each part, after the first, whose place on the line has one bit less.
    private static readonly byte[] Second =
    [
        15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 2, 8, 2, 2, 8, 8, 15, 2, 8, 2, 2, 8, 8, 2, 2,
        15, 15, 6, 8, 2, 8, 15, 15, 2, 8, 2, 2, 2, 15, 15, 6, 6, 2, 6, 8, 15, 15, 2, 2, 15, 15, 15, 15, 15, 2, 2, 15
    ];
    private static readonly byte[] SecondAndThird = // sixteen times the one of the second part, and that of the third
    [
        63, 56, 248, 243, 143, 63, 243, 248, 143, 143, 111, 111, 111, 95, 63, 56,
        63, 56, 143, 243, 63, 56, 111, 168, 83, 143, 134, 106, 143, 95, 250, 248,
        143, 243, 63, 90, 106, 168, 137, 250, 246, 63, 248, 95, 243, 246, 246, 248,
        63, 243, 95, 95, 95, 143, 95, 175, 95, 175, 143, 223, 243, 207, 63, 56
    ];
    public static readonly byte[] Four = [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64];
    private static readonly byte[] Three = [0, 9, 18, 27, 37, 46, 55, 64], Two = [0, 21, 43, 64];

    private static ReadOnlySpan<byte> ColourBits => [4, 6, 5, 7, 5, 7, 7, 5];
    private static ReadOnlySpan<byte> LastBits => [0, 0, 0, 0, 6, 8, 7, 5];
    private static ReadOnlySpan<byte> Parts => [3, 2, 3, 2, 1, 1, 1, 2];

    private ref struct Bits(UInt128 all)
    {
        private UInt128 _all = all;
        public int Next(int count) { int value = (int)(_all & (UInt128)((1u << count) - 1)); _all >>= count; return value; }
    }

    public static int ModeOf(ReadOnlySpan<byte> block) => System.Numerics.BitOperations.TrailingZeroCount(block[0] | 256u);

    public static void Read(ReadOnlySpan<byte> block, Span<byte> points)
    {
        int mode = ModeOf(block);
        if (mode > 7) { points[..64].Clear(); return; }
        var bits = new Bits(System.Buffers.Binary.BinaryPrimitives.ReadUInt128LittleEndian(block));
        bits.Next(mode + 1);
        int parts = Parts[mode], shape = parts > 1 ? bits.Next(mode == 0 ? 4 : 6) : 0;
        int turn = mode is 4 or 5 ? bits.Next(2) : 0;
        bool swapped = mode == 4 && bits.Next(1) == 1;
        Span<int> ends = stackalloc int[24];
        ends.Clear();
        for (int c = 0; c < 4; c++) for (int e = 0; e < parts * 2; e++) { int wide = c < 3 ? ColourBits[mode] : LastBits[mode]; if (wide > 0) ends[e * 4 + c] = bits.Next(wide); }
        bool low = mode is 0 or 1 or 3 or 6 or 7;
        if (low)
        {
            if (mode == 1) { int a = bits.Next(1), b = bits.Next(1); for (int e = 0; e < 4; e++) for (int c = 0; c < 3; c++) ends[e * 4 + c] = ends[e * 4 + c] << 1 | (e < 2 ? a : b); }
            else for (int e = 0; e < parts * 2; e++) { int p = bits.Next(1); for (int c = 0; c < 4; c++) ends[e * 4 + c] = ends[e * 4 + c] << 1 | p; }
        }
        for (int e = 0; e < parts * 2; e++)
            for (int c = 0; c < 4; c++)
            {
                int wide = c < 3 ? ColourBits[mode] : LastBits[mode];
                if (wide == 0) { ends[e * 4 + c] = 255; continue; }
                if (low) wide++;
                int v = ends[e * 4 + c] << (8 - wide);
                ends[e * 4 + c] = v | v >> wide;
            }
        int fine = mode is 0 or 1 ? 3 : mode == 6 ? 4 : 2, other = mode == 4 ? 3 : mode == 5 ? 2 : 0;
        byte[] weights = fine == 4 ? Four : fine == 3 ? Three : Two, others = other == 3 ? Three : Two;
        uint belongs = parts == 1 ? 0 : Shapes[(parts - 2) * 64 + shape];
        int second = parts == 2 ? Second[shape] : parts == 3 ? SecondAndThird[shape] >> 4 : -1, third = parts == 3 ? SecondAndThird[shape] & 15 : -1;
        Span<int> place = stackalloc int[16];
        for (int n = 0; n < 16; n++) place[n] = bits.Next(n == 0 || n == second || n == third ? fine - 1 : fine);
        for (int n = 0; n < 16; n++)
        {
            int from = (int)(belongs >> (2 * n) & 3) * 8, colour = weights[place[n]], last = colour;
            if (other > 0) { last = others[bits.Next(n == 0 ? other - 1 : other)]; if (swapped) (colour, last) = (last, colour); }
            for (int c = 0; c < 4; c++) { int w = c < 3 ? colour : last; points[n * 4 + c] = (byte)((ends[from + c] * (64 - w) + ends[from + 4 + c] * w + 32) >> 6); }
            if (turn > 0) (points[n * 4 + 3], points[n * 4 + turn - 1]) = (points[n * 4 + turn - 1], points[n * 4 + 3]);
        }
    }
}
