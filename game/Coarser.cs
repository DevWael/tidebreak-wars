using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Makes a coarser shape of a soldier while the game loads. It moves no corner, so each keeps its bone.
/// </summary>
public static class Coarser
{
    private static readonly Vector3[] _upright = [Vector3.Right, Vector3.Up, Vector3.Back];

    /// <summary>
    /// A soldier made of some boxes. He is put together of fifty to three hundred small pieces, and whoever leaves corners out of the whole of him loses whole pieces: nearly
    /// all soldiers of the world stood on the field without legs, and many without a head (docs/second-stranger.md). So each piece becomes a box between its own
    /// outermost corners, each side in the one colour of the largest face that looks there, and the smallest pieces, such as buckles, are left out.
    /// </summary>
    /// <param name="triangles">Not many more than so many.</param>
    /// <param name="serves">One of a crew: what he takes into his hands now and then counts least. Posts.cs</param>
    public static ArrayMesh Man(ArrayMesh fine, int triangles, bool serves = false)
    {
        Godot.Collections.Array data = fine.SurfaceGetArrays(0);
        Vector3[] at = data[(int)Mesh.ArrayType.Vertex].AsVector3Array(), faces = data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Vector2[] paint = data[(int)Mesh.ArrayType.TexUV].AsVector2Array(), knows = data[(int)Mesh.ArrayType.TexUV2].AsVector2Array(); // knows: game/soldier.gdshader
        float[] along4 = data[(int)Mesh.ArrayType.Tangent].AsFloat32Array();
        int[] corners = data[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (faces.Length != at.Length || paint.Length != at.Length || knows.Length != at.Length || along4.Length != 4 * at.Length || corners.Length <= 3 * triangles) return fine;

        // Which triangles hang together. The same place counts as one corner, whatever the light there is.
        int[] root = [.. Enumerable.Range(0, at.Length)];
        int Root(int c) { while (root[c] != c) c = root[c] = root[root[c]]; return c; }
        var places = new Dictionary<Vector3I, int>();
        for (int c = 0; c < at.Length; c++)
        {
            var place = (Vector3I)(at[c] * 2000).Round();
            if (places.TryGetValue(place, out int same)) root[c] = Root(same); else places[place] = c;
        }
        for (int t = 0; t < corners.Length; t += 3) { root[Root(corners[t])] = Root(corners[t + 1]); root[Root(corners[t + 1])] = Root(corners[t + 2]); }
        int[][] pieces = [.. Enumerable.Range(0, corners.Length / 3).GroupBy(t => Root(corners[3 * t])).Select(piece => (int[])[.. piece.SelectMany(t => corners[(3 * t)..(3 * t + 3)])]).OrderByDescending(piece => Skin(piece) * Tells(piece))];

        // On which side a triangle of this shape is seen.
        float side = Math.Sign(Enumerable.Range(0, corners.Length / 3).Sum(t => (at[corners[3 * t + 1]] - at[corners[3 * t]]).Cross(at[corners[3 * t + 2]] - at[corners[3 * t]]).Dot(faces[corners[3 * t]])));
        var made = new List<(int From, Vector3 Looks, Vector2 Paint, Vector2 Knows)>();
        foreach (int[] piece in pieces)
        {
            if (made.Count >= 3 * triangles) break;
            if (piece.Length <= 36) { made.AddRange(piece.Select(c => (c, faces[c], paint[c], knows[c]))); continue; }
            var (straight, along) = (Box(piece, _upright), Box(piece, Axes(piece)));
            made.AddRange(Skin([.. along.Select(c => c.From)]) > 1.05f * Skin([.. straight.Select(c => c.From)]) ? along : straight);
        }
        var shape = new Godot.Collections.Array();
        shape.Resize((int)Mesh.ArrayType.Max);
        shape[(int)Mesh.ArrayType.Vertex] = made.Select(c => at[c.From]).ToArray();
        shape[(int)Mesh.ArrayType.Normal] = made.Select(c => c.Looks).ToArray();
        shape[(int)Mesh.ArrayType.Tangent] = made.SelectMany(c => along4[(4 * c.From)..(4 * c.From + 4)]).ToArray();
        shape[(int)Mesh.ArrayType.TexUV] = made.Select(c => c.Paint).ToArray();
        shape[(int)Mesh.ArrayType.TexUV2] = made.Select(c => c.Knows).ToArray();
        shape[(int)Mesh.ArrayType.Index] = Enumerable.Range(0, made.Count).ToArray();
        var coarse = new ArrayMesh();
        Handed.Surface(coarse, shape);
        return coarse;

        // What he holds and what is on his back tells what he is, and without head, shins and feet he is no man; his fingers tell nothing (the bones of tools/soldiers/rig.py). What comes last is left out when there are too many.
        float Tells(int[] piece) => ((int)(knows[piece[0]].X + 0.02f) % 32) switch { (16 or 17 or 20 or 21 or 22) when serves => 0.2f, 3 or 16 or 17 or 18 or 11 or 12 or 14 or 15 => 2, 6 or 9 => 0.5f, _ => 1 };

        float Skin(int[] piece)
        {
            float all = 0;
            for (int t = 0; t < piece.Length; t += 3) all += (at[piece[t + 1]] - at[piece[t]]).Cross(at[piece[t + 2]] - at[piece[t]]).Length();
            return all;
        }

        // Six sides between the outermost corners.
        List<(int From, Vector3 Looks, Vector2 Paint, Vector2 Knows)> Box(int[] piece, Vector3[] axes)
        {
            int[] own = [.. piece.Distinct()];
            var (low, high) = (new float[3], new float[3]);
            for (int a = 0; a < 3; a++) (low[a], high[a]) = (own.Min(c => at[c].Dot(axes[a])), own.Max(c => at[c].Dot(axes[a])));
            var box = new List<(int From, Vector3 Looks, Vector2 Paint, Vector2 Knows)>(36);
            for (int a = 0; a < 3; a++)
                foreach (int way in (ReadOnlySpan<int>)[-1, 1])
                {
                    Vector3 looks = axes[a] * way;
                    int face = Enumerable.Range(0, piece.Length / 3).MaxBy(t => Seen(piece, t, looks)) * 3;
                    Vector2 colour = (paint[piece[face]] + paint[piece[face + 1]] + paint[piece[face + 2]]) / 3;
                    float stuff = Mathf.Floor(knows[piece[face]].Y + 0.02f);
                    int[] four = [Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)];
                    foreach (int[] three in (int[][])[[four[0], four[1], four[2]], [four[0], four[2], four[3]]])
                    {
                        Vector3 across = (at[three[1]] - at[three[0]]).Cross(at[three[2]] - at[three[0]]);
                        if (across.LengthSquared() < 1e-12f) continue;
                        foreach (int c in across.Dot(looks) * side >= 0 ? three : [three[0], three[2], three[1]])
                            box.Add((c, (looks + 0.5f * faces[c]).Normalized(), colour, new Vector2(knows[c].X, stuff + knows[c].Y - Mathf.Floor(knows[c].Y + 0.02f)))); // a little round
                    }

                    int Corner(int right, int up) => own.MaxBy(c => Out(c, a, way) + Out(c, (a + 1) % 3, right) + Out(c, (a + 2) % 3, up) + 0.1f * faces[c].Dot(looks));
                }
            return box;

            float Out(int c, int a, int way) => high[a] - low[a] < 1e-5f ? 0 : (at[c].Dot(axes[a]) - low[a]) / (high[a] - low[a]) * way;
        }

        // How large a face is for somebody who looks at it from there.
        float Seen(int[] piece, int t, Vector3 from) => (at[piece[3 * t + 1]] - at[piece[3 * t]]).Cross(at[piece[3 * t + 2]] - at[piece[3 * t]]).Dot(from) * side;

        // The way a piece is long, for a rifle that is held at a slant, and two across it.
        Vector3[] Axes(int[] piece)
        {
            int[] own = [.. piece.Distinct()];
            Vector3 middle = own.Aggregate(Vector3.Zero, (sum, c) => sum + at[c]) / own.Length, along = Farthest(own, middle) - middle;
            for (int n = 0; n < 6; n++) along = own.Aggregate(Vector3.Zero, (sum, c) => sum + (at[c] - middle) * (at[c] - middle).Dot(along)).Normalized();
            if (along.LengthSquared() < 0.5f) return _upright;
            Vector3 across = _upright.MinBy(a => Math.Abs(a.Dot(along))).Cross(along).Normalized();
            return [along, across, along.Cross(across)];
        }

        Vector3 Farthest(int[] own, Vector3 from) => at[own.MaxBy(c => at[c].DistanceSquaredTo(from))];
    }
}
