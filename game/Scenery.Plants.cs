using Godot;

namespace TidebreakWars.Game;

// Draws the plants. Flora says what grows where, Planting puts it together, and all of them share one shader (plant.gdshader)
// and one stack of pictures. See docs/nature.md.
public partial class Scenery
{
    private const int Levels = PlantShapes.Levels;
    private const float FirstTurn = 115; // m from the camera: from there on the second level is drawn, and from Planting.LastTurn on the third
    private const float Turning = 0.72f; // of these distances: from there on a level turns into the next one bit by bit
    private static readonly ShaderMaterial?[] _leafPaint = new ShaderMaterial?[Levels];

    private void BuildPlants()
    {
        Planting planting = Planting.Of(_land);
        float[] turns = [0, FirstTurn, planting.LastTurn, 0];
        for (int level = 0; level < Levels - 1; level++) LeafPaint(level).SetShaderParameter("turns", new Vector2(turns[level + 1] * Turning, turns[level + 1]));
        foreach (Planting.Group piece in planting.Groups)
        {
            PlantShapes kind = PlantShapes.Of(piece.Kind);
            bool low = Flora.IsLow(piece.Kind);
            Tree[] trees = Array.ConvertAll(piece.Plants, p => new Tree { Where = p.Where, Shade = p.Shade, Warm = p.Warm, High = low ? 0 : kind.High * p.Where.Basis.Y.Length() });
            foreach (Tree tree in trees) Root(tree);
            int first = !piece.Small ? 0 : piece.Kind is "drift" or "kelp" ? 1 : Levels - 1;
            // The engine measures the distance to the middle of the box, and the shader to the node: they are the same place.
            var box = new Aabb(-piece.Reach, piece.Reach * 2);
            for (int level = first; level < Levels; level++)
            {
                var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = kind.Mesh(piece.Shape, level), InstanceCount = trees.Length, Buffer = piece.List };
                _thin.Add(group);
                for (int n = 0; n < trees.Length; n++) trees[n].Drawn.Add((group, n, piece.Middle));
                Draw(level > 0 && !piece.Small ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, level == first ? 0 : turns[level], turns[level + 1]);
                // For the shadow of the finest shape the next one is enough.
                if (level == 1 && !piece.Small) Draw(GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, 0, turns[level]);

                void Draw(GeometryInstance3D.ShadowCastingSetting shadow, float from, float to) =>
                    AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = LeafPaint(level), Position = piece.Middle, CustomAabb = box, VisibilityRangeBegin = from, VisibilityRangeEnd = to, CastShadow = shadow });
            }
        }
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

    /// <summary>For a plant that is drawn alone and never changes its level.</summary>
    public static ShaderMaterial LonePaint() => LeafPaint(Levels - 1);

    private static ShaderMaterial LeafPaint(int level)
    {
        if (_leafPaint[level] is { } known) return known;
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://plant.gdshader") };
        paint.SetShaderParameter("leaves", LeafPictures);
        paint.SetShaderParameter("calm", 0.9f * level);
        return _leafPaint[level] = paint;
    }
}
