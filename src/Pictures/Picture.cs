using System.Buffers.Binary;

namespace TidebreakWars.Pictures;

/// <summary>How a picture is written anew. Price: how much may be given for a bit. Counts and Smooth: see <see cref="Rewriter"/>.</summary>
internal sealed record Manner(float Price, int[] Counts, float Smooth, bool Shines = false) { public override string ToString() => FormattableString.Invariant($"{Price}/{string.Join(',', Counts)}/{Smooth}{(Shines ? "/shines" : "")}"); }

/// <summary>A .ctex of Godot 4: a head of 36 bytes, what kind of picture follows, and the picture in all its sizes.</summary>
internal sealed class Picture
{
    public const int Blocks = 0, WebP = 2;
    private const int Bptc = 22, Head = 52;
    private readonly byte[] _data;
    private readonly int _wide, _high, _smaller, _format;

    /// <summary>What it is packed as: 0 as the graphics card wants it, 1 PNG, 2 WebP.</summary>
    public readonly int Kind;
    /// <summary>False when this is no picture that the program understands. Then nobody touches it.</summary>
    public readonly bool Known;
    public double Off { get; private set; }
    public int Most { get; private set; }

    public Picture(byte[] data)
    {
        _data = data;
        if (data.Length < Head + 4 || !data.AsSpan(0, 4).SequenceEqual("GST2"u8) || Number(4) != 1) return;
        (Kind, _wide, _high, _smaller, _format) = (Number(36), BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(40)), BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(42)), Number(44), Number(48));
        if (Kind == Blocks) Known = _format == Bptc && Sizes().Sum(s => s.Length) == data.Length - Head;
        else if (Kind == WebP) Known = _smaller == 0 && Number(Head) == data.Length - Head - 4;
    }

    public int Wide => _wide;
    private int Number(int at) => BinaryPrimitives.ReadInt32LittleEndian(_data.AsSpan(at));

    private IEnumerable<(int At, int Length)> Sizes()
    {
        for (int n = 0, at = Head, wide = _wide, high = _high; n <= _smaller; n++, wide = Math.Max(1, wide / 2), high = Math.Max(1, high / 2))
        {
            int length = (wide + 3) / 4 * ((high + 3) / 4) * 16;
            yield return (at, length);
            at += length;
        }
    }

    public byte[] Rewritten(Manner how)
    {
        byte[] now = [.. _data];
        var work = new Rewriter(how.Counts, how.Smooth, how.Shines);
        foreach ((int at, int length) in Sizes()) work.Write(now.AsSpan(at, length), how.Price);
        (Off, Most) = (Math.Sqrt(work.Changed.Sum() / (work.Points * 4.0)), work.Most);
        return now;
    }

    /// <summary>
    /// Godot unpacks a picture and packs it again without any loss, four times as large. When it lies in git as WebP with loss and Godot changed nothing, what
    /// lies in git says the same. Null for a picture without loss, and for one with see-through places: Godot has its own way with these.
    /// </summary>
    public byte[]? WithSource(byte[] source)
    {
        if (source.Length < 30 || !source.AsSpan(12, 4).SequenceEqual("VP8 "u8)) return null;
        if ((BinaryPrimitives.ReadUInt16LittleEndian(source.AsSpan(26)) & 0x3fff, BinaryPrimitives.ReadUInt16LittleEndian(source.AsSpan(28)) & 0x3fff) != (_wide, _high)) return null;
        var now = new byte[Head + 4 + source.Length];
        _data.AsSpan(0, Head).CopyTo(now);
        BinaryPrimitives.WriteInt32LittleEndian(now.AsSpan(Head), source.Length);
        source.CopyTo(now, Head + 4);
        return now;
    }
}
