using System.IO.Compression;

namespace TidebreakWars.NewCoast;

/// <summary>Something that stands on the ground: a model of game/assets/scenery, or "stone". Metres and radians, as in a NAME.view.</summary>
public readonly record struct Piece(string Name, float X, float Z, float Size, float Turn, float Sink);

/// <summary>A fortress as tools/maps/stamps.py has baked it on level ground, seen from its middle.</summary>
internal sealed class Stamp
{
    public required string Name { get; init; }
    /// <summary>It is 2 * Half cells wide and deep.</summary>
    public required int Half { get; init; }
    public required byte[] Flags { get; init; }
    public required short[] Up { get; init; }
    public required byte[][] Shares { get; init; }
    public required (bool Gap, float X, float Z, float Turn)[] Holes { get; init; }
    public required float Reach { get; init; }
    public required Piece[] Pieces { get; init; }

    private static readonly Lazy<Dictionary<string, Stamp>> _all = new(Read);
    public static Stamp Of(string name) => _all.Value[name];

    private static Dictionary<string, Stamp> Read()
    {
        using Stream packed = typeof(Stamp).Assembly.GetManifestResourceStream("coast/forts.bin")!;
        using var plain = new MemoryStream();
        using (var unzip = new GZipStream(packed, CompressionMode.Decompress)) unzip.CopyTo(plain);
        plain.Position = 0;
        using var file = new BinaryReader(plain);
        var all = new Dictionary<string, Stamp>();
        for (int left = file.ReadInt32(); left > 0; left--)
        {
            string name = file.ReadString();
            int half = file.ReadUInt16(), cells = 4 * half * half;
            byte[] flags = file.ReadBytes(cells);
            short[] up = [.. Enumerable.Range(0, cells).Select(_ => file.ReadInt16())];
            byte[][] shares = [file.ReadBytes(cells), file.ReadBytes(cells), file.ReadBytes(cells)];
            var holes = new (bool, float, float, float)[file.ReadByte()];
            for (int n = 0; n < holes.Length; n++) holes[n] = (file.ReadByte() != 0, file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
            float reach = file.ReadSingle();
            string[] names = [.. Enumerable.Range(0, file.ReadByte()).Select(_ => file.ReadString())];
            Piece[] pieces = [.. Enumerable.Range(0, file.ReadInt32()).Select(_ => new Piece(names[file.ReadByte()], file.ReadSingle(), file.ReadSingle(), file.ReadSingle(), file.ReadSingle(), file.ReadSingle()))];
            all[name] = new Stamp { Name = name, Half = half, Flags = flags, Up = up, Shares = shares, Holes = holes, Reach = reach, Pieces = pieces };
        }
        return all;
    }

    /// <summary>A place turned by quarters around the middle. Clockwise as one sees it from above: east becomes south.</summary>
    public static P Turned(float x, float z, int quarters) => (quarters & 3) switch { 0 => new(x, z), 1 => new(-z, x), 2 => new(-x, -z), _ => new(z, -x) };

    /// <summary>The number of the cell of the stamp that comes to lie at (column, row), counted from the corner, after it was turned.</summary>
    public int Cell(int column, int row, int quarters)
    {
        int last = 2 * Half - 1;
        (int c, int r) = (quarters & 3) switch { 0 => (column, row), 1 => (row, last - column), 2 => (last - column, last - row), _ => (last - row, column) };
        return r * 2 * Half + c;
    }
}
