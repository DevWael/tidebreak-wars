using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What upgrades look like in the battle: parts on the units, the colour of their shots, and what they do. None of it makes news.
public partial class Battle
{
    private readonly UpgradeModels _upgrades;

    private IEnumerable<Upgrade> UpgradesOn(int i)
    {
        for (int left = Now.Upgrades[i]; left != 0; left &= left - 1) yield return Match.World.Types.Upgrades[System.Numerics.BitOperations.TrailingZeroCount(left)];
    }

    private UpgradeModels.Doing DoingOf(int i, float level) => new(Now.Guard[i], Now.Moving[i], Now.Health[i] < 0.995f, Now.Place[i].Y < level + 1 ? level : null, (float)_clock + i * 1.37f);

    private void DrawUpgrades(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        if (Now.Upgrades[i] == 0 || _zoom > 320 || Now.Depths[i] == Depth.Under || !Camera.IsPositionInFrustum(place) && place.DistanceTo(_focus) > 40) return;
        var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        bool near = _zoom < 220;
        foreach (Upgrade upgrade in UpgradesOn(i))
        {
            Vector3 spot = _upgrades.Wear(upgrade, type, _units.PosesOf(i, type, Now.Figures[i], type.Mover == Mover.Foot && !Now.Swims[i] && Now.Crosses[i] == Crossing.None ? FootAt : null), DoingOf(i, level));
            if (!near) continue;
            switch (upgrade.Gift)
            {
                case Gift.Jets when Now.Moving[i] && place.Y < level + 1: _effects.WaterJet(spot with { Y = level + 0.4f }, way, UnitModels.MountOf(type).Size, delta); break;
                case Gift.Dust when Now.Moving[i] && place.Y > level - 0.3f: _effects.Dusty(spot, UnitModels.MountOf(type).Size, delta); break;
                case Gift.Arms when Now.Health[i] < 0.995f: _effects.Weld(spot, 0.7f, delta); break;
            }
        }
    }

    /// <summary>The colour of the shots of a unit. That of its country comes first.</summary>
    private void TingeShot(int i, Weapon gun, Vector3 from, Vector3 to)
    {
        if (Now.Upgrades[i] == 0 || UpgradesOn(i).Select(UpgradeModels.ShotOf).LastOrDefault(c => c != null) is not { } colour) return;
        _effects.Tinge(from, to, colour, gun.Flight is Flight.Bolt or Flight.Shell or Flight.Instant or Flight.Beam, gun.FlightTicks((int)(from.DistanceTo(to) * 1000)) * (float)TickLength);
    }

    private void ReactToUpgrade(Event happened)
    {
        int unit = happened.Unit;
        if (happened.Kind == EventKind.Upgraded)
        {
            // His units shine for a moment, and the small sound of a promotion is all that is heard.
            if (unit != Player || Watching) return;
            _sounds.Play("promote");
            for (int i = 0; i < Now.Count; i++)
                if (Now.Alive[i] && Now.Player[i] == Player && (Now.Upgrades[i] >> Match.World.Types[happened.Other].Upgrade!.Number & 1) != 0) _effects.Glint(Now.Place[i] + Vector3.Up * 1.5f, Math.Clamp(Match.World.Types[Now.Type[i]].Reach / 1000f, 1, 7));
            return;
        }
        Snapshot seen = Now.Alive[unit] ? Now : _before;
        if (!seen.Alive[unit]) return;
        Vector3 place = seen.Place[unit] + Vector3.Up * 1.6f;
        float size = Math.Clamp(Match.World.Types[seen.Type[unit]].Reach / 1000f, 1.3f, 8);
        switch ((Gift)happened.Other)
        {
            case Gift.Arc when Now.Alive[happened.X] || _before.Alive[happened.X]:
                _effects.Lightning(place, (Now.Alive[happened.X] ? Now : _before).Place[happened.X] + Vector3.Up * 1.6f, 0.75f);
                break;
            case Gift.Flares:
                _effects.Flares(place, new Vector3(Mathf.Sin(seen.Heading[unit]), 0, Mathf.Cos(seen.Heading[unit])));
                _sounds.PlayAt("flak", place, softer: 4);
                break;
            case Gift.Pack: _effects.Held(place, size + 1.4f, new Color("59b8ff")); break;
            case Gift.Plates: _effects.Shed(place); break;
            case Gift.Shock: _effects.Shock(place with { Y = Math.Max(place.Y - 1, WaterLevel + 0.4f) }, 6, new Color("ffe2b0")); break;
            case Gift.Wing when Now.Alive[unit] && (Now.Alive[happened.X] || _before.Alive[happened.X]):
                Upgrade? drone = UpgradesOn(unit).FirstOrDefault(u => u.Gift == Gift.Wing);
                if (drone == null) break;
                Mount mount = UnitModels.MountOf(Match.World.Types[Now.Type[unit]]);
                Vector3 from = _units.PlaceOn(unit, new Vector3(mount.Half + 1.7f * mount.Size, mount.RearTop.Y + 1.8f * mount.Size, 0.6f)), to = (Now.Alive[happened.X] ? Now : _before).Place[happened.X] + Vector3.Up * 1.4f;
                _effects.Tinge(from, to, new Color("52ffb0"), true, 0);
                break;
        }
    }
}
