using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What one sees of a unit that is hit, nearly gone or lost: docs/hits-units.md. Only for the eye.
public partial class Battle
{
    private enum After : byte { None, Flames, Arcs, Heat, Cold }
    private readonly (After What, double Until)[] _lingers = new (After, double)[Snapshot.Capacity];

    /// <summary>How badly the hull of a unit looks: nothing above 92 percent, everything below 8.</summary>
    private float HurtLook(int i) => Now.Kind[i] == Mover.Foot ? 0 : Mathf.Clamp((0.92f - Now.Health[i]) / 0.84f, 0, 1);

    /// <summary>Each kind of weapon leaves something of its own on the hull for some seconds.</summary>
    private void Marks(Weapon gun, int slot)
    {
        if (Now.Kind[slot] is Mover.Fixed or Mover.Foot) return;
        After what = gun.DamageType == DamageType.Fire ? After.Flames : gun.Flight == Flight.Lightning ? After.Arcs : gun.Flight == Flight.Flame ? After.Cold : gun.DamageType == DamageType.Energy ? After.Heat : After.None;
        if (what != After.None) _lingers[slot] = (what, _clock + (what == After.Flames ? 2.6 : what == After.Arcs ? 1.1 : 1.8));
    }

    /// <summary>
    /// Three steps that one sees at once: thin grey smoke below 72 percent, black smoke and small flames below 46, and below 24 it burns from end to end.
    /// Large ships burn in several places.
    /// </summary>
    private void DrawHurt(int i, UnitType type, Vector3 place, float level, float delta)
    {
        float health = Now.Health[i], reach = type.Reach / 1000f, wide = Math.Clamp(reach / 4.2f, 0.45f, 1.9f);
        (After what, double until) = _lingers[i];
        if (what != After.None && until > _clock && _units.TurnOf(i) is var turn)
        {
            float aside = (Random.Shared.NextSingle() - 0.5f) * reach * 0.7f;
            if (what == After.Flames && Now.Kind[i] != Mover.Ship) aside = Mathf.Lerp(aside, Math.Sign(aside) * reach * 0.42f, HighUp); // burning fuel runs down its sides, and the roof stays free
            Vector3 on = place + turn * new Vector3(aside, 1 + 0.6f * wide, (Random.Shared.NextSingle() - 0.5f) * reach * 1.1f);
            _effects.Lingers((int)what, on, wide, delta);
        }
        if (health >= 0.72f || Now.Depths[i] == Depth.Under) return;
        float amount = health >= 0.46f ? 0.12f + 0.5f * (0.72f - health) : health >= 0.24f ? 0.30f + 0.7f * (0.46f - health) : 0.62f + 0.9f * (0.24f - health);
        Vector3 spot = UnitModels.SmokeOf(type), going = i < _before.Count && _before.Alive[i] && _before.Id[i] == Now.Id[i] ? (Now.Place[i] - _before.Place[i]) * Tide.TicksPerSecond : default;
        if (going.Length() > 60) going = default;
        bool ship = Now.Kind[i] == Mover.Ship;
        if (ship) wide *= 1 + 0.45f * HighUp; // from the usual height one has to see it too
        else if (HighUp > 0)
        {
            // From the usual height a fire on the roof hides what it is and whose. So there it burns at that edge of the stern which is farthest from the eye,
            // for flames and smoke rise up the picture, and what they rise from there is no longer the hull: docs/apart.md.
            Basis pose = _units.TurnOf(i);
            Vector3 up = (-Camera.GlobalBasis.Z with { Y = 0 }).Normalized(), first = default, second = default;
            float best = float.MinValue, next = float.MinValue, high = spot.Y > 4 ? spot.Y - 1 : Math.Min(spot.Y, 1.5f);
            foreach (Vector3 edge in new ReadOnlySpan<Vector3>([new(0, high, -reach * 0.92f), new(reach * 0.43f, high, -reach * 0.55f), new(-reach * 0.43f, high, -reach * 0.55f)]))
            {
                float far = (pose * edge).Dot(up);
                if (far > best) (next, second, best, first) = (best, first, far, edge);
                else if (far > next) (next, second) = (far, edge);
            }
            Vector3 at = _units.PlaceOn(i, spot.Lerp(first, HighUp)), off = (up * 1.6f + ((at - place) with { Y = 0 }).Normalized() * 1.4f) * HighUp;
            // Where the stern looks at us, its smoke would cross the roof: there it is thin and goes off to the side.
            float over = (1 - Mathf.SmoothStep(0.05f, 0.5f, best / reach)) * HighUp;
            off += _units.TurnOf(i).X * Math.Sign(first.X) * 3 * over;
            float size = wide * (1 + (health < 0.24f ? 0.65f : 0.15f) * HighUp); // beside the hull there is room, and one has to see it from up here
            _effects.Burn(at, amount, delta, size, going, i + 1, off, HighUp, over);
            if (health < 0.24f) _effects.Burn(_units.PlaceOn(i, spot.Lerp(second, HighUp)), amount * 0.6f, delta, size * 0.75f, going, 700 + i, off, HighUp, over);
            return;
        }
        _effects.Burn(_units.PlaceOn(i, spot), amount, delta, wide, going, i + 1);
        // A long hull burns in more places the less is left of it.
        int more = (health < 0.46f ? 1 : 0) + (health < 0.24f ? 1 : 0);
        if (reach < 5.5f && health >= 0.24f) return;
        for (int n = 0; n < (reach < 5.5f ? 1 : more); n++)
            _effects.Burn(_units.PlaceOn(i, spot + new Vector3((n == 0 ? 0.25f : -0.2f) * wide, -0.3f, (n == 0 ? 1 : -1) * reach * 0.42f * (spot.Z > 0 ? -1 : 1))), amount * (reach < 5.5f ? 0.6f : 0.85f), delta, wide * 0.85f, going, 700 * (n + 1) + i);
    }

