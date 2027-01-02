using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace TidebreakWars.Saves;

/// <summary>A file makes no sense: it is damaged, or it was made by another program. The sentence is for builders, never for the player.</summary>
public sealed class BrokenSaveException(string what) : Exception(what);

/// <summary>Writes numbers and texts one behind the other, and remembers which objects it has met.</summary>
public sealed class Pen
{
    private byte[] _bytes;
    private int _length;
    internal readonly Dictionary<object, int> Met;
    internal readonly Origin? Origin;
    /// <summary>How many objects it has met. Some of them may not be in the list.</summary>
    internal int Count;
    /// <summary>The state of a match that must go on soon: see <see cref="Saves.Taking"/>.</summary>
    internal Taking? Taking;
    /// <summary>A list that is written as if it were empty.</summary>
    internal object? Hollow;

    /// <param name="objects">How many objects it will meet, about. Without it the list of them grows many times.</param>
    internal Pen(Origin? origin = null, byte[]? into = null, int from = 0, int objects = 0) => (Origin, _bytes, _length, Met) = (origin, into ?? new byte[1 << 20], from, new(objects, ReferenceEqualityComparer.Instance));

    /// <summary>What it writes into. It is another one after it had to grow.</summary>
    internal byte[] Room() => _bytes;

    internal int Length => _length;
    internal void Empty() => _length = 0;

    public ReadOnlySpan<byte> Written => _bytes.AsSpan(0, _length);

    /// <summary>Puts a number where another one stood.</summary>
    internal void PutLong(int at, long value) => BinaryPrimitives.WriteInt64LittleEndian(_bytes.AsSpan(at, 8), value);

    private Span<byte> Room(int count)
    {
        if (_bytes.Length - _length < count) Array.Resize(ref _bytes, (int)Math.Min(Array.MaxLength, Math.Max(_length + (long)count, 2L * _bytes.Length)));
        _length += count;
        return _bytes.AsSpan(_length - count, count);
    }

    public void Bytes(ReadOnlySpan<byte> bytes) => bytes.CopyTo(Room(bytes.Length));
    public void Byte(byte value) => Room(1)[0] = value;
    public void Int(int value) => BinaryPrimitives.WriteInt32LittleEndian(Room(4), value);
    public void Long(long value) => BinaryPrimitives.WriteInt64LittleEndian(Room(8), value);

    public void Text(string? text)
    {
        if (text == null) { Int(-1); return; }
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        Int(bytes.Length);
        Bytes(bytes);
    }
}

/// <summary>Reads what a <see cref="Pen"/> has written. It never believes a length that the file cannot hold.</summary>
public sealed class Reading
{
    private readonly ReadOnlyMemory<byte> _bytes;
    private int _at;
    internal int Depth;
    internal readonly List<object> Met = [];
    internal readonly Origin? Origin;

    internal Reading(ReadOnlyMemory<byte> bytes, Origin? origin = null) => (_bytes, Origin) = (bytes, origin);

    public int Left => _bytes.Length - _at;

    /// <summary>Large lists are saved without their zeros, so the file does not show how much memory they need. No match has so many that this runs out.</summary>
    internal bool Grant(long bytes) => (_grant -= bytes) >= 0;
    private long _grant = 1L << 30;

    public ReadOnlySpan<byte> Bytes(int count)
    {
        if (count < 0 || count > Left) throw new BrokenSaveException($"{count} bytes are wanted at {_at}, and {Left} are left");
        _at += count;
        return _bytes.Span.Slice(_at - count, count);
    }

    public byte Byte() => Bytes(1)[0];
    public int Int() => BinaryPrimitives.ReadInt32LittleEndian(Bytes(4));
    public long Long() => BinaryPrimitives.ReadInt64LittleEndian(Bytes(8));

    /// <summary>How many of something follow. Each of them needs that many bytes at least.</summary>
    public int Count(int least = 1)
    {
        int count = Int();
        return count >= 0 && (long)count * least <= Left ? count : throw new BrokenSaveException($"{count} things of {least} bytes cannot be in the {Left} bytes that are left");
    }

    public string? Text()
    {
        int length = Int();
        return length == -1 ? null : Encoding.UTF8.GetString(Bytes(length));
    }
}
