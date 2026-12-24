using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A brine-fire vent: the rock with its crystals, a ring for the area that counts and a beam in the colour of its owner.</summary>
public partial class VentModel : Node3D
{
    private const float Radius = Match.VentRadius / 1000f, RingWide = 5;
    private static readonly Color Unowned = new("ffb25e");
    private readonly ShaderMaterial _ring = new() { Shader = GD.Load<Shader>("res://vent_ring.gdshader"), RenderPriority = 1 };
    private readonly ShaderMaterial _beam = new() { Shader = GD.Load<Shader>("res://beam.gdshader"), RenderPriority = 2 };
    private readonly OmniLight3D _light;

    // The large cull margin draws ring and beam from the first frame on, so their shaders are built while loading.
    public VentModel(Vector3 place, Landscape land)
    {
        Position = place;
        AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels("res://assets/scenery/vent.glb")[1], MaterialOverride = Scenery.Paint("vent"), Scale = Vector3.One * 1.35f });
        AddChild(new MeshInstance3D { Mesh = Border(place, land), MaterialOverride = _ring, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2000, CustomAabb = new Aabb(new Vector3(-Radius, -5, -Radius), new Vector3(2 * Radius, 15, 2 * Radius)) });
        AddChild(new MeshInstance3D { Position = Vector3.Up * 15, Mesh = new CylinderMesh { TopRadius = 3f, BottomRadius = 2f, Height = 28, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false, Material = _beam }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2000 });
        AddChild(_light = new OmniLight3D { Position = Vector3.Up * 6, OmniRange = 20, LightEnergy = 3 });
    }

    /// <summary>A flat band that follows the ground; its shader lifts it to the water.</summary>
    private static ArrayMesh Border(Vector3 middle, Landscape land)
    {
        const int around = 96, across = 2;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int n = 0; n <= around; n++)
            for (int ring = 0; ring <= across; ring++)
            {
                float angle = n * Mathf.Tau / around, part = ring / (float)across, radius = Radius - RingWide * (1 - part);
                float x = Mathf.Sin(angle) * radius, z = -Mathf.Cos(angle) * radius;
                tool.SetUV(new Vector2(n / (float)around, part));
                tool.AddVertex(new Vector3(x, land.HeightAt(middle.X + x, middle.Z + z) - middle.Y, z));
            }
        for (int n = 0; n < around; n++)
            for (int ring = 0; ring < across; ring++)
            {
                int at = n * (across + 1) + ring;
                foreach (int corner in (ReadOnlySpan<int>)[at, at + 1, at + across + 1, at + 1, at + across + 2, at + across + 1]) tool.AddIndex(corner);
            }
        return tool.Commit();
    }

    /// <param name="owner">0, 1 or -1 for nobody.</param>
    /// <param name="capture">-1 when it is all blue, 1 when it is all red.</param>
    public void Show(int owner, float capture, bool contested, float level, double clock)
    {
        _ring.SetShaderParameter("colour", UnitModels.SideLight[capture < 0 ? 0 : 1]);
        _ring.SetShaderParameter("taken", Math.Abs(capture));
        _ring.SetShaderParameter("level", level - Position.Y);
        _ring.SetShaderParameter("pulse", contested ? 0.5f + 0.5f * Mathf.Sin((float)clock * 10) : 0);
        Color light = owner < 0 ? Unowned : UnitModels.SideLight[owner];
        _beam.SetShaderParameter("colour", light);
        _beam.SetShaderParameter("strength", owner < 0 ? 0.3f : contested || Math.Abs(capture) < 1 ? 0.35f : 1f); // where units fight for it nothing may cover them
        _light.LightColor = light;
    }
}
