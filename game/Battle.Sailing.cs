using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What a ship does with the water, and which lamps it carries at night. Sailing.cs works it out.
public partial class Battle
{
    private readonly Sailing _sailing;
    internal Sailing Sailing => _sailing;
    private static readonly Color PortLamp = new(1f, 0.13f, 0.08f), StarLamp = new(0.10f, 1f, 0.36f);

    /// <summary>How much higher a ship is drawn than it floats: on its wings, or by its own weight when it starts. Without that it would seem to have run aground.</summary>
    private float Rides(int i, UnitType type) => (type.Foils ? _wings[i] : 0) + _sailing.HeaveOf(i);

    /// <summary>The bow wave of a ship that floats, and spray when it is seen from near.</summary>
    private void DrawWave(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        DrawShipLife(i, type, place, heading, level, delta);
        if (Now.Depths[i] != Depth.None) _sailing.Below(i, type, _units.PoseOf(i), level, Paint.Of(Now.Team[i], Now.Player[i]) with { A = 1 });
        if (place.Y - Rides(i, type) <= level - 0.8f && !type.IsSnare && _zoom < 300 && !(type.Foils && _wings[i] > 0.5f)) _sailing.Line(i, type, place, heading, level, Now.Depths[i] == Depth.None ? 0 : _sunk[i]);
        if (place.Y - Rides(i, type) > level - 0.8f && Now.Depths[i] != Depth.Under || Now.Depths[i] == Depth.Under && _sunk[i] > HiddenDepth + 0.5f || type.IsSnare) return;
        float flies = type.Foils ? Math.Clamp(_wings[i] / 1.35f, 0, 1) : 0, pace = _sailing.PaceOf(i);
        _sailing.Wave(i, type, place, heading, level, 1 - 0.45f * flies, Now.Depths[i] == Depth.None ? 0 : _sunk[i]);
        if (pace < 0.55f || _zoom > 190 || !Camera.IsPositionInFrustum(place)) return;
        if (_sunk[i] > 0.5f && Now.Depths[i] != Depth.None || flies > 0.5f) return;
        Sailing.Hull hull = _sailing.HullOf(type);
        Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading)), port = new(ahead.Z, 0, -ahead.X), stem = new Vector3(place.X, level + 0.2f, place.Z) + ahead * (hull.Stem - 0.5f);
        if (Random.Shared.NextSingle() < delta * 14 * pace) _effects.BowSpray(stem, ahead, port * (Random.Shared.NextSingle() < 0.5f ? 1 : -1), Math.Clamp(hull.Long / 22, 0.45f, 1.3f) * pace);
    }

    private const float SnareLies = -0.10f; // m: so the glass balls lie in the water to their middle. They hung above it once
    /// <summary>A net on floats is never under a wave: each crest lifts it. In m over the still sea.</summary>
    private float Buoyed(int i, Vector3 place, float level)
    {
        if (_terrain.Swell is not { } field) return SnareLies - Pulled(i);
        (float strong, float late) = field.At(place.X, place.Z, level);
        return SnareLies + 0.30f * strong * Mathf.Cos((float)(_terrain.Flow - late) / SeaField.Surge * Mathf.Tau) - Pulled(i);
    }

    /// <summary>What it has caught pulls the net under for a moment. Then it comes up again, too far at first, and rocks. In m.</summary>
    private float Pulled(int i)
    {
        float since = (float)(_clock - _caught.GetValueOrDefault(i, -100));
        return since is < 0 or > 4 ? 0 : 1.5f * Mathf.Exp(-1.3f * since) * Mathf.Sin(since * 4.2f);
    }
    private readonly Dictionary<int, double> _caught = [];

    /// <summary>A salvo pushes the ship to the other side. One that lies on the ground stands fast.</summary>
    private void Recoils(int unit, UnitType type, Vector3 to)
    {
        if (type.Mover != Mover.Ship || Now.Place[unit].Y > WaterLevel - 0.8f || type.Guns.FirstOrDefault() is not { } gun || gun.Flight is not (Flight.Shell or Flight.Lob or Flight.Bolt or Flight.Missile or Flight.Rocket)) return;
        Vector3 way = to - Now.Place[unit];
        _sailing.Shot(unit, type, Mathf.AngleDifference(Now.Heading[unit], Mathf.Atan2(way.X, way.Z)), Math.Min(0.52f, gun.Damage * gun.Volley / (gun.Flight is Flight.Missile or Flight.Rocket ? 4200f : 1500f)));
    }

    /// <summary>Red light to port, green to starboard, white behind: they lie on the water beside the ship.</summary>
    private static void LightShip(NightView night, UnitType type, Vector3 place, Vector3 way, float half)
    {
        var port = new Vector3(way.Z, 0, -way.X);
        float beside = half * 0.34f + 1.2f, reach = 2.6f + half * 0.24f;
        night.Glow(place + port * beside + way * half * 0.15f, reach, PortLamp * 0.75f);
        night.Glow(place - port * beside + way * half * 0.15f, reach, StarLamp * 0.60f);
        night.Glow(place - way * (half + 1), reach, White * 0.45f);
    }
}
