using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Portraits
{
    private static readonly Vector2I NearSize = new(640, 420);

    /// <summary>
    /// --near: everything as the photo mode sees it, from 18 m before its nearest side, in one plain daylight: from the front, from the side,
    /// and from behind and above. Aircraft are seen from below there. Upgrades are shown on their unit. tools/near.sh makes sheets of it.
    /// </summary>
    private async Task Near(SubViewport picture, Camera3D camera, UnitModels units, MeshInstance3D floor, Godot.Environment air, DirectionalLight3D[] lights)
    {
        string? wear = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--wear="))?[7..];
        // --share=1/3: only every third one, so that several programs can do it side by side.
        int[] share = [.. (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--share="))?[8..] ?? "0/1").Split('/').Select(int.Parse)];
        int count = 0;
        picture.Size = NearSize;
        UnitModels.Close = true;
        (lights[0].LightColor, lights[0].LightEnergy, lights[0].RotationDegrees) = (new Color("fff3e2"), 1.8f, new Vector3(-46, -32, 0));
        (lights[1].LightEnergy, lights[2].LightEnergy, air.AmbientLightEnergy) = (0.30f, 0.25f, 0.70f);
        air.TonemapExposure = 1;
        foreach (Node behind in picture.GetChildren()) if (behind is MeshInstance3D { Mesh: QuadMesh } painted) painted.Visible = false;
        air.BackgroundColor = new Color("7f8f99");
        floor.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("5d6262"), Roughness = 0.95f };
        var buildings = new BuildingModels();
        var parts = new UpgradeModels();
        var giants = new GiantModels();
        foreach (Node3D one in (Node3D[])[buildings, parts, giants]) picture.AddChild(one);

        foreach (UnitType type in Catalogue.Standard.All.Where(t => (t.IsBuilding ? buildings.Has(t) : t.IsGiant || UnitModels.Has(t.Model)) && Wants(t.Model)).DistinctBy(t => t.Model)) await Take(type, null, type.Model);
        foreach (Upgrade upgrade in Catalogue.Standard.Upgrades.Where(u => Wants(u.Id))) await Take(Catalogue.Standard.All.First(t => t.Model == Shown[upgrade.Id].Unit), upgrade, upgrade.Id);

        async Task Take(UnitType type, Upgrade? upgrade, string name)
        {
            if (count++ % share[1] != share[0]) return;
            string army = upgrade?.Army ?? type.Army;
            Paint.Wear(wear ?? (army == "nato" ? "usa" : army == "soviet" ? "russia" : army));
            float size = type.IsGiant ? GiantModels.HeightOf(type.Model) * 0.8f : type.IsBuilding ? Math.Max(type.Wide, type.Deep) * 2 : Math.Max(UnitModels.LengthOf(type), type.Figures > 1 ? 7 : 0);
            float tall = type.IsGiant ? GiantModels.HeightOf(type.Model) : type.IsBuilding ? Towers.GetValueOrDefault(type.Model, size * 0.35f) : UnitModels.HeightOf(type);
            bool flies = type.Mover == Mover.Air;
            floor.Position = Vector3.Down * (flies ? size * 0.9f : 0);
            var all = Image.CreateEmpty(NearSize.X * 3, NearSize.Y, false, Image.Format.Rgba8);
            (float Turn, float Steep)[] sides = [(0.42f, 13), (Mathf.Pi / 2, 9), (0.42f + Mathf.Pi, flies ? -24 : 30)];
            for (int n = 0; n < sides.Length; n++)
            {
                (float turn, float steep) = sides[n];
                float far = size / 2 + 18, down = Mathf.DegToRad(steep);
                camera.Fov = Mathf.RadToDeg(2 * Mathf.Atan(Math.Max(size * 0.68f * NearSize.Y / NearSize.X, tall * 0.66f) / far));
                camera.LookAtFromPosition(new Vector3(0, Mathf.Sin(down), Mathf.Cos(down)) * far + Vector3.Up * tall * (flies ? 0 : 0.45f), Vector3.Up * tall * (flies ? 0 : 0.45f));
                for (int frame = 0; frame < 3; frame++)
                {
                    units.Begin(camera, 0.05f, 3);
                    buildings.Begin(camera, 0.05f, 3);
                    giants.Begin(camera, 0.05f);
                    parts.Begin(camera);
                    if (type.IsGiant) giants.DrawStanding(type, turn);
                    else if (type.IsBuilding) buildings.Draw(0, type, 0, 0, Vector3.Zero, turn, 0, false, false, works: true);
                    else units.Draw(0, type, 0, 0, type.Mover == Mover.Ship ? Vector3.Down * 1.2f : Vector3.Zero, new Basis(Vector3.Up, turn), turn, turn - 0.2f, 0, 0, type.Figures);
                    if (upgrade != null) parts.Wear(upgrade, type, units.PosesOf(0, type, type.Figures, null), new UpgradeModels.Doing(1, false, true, upgrade.Gift == Gift.Jets ? 0 : null, 0.4f));
                    units.End();
                    buildings.End();
                    giants.End();
                    parts.End();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                Image shot = picture.GetTexture().GetImage();
                shot.Convert(Image.Format.Rgba8);
                all.BlitRect(shot, new Rect2I(Vector2I.Zero, NearSize), new Vector2I(n * NearSize.X, 0));
            }
            all.SavePng($"{folder}/{name}.png");
        }
    }
}
