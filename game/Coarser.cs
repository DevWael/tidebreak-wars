using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Makes a coarser shape of a model while the game loads, where the file has none that is coarse enough. It leaves corners out and moves none,
/// so everything that a corner knows (its bone, what it is made of) stays right.
/// </summary>
public static class Coarser
{
    /// <summary>The same shape with about so many triangles, or itself when it cannot be done.</summary>
    public static ArrayMesh Of(ArrayMesh fine, int triangles)
    {
        Godot.Collections.Array data = fine.SurfaceGetArrays(0);
        var work = new ImporterMesh();
        work.AddSurface(Mesh.PrimitiveType.Triangles, data);
        work.GenerateLods(60, 25, []);
        int[]? best = null;
        for (int n = 0; n < work.GetSurfaceLodCount(0); n++)
        {
            int[] corners = work.GetSurfaceLodIndices(0, n);
            if (best == null || Off(corners) < Off(best)) best = corners;
        }
        if (best == null || best.Length / 3 > 2 * triangles) return fine;
        data[(int)Mesh.ArrayType.Index] = best;
        var coarse = new ArrayMesh();
        coarse.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        return coarse;

        double Off(int[] corners) => Math.Abs(Math.Log(corners.Length / 3.0 / triangles));
    }
}
