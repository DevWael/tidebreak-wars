using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// At night each lamp on a machine lights what is before it, and the hull that it sits on: head lamps throw two beams on the ground, a great lamp one in its own colour,
// a sun, a furnace or a fire in a bowl a pool around it. One rule for all: UnitLamps.cs knows where they are. docs/light-and-fire.md
public partial class Battle
{
    /// <summary>How a fire breathes: never so fast that it flickers in the eye.</summary>
    private static float Breathing(float now, float own) => 0.86f + 0.12f * Mathf.Sin(now * 7.3f + own) * Mathf.Sin(now * 3.1f + own * 2) + 0.08f * Mathf.Sin(now * 1.3f + own);

    /// <summary>The lamps of a vehicle, a ship or an aircraft. False when its model has none that throws light ahead: then it gets the usual one.</summary>
    private bool LightLamps(NightView night, int i, UnitType type, float now)
    {
        UnitLamps.Lamp[] lamps = UnitLamps.Of(type.Model);
        if (lamps.Length == 0 || type.Figures > 1 || type.Chain) return false;
        (Transform3D where, Color moves) = _units.LastOf(i, type);
        bool thrown = false, moving = Now.Moving[i];
        int shone = 0;
        int most = _zoom > 260 ? 2 : _zoom > 150 ? 4 : 6;
        for (int n = 0; n < lamps.Length && n < most; n++)
        {
            UnitLamps.Lamp lamp = lamps[n];
            Vector3 at = where * UnitModels.Moved(type, moves, lamp.Part, lamp.Place);
            Vector3 way = where.Basis * (lamp.Part is 1 or 2 ? new Basis(Vector3.Up, moves.R) * lamp.Way : lamp.Way);
            if (type.Model == "refractor") { night.Glow(at, 3, lamp.Colour * 0.35f); if (n == 2) return false; continue; } // its light is for its weapon: only the glass shines on the hull
            // Small ones close together are one light, or they would add up to a flat disc with an edge.
            if (lamp.Kind == UnitLamps.Kind.Shine) lamp = lamp with { Colour = lamp.Colour * (1f / (1 + 1.5f * shone++)) };
            thrown |= Throws(night, lamp, at, way, where.Basis.Scale.X, moving, now, i * 1.7f + n * 2.4f, _zoom < 240);
        }
        return thrown;
    }

    private static bool Throws(NightView night, in UnitLamps.Lamp lamp, Vector3 at, Vector3 way, float scale, bool moving, float now, float own, bool beam)
    {
        float heading = Mathf.Atan2(way.X, way.Z), size = Mathf.Sqrt(lamp.Area) * scale, bright = lamp.Fire ? Breathing(now, own) : 1;
        switch (lamp.Kind)
        {
            case UnitLamps.Kind.Head:
                float far = moving ? 27 : 21;
                night.Cone(at, heading, far, far * 0.42f, lamp.Colour.Lerp(White, 0.5f) * (moving ? 1.45f : 1.15f));
                night.Glow(at + way.Normalized() * far * 0.40f, far * 0.24f, lamp.Colour.Lerp(White, 0.5f) * 0.40f); // the pool where its light meets the ground
                night.Glow(at, 2.6f, lamp.Colour * 0.65f); // the hull around it
                return true;
            case UnitLamps.Kind.Great:
                float reach = 18 + 14 * Math.Min(size, 1.6f);
                // Blue light on green grass would be nearly nothing, so what it throws is paler than the glass.
                Color thrown = lamp.Colour.Lerp(Colors.White, 0.40f);
                night.Cone(at, heading, reach, reach * 0.55f, thrown * (1.9f * bright));
                night.Glow(at + way.Normalized() * reach * 0.48f, reach * 0.30f, thrown * (1.1f * bright));
                night.Glow(at, 2.8f + 1.8f * size, thrown * (0.60f * bright));
                if (beam && lamp.Area * scale * scale > 0.5f) night.BeamAmong(at, at + new Vector3(way.X, 0, way.Z).Normalized() * reach * 0.55f + Vector3.Down * 1.5f, 0.35f * size, reach * 0.09f, thrown * 0.24f);
                return true;
            case UnitLamps.Kind.Shine:
                // The paint of a fire is red; its light is gold.
                Color shines = (lamp.Fire ? lamp.Colour.Lerp(new Color(1, 0.72f, 0.30f), 0.5f) : lamp.Colour.Lerp(Colors.White, 0.12f)) * ((0.65f + 0.65f * Math.Min(size, 1.2f)) * bright);
                float pool = 4.4f + 6.5f * Math.Min(size, 1.8f);
                // A large pool ends in a second, paler one, or one would see its edge.
                night.Glow(at, pool, shines * (size > 0.3f ? 0.72f : 1));
                if (size > 0.3f) night.Glow(at, pool * 1.6f, shines * 0.26f);
                return false;
            default:
                night.Glow(at, 2.2f + 2.4f * Math.Min(size, 1), lamp.Colour * 0.40f);
                return false;
        }
    }

    /// <summary>What shines on the turning parts of a building: a lens, a ball of lightning, the sun in a mirror.</summary>
    private void LightTurning(NightView night, int i, UnitType type, float now, int most)
    {
        UnitLamps.Lamp[] lamps = UnitLamps.TurningOn(type.Model);
        if (lamps.Length == 0) return;
        (Transform3D where, Color moves) = _buildings.LastOf(i);
        for (int n = 0; n < lamps.Length && n < most; n++)
        {
            UnitLamps.Lamp lamp = lamps[n];
            Vector3 at = where * BuildingModels.Moved(type, moves, lamp.Part, lamp.Place, BuildingModels.LiftIn(where.Basis)), way = where.Basis * (new Basis(Vector3.Up, moves.R) * lamp.Way);
            float size = Math.Min(Mathf.Sqrt(lamp.Area), 2.4f), bright = lamp.Fire ? Breathing(now, i + n * 2.4f) : 1;
            night.Glow(at + way * (1 + 0.3f * lamp.Place.Y), 4.5f + 0.5f * Math.Min(lamp.Place.Y, 12) + 2 * size, lamp.Colour * ((0.40f + 0.25f * size) * bright));
        }
    }

    /// <summary>What a soldier carries: a lamp at the helmet or on the back, or a fire.</summary>
    private void LightSoldier(NightView night, int i, UnitType type, Vector3 place, Vector3 way, float heading, float now)
    {
        UnitLamps.Lamp[] lamps = UnitLamps.Of(type.Model);
        if (lamps.Length == 0) { night.Glow(place, 6.5f, Warm * 0.34f); return; }
        Color all = Colors.Black;
        float much = 0;
        bool fire = false, ahead = false;
        foreach (UnitLamps.Lamp lamp in lamps) { all += lamp.Colour * lamp.Area; much += lamp.Area; fire |= lamp.Fire; ahead |= lamp.Way.Z > 0.7f; }
        all = (all / much) with { A = 1 };
        float bright = fire ? Breathing(now, i) : 1, size = Math.Min(Mathf.Sqrt(much), 0.5f);
        night.Glow(place, 5.5f + 4 * size, all * ((0.55f + 0.6f * size) * bright));
        if (ahead) night.Cone(place + way * 0.6f, heading, 15, 8.5f, all.Lerp(White, fire ? 0.1f : 0.35f) * (1.25f * bright));
    }
}
