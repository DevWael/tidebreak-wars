using Godot;

namespace TidebreakWars.Game;

/// <summary>The prints of boots in mud, sand and snow. Each is written once and fades by itself (steps.gdshader); the oldest makes place for a new one. Only near the camera, where one can see them.</summary>
public sealed partial class Steps : MultiMeshInstance3D
{
    private const int Most = 900;
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://steps.gdshader"), RenderPriority = -2 };
    private int _next;
    private double _ends = -1;

    public Steps()
    {
        CastShadow = ShadowCastingSetting.Off;
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(1, 1), Material = _paint }, InstanceCount = Most, VisibleInstanceCount = 0 };
        ExtraCullMargin = 16384;
    }

    /// <param name="faces">Which way he goes.</param>
    /// <param name="up">How the ground lies.</param>
    /// <param name="deep">0 to 1: snow takes a print better than sand.</param>
    public void Print(Vector3 place, float faces, Vector3 up, float size, Color ground, float deep, double now, float lasts)
    {
        Vector3 ahead = new(Mathf.Sin(faces), 0, Mathf.Cos(faces));
        Vector3 side = up.Cross(ahead).Normalized();
        ahead = side.Cross(up);
        // The shape has its toes at -z.
        Multimesh.SetInstanceTransform(_next, new Transform3D(new Basis(-side * 0.20f * size, up, -ahead * 0.42f * size), place + up * 0.02f));
        Multimesh.SetInstanceColor(_next, ground);
        Multimesh.SetInstanceCustomData(_next, new Color((float)now, lasts, _next * 0.618f % 1, deep));
        _next = (_next + 1) % Most;
        if (Multimesh.VisibleInstanceCount < Most) Multimesh.VisibleInstanceCount = Math.Max(Multimesh.VisibleInstanceCount, _next == 0 ? Most : _next);
        _ends = Math.Max(_ends, now + lasts);
    }

    public void Follow(double now, float far)
    {
        Visible = far < 120 && now < _ends;
        if (Visible) _paint.Tell("clock", (float)now);
        else if (now >= _ends && Multimesh.VisibleInstanceCount > 0) (Multimesh.VisibleInstanceCount, _next) = (0, 0);
    }
}
