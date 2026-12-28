using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Godot;

namespace TidebreakWars.Game;

// The plants of tools/blender/nature. The map file says "palm" or "jungle" and where; which kind really grows there, and which of its
// shapes stands at a place, is decided here, always in the same way. All of them share one shader and one stack of pictures.
// See docs/nature.md.
public partial class Scenery
{
    private const int Levels = 3;
    /// <summary>Where the levels of detail of plants change, in m from the camera. Before that a level turns into the next one bit by bit.</summary>
    private static readonly float[] Turns = [115, 300];
    private const int Crowded = 700; // trees in three by three pieces: from there on the coarsest shape comes sooner
    private const float Turning = 0.72f; // of that distance: where it begins

    /// <summary>A kind of plant: how high it is at size 1 in m, and in how many shapes it comes.</summary>
    private sealed record Kind(Mesh[][] Shapes, float High);
    private static readonly Dictionary<string, Kind> _kinds = [];
    private static readonly ShaderMaterial?[] _leafPaint = new ShaderMaterial?[Levels];

    private readonly Dictionary<(string Kind, int Shape, bool Small, int X, int Z), List<(Transform3D Where, float Shade, float Warm)>> _grown = [];

    /// <returns>Whether it is a plant and will be drawn by <see cref="BuildPlants"/>.</returns>
    private bool Grow(Landscape.Thing thing)
    {
        if (Flora.Of(_land.Id, thing) is not (string name, float size)) return false;
        Kind kind = Of(name);
        float x = thing.X, z = thing.Z;
        int shape = Flora.Shape(x, z, kind.Shapes.Length);
        float wide = 0.90f + 0.20f * Flora.Luck(x, z, 2), high = 0.88f + 0.26f * Flora.Luck(x, z, 3), lean = 0.07f * Flora.Luck(x, z, 4), side = Mathf.Tau * Flora.Luck(x, z, 5);
        Basis basis = new Basis(new Vector3(Mathf.Cos(side), 0, Mathf.Sin(side)), lean) * new Basis(Vector3.Up, thing.Turn) * Basis.FromScale(new Vector3(wide, high, wide) * size);
        var key = (name, shape, thing.Size < 0.45f, Mathf.FloorToInt(x / Piece), Mathf.FloorToInt(z / Piece));
        if (!_grown.TryGetValue(key, out var list)) _grown[key] = list = [];
        float warm = Mathf.Clamp(0.5f + 0.42f * Landscape.Noise(x, z, 57, 9) + 0.5f * (Flora.Luck(x, z, 6) - 0.5f), 0, 1);
        list.Add((new Transform3D(basis, new Vector3(x, _land.HeightAt(x, z) - thing.Sink, z)), 0.84f + 0.30f * Flora.Luck(x, z, 7), warm));
        return true;
    }

