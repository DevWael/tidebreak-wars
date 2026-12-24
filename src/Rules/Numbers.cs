namespace TidebreakWars.Rules;

/// <summary>Whole-number helpers. The rules never use float or double.</summary>
public static class Numbers
{
    public static int Sqrt(long value)
    {
        if (value <= 0) return 0;
        long root = 0, bit = 1L << ((63 - System.Numerics.BitOperations.LeadingZeroCount((ulong)value)) & ~1);
        while (bit != 0)
        {
            if (value >= root + bit) { value -= root + bit; root = (root >> 1) + bit; }
            else root >>= 1;
            bit >>= 2;
        }
        return (int)root;
    }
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
