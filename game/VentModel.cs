using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A brine-fire vent: the rock with its crystals, a ring for the area that counts and a beam in the colour of its owner.</summary>
public partial class VentModel : Node3D
{
    private readonly MeshInstance3D _ring;
    private readonly StandardMaterial3D _ringLook;
    private readonly ShaderMaterial _beam = new() { Shader = GD.Load<Shader>("res://beam.gdshader") };
    private readonly OmniLight3D _light;

    public VentModel()
    {
        AddChild(new MeshInstance3D { Mesh = UnitModels.LoadLevels("res://assets/scenery/vent.glb")[1], MaterialOverride = Scenery.Paint("vent"), Scale = Vector3.One * 1.35f });
        float radius = Match.VentRadius / 1000f;
        _ringLook = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        AddChild(_ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = radius - 0.55f, OuterRadius = radius, Rings = 72, RingSegments = 6, Material = _ringLook }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(new MeshInstance3D { Position = Vector3.Up * 14, Mesh = new CylinderMesh { TopRadius = 1.5f, BottomRadius = 1.5f, Height = 24, RadialSegments = 20, CapTop = false, CapBottom = false, Material = _beam }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        AddChild(_light = new OmniLight3D { Position = Vector3.Up * 6, OmniRange = 18, LightEnergy = 3 });
    }

    public void Show(Color colour, float level, bool owned)
    {
        _ringLook.AlbedoColor = new Color(colour, 0.9f);
        _ring.Position = Vector3.Up * (Math.Max(0, level - Position.Y) + 0.4f);
        _beam.SetShaderParameter("colour", colour);
        _beam.SetShaderParameter("strength", owned ? 1.1f : 0.35f);
        _light.LightColor = owned ? colour : new Color("ff9a3c");
    }
}
