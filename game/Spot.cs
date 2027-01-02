using Godot;

namespace TidebreakWars.Game;

/// <summary>An area that lies on land and sea, round or along a line: see spot.gdshaderinc.</summary>
public sealed partial class Spot : MeshInstance3D
{
    public enum Kind { Target, Fallout, Shock, Field }
    private static readonly PlaneMesh _sheet = new() { Size = new Vector2(2, 2), SubdivideWidth = 56, SubdivideDepth = 56 }, _strip = new() { Size = new Vector2(2, 2), SubdivideWidth = 40, SubdivideDepth = 130 };
    private readonly ShaderMaterial _paint;

    public Spot(Terrain terrain, Kind kind, Color colour)
    {
        Mesh = _sheet;
        CastShadow = ShadowCastingSetting.Off;
        MaterialOverride = _paint = new ShaderMaterial { Shader = GD.Load<Shader>(kind == Kind.Target ? "res://spot_over.gdshader" : "res://spot.gdshader"), RenderPriority = kind == Kind.Target ? 4 : 2 };
        // The height comes from the ground, so the box must be tall or the engine leaves it out.
        CustomAabb = new Aabb(new Vector3(-1.1f, -20, -1.1f), new Vector3(2.2f, 60, 2.2f));
        terrain.Teach(_paint);
        Set("mode", (int)kind);
        Set("colour", colour);
        Visible = false;
    }

    private void Set(string name, Variant value) => _paint.SetShaderParameter(Telling.Name(name), value);

    /// <summary>The sign of the weapon that will come down here, and how long that takes still. Call it after Show.</summary>
    /// <param name="size">Half its width in m, 0 for none.</param>
    /// <param name="yaw">How far the view is turned.</param>
    /// <param name="left">From 1 to 0 until the first hit, or -1.</param>
    public void Sign(Texture2D? icon, Vector3 at, float size, float yaw, float left)
    {
        if (!Visible) return;
        if (icon != null) Set("sign_map", icon);
        Set("sign_lies", new Vector4(at.X, at.Z, icon == null ? 0 : size, yaw));
        Set("time_left", left);
    }

    /// <param name="turn">How far the marks have turned, or how far the shock has run, in m.</param>
    /// <param name="washed">Fallout: how high the sea has been.</param>
    public void Show(Vector3 middle, float inner, float outer, float level, float strength, float turn = 0, float washed = -100)
    {
        Visible = strength > 0.01f;
        if (!Visible) return;
        Mesh = _sheet;
        Set("shape", 0);
        Transform = new Transform3D(Basis.FromScale(new Vector3(outer + 3, 1, outer + 3)), new Vector3(middle.X, 0, middle.Z));
        Set("middle", middle);
        Set("inner", inner);
        Set("outer", outer);
        Set("level", level);
        Set("strength", strength);
        Set("turn", turn);
        Set("washed", washed);
    }

    /// <summary>Everything within a distance of the line between two places.</summary>
    /// <param name="arrows">Something will run along it.</param>
    /// <param name="top">Ground that is higher than this at the beginning and at the end is safe, in m.</param>
    public void ShowLine(Vector3 from, Vector3 to, bool arrows, float inner, float outer, float level, float strength, float turn, Vector2 top)
    {
        Visible = strength > 0.01f;
        if (!Visible) return;
        Mesh = _strip;
        Vector3 way = (to - from) with { Y = 0 }, middle = (from + to) / 2;
        Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(way.X, way.Z)) * Basis.FromScale(new Vector3(outer + 3, 1, way.Length() / 2 + outer + 3)), new Vector3(middle.X, 0, middle.Z));
        Set("shape", arrows ? 2 : 1);
        Set("middle", from);
        Set("ending", to);
        Set("inner", inner);
        Set("outer", outer);
        Set("level", level);
        Set("strength", strength);
        Set("turn", turn);
        Set("top", top);
    }
}
