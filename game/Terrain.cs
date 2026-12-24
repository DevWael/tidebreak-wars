using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The ground, the water and the light of the test map.</summary>
public partial class Terrain : Node3D
{
    private readonly ShaderMaterial _ground = new() { Shader = GD.Load<Shader>("res://ground.gdshader") };
    private readonly ShaderMaterial _water = new() { Shader = GD.Load<Shader>("res://water.gdshader") };
    private MeshInstance3D _surface = null!;

    public Terrain(Map map)
    {
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-52, 38, 0), ShadowEnabled = true, LightEnergy = 0.8f, DirectionalShadowMaxDistance = 600 });
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("9fb9c6"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("c8d8e2"), AmbientLightEnergy = 0.45f,
            },
        });
        Build(map);
    }

    public static Color ColourOf(float height) =>
        height > 4 ? new Color("7f9a5b") : height > 1.4f ? new Color("c9b483") : height > 0 ? new Color("d8c799") : new Color("7d7a62");

    public void Show(float level, float preview, float warning)
    {
        _surface.Position = new Vector3(Map.Width, level, Map.Height);
        _ground.SetShaderParameter("level", level);
        _ground.SetShaderParameter("preview", preview);
        _ground.SetShaderParameter("warning", warning);
        _water.SetShaderParameter("level", level);
        _water.SetShaderParameter("preview", preview);
    }

    private void Build(Map map)
    {
        var heights = Image.CreateEmpty(Map.Width, Map.Height, false, Image.Format.Rf);
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int cell = 0; cell < Map.Cells; cell++)
        {
            int x = cell % Map.Width, y = cell / Map.Width;
            float height = map.Ground[cell] / 1000f;
            tool.AddVertex(new Vector3(x * 2 + 1, height, y * 2 + 1));
            heights.SetPixel(x, y, new Color(height, 0, 0));
        }
        for (int y = 0; y < Map.Height - 1; y++)
            for (int x = 0; x < Map.Width - 1; x++)
            {
                int cell = y * Map.Width + x;
                foreach (int corner in (ReadOnlySpan<int>)[cell, cell + 1, cell + Map.Width, cell + 1, cell + Map.Width + 1, cell + Map.Width]) tool.AddIndex(corner);
            }
        tool.GenerateNormals();
        tool.SetMaterial(_ground);
        AddChild(new MeshInstance3D { Mesh = tool.Commit() });
        _water.SetShaderParameter("ground", ImageTexture.CreateFromImage(heights));
        AddChild(_surface = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(Map.Width * 2, Map.Height * 2), Material = _water } });
    }
}
