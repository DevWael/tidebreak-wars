using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The wind below what hovers: dust, snow and spray fly out in a ring, and grass bends (Battle.Nature.cs). For the eye only. docs/motion-two.md
public partial class Battle
{
    private const float WindEnds = 300;      // zoom: from higher up nobody sees it
    private readonly float[] _blown = new float[Snapshot.Capacity]; // how much of the next puff is due

    /// <summary>It glides on its own air, with a skirt around it.</summary>
    private static bool Hovers(UnitType type) => type.Mover == Mover.Hover && UnitModels.RollsOf(type) is { Wheels.Length: 0 } && !type.Stilts && !type.Paves && type.Swims == 0;

    /// <summary>How many puffs are due in this picture: a steady stream and no dice, so that the ring never has a gap.</summary>
    private int Due(int i, float many, float delta)
    {
        float due = Math.Min(_blown[i] + many * delta, 8);
        _blown[i] = due - (int)due;
        return (int)due;
    }

    /// <summary>Under rotors and fans. The larger it is, the higher it may be and still stir the ground.</summary>
    private void DrawWind(int i, UnitType type, Vector3 place, float heading, float under, float level, float delta)
    {
        if (type.Jet || _zoom > WindEnds || Now.Sits[i] >= 0.97f || World.FallsHard(type) && type.Role == Role.Bomber) return;
        float size = UnitModels.CircleOf(type), above = place.Y - under, power = size / 7, force = Math.Clamp(1.3f - above / (9 + 22 * power), 0, 1);
        if (force <= 0.05f || !_units.Sees(place, size + 6)) return;
        force *= 1 - 0.5f * Math.Clamp(Now.Sits[i], 0, 1);
        float near = Mathf.SmoothStep(WindEnds, 60, _zoom);
        for (int n = Due(i, (11 + 27 * near) * force * Math.Clamp(power, 0.6f, 1.6f), delta); n > 0; n--)
            _effects.Blown(place with { Y = under }, size * 0.62f, force, Math.Clamp(power, 0.45f, 1.7f), Mathf.Lerp(1.7f, 1, near), under <= level + 0.02f && _terrain.Land.HeightAt(place.X, place.Z) < level - 0.1f);
    }

    /// <summary>Under the skirt of a hovercraft: a little at rest, all around it on its way, and a wall of it before the bow when it brakes.</summary>
    private void DrawCushion(int i, UnitType type, Vector3 place, float heading, float level, float delta)
    {
        if (_zoom > 290 || !UnitModels.Weighs || !_units.Sees(place, 12)) return;
        (float speed, float jerks, float turns) = _units.DrivesHow(i);
        float quick = Math.Clamp(speed / 10, 0, 1.3f), near = Mathf.SmoothStep(WindEnds, 50, _zoom), ground = HeightAt(place.X, place.Z), under = Math.Max(ground, level);
        float skirt = _units.SkirtOf(i);
        bool wet = ground < level - 0.1f;
        Mount mount = UnitModels.MountOf(type);
        Vector3 going = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading)) * speed;
        float many = (2.5f + 9 * skirt + 13 * quick + 20 * jerks) * Mathf.Lerp(0.35f, 1, near);
        for (int n = Due(i, many, delta); n > 0; n--)
        {
            // A place on the edge of the skirt. On its way more of it comes out behind, in a stop before the bow.
            float side = Random.Shared.Next(2) * 2 - 1, along = Random.Shared.NextSingle(), edge = Random.Shared.NextSingle();
            bool brakes = jerks > 0.25f && _units.Brakes(i);
            Vector3 at, way;
            if (edge < (brakes ? 0.55f : 0.25f + 0.25f * quick))
            {
                float end = brakes ? 1 : quick > 0.2f ? -1 : side;
                (at, way) = (new Vector3((along * 2 - 1) * mount.Half * 0.9f, 0, end > 0 ? mount.Front * 0.86f : mount.Rear * 0.92f), new Vector3((along * 2 - 1) * 0.5f, 0, end));
            }
            else (at, way) = (new Vector3(side * mount.Half, 0, Mathf.Lerp(mount.Rear, mount.Front * 0.9f, along)), new Vector3(side, 0, (along - 0.5f) * 0.5f));
            at = _units.PlaceOn(i, at);
            at.Y = Math.Max(HeightAt(at.X, at.Z), level);
            float much = Math.Clamp(0.16f + 0.30f * skirt + 0.45f * quick + 0.6f * jerks, 0, 1);
            _effects.Cushion(at, (_units.TurnOf(i) * way).Normalized(), going, much, Mathf.Lerp(1.7f, 1, near), wet);
        }
    }

    /// <summary>What the back wheel of a bike throws up: most where it pulls away, brakes or lies in a curve.</summary>
    private void DrawBikeDust(int i, UnitType type, float level, float delta)
    {
        if (_zoom > WindEnds) return;
        foreach ((Vector3 wheel, Vector3 way, float pace, float hard) in _units.BikesOf(i, type))
        {
            if (pace < 1.5f) continue;
            float near = Mathf.SmoothStep(WindEnds, 50, _zoom), ground = HeightAt(wheel.X, wheel.Z);
            if (Random.Shared.NextSingle() >= delta * (5 + 20 * hard) * Mathf.Lerp(0.4f, 1, near)) continue;
            bool wet = ground < level - 0.1f;
            _effects.WheelDust(wheel with { Y = Math.Max(ground, level) + 0.15f }, way * pace, 0.62f, Math.Clamp(0.3f + 0.7f * hard, 0, 1), wet);
        }
    }

    /// <summary>The foot of a machine comes down: a print, and what it presses out from under it.</summary>
    private void TreadOf(Vector3 foot, float size)
    {
        float ground = HeightAt(foot.X, foot.Z);
        foot.Y = Math.Max(ground, WaterLevel);
        if (ground < WaterLevel - 0.1f) { if (_zoom < WindEnds) _effects.Bubble(foot, 1.4f, 0.5f); return; }
        _terrain.Trails.Stain(foot, 0.95f * size, false, 210);
        if (_zoom < WindEnds) _effects.FootDown(foot, (_zoom > 120 ? 1.2f : 0.8f) * size);
    }
}
