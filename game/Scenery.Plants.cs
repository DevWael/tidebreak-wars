using Godot;

namespace TidebreakWars.Game;

// Draws the plants. Flora says what grows where, Planting puts it together, and all of them share one shader (plant.gdshader)
// and one stack of pictures. See docs/nature.md.
public partial class Scenery
{
    private const int Levels = PlantShapes.Levels;
    private const float FirstTurn = 98; // m from the camera: from there on the second level is drawn, and from Planting.LastTurn on the third
    private const float Turning = 0.72f; // of these distances: from there on a level turns into the next one bit by bit
    private static readonly ShaderMaterial?[] _leafPaint = new ShaderMaterial?[Levels];

    private void BuildPlants()
    {
        var sown = _land.Worked.Trees.Select(t => (t.X, t.Z)).ToHashSet();
        Planting planting = Planting.Of(_land);
        HashSet<string> woods = Flora.Woods(_land);
        float[] turns = [0, FirstTurn, planting.LastTurn, 0];
        TellTurns(1);
        foreach (Planting.Group piece in planting.Groups)
        {
            PlantShapes kind = PlantShapes.Of(piece.Kind);
            bool low = Flora.IsLow(piece.Kind);
            // Small ones have one level, and what lies on the shore is so simple that it can be the middle one.
            int first = !piece.Small ? 0 : piece.Kind is "drift" or "kelp" ? 1 : Levels - 1, last = piece.Small ? first : Levels - 1;
            var drawn = new MultiMesh[last - first + 1];
            // The engine measures the distance to the middle of the box.
            var box = new Aabb(-piece.Reach, piece.Reach * 2);
            for (int level = first; level <= last; level++)
            {
                var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = kind.Mesh(piece.Shape, level), InstanceCount = piece.Plants.Length, Buffer = piece.List };
                if (piece.Small || !woods.Contains(piece.Kind)) _thin.Add(group);
                drawn[level - first] = group;
                // The middle level begins at once, because from near it throws the shadow for the finest: see plant.gdshader.
                var drawing = new MultiMeshInstance3D
                {
                    Multimesh = group, MaterialOverride = piece.Small ? LonePaint() : LeafPaint(level), Position = piece.Middle, CustomAabb = box,
                    VisibilityRangeBegin = level == Levels - 1 && !piece.Small ? turns[level] : 0, VisibilityRangeEnd = piece.Small ? 0 : turns[level + 1],
                    CastShadow = level > 0 && !piece.Small ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
                };
                AddChild(drawing);
            }
            for (int n = 0; n < piece.Plants.Length; n++)
            {
                (Transform3D where, float shade, float warm) = piece.Plants[n];
                Root(new Tree { Where = where, Shade = shade, Warm = warm, High = low ? 0 : kind.High * where.Basis.Y.Length(), Drawn = drawn, Number = n, Middle = piece.Middle, Leafy = HasBroadLeaves(piece.Kind), Sown = sown.Contains((where.Origin.X, where.Origin.Z)) });
            }
        }
    }

    /// <summary>The plants change their level bit by bit, so their paint has to know where.</summary>
    private void TellTurns(float times)
    {
        float[] turns = [FirstTurn * times, Planting.Of(_land).LastTurn * times];
        for (int level = 0; level < Levels - 1; level++) LeafPaint(level).SetShaderParameter("turns", new Vector2(turns[level] * Turning, turns[level]));
        LeafPaint(1).SetShaderParameter("from", turns[0]);
        _told = times;
    }

    /// <summary>For the budget: a kind and shape as one name, whether it is drawn as a small one, and the triangles of its levels.</summary>
    private static (string Name, bool Small, int[] Triangles)? Counted(Landscape land, in Landscape.Thing thing)
    {
        if (Flora.Of(land.Id, thing) is not (string name, float)) return null;
        PlantShapes kind = PlantShapes.Of(name);
        int shape = Flora.Shape(thing.X, thing.Z, kind.Count);
        return ($"{name}/{shape}", Planting.IsSmall(thing), [.. Enumerable.Range(0, Levels).Select(l => kind.Triangles(shape, l))]);
    }

    /// <summary>The pictures of all plants.</summary>
    public static TextureLayered LeafPictures => Ahead.Load<TextureLayered>("res://assets/nature/leaves.webp");

    /// <summary>Plants of a small picture of a land, like the table of the war: their simplest shape.</summary>
    /// <param name="name">As a map file names them.</param>
    public static MultiMeshInstance3D Small(string name, Transform3D[] places)
    {
        (string kind, float size) = Flora.Usual(name);
        PlantShapes shapes = PlantShapes.Of(kind);
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = shapes.Mesh(0, Levels - 1), InstanceCount = places.Length };
        for (int n = 0; n < places.Length; n++)
        {
            group.SetInstanceTransform(n, places[n].ScaledLocal(Vector3.One * size));
            group.SetInstanceColor(n, Colors.White);
            group.SetInstanceCustomData(n, new Color(0.9f + 0.2f * (n * 0.618f % 1), 0, n * 0.382f % 1, 0));
        }
        return new MultiMeshInstance3D { Multimesh = group, MaterialOverride = LonePaint() };
    }

    /// <summary>For a plant that is drawn alone and never changes its level.</summary>
    public static ShaderMaterial LonePaint() => LeafPaint(Levels - 1);

    private static ShaderMaterial LeafPaint(int level)
    {
        if (_leafPaint[level] is { } known) return known;
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://plant.gdshader") };
        paint.SetShaderParameter("leaves", LeafPictures);
        paint.SetShaderParameter("calm", 0.9f * level);
        paint.SetShaderParameter("piece", (float)Planting.Piece);
        paint.SetShaderParameter("middle_high", Planting.MiddleHigh);
        return _leafPaint[level] = paint;
    }
}
