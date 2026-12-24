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

    // How far away the camera stands, how high it looks, and how the unit is turned. The others get these numbers from their size.
    private static readonly Dictionary<string, (float Far, float Up, float Turn)> Poses = new() { ["halberd"] = (17.5f, 1.4f, 0.62f), ["skiff-lancer"] = (12.5f, 1.4f, 0.62f), ["lamplighter"] = (43, 3.4f, 0.74f), ["gull"] = (14.5f, 0.6f, 0.62f), ["nightjar"] = (31, 0.4f, 0.95f), ["panther"] = (18, 1.4f, 0.62f), ["desert-raider"] = (15, 1.6f, 0.62f), ["ghost"] = (39, 0.4f, 0.95f), ["gun-truck"] = (21, 1.8f, 0.62f), ["desert-shield"] = (20, 2, 0.62f), ["carrier-hunter"] = (21, 1.8f, 0.62f), ["drone-truck"] = (17, 1.8f, 0.62f), ["furnace"] = (17, 1.7f, 0.62f), ["sea-tigers"] = (19, 1.1f, 0.62f), ["crossing-rig"] = (22, 1.6f, 0.62f), ["shrike"] = (9f, 0.5f, 0.62f), ["hush"] = (13.6f, 0.8f, 0.62f), ["lightkeeper"] = (13.4f, 1.7f, 0.62f), ["hornets"] = (15.5f, 0.6f, 0.62f), ["static"] = (16.5f, 2.4f, 0.62f), ["zeppelin"] = (40, 0, 0.8f), ["pike"] = (38, 2.6f, 0.74f), ["conscripts"] = (13.5f, 1.4f, 0.4f), ["grenadiers"] = (13, 1.5f, 0.4f) };

    // High ones need more room above. In m.
    private static readonly Dictionary<string, float> Towers = new() { ["concord-extractor"] = 15, ["concord-radar"] = 19, ["concord-navalyard"] = 17, ["concord-sentinel"] = 8, ["concord-power"] = 12, ["concord-skyguard"] = 9, ["high-dam"] = 26, ["orbital-uplink"] = 16, ["thunder-gun"] = 13, ["bomber-base"] = 14, ["submarine-pen"] = 22, ["concord-halo"] = 28, ["monsoon-tower"] = 34, ["dragon-battery"] = 15, ["ghibli-mast"] = 27, ["drone-hive"] = 19, ["ironward-bastion"] = 29, ["ironward-furnace"] = 21, ["ironward-extractor"] = 19, ["ironward-foundry"] = 20, ["ironward-hall"] = 13, ["ironward-techworks"] = 18, ["ironward-mast"] = 38, ["ironward-flak"] = 17, ["ironward-drydock"] = 19 };

    // --models=NAME,NAME takes only these. "parade" is the picture of all units.
    private static readonly string[]? Wanted = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--models="))?[9..].Split(',');
    private static bool Wants(string model) => Wanted == null || Wanted.Contains(model);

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
        var units = new UnitModels(80);
        picture.AddChild(units);
        foreach (UnitType type in Catalogue.Standard.All.Where(t => !t.IsBuilding && UnitModels.Has(t.Model) && Wants(t.Model)).DistinctBy(t => t.Model))
        {
            float size = UnitModels.LengthOf(type), high = UnitModels.HeightOf(type);
            (float far, float up, float turn) = Poses.GetValueOrDefault(type.Model, (Math.Max(size * 1.72f, high * 2.6f), high * 0.38f, 0.62f));
            camera.Position = new Vector3(0, far * 0.42f, far);
            camera.LookAtFromPosition(camera.Position, new Vector3(0, up, 0));
            Clear(far);
            for (int n = 0; n < 4; n++)
            {
                units.Begin(camera, 0.05f);
                units.Draw(0, type, 0, 0, type.Mover == Mover.Ship ? Vector3.Down * 1.2f : Vector3.Zero, new Basis(Vector3.Up, turn), turn, turn - 0.25f, 0, 0, type.Figures);
                units.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{type.Model}.png");
        }
        units.Visible = false;
        var buildings = new BuildingModels(4);
        picture.AddChild(buildings);
        foreach (UnitType type in Catalogue.Standard.All.Where(t => t.IsBuilding && buildings.Has(t) && Wants(t.Model)).DistinctBy(t => t.Model))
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
        if (Wants("parade")) await Parade(picture, camera, air, units, buildings);
        GetTree().Quit();
    }

    /// <summary>Everything in rows, in the colours of both sides: one look shows whether a unit can be told from the others.</summary>
    private async Task Parade(SubViewport picture, Camera3D camera, Godot.Environment air, UnitModels units, BuildingModels buildings)
    {
        units.Visible = true;
        buildings.Visible = false;
        picture.Size = new Vector2I(1920, 1080);
        UnitType[] types = [.. Catalogue.Standard.All.Where(t => !t.IsBuilding && UnitModels.Has(t.Model))];
        for (int page = 0; page < 2; page++)
        {
            camera.LookAtFromPosition(new Vector3(2, 150, 98), new Vector3(2, 0, -2));
            (air.FogDepthBegin, air.FogDepthEnd) = (400, 900);
            for (int turns = 0; turns < 4; turns++)
            {
                units.Begin(camera, 0.05f);
                float x = -46, z = -30, deep = 0;
                for (int n = 0; n < types.Length; n++)
                {
                    float room = Math.Max(5, UnitModels.LengthOf(types[n]) * 0.62f + 3);
                    if (x + room > 50) { x = -46; z += deep + 5; deep = 0; }
                    x += room / 2;
                    deep = Math.Max(deep, UnitModels.LengthOf(types[n]) * 0.8f);
                    var place = new Vector3(x, types[n].Mover == Mover.Air ? 3 : 0, z + UnitModels.LengthOf(types[n]) * 0.4f);
                    units.Draw(n, types[n], page, page, place, new Basis(Vector3.Up, 0.5f), 0.5f, null, n % 2, 0, types[n].Figures);
                    x += room / 2;
                }
                units.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/parade{page}.png");
        }
    }
}
