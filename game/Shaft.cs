using Godot;

namespace TidebreakWars.Game;

/// <summary>A straight shaft of light between two places: see shaft.gdshader.</summary>
public sealed partial class Shaft : MeshInstance3D
{
    private static readonly CylinderMesh _round = new() { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false };
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://shaft.gdshader"), RenderPriority = 3 };

    /// <param name="tail">1: bright only at its lower end, as a trail is.</param>
    public Shaft(Color colour, float tail = 0, float ripple = 0)
    {
        (Mesh, MaterialOverride, CastShadow, Visible) = (_round, _paint, ShadowCastingSetting.Off, false);
        _paint.SetShaderParameter("colour", colour);
        _paint.SetShaderParameter("tail", tail);
        _paint.SetShaderParameter("ripple", ripple);
    }

    public void Bright(float strength) => _paint.SetShaderParameter("strength", strength);

    public void Show(Vector3 from, Vector3 to, float radius, float strength)
    {
        Visible = strength > 0.01f && from.DistanceSquaredTo(to) > 0.01f;
        if (!Visible) return;
        _paint.SetShaderParameter("strength", strength);
        Vector3 up = from - to;
        float length = up.Length();
        Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, up / length)) * Basis.FromScale(new Vector3(radius, length, radius)), (from + to) / 2);
    }
}
