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
    private readonly MeshInstance3D _border;
    private (int, Color, Color, float, bool, float, bool) _told = (-9, default, default, 0, false, 0, true);

    public VentModel(Vector3 place, Landscape land)
    {
        Position = place;
        AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels("res://assets/scenery/vent.glb")[1], MaterialOverride = Scenery.Paint("vent"), Scale = Vector3.One * 1.35f });
        AddChild(Warm.Up(_border = new MeshInstance3D { Mesh = Border(place, land), MaterialOverride = _ring, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-Radius, -5, -Radius), new Vector3(2 * Radius, 15, 2 * Radius)) }));
        AddChild(Warm.Up(new MeshInstance3D { Position = Vector3.Up * 15, Mesh = new CylinderMesh { TopRadius = 3f, BottomRadius = 2f, Height = 28, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false, Material = _beam }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }));
        AddChild(_light = new OmniLight3D { Position = Vector3.Up * 6, OmniRange = 20, LightEnergy = 3 });
    }

    /// <summary>Only the rock and its light, for a film: ring and beam are for players.</summary>
    public void Undress(bool bare = true) { foreach (MeshInstance3D part in GetChildren().OfType<MeshInstance3D>().Where(p => p.MaterialOverride == _ring || p.Mesh is CylinderMesh)) part.Visible = !bare; }

    /// <summary>A flat band that follows the ground; its shader lifts it to the water.</summary>
    internal static ArrayMesh Border(Vector3 middle, Landscape land)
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

    /// <param name="owner">The side that holds it, or -1 for nobody.</param>
    /// <param name="taker">The side that has taken as much of it as capture says, from 0 to 1.</param>
    /// <param name="ringed">Its border is only there under the mouse, and while somebody takes it.</param>
    public void Show(int owner, int taker, float capture, bool contested, float level, double clock, bool ringed)
    {
        Color light = owner < 0 ? Unowned : Sides.Light(owner), ring = taker >= 0 && capture > 0 ? Sides.Light(taker) : Unowned;
        // There are up to 33 of them, and most stay as they are for minutes. The colours can change in the settings.
        var now = (owner, light, ring, capture, contested, Mathf.Round(level * 100), ringed);
        if (!contested && now == _told) return;
        _told = now;
        _border.Layers = ringed ? 1u : 0;
        _ring.Tell("colour", ring);
        _ring.Tell("taken", capture);
        _ring.Tell("level", level - Position.Y);
        _ring.Tell("pulse", contested ? 0.5f + 0.5f * Mathf.Sin((float)clock * 10) : 0);
        _beam.Tell("colour", light);
        _beam.Tell("strength", owner < 0 ? 0.3f : contested || capture < 1 ? 0.35f : 0.55f); // where units fight for it nothing may cover them
        _light.LightColor = light;
    }
}