    /// <summary>0 from near, 1 from the height at which people play.</summary>
    private float HighUp => Mathf.SmoothStep(100, 170, _zoom);

    /// <summary>How large the blast is with which a vehicle goes. Small things stay small.</summary>
    private static float LossSize(UnitType type) => Math.Clamp(type.Reach / 4300f, 0.62f, 1.45f);

    /// <summary>Plates in the colour of its side, bare ones, and a bar or two: so one sees that it was a machine.</summary>
    private void FliesOff(UnitType type, Vector3 spot, int player)
    {
        float size = LossSize(type);
        Vector3 middle = spot + Vector3.Up * 1.3f;
        _plumes.Shards(Plumes.Form.Plate, middle, 0.8f * size, 11, 3, Sides.ColourOf(player).SrgbToLinear() * 0.40f, 1.5f * size, 0.12f);
        _plumes.Shards(Plumes.Form.Plate, middle, 0.8f * size, 12, 3, new Color(0.075f, 0.072f, 0.070f), 1.2f * size, 0.45f);
        _plumes.Shards(Plumes.Form.Beam, middle, 0.6f * size, 10, 2, new Color(0.06f, 0.055f, 0.05f), 0.9f * size, 0.7f);
    }

    /// <summary>A wreck burns from end to end, and a column of black smoke stands over it for a while. In a crowd it is shorter and thinner.</summary>
    private void BurnOut(Vector3 heart, Vector3 along, float size, bool crowd)
    {
        // Some burn high, and some only smoulder.
        float luck = _plumes.Any(0, 1), lasts = crowd ? 5 : 14 + 9 * _plumes.Any(0, 1), high = luck < 0.3f ? 0.62f : _plumes.Any(0.85f, 1.25f);
        _plumes.Fire(heart + Vector3.Up * 0.7f, 1.6f * size * high, lasts, 0, 0.3f);
        _plumes.Fire(heart + along * 1.7f * size * _plumes.Any(0.5f, 1.2f) + Vector3.Up * 0.4f, _plumes.Any(0.6f, 0.95f) * size, lasts * 0.7f, 0, 0.5f);
        if (!crowd) _plumes.Fire(heart - along * 1.8f * size * _plumes.Any(0.4f, 1.2f) + Vector3.Up * 0.4f, _plumes.Any(0.35f, 0.7f) * size, lasts * 0.5f, 0, 0.8f);
        _plumes.Pillar(heart + Vector3.Up * 1.2f * size, 1.45f * size * high, lasts + (crowd ? 2 : 8), crowd ? 0.5f : 1, 0.5f, crowd ? 8 : 14);
    }

    /// <summary>A soldier is lost: a puff of dust where he stood, his helmet flies on its own, and who burnt leaves a black spot.</summary>
    private void GoesDown(Vector3 place, Vector3 way, bool burnt, bool zapped)
    {
        if (!OnScreen(place)) return;
        _effects.ManDown(place, way != default, burnt, zapped);
        if (way != default) _plumes.Shards(Plumes.Form.Lump, place + Vector3.Up * 1.7f, 0.1f, 5, 1, new Color(0.17f, 0.18f, 0.14f), 0.5f, stays: 9); // steel, never the red of a side: that would look like blood
        if (burnt) { _terrain.Trails.Stain(place, 2.6f, false, 255); Scars.Burn(place, 1.9f, 25); }
    }

    private readonly float[] _shieldWas = new float[Snapshot.Capacity];

    /// <summary>The shield of a giant is used up: its skin falls down in pieces of light.</summary>
    private void ShieldBreaks(Vector3 place)
    {
        if (_sounds.Voices.Rehearses) return;
        _effects.Glow(place + Vector3.Up * 20, 40, new Color(0.35f, 0.65f, 1f), 0.4f);
        for (int n = 0; n < 26; n++)
        {
            float round = n * 2.4f, high = _plumes.Any(0.05f, 0.95f), wide = 26 * Mathf.Sqrt(1 - high * high);
            _plumes.Shards(Plumes.Form.Plate, place + new Vector3(Mathf.Sin(round) * wide, high * 60, Mathf.Cos(round) * wide), 1.5f, 5, 1, new Color(0.35f, 0.62f, 0.85f), 2.6f, stays: 1.5f);
        }
    }

    /// <summary>For pictures.</summary>
    internal bool? TreesAt(float x, float z) => _terrain.Scenery?.HasTrees(x, z);
}
