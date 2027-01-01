using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What is heavy moves like it, for the eye only: docs/weight.md. The springs of vehicles are in UnitModels.Weight.cs, those of aircraft in Soaring.cs.
public partial class Battle
{
    private readonly Soaring _soaring = new();

    /// <summary>A shot has hit somebody: he gives way to where it was going.</summary>
    private void Shakes(Weapon gun, int slot, Vector3 way)
    {
        if (slot < 0 || !Now.Alive[slot] || way == Vector3.Zero || !UnitModels.Weighs) return;
        UnitType type = Match.World.Types[Now.Type[slot]];
        Marks(gun, slot);
        if (Now.Kind[slot] == Mover.Foot) _units.Struck(slot, way, gun.Flight == Flight.Instant ? 0.1f : Math.Clamp(gun.Damage / 160f + gun.Blast / 5000f, 0, 1), gun.DamageType == DamageType.Fire, gun.Flight == Flight.Lightning);
        float strong = gun.Damage * (gun.Volley > 1 ? 1.4f : 1);
        switch (Now.Kind[slot])
        {
            case Mover.Air: _soaring.Struck(slot, type, way, strong); break;
            case Mover.Tank or Mover.Hover: _units.Struck(slot, type, way, strong); break;
            case Mover.Fixed when strong >= 80: _buildings.Push(slot, type, way, Math.Min(2, strong / 220)); break;
            // Shot throws a ship away from where it goes, so a hit is a shot the other way round.
            case Mover.Ship when Now.Place[slot].Y <= WaterLevel - 0.8f && strong * 12 > type.Health: _sailing.Shot(slot, type, Mathf.AngleDifference(Now.Heading[slot], Mathf.Atan2(-way.X, -way.Z)), Math.Min(0.24f, 0.9f * strong / type.Health)); break;
        }
    }

    /// <summary>Dust, mud or spray behind what drives: most when it starts, brakes or turns hard.</summary>
    private void DrawWheelDust(int i, UnitType type, Vector3 place, float level, float delta)
    {
        if (_zoom > 290 || !UnitModels.Weighs || type.Stilts || type.Paves || UnitModels.Walks(type)) return;
        (float speed, float jerks, float turns) = _units.DrivesHow(i);
        if (speed < 0.6f && (jerks < 0.15f || Math.Abs(turns) < 0.25f)) return; // who only settles down throws up nothing
        // From high above there are fewer and larger clouds.
        float quick = Math.Clamp(speed / 9, 0, 1.4f), high = Mathf.SmoothStep(60, 200, _zoom), near = 1 - Mathf.SmoothStep(35, 120, _alive.Eye.DistanceTo(place));
        float many = (1.2f + 4.2f * quick + Mathf.Lerp(13, 22, near) * jerks) * Mathf.Lerp(1.5f, 0.55f, high);
        many *= Mathf.Lerp(1, 2.6f, near); // from near one looks for the single puffs
        if (Random.Shared.NextSingle() >= delta * many) return;
        Mount mount = UnitModels.MountOf(type);
        float bulk = Math.Clamp((mount.Front - mount.Rear) / 9 - 0.6f, 0, 1); // a base on tracks is slow, and moves more earth than any scout
        float ground = HeightAt(place.X, place.Z), size = Math.Clamp(type.Reach / 4200f, 0.75f, 2.2f);
        bool glides = Now.Kind[i] == Mover.Hover, wet = ground < level - 0.12f;
        if (wet && (Now.Afloat[i] || ground < level - 1.4f) && !glides) return;
        // The outer side has the longer way and throws up more.
        float side = (Random.Shared.NextSingle() < 0.5f - 0.42f * Math.Clamp(turns * 1.3f, -1, 1) ? 1 : -1) * mount.Half * 0.78f;
        // It comes from under the whole length when wheels and links slip, and else from behind the last one.
        float along = Random.Shared.NextSingle() < 0.75f * jerks ? Mathf.Lerp(mount.Rear, mount.Front * 0.7f, Random.Shared.NextSingle()) : mount.Rear * 0.9f;
        bool beside = along > mount.Rear * 0.8f;
        Vector3 foot = _units.PlaceOn(i, new Vector3(beside ? Mathf.Sign(side) * (mount.Half + 0.45f * size) : side, 0, beside ? along : along - 0.5f * size));
        foot.Y = Math.Max(ground, level) + 0.25f;
        _effects.WheelDust(foot, new Vector3(Mathf.Sin(Now.Heading[i]), 0, Mathf.Cos(Now.Heading[i])) * speed, size * Mathf.Lerp(1, 1.5f, high), Math.Clamp(0.55f * quick + 0.9f * jerks + 0.3f * bulk, 0.2f, 1), wet, beside ? _units.TurnOf(i).X * Mathf.Sign(side) : default, !glides || type.Stilts || type.Paves);
    }
}
