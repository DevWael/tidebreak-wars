using System.Buffers.Binary;
using System.IO.Compression;

namespace TidebreakWars.Rules;

/// <summary>
/// What is in a game/maps/NAME.view, unpacked. There are two forms of its blocks: packed with gzip, as tools/maps writes them, and half as
/// large as Tight has them, for the game. docs/maps.md describes the file. The rules do not use it; it is here so that the game and
/// src/MapPress read it with the same lines.
/// </summary>
/// <param name="Heights">In cm, for each point.</param>
/// <param name="Colour">A WebP picture.</param>
/// <param name="Shares">Two pictures with four materials in each point.</param>
/// <param name="Things">Still a list of bytes.</param>
/// <param name="Look">JSON, or empty.</param>
public sealed record ViewFile(int Wide, int High, byte[] Palette, short[] Heights, byte[] Colour, byte[][] Shares, byte[] Things, byte[] Look, byte[]? Ice)
{
    public static ViewFile Read(byte[] file, string name)
    {
        if (file.Length < 16 || !file.AsSpan(0, 4).SequenceEqual("VIEW"u8)) throw new FormatException($"{name} is no picture of a map");
        int wide = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(4)), high = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(6)), at = 16;
        byte[] Next()
        {
            if (at >= file.Length) return [];
            int length = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at));
            at += 4 + length;
            return file[(at - length)..at];
        }
        byte[] height = Next(), colour = Next(), first = Next(), second = Next(), things = Next(), look = Next(), frost = Next();
        short[] heights = [];
        byte[][] shares = [[], []];
        byte[]? ice = null;
        Parallel.Invoke(
            () => heights = Tight.Is(height) ? Tight.ReadNumbers(height, wide, high) : Added(Unpack(height, wide * high * 2), wide, high),
            () => { if (Tight.Is(first)) shares = Tight.ReadShares(first, wide, high); else shares[0] = Woven(Unpack(first, wide * high * 4), wide, high); },
            () => { if (!Tight.Is(first)) shares[1] = Woven(Unpack(second, wide * high * 4), wide, high); },
            () => ice = frost.Length == 0 ? null : Tight.Is(frost) ? Array.ConvertAll(Tight.ReadNumbers(frost, wide, high), i => (byte)i) : AddedUp(Unpack(frost, wide * high), wide));
        return new ViewFile(wide, high, file[8..16], heights, colour, shares, things is [SortedMark, ..] ? Unsorted(Unpack(things[1..])) : Unpack(things), look, ice);
    }

    // The list of things has 21 bytes for each. All first bytes together, then all second ones, and so on: a sixth less.
    private const byte SortedMark = (byte)'T';
    private const int OfThing = 21;

    private static int NamesOf(ReadOnlySpan<byte> things)
    {
        int at = 1;
        for (int n = 0; n < things[0]; n++) at += 1 + things[at];
        return at + 4; // and how many things there are
    }

    /// <summary>For src/MapPress.</summary>
    public static byte[] Sorted(byte[] things)
    {
        int names = NamesOf(things), count = (things.Length - names) / OfThing;
        var packed = new MemoryStream();
        packed.WriteByte(SortedMark);
        using (var zip = new GZipStream(packed, CompressionLevel.SmallestSize))
        {
            zip.Write(things, 0, names);
            for (int b = 0; b < OfThing; b++) for (int n = 0; n < count; n++) zip.WriteByte(things[names + n * OfThing + b]);
        }
        return packed.ToArray();
    }

    private static byte[] Unsorted(byte[] sorted)
    {
        int names = NamesOf(sorted), count = (sorted.Length - names) / OfThing;
        var things = new byte[sorted.Length];
        Array.Copy(sorted, things, names);
        for (int b = 0, at = names; b < OfThing; b++) for (int n = 0; n < count; n++) things[names + n * OfThing + b] = sorted[at++];
        return things;
    }

    private static byte[] Unpack(byte[] packed, int length = 0)
    {
        using var stream = new GZipStream(new MemoryStream(packed), CompressionMode.Decompress);
        if (length > 0)
        {
            var known = GC.AllocateUninitializedArray<byte>(length); // nothing is copied a second time
            stream.ReadExactly(known);
            return known;
        }
        using var all = new MemoryStream();
        stream.CopyTo(all);
        return all.ToArray();
    }

    // In the form with gzip every number is the difference to the one on its left.
    private static short[] Added(byte[] steps, int wide, int high)
    {
        var heights = GC.AllocateUninitializedArray<short>(wide * high);
        Parallel.For(0, high, row =>
        {
            short so = 0;
            for (int n = row * wide; n < (row + 1) * wide; n++) heights[n] = so += BinaryPrimitives.ReadInt16LittleEndian(steps.AsSpan(n * 2));
        });
        return heights;
    }

    private static byte[] AddedUp(byte[] steps, int wide)
    {
        for (int n = 0; n < steps.Length; n++) if (n % wide > 0) steps[n] += steps[n - 1];
        return steps;
    }

    // And each row of the picture is four rows, one for each material.
    private static byte[] Woven(byte[] rows, int wide, int high)
    {
        var picture = new byte[wide * high * 4];
        Parallel.For(0, high * 4, line =>
        {
            byte so = 0;
            for (int column = 0, to = line / 4 * wide * 4 + line % 4; column < wide; column++, to += 4) picture[to] = so += rows[line * wide + column];
        });
        return picture;
    }
}
