using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: all ten countries beside each other on plain sand, five in a row, as seen in a match.
/// --parade=FOLDER saves own.png and enemy.png, with --zoom=N for the height of the camera and --at=X,Z for a part of it.
/// </summary>
public partial class Parade(string folder) : Node3D
{
    public override async void _Ready()
    {
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, -40, 0), LightColor = new Color("fff0d8"), LightEnergy = 1.5f, ShadowEnabled = true, DirectionalShadowMaxDistance = 400 });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("9db7c4"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("b8d0de"), AmbientLightEnergy = 0.7f, TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapWhite = 6 } });
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(900, 900), Material = new StandardMaterial3D { AlbedoColor = new Color("a8906a"), Roughness = 0.9f } } });
        var camera = new Camera3D { Fov = 45, Current = true };
        AddChild(camera);
        string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        float zoom = Option("--zoom")?.ToFloat() ?? 150;
        float[] at = [.. (Option("--at") ?? "0,0").Split(',').Select(a => a.ToFloat())];
        var target = new Vector3(at[0], 0, at[1]);
        camera.LookAtFromPosition(target + new Vector3(0, zoom * 0.8f, zoom * 0.6f), target);
        Catalogue types = Catalogue.Standard;
        UnitType[] row = [.. new[] { "halberd", "skiff-lancer", "lamplighter" }.Select(id => types[types.Find(id)])];
        UnitType[] houses = [.. types.All.Where(t => t.Model is "concord-hq" or "concord-sentinel" or "missile-silo")];
        var units = new UnitModels();
        var buildings = new BuildingModels();
        var flags = new Flags();
        AddChild(units);
        AddChild(buildings);
        AddChild(flags);
        for (int team = 0; team < 2; team++)
        {
            for (int n = 0; n < 5; n++)
            {
                units.Begin(camera, 0.2f);
                buildings.Begin(camera, 0.2f);
                flags.Begin(camera, 0.2f);
                foreach (Country country in Country.All)
                {
                    // The paint belongs to a player, so each country is player 0 for a moment.
                    Paint.Choose(MatchSetup.Duel(1).With(country.Id, country.Id));
                    var place = new Vector3((country.Index % 5 - 2) * 46, 0, country.Index / 5 * 76 - 44);
                    int slot = country.Index * 10;
                    for (int u = 0; u < row.Length; u++) units.Draw(slot + u, row[u], team, team, place + new Vector3(u * 11 - 14 + (u == 2 ? 3 : 0), 0, u == 2 ? 32 : 26), new Basis(Vector3.Up, 0.5f), 0.5f, null, 0, 0);
                    buildings.Draw(slot, houses[0], team, team, place, 0.2f, 0, false, false);
                    buildings.Draw(slot + 1, houses[1], team, team, place + new Vector3(-16, 0, 32), 0.4f, 0, false, false);
                    buildings.Draw(slot + 2, houses[2], team, team, place + new Vector3(20, 0, 24), 0, 0, false, false, works: country.Index % 2 == 1);
                    flags.Draw(Nation.Find(country.Id), place + Flags.PlaceOn(houses[0]), 1);
                }
                units.End();
                buildings.End();
                flags.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            GetViewport().GetTexture().GetImage().SavePng($"{folder}/{(team == 0 ? "own" : "enemy")}.png");
        }
        Beside.Quit(GetTree());
    }
}
