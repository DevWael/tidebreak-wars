using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

public partial class Portraits
{
    // Whom an upgrade is shown on, how he is turned, how near the camera comes (1 is as far as for the unit itself), and how high it stands.
    private static readonly Dictionary<string, (string Unit, float Turn, float Near, float High)> Shown = new()
    {
        ["arc-rounds"] = ("halberd", 3.7f, 0.62f, 0.42f), ["shield-packs"] = ("riflemen", 3.75f, 0.86f, 0.22f), ["water-jets"] = ("skiff-lancer", 3.6f, 0.75f, 0.42f),
        ["fire-shells"] = ("bulwark", 3.7f, 0.58f, 0.42f), ["blast-plates"] = ("bulwark", 0.62f, 0.72f, 0.42f), ["swim-vests"] = ("conscripts", 0.4f, 0.86f, 0.20f),
        ["sky-flares"] = ("kestrel", 3.7f, 0.70f, 0.62f), ["marker-shells"] = ("cuirassier", 3.7f, 0.60f, 0.46f), ["repair-arms"] = ("panther", 3.8f, 0.66f, 0.36f), ["salt-shells"] = ("indus", 3.7f, 0.60f, 0.46f),
        ["dust-wheels"] = ("steppe-raider", 3.7f, 0.78f, 0.40f), ["shock-shells"] = ("bulwark", 3.7f, 0.60f, 0.42f), ["spare-parts"] = ("gun-truck", 3.7f, 0.60f, 0.42f), ["sun-dishes"] = ("halberd", 0.85f, 0.70f, 0.34f),
        ["leaf-nets"] = ("bulwark", 0.62f, 0.80f, 0.46f), ["wing-drones"] = ("bulwark", 0.5f, 0.80f, 0.36f),
    };

    /// <summary>The pictures of the upgrades: their parts from near, on a unit that has them.</summary>
    private async Task Upgrades(SubViewport picture, Camera3D camera, UnitModels units, Action<float, Mover, bool> clear)
    {
        var parts = new UpgradeModels();
        picture.AddChild(parts);
        foreach (Upgrade upgrade in Catalogue.Standard.Upgrades.Where(u => Wants(u.Id)))
        {
            (string unit, float turn, float near, float high) = Shown[upgrade.Id];
            UnitType type = Catalogue.Standard.All.First(t => t.Model == unit);
            Mount mount = UnitModels.MountOf(type);
            float far = Math.Max(UnitModels.LengthOf(type) * 1.72f, UnitModels.HeightOf(type) * 2.6f) * near;
            Paint.Wear(Country.Find(upgrade.Army) != null ? upgrade.Army : upgrade.Army == "nato" ? "usa" : upgrade.Army);
            Vector3 stands = type.Mover == Mover.Air ? Vector3.Up * 2 : Vector3.Zero, spot = stands + Vector3.Up * UnitModels.HeightOf(type) * (type.Mover == Mover.Foot ? 0.62f : 0.4f);
            for (int n = 0; n < 4; n++)
            {
                camera.LookAtFromPosition(new Vector3(0, far * high + spot.Y, far), spot);
                clear(far, type.Mover, upgrade.Gift is Gift.Jets);
                units.Begin(camera, 0.05f);
                parts.Begin(camera);
                units.Draw(0, type, 0, 0, stands, new Basis(Vector3.Up, turn), turn, turn, 0, 0, type.Figures);
                Vector3 at = parts.Wear(upgrade, type, units.PosesOf(0, type, type.Figures, null), new UpgradeModels.Doing(1, false, true, upgrade.Gift == Gift.Jets ? 0 : null, 0.4f));
                // Between the middle of the unit and the part, so that both are seen.
                if (type.Mover != Mover.Foot) spot = (stands + Vector3.Up * mount.RearTop.Y * 0.8f).Lerp(at, upgrade.Gift == Gift.Wing ? 0.68f : 0.55f);
                units.End();
                parts.End();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            picture.GetTexture().GetImage().SavePng($"{folder}/{upgrade.Id}.png");
        }
        parts.Visible = false;
    }
}
