namespace TidebreakWars.Rules;

/// <summary>Whole-number helpers. The rules never use float or double.</summary>
public static class Numbers
{
    /// <summary>The root without what comes behind the point. A guess for the first eight bits from a list, and each division makes twice as many of them right; the last one can be one too much.</summary>
    public static int Sqrt(long value)
    {
        if (value <= 0) return 0;
        int shift = System.Numerics.BitOperations.LeadingZeroCount((ulong)value) & ~1;
        ulong high = (ulong)value << shift;
        uint root = Roots[(int)(high >> 56) - 64];
        root = (root << 7) + (uint)(high >> 41) / root;
        root = (root << 15) + (uint)((high >> 17) / root) >> shift / 2;
        return (int)((ulong)root * root > (ulong)value ? root - 1 : root);
    }

    // The root of (n + 64) * 256.
    private static ReadOnlySpan<byte> Roots =>
    [
        128, 129, 130, 131, 132, 133, 134, 135, 136, 137, 138, 139, 140, 141, 142, 143, 144, 144, 145, 146, 147, 148, 149, 150, 151, 151, 152, 153, 154, 155, 156, 156,
        157, 158, 159, 160, 160, 161, 162, 163, 164, 164, 165, 166, 167, 167, 168, 169, 170, 170, 171, 172, 173, 173, 174, 175, 176, 176, 177, 178, 179, 179, 180, 181,
        181, 182, 183, 183, 184, 185, 186, 186, 187, 188, 188, 189, 190, 190, 191, 192, 192, 193, 194, 194, 195, 196, 196, 197, 198, 198, 199, 200, 200, 201, 201, 202,
        203, 203, 204, 205, 205, 206, 206, 207, 208, 208, 209, 210, 210, 211, 211, 212, 213, 213, 214, 214, 215, 216, 216, 217, 217, 218, 219, 219, 220, 220, 221, 221,
        222, 223, 223, 224, 224, 225, 225, 226, 227, 227, 228, 228, 229, 229, 230, 230, 231, 232, 232, 233, 233, 234, 234, 235, 235, 236, 237, 237, 238, 238, 239, 239,
        240, 240, 241, 241, 242, 242, 243, 243, 244, 244, 245, 246, 246, 247, 247, 248, 248, 249, 249, 250, 250, 251, 251, 252, 252, 253, 253, 254, 254, 255, 255, 255,
    ];
}

/// <summary>Adds up a state into one number.</summary>
internal struct Hash()
{
    public ulong Value { get; private set; } = 14695981039346656037UL;

    public void Add(long part)
    {
        Value = (Value ^ (ulong)part) * 1099511628211UL;
        Value ^= Value >> 29;
    }

    public void Add(ReadOnlySpan<byte> bytes)
    {
        for (; bytes.Length >= 8; bytes = bytes[8..]) Add(System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(bytes));
        foreach (byte part in bytes) Add(part);
    }
}

/// <summary>The one random generator of a match.</summary>
public struct Random64(ulong seed)
{
    private ulong _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;

    public int Next(int limit)
    {
        _state ^= _state >> 12;
        _state ^= _state << 25;
        _state ^= _state >> 27;
        return (int)((_state * 0x2545F4914F6CDD1DUL >> 33) % (ulong)limit);
    }

    public readonly ulong State => _state;
}
