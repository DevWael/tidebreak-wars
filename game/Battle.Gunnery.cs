using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What the guns of a base look at, and what one feels when they fire. For the eye only: docs/strongholds.md.
public partial class Battle
{
    private const float LooksFurther = 1.55f;   // a gun follows what comes from this many times its range on
    private const int LooksAgain = 11;          // ticks between two looks around, each gun at its own
    private readonly (int Slot, int Id, int Tick)[] _followed = new (int, int, int)[Snapshot.Capacity];

    /// <summary>Whom a gun looks at: the one that the rules have chosen, or else the nearest one that it could hit if it came closer. That one it only follows.</summary>
    private BuildingModels.Sight? SightOf(int i, UnitType type, Vector3 place)
    {
        if (type.Guns.Length == 0 || !Now.Alive[i] || Now.Remembered[i] || Now.Asleep[i] || Now.Unpowered[i]) return null;
        Weapon gun = type.Guns[0];
        int target = Now.Aim[i];
        if (target >= 0 && target < Now.Count && Now.Alive[target]) return On(target, true);
        ref (int Slot, int Id, int Tick) followed = ref _followed[i];
        if (Now.Tick >= followed.Tick || Now.Tick < followed.Tick - 2 * LooksAgain)
        {
            followed = (-1, 0, Now.Tick + LooksAgain + i % 3);
            float best = gun.Range / 1000f * LooksFurther;
            for (int n = 0; n < Now.Count; n++)
            {
                if (!Now.Alive[n] || Now.Remembered[n] || Now.Team[n] == Now.Team[i] || Now.Kind[n] == Mover.Fixed) continue;
                UnitType other = Match.World.Types[Now.Type[n]];
                // A gun of the enemy must not show the player that it saw somebody it has not found.
                if (other.Stealth + other.Dives + other.Still > 0 && Now.Team[n] == Side && !Now.Exposed[n]) continue;
                float far = new Vector2(Now.Place[n].X - place.X, Now.Place[n].Z - place.Z).Length();
                if (far >= best || gun.Prefers[(int)(Now.Kind[n] == Mover.Air && !Now.Landed[n] ? Armour.Air : other.Armour)] == 0) continue;
                (best, followed.Slot, followed.Id) = (far, n, Now.Id[n]);
            }
        }
        return followed.Slot >= 0 && followed.Slot < Now.Count && Now.Alive[followed.Slot] && Now.Id[followed.Slot] == followed.Id ? On(followed.Slot, false) : null;

        BuildingModels.Sight On(int slot, bool reaches)
        {
            Vector3 way = PlaceOf(slot) + Vector3.Up * 1.2f - place - Vector3.Up * _buildings.JointOf(type);
            float far = new Vector2(way.X, way.Z).Length();
            return new(Mathf.Atan2(way.X, way.Z), Mathf.Atan2(way.Y, Math.Max(1, far)), far * 1000 / gun.Range, reaches);
        }
    }

    /// <summary>Whether something may lie beside a building there.</summary>
    private bool IsYard(int slot, Vector3 at)
    {
        if (Now.WallAt(CellAt(at)) != null || Map.HouseAt(CellAt(at)) >= 0 || at.Y < WaterLevel + 0.1f) return false;
        for (int n = 0; n < Now.Count; n++)
        {
            if (n == slot || !Now.Alive[n] || Now.Kind[n] != Mover.Fixed) continue;
            Vector3 off = Now.Place[n] - at;
            if (Math.Abs(off.X) > 24 || Math.Abs(off.Z) > 24) continue;
            UnitType type = Match.World.Types[Now.Type[n]];
            if (Math.Abs(off.X) < type.Wide + 0.9f && Math.Abs(off.Z) < type.Deep + 0.9f) return false;
        }
        return true;
    }

    /// <summary>A gun of a base fires: the ground around it and the walls beside it feel it.</summary>
    private void Thunders(int i, Weapon gun, Vector3 muzzle, Vector3 to)
    {
        if (!Dressing.Shows || !Now.Alive[i]) return;
        UnitType type = Match.World.Types[Now.Type[i]];
        float might = gun.Flight switch { Flight.Shell or Flight.Lob => Effects.Might(gun), Flight.Missile or Flight.Rocket => 0.8f, Flight.Bolt or Flight.Lightning => 0.6f, _ => 0 };
        if (might <= 0) return;
        Vector3 place = Now.Place[i], way = (to - muzzle).Normalized();
        _effects.Thunder(place, type.Wide, type.Deep, muzzle, way, might, gun, type.Army == "soviet", _buildings.BreechOf(i, type)); // no text
        if (might >= 0.75f) _walls.Trembles(place, type.Wide + 7, might, _effects);
    }

    /// <summary>Hot barrels smoke after the fight.</summary>
    private void Cools(int i, UnitType type, float delta)
    {
        float heat = _buildings.HeatOf(i);
        if (!Dressing.Shows || heat < 0.16f || !_buildings.Sees(Now.Place[i], 8)) return;
        _effects.BarrelSmoke(_buildings.MouthOf(i, type), heat, delta);
    }
}
