using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// A kind of plant from assets/nature, made by tools/blender/nature: some shapes, each in three levels of detail. Reading the
/// file goes on beside the menu; what the graphics card needs is made when it is first drawn.
/// </summary>
public sealed class PlantShapes
{
    public const int Levels = 3;
    private sealed record Raw(Vector3[] Places, Vector3[] Normals, Vector2[] Pictures, Color[] Colours, byte[] Feet, int[] Corners);
    private static readonly Dictionary<string, Lazy<PlantShapes>> _all = [];

    private readonly Raw?[][] _raw;
    private readonly Mesh?[][] _made;
    private readonly int[][] _triangles;

    /// <summary>How many shapes there are.</summary>
    public int Count => _raw.Length;
    /// <summary>The average height at size 1, in m.</summary>
    public readonly float High;
    public int Triangles(int shape, int level) => _triangles[shape][level];

    /// <summary>Every kind is read once and stays. Any thread may ask.</summary>
    public static PlantShapes Of(string name)
    {
        Lazy<PlantShapes>? kind;
        lock (_all) if (!_all.TryGetValue(name, out kind)) _all[name] = kind = new Lazy<PlantShapes>(() => new PlantShapes(name));
        return kind.Value;
    }

    private PlantShapes(string name)
    {
        byte[] data;
        using (var packed = new GZipStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes($"res://assets/nature/{name}.plant")), CompressionMode.Decompress))
        using (var all = new MemoryStream(900_000)) { packed.CopyTo(all); data = all.ToArray(); }
        if (data.Length < 6 || !data.AsSpan(0, 4).SequenceEqual("PLNT"u8) || data[5] != Levels) throw new FormatException($"assets/nature/{name}.plant is no plant");
        int at = 6;
        T[] Next<T>(int count) where T : unmanaged
        {
            int size = count * Marshal.SizeOf<T>();
            at += size;
            return MemoryMarshal.Cast<byte, T>(data.AsSpan(at - size, size)).ToArray();
        }
        (_raw, _made, _triangles) = (new Raw?[data[4]][], new Mesh?[data[4]][], new int[data[4]][]);
        for (int n = 0; n < Count; n++)
        {
            (_raw[n], _made[n], _triangles[n]) = (new Raw?[Levels], new Mesh?[Levels], new int[Levels]);
            for (int level = 0; level < Levels; level++)
            {
                int points = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at)), corners = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at + 4));
                at += 8;
                var raw = new Raw(Next<Vector3>(points), Next<Vector3>(points), Next<Vector2>(points), Array.ConvertAll(Next<uint>(points), c => new Color((c & 255) / 255f, (c >> 8 & 255) / 255f, (c >> 16 & 255) / 255f, (c >> 24) / 255f)), Next<byte>(points * 8), Array.ConvertAll(Next<ushort>(corners), c => (int)c));
                (_raw[n][level], _triangles[n][level]) = (raw, corners / 3);
                if (level == 0) High += raw.Places.Max(p => p.Y) / Count;
            }
        }
    }

    /// <summary>One shape for the graphics card.</summary>
    /// <param name="level">0 is the finest.</param>
    public Mesh Mesh(int shape, int level)
    {
        if (_made[shape][level] is { } known) return known;
        Raw raw = _raw[shape][level]!;
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Godot.Mesh.ArrayType.Max);
        arrays[(int)Godot.Mesh.ArrayType.Vertex] = raw.Places;
        arrays[(int)Godot.Mesh.ArrayType.Normal] = raw.Normals;
        arrays[(int)Godot.Mesh.ArrayType.TexUV] = raw.Pictures;
        arrays[(int)Godot.Mesh.ArrayType.Color] = raw.Colours;
        arrays[(int)Godot.Mesh.ArrayType.Custom0] = raw.Feet;
        arrays[(int)Godot.Mesh.ArrayType.Index] = raw.Corners;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays, null, null, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaHalf << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift) | Godot.Mesh.ArrayFormat.FlagCompressAttributes);
        _raw[shape][level] = null; // the graphics card has it now
        return _made[shape][level] = mesh;
    }
}
