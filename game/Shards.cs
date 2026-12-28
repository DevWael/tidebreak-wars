using Godot;

namespace TidebreakWars.Game;

/// <summary>Cuts a part out of a model.</summary>
public static class Shards
{
    /// <summary>A mesh of the triangles whose middle is wanted. All points stay, and only the list of corners gets shorter.</summary>
    public static ArrayMesh Cut(Godot.Collections.Array data, Vector3[] points, Func<Vector3, bool> wanted)
    {
        int[] corners = data[(int)Mesh.ArrayType.Index].AsInt32Array();
        var own = new Godot.Collections.Array(data) { [(int)Mesh.ArrayType.Index] = corners.Chunk(3).Where(c => wanted((points[c[0]] + points[c[1]] + points[c[2]]) / 3)).SelectMany(c => c).ToArray() };
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, own);
        return mesh;
    }
}
