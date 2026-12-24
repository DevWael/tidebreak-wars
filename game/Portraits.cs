using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: takes the pictures of the units for the unit card and the menus from their 3D models.
/// --portraits=FOLDER saves one PNG for each model; tools/portraits.sh turns them into game/assets/portraits.
/// </summary>
public partial class Portraits(string folder) : Node3D
{
    private static readonly Vector2I Size = new(504, 420);

    // How far away the camera stands, how high it looks, and how the unit is turned.
    private static readonly Dictionary<string, (float Far, float Up, float Turn)> Poses = new() { ["halberd"] = (17.5f, 1.4f, 0.62f), ["skiff-lancer"] = (12.5f, 1.4f, 0.62f), ["lamplighter"] = (43, 3.4f, 0.74f) };

    // High ones need more room above. In m.
    private static readonly Dictionary<string, float> Towers = new() { ["concord-extractor"] = 15, ["concord-radar"] = 19, ["concord-navalyard"] = 17, ["concord-sentinel"] = 8, ["concord-power"] = 12 };

    public override async void _Ready()
    {
        var picture = new SubViewport { Size = Size, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = Viewport.Msaa.Msaa4X };
        AddChild(picture);
        picture.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-42, -28, 0), LightColor = new Color("ffe6c0"), LightEnergy = 2.3f, ShadowEnabled = true });
        picture.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-14, 150, 0), LightColor = new Color("6fb4ff"), LightEnergy = 1.1f });
        var air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("0d2230"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("8fb4cc"), AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapExposure = 1.05f, TonemapWhite = 6, SsaoEnabled = true,
                FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = new Color("16374b"), FogLightEnergy = 1, FogDensity = 1,
            };
        picture.AddChild(new WorldEnvironment { Environment = air });
        picture.AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(400, 400), Material = new StandardMaterial3D { AlbedoColor = new Color("23475a"), Roughness = 0.5f } } });
        var camera = new Camera3D { Fov = 26, Current = true };
        picture.AddChild(camera);
        // The haze begins behind the model, however far away it stands.
        void Clear(float far) => (air.FogDepthBegin, air.FogDepthEnd) = (far * 1.5f, far * 6);
        var units = new UnitModels(8);
        picture.AddChild(units);
        foreach (UnitType type in Catalogue.Standard.All.Where(t => Poses.ContainsKey(t.Model)).DistinctBy(t => t.Model))
        {
            (float far, float up, float turn) = Poses[type.Model];
            camera.Position = new Vector3(0, far * 0.42f, far);
            camera.LookAtFromPosition(camera.Position, new Vector3(0, up, 0));
            Clear(far);
            for (int n = 0; n < 4; n++)
            {
                units.Begin(camera, 0.05f);
                units.Draw(0, type, 0, 0, type.Mover == Mover.Ship ? Vector3.Down * 1.2f : Vector3.Zero, new Basis(Vector3.Up, turn), turn, turn - 0.25f, 0, 0);
                units.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{type.Model}.png");
        }
        units.Visible = false;
        var buildings = new BuildingModels(4);
        picture.AddChild(buildings);
        foreach (UnitType type in Catalogue.Standard.All.Where(t => t.IsBuilding && buildings.Has(t)).DistinctBy(t => t.Model))
        {
            // The larger the building, the farther the camera. Its front looks a little to the left.
            float size = Math.Max(type.Wide, type.Deep) * 2, tall = Towers.GetValueOrDefault(type.Model, size * 0.35f), far = Math.Max(size * 1.8f, tall * 1.7f + size * 0.35f) + 5;
            camera.LookAtFromPosition(new Vector3(0, far * 0.55f, far), new Vector3(0, tall * 0.38f, 0));
            Clear(far);
            for (int n = 0; n < 4; n++)
            {
                buildings.Begin(camera, 0.05f);
                buildings.Draw(0, type, 0, 0, Vector3.Zero, 0.5f, 0, false, false, works: true);
                buildings.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{type.Model}.png");
        }
        GetTree().Quit();
    }
}
