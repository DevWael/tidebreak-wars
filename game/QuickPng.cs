using Godot;
using System.Buffers.Binary;
using System.IO.Compression;

namespace TidebreakWars.Game;

/// <summary>
/// Writes a picture of the self-test as PNG. The one of the engine takes 300 ms for a screen, because it looks for the smallest file:
/// with a few thousand pictures that was a good part of the full test. This one takes the quickest way. The picture is the same.
/// </summary>
public static class QuickPng
{
    private static readonly uint[] _table = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) == 1 ? 0xEDB88320 ^ (c >> 1) : c >> 1; return c; })];

    public static void Save(Image picture, string file)
    {
        if (picture.GetFormat() != Image.Format.Rgb8) picture.Convert(Image.Format.Rgb8);
        (int wide, int high) = (picture.GetWidth(), picture.GetHeight());
        byte[] colours = picture.GetData();
        int row = wide * 3;
        byte[] lines = new byte[(row + 1) * high];
        for (int y = 0; y < high; y++)
        {
            Span<byte> from = colours.AsSpan(y * row, row), to = lines.AsSpan(y * (row + 1), row + 1);
            to[0] = 1; // each point as the difference to the one at its left
            from[..3].CopyTo(to[1..]);
            for (int x = 3; x < row; x++) to[x + 1] = (byte)(from[x] - from[x - 3]);
        }
        using var packed = new System.IO.MemoryStream();
        using (var pack = new ZLibStream(packed, CompressionLevel.Fastest, true)) pack.Write(lines);

        using System.IO.FileStream all = System.IO.File.Create(file);
        all.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10]);
        byte[] head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, wide);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), high);
        (head[8], head[9]) = (8, 2); // eight bits, three colours
        Piece("IHDR", head); // no text
        Piece("IDAT", packed.GetBuffer().AsSpan(0, (int)packed.Length)); // no text
        Piece("IEND", []); // no text

        void Piece(string name, ReadOnlySpan<byte> content)
        {
            byte[] number = new byte[4], title = System.Text.Encoding.ASCII.GetBytes(name);
            BinaryPrimitives.WriteInt32BigEndian(number, content.Length);
            all.Write(number);
            all.Write(title);
            all.Write(content);
            uint sum = 0xFFFFFFFF;
            foreach (byte b in title) sum = _table[(byte)(sum ^ b)] ^ (sum >> 8);
            foreach (byte b in content) sum = _table[(byte)(sum ^ b)] ^ (sum >> 8);
            BinaryPrimitives.WriteUInt32BigEndian(number, ~sum);
            all.Write(number);
        }
    }
}
