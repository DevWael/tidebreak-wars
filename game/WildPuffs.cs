using Godot;

namespace TidebreakWars.Game;

/// <summary>Smoke, fire, steam and sparks that follow from the time alone, so that a loaded match and a jump in a replay look right at once. Each picture says anew where all are.</summary>
public sealed partial class WildPuffs : MultiMeshInstance3D
{
    public enum Kind { Light = 0, Fire = 1, Smoke = 2, Spray = 3, Spark = 5 }

    private readonly List<(float Far, Transform3D Where, Color Colour, Color Custom)> _drawn = [];
    private readonly int _most;
    private Vector3 _eye;

    /// <param name="ash">Heavy clouds with ash.gdshader. Otherwise the usual puffs, fire and sparks.</param>
    public WildPuffs(int most, Landscape land, bool ash)
    {
        _most = most;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = ash ? AshPaint() : Effects.PuffPaint() }, InstanceCount = most };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = Landscape.Field(land, new Vector3(-500, -50, -500), new Vector3(1700, 600, 1700));
    }

    private static ShaderMaterial AshPaint()
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://ash.gdshader"), RenderPriority = 2 };
        paint.SetShaderParameter("lumps_map", Effects.LumpsMap);
        return paint;
    }

    /// <summary>A heavy cloud.</summary>
    /// <param name="fire">How much the fire below lights it.</param>
    /// <param name="solid">0: a soft veil, 1: a hard edge.</param>
    public void Cloud(Vector3 at, float size, Color colour, float seed, float turn, float fire, float solid)
    {
        float far = at.DistanceTo(_eye);
        colour.A *= Mathf.SmoothStep(size * 1.2f + 8, size * 2.5f + 70, far); // what drifts past the eye gets thin, so that it never hides the view
        if (colour.A < 0.01f || _drawn.Count >= _most * 2) return;
        _drawn.Add((far * far, new Transform3D(new Basis(Vector3.Right * size, Vector3.Up, Vector3.Back), at), colour, new Color(seed, turn, fire, solid)));
    }

    public void Begin(Vector3 eye) { _drawn.Clear(); _eye = eye; }

    /// <param name="age">0 when it is born, 1 when it is gone.</param>
    /// <param name="seed">0 to 1.</param>
    public void Put(Kind kind, Vector3 at, float size, Color colour, float age, float seed, float turn = 0, Vector3 along = default)
    {
        float far = at.DistanceTo(_eye);
        // What drifts past the eye gets thin, so that it never hides the view.
        if (kind == Kind.Smoke) colour.A *= Mathf.SmoothStep(size * 1.2f + 8, size * 3 + 75, far);
        if (colour.A < 0.01f || _drawn.Count >= _most * 2) return;
        var turned = kind == Kind.Spark ? new Basis(Vector3.Right * size, Vector3.Up, along) : new Basis(Vector3.Right * size, Vector3.Up, Vector3.Back);
        _drawn.Add((far * far, new Transform3D(turned, at), colour, new Color((float)kind, age, seed, turn)));
    }

    public void End()
    {
        _drawn.Sort((a, b) => b.Far.CompareTo(a.Far)); // far ones first, or a cloud has no depth
        int count = Math.Min(_drawn.Count, _most);
        for (int n = 0; n < count; n++)
        {
            Multimesh.SetInstanceTransform(n, _drawn[n].Where);
            Multimesh.SetInstanceColor(n, _drawn[n].Colour);
            Multimesh.SetInstanceCustomData(n, _drawn[n].Custom);
        }
        Multimesh.VisibleInstanceCount = count;
        Visible = count > 0;
    }
}
