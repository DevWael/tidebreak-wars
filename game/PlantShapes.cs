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
    private sealed record Raw(Vector3[] Places, Vector3[] Normals, Vector2[] Pictures, uint[] Colours, byte[] Feet, int[] Corners);
    private static readonly Dictionary<string, Lazy<PlantShapes>> _all = [];

    private readonly Raw?[][] _raw;
    private readonly Mesh?[][] _made;
    private readonly int[][] _triangles;

    /// <summary>How many shapes there are.</summary>
    public int Count => _raw.Length;
    /// <summary>The average height at size 1, in m.</summary>
    public readonly float High;
    /// <summary>The average width at size 1, in m.</summary>
    public readonly float Wide;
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
        using var data = new GZipStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes($"res://assets/nature/{name}.plant")), CompressionMode.Decompress);
        byte[] room = [];
        // Of every list the first bytes of all its points come first, then all second ones, and so on: that packs a fifth better.
        T[] Next<T>(int count, int wide) where T : unmanaged
        {
            var list = GC.AllocateUninitializedArray<T>(count);
            Span<byte> bytes = MemoryMarshal.AsBytes(list.AsSpan());
            if (room.Length < bytes.Length) room = new byte[bytes.Length];
            data.ReadExactly(room, 0, bytes.Length);
            for (int place = 0, from = 0; place < wide; place++) for (int to = place; to < bytes.Length; to += wide) bytes[to] = room[from++];
            return list;
        }
        int[] Corners(int count)
        {
            // How far each is from the one before it: 0, -1, 1, -2 ...
            ushort[] steps = Next<ushort>(count, 2);
            var list = GC.AllocateUninitializedArray<int>(count);
            for (int n = 0, so = 0; n < count; n++) list[n] = so = (ushort)(so + (steps[n] >> 1 ^ -(steps[n] & 1)));
            return list;
        }
        byte[] head = Next<byte>(6, 1);
        if (!head.AsSpan(0, 4).SequenceEqual("PLN2"u8) || head[5] != Levels) throw new FormatException($"assets/nature/{name}.plant is no plant");
        (_raw, _made, _triangles) = (new Raw?[head[4]][], new Mesh?[head[4]][], new int[head[4]][]);
        for (int n = 0; n < Count; n++)
        {
            (_raw[n], _made[n], _triangles[n]) = (new Raw?[Levels], new Mesh?[Levels], new int[Levels]);
            for (int level = 0; level < Levels; level++)
            {
                int points = Next<int>(1, 4)[0], corners = Next<int>(1, 4)[0];
                var raw = new Raw(Next<Vector3>(points, 12), Next<Vector3>(points, 12), Next<Vector2>(points, 8), Next<uint>(points, 4), Next<byte>(points * 8, 8), Corners(corners));
                (_raw[n][level], _triangles[n][level]) = (raw, corners / 3);
                if (level > 0) continue;
                High += raw.Places.Max(p => p.Y) / Count;
                Wide += 2 * MathF.Sqrt(raw.Places.Max(p => p.X * p.X + p.Z * p.Z)) / Count;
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
        arrays[(int)Godot.Mesh.ArrayType.Color] = Array.ConvertAll(raw.Colours, c => new Color((c & 255) / 255f, (c >> 8 & 255) / 255f, (c >> 16 & 255) / 255f, (c >> 24) / 255f));
        arrays[(int)Godot.Mesh.ArrayType.Custom0] = raw.Feet;
        arrays[(int)Godot.Mesh.ArrayType.Index] = raw.Corners;
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, arrays, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaHalf << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift) | Godot.Mesh.ArrayFormat.FlagCompressAttributes);
        GC.KeepAlive(arrays); // see Handed
        _raw[shape][level] = null; // the graphics card has it now
        return _made[shape][level] = mesh;
    }
}