    private void BuildPlants()
    {
        if (OS.GetCmdlineUserArgs().Contains("--nursery")) PlantNursery();
        else WashAshore();
        Turns[1] = LastTurn(_grown.SelectMany(g => g.Value.Select(p => (g.Key.Kind, p.Where.Origin.X, p.Where.Origin.Z))));
        foreach (var ((name, shape, small, _, _), list) in _grown.OrderBy(g => g.Key))
        {
            Kind kind = Of(name);
            Mesh[] levels = kind.Shapes[shape];
            Shuffled(list);
            Vector3 middle = list.Aggregate(Vector3.Zero, (sum, o) => sum + o.Where.Origin) / list.Count;
            // The engine measures the distance to the middle of the box, and the shader to the node: they are the same place.
            var reach = Vector3.Zero;
            foreach (var (where, _, _) in list) reach = reach.Max((where.Origin - middle).Abs() + Vector3.One * kind.High * where.Basis.Y.Length() * 1.6f);
            var trees = new Tree[list.Count];
            for (int n = 0; n < trees.Length; n++)
            {
                (Transform3D where, float shade, float warm) = list[n];
                trees[n] = new Tree { Where = where, Shade = shade, Warm = warm, High = Flora.IsLow(name) ? 0 : kind.High * where.Basis.Y.Length() };
                Root(trees[n]);
            }
            for (int level = small ? name is "drift" or "kelp" ? 1 : Levels - 1 : 0; level < Levels; level++)
            {
                var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = levels[level], InstanceCount = trees.Length };
                _thin.Add(group);
                for (int n = 0; n < trees.Length; n++)
                {
                    trees[n].Drawn.Add((group, n, middle));
                    group.SetInstanceTransform(n, trees[n].Where with { Origin = trees[n].Where.Origin - middle });
                    group.SetInstanceCustomData(n, new Color(trees[n].Shade, 0, trees[n].Warm, 0));
                }
                var box = new Aabb(-reach, reach * 2);
                float from = level == 0 || small && level == (name is "drift" or "kelp" ? 1 : Levels - 1) ? 0 : Turns[level - 1], to = level == Levels - 1 ? 0 : Turns[level];
                bool shadow = level > 0 && !small;
                AddChild(new MultiMeshInstance3D
                {
                    Multimesh = group, MaterialOverride = LeafPaint(level), Position = middle, CustomAabb = box, VisibilityRangeBegin = from, VisibilityRangeEnd = to,
                    CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                });
                // For the shadow of the finest shape the next one is enough.
                if (level == 1 && !small) AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = LeafPaint(level), Position = middle, CustomAabb = box, VisibilityRangeEnd = from, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
            }
        }
        _grown.Clear();
    }

    /// <summary>Development only, with --nursery: every kind in all its shapes, in rows from the corner of the map.</summary>
    private void PlantNursery()
    {
        string[] kinds = [.. DirAccess.GetFilesAt("res://assets/nature").Where(f => f.EndsWith(".plant")).Select(f => f[..^6]).Order()];
        _grown.Clear();
        for (int n = 0; n < kinds.Length; n++)
            for (int shape = 0; shape < Of(kinds[n]).Shapes.Length; shape++)
            {
                float x = 200 + n % 8 * 28 + shape * 8.5f, z = 200 + n / 8 * 20;
                _grown[(kinds[n], shape, false, n, shape)] = [(new Transform3D(Basis.Identity, new Vector3(x, _land.HeightAt(x, z), z)), 1, 0.5f)];
            }
        GD.Print(string.Join(' ', kinds));
    }

    /// <summary>For the budget: a kind and shape as one name, whether it is drawn as a small one, the triangles of its levels, and where they change.</summary>
    private static (string Name, bool Small, int[] Triangles)? Counted(Landscape land, in Landscape.Thing thing)
    {
        if (Flora.Of(land.Id, thing) is not (string name, float)) return null;
        Kind kind = Of(name);
        int shape = Flora.Shape(thing.X, thing.Z, kind.Shapes.Length);
        return ($"{name}/{shape}", thing.Size < 0.45f, [.. kind.Shapes[shape].Select(m => ((ArrayMesh)m).SurfaceGetArrayIndexLen(0) / 3)]);
    }

    /// <summary>From where on the plants of a map are drawn in the coarsest shape. A thick wood changes sooner.</summary>
    private static float LastTurn(IEnumerable<(string Kind, float X, float Z)> plants) =>
        Fullness(plants.Where(p => !Flora.IsLow(p.Kind)).GroupBy(p => (Mathf.FloorToInt(p.X / Piece), Mathf.FloorToInt(p.Z / Piece))).Select(g => (g.Key.Item1, g.Key.Item2, g.Count()))) > Crowded ? 212 : 300;

    /// <summary>The most plants in three by three pieces of the map.</summary>
    private static int Fullness(IEnumerable<(int X, int Z, int Count)> pieces)
    {
        var all = pieces.GroupBy(p => (p.X, p.Z)).ToDictionary(g => g.Key, g => g.Sum(p => p.Count));
        return all.Count == 0 ? 0 : all.Keys.Max(k => Enumerable.Range(0, 9).Sum(n => all.GetValueOrDefault((k.X + n % 3 - 1, k.Z + n / 3 - 1))));
    }

    /// <summary>Driftwood and seaweed along the line that the highest water reaches.</summary>
    private void WashAshore()
    {
        const int step = 9;
        for (int row = -4; row < _land.MapHigh / step + 4; row++)
            for (int column = -4; column < _land.MapWide / step + 4; column++)
            {
                float x = (column + Flora.Luck(column, row, 21)) * step, z = (row + Flora.Luck(column, row, 22)) * step, high = _land.HeightAt(x, z) - Landscape.FloodLine;
                if (high is < -0.55f or > 0.25f || _land.NormalAt(x, z, 3).Y < 0.965f) continue;
                float luck = Flora.Luck(x, z, 23), size = 0.7f + 0.6f * Flora.Luck(x, z, 24);
                string? kind = luck < 0.055f && high > -0.25f ? "drift" : luck < 0.42f ? "kelp" : null;
                // The sea leaves things in heaps: here much, there nothing.
                if (kind == null || Landscape.Noise(x, z, 70, 31) < -0.05f) continue;
                // They lie along the shore.
                Vector3 lean = _land.NormalAt(x, z, 3);
                float turn = Mathf.Atan2(lean.X, lean.Z) + 0.9f * (Flora.Luck(x, z, 25) - 0.5f);
                Basis basis = new Basis(new Quaternion(Vector3.Up, lean)) * new Basis(Vector3.Up, turn) * Basis.FromScale(Vector3.One * size);
                var key = (kind, (int)(Flora.Luck(x, z, 26) * 1.999f), true, Mathf.FloorToInt(x / Piece), Mathf.FloorToInt(z / Piece));
                if (!_grown.TryGetValue(key, out var list)) _grown[key] = list = [];
                list.Add((new Transform3D(basis, new Vector3(x, high + Landscape.FloodLine, z)), 0.85f + 0.3f * luck, 0.5f));
            }
    }

    public static TextureLayered LeafPictures => Ahead.Load<TextureLayered>("res://assets/nature/leaves.webp");
    /// <summary>One shape of a kind for who draws it by himself.</summary>
    public static Mesh PlantMesh(string kind, int shape, int level) => Of(kind).Shapes[shape][level];

    /// <summary>For a plant that is drawn alone and never changes its level.</summary>
    public static ShaderMaterial LonePaint() => LeafPaint(Levels - 1);

    private static ShaderMaterial LeafPaint(int level)
    {
        if (_leafPaint[level] is not { } paint)
        {
            _leafPaint[level] = paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://plant.gdshader") };
            paint.SetShaderParameter("leaves", LeafPictures);
            paint.SetShaderParameter("calm", 0.9f * level);
        }
        if (level < Levels - 1) paint.SetShaderParameter("turns", new Vector2(Turns[level] * Turning, Turns[level]));
        return paint;
    }

    /// <summary>Reads a kind of plant: its shapes, each with its levels of detail.</summary>
    private static Kind Of(string name)
    {
        if (_kinds.TryGetValue(name, out Kind? known)) return known;
        byte[] data;
        using (var packed = new GZipStream(new MemoryStream(Godot.FileAccess.GetFileAsBytes($"res://assets/nature/{name}.plant")), CompressionMode.Decompress))
        using (var all = new MemoryStream()) { packed.CopyTo(all); data = all.ToArray(); }
        int at = 6;
        T[] Next<T>(int count) where T : unmanaged
        {
            T[] part = MemoryMarshal.Cast<byte, T>(data.AsSpan(at, count * Marshal.SizeOf<T>())).ToArray();
            at += count * Marshal.SizeOf<T>();
            return part;
        }
        var shapes = new Mesh[data[4]][];
        float high = 0;
        for (int n = 0; n < shapes.Length; n++)
        {
            shapes[n] = new Mesh[data[5]];
            for (int level = 0; level < data[5]; level++)
            {
                int points = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at)), corners = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at + 4));
                at += 8;
                var arrays = new Godot.Collections.Array();
                arrays.Resize((int)Mesh.ArrayType.Max);
                Vector3[] places = Next<Vector3>(points);
                arrays[(int)Mesh.ArrayType.Vertex] = places;
                arrays[(int)Mesh.ArrayType.Normal] = Next<Vector3>(points);
                arrays[(int)Mesh.ArrayType.TexUV] = Next<Vector2>(points);
                arrays[(int)Mesh.ArrayType.Color] = Array.ConvertAll(Next<uint>(points), c => new Color((c & 255) / 255f, (c >> 8 & 255) / 255f, (c >> 16 & 255) / 255f, (c >> 24) / 255f));
                arrays[(int)Mesh.ArrayType.Custom0] = Next<byte>(points * 8);
                arrays[(int)Mesh.ArrayType.Index] = Array.ConvertAll(Next<ushort>(corners), c => (int)c);
                var mesh = new ArrayMesh();
                mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaHalf << (int)Mesh.ArrayFormat.FormatCustom0Shift) | Mesh.ArrayFormat.FlagCompressAttributes);
                shapes[n][level] = mesh;
                if (level == 0) high += places.Max(p => p.Y) / shapes.Length;
            }
        }
        return _kinds[name] = new Kind(shapes, high);
    }
}
