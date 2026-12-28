using System.Buffers.Binary;
using System.Text;

namespace TidebreakWars.Together;

/// <summary>What came from the network makes no sense. Whoever sent it is not listened to, and nothing else happens.</summary>
public sealed class BadParcelException(string what) : Exception(what);

/// <summary>Writes a message. Small numbers take one byte.</summary>
public sealed class Parcel
{
    private byte[] _bytes = new byte[64];
    private int _length;

    public Parcel() { }
    public Parcel(Word word) => Byte((byte)word);

    public ReadOnlySpan<byte> Written => _bytes.AsSpan(0, _length);
    public int Length => _length;
    public byte[] ToArray() => Written.ToArray();
    public void Clear() => _length = 0;

    private Span<byte> Room(int count)
    {
        if (_bytes.Length - _length < count) Array.Resize(ref _bytes, Math.Max(_length + count, 2 * _bytes.Length));
        _length += count;
        return _bytes.AsSpan(_length - count, count);
    }

    public Parcel Byte(byte value) { Room(1)[0] = value; return this; }
    public Parcel Yes(bool value) => Byte(value ? (byte)1 : (byte)0);
    public Parcel Long(ulong value) { BinaryPrimitives.WriteUInt64LittleEndian(Room(8), value); return this; }
    public Parcel Raw(ReadOnlySpan<byte> bytes) { bytes.CopyTo(Room(bytes.Length)); return this; }

    /// <summary>A whole number, also below 0.</summary>
    public Parcel Num(int value)
    {
        uint rest = (uint)(value << 1 ^ value >> 31);
        for (; rest >= 0x80; rest >>= 7) Byte((byte)(rest | 0x80));
        return Byte((byte)rest);
    }

    public Parcel Bytes(ReadOnlySpan<byte> bytes) { Num(bytes.Length); return Raw(bytes); }
    public Parcel Text(string text) => Bytes(Encoding.UTF8.GetBytes(text));
}

/// <summary>Reads a message of a stranger. Every length and every number has a limit, and nothing is made before it is known that the bytes are there.</summary>
public ref struct Unpacking(ReadOnlySpan<byte> bytes)
{
    private ReadOnlySpan<byte> _rest = bytes;

    public readonly int Left => _rest.Length;

    public ReadOnlySpan<byte> Raw(int count)
    {
        if ((uint)count > (uint)_rest.Length) throw new BadParcelException($"{count} bytes are wanted and {_rest.Length} are left");
        ReadOnlySpan<byte> taken = _rest[..count];
        _rest = _rest[count..];
        return taken;
    }

    public byte Byte() => Raw(1)[0];
    public bool Yes() => Byte() switch { 0 => false, 1 => true, var other => throw new BadParcelException($"{other} is neither yes nor no") };
    public ulong Long() => BinaryPrimitives.ReadUInt64LittleEndian(Raw(8));

    public int Num(int least = int.MinValue, int most = int.MaxValue)
    {
        uint all = 0;
        for (int shift = 0; ; shift += 7)
        {
            byte next = Byte();
            if (shift == 28 && next > 15) throw new BadParcelException("A number is too long");
            all |= (uint)(next & 0x7F) << shift;
            if (next < 0x80) break;
        }
        int value = (int)(all >> 1) ^ -(int)(all & 1);
        return value >= least && value <= most ? value : throw new BadParcelException($"{value} is not between {least} and {most}");
    }

    /// <summary>One of the names of an enum.</summary>
    public T One<T>() where T : struct, Enum
    {
        var value = (T)Enum.ToObject(typeof(T), Byte());
        return Enum.IsDefined(value) ? value : throw new BadParcelException($"There is no such {typeof(T).Name}");
    }

    public ReadOnlySpan<byte> Bytes(int most) => Raw(Num(0, most));

    /// <summary>A text on one line. Signs that nobody can see are left out: they could turn the words around it.</summary>
    public string Text(int most)
    {
        string text = Encoding.UTF8.GetString(Bytes(most * 4));
        text = string.Concat(text.EnumerateRunes().Where(r => System.Text.Rune.GetUnicodeCategory(r) is not (System.Globalization.UnicodeCategory.Control or System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.Surrogate or System.Globalization.UnicodeCategory.PrivateUse or System.Globalization.UnicodeCategory.LineSeparator or System.Globalization.UnicodeCategory.ParagraphSeparator)).Take(most).Select(r => r.ToString()));
        return text.Trim();
    }

    public readonly void End() { if (_rest.Length != 0) throw new BadParcelException($"{_rest.Length} bytes are too many"); }
}
