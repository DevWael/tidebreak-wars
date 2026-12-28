using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Marks of great heat on the ground: the track of a burning beam that glows and cools to glass, the star that lightning
/// burns, the heat that is left in a deep hole, and fallen ash. The holes and burnt earth are in Scars.cs. All of them are one drawing: see strike_mark.gdshader. They follow the clock of the match.
/// </summary>
public sealed partial class StrikeMarks : MultiMeshInstance3D
{
    public enum Kind { Glass, Star, Heat, Ash }
    private const int Most = 240;
    private record struct Mark(Kind Kind, Vector3 Place, float Size, float Born, float Lasts, float Turn);
    private readonly Mark[] _marks = new Mark[Most];
    private int _next, _used;
    private bool _drew;

    public StrikeMarks(Terrain terrain)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://strike_mark.gdshader"), RenderPriority = 0 };
        terrain.Teach(paint);
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 7, SubdivideDepth = 7, Material = paint }, InstanceCount = Most, VisibleInstanceCount = 0 };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = Landscape.Field(terrain.Land, new Vector3(-50, -20, -50), new Vector3(740, 80, 676));
    }

    /// <summary>A new mark. The oldest one goes when there are too many.</summary>
    /// <param name="now">Seconds of the match.</param>
    public void Burn(Kind kind, Vector3 place, float size, float now, float lasts)
    {
        _marks[_next] = new Mark(kind, place, size, now, lasts, GD.Randf() * Mathf.Tau);
        _next = (_next + 1) % Most;
        _used = Math.Max(_used, _next == 0 ? Most : _next);
    }

    public void Show(float now)
    {
        int shown = 0;
        // From the oldest to the newest, so that the hot end of a track lies on top.
        for (int k = 0; k < _used; k++)
        {
            ref Mark mark = ref _marks[_used < Most ? k : (_next + k) % Most];
            float age = now - mark.Born;
            if (age < 0 || age > mark.Lasts) continue;
            Multimesh.SetInstanceTransform(shown, new Transform3D(new Basis(Vector3.Up, mark.Turn) * Basis.FromScale(new Vector3(mark.Size, 1, mark.Size)), mark.Place with { Y = 0 }));
            Multimesh.SetInstanceCustomData(shown++, new Color((int)mark.Kind, age, age / mark.Lasts, mark.Turn / Mathf.Tau));
        }
        if (shown == 0 && !_drew) return;
        _drew = shown > 0;
        Multimesh.VisibleInstanceCount = shown;
    }
}
