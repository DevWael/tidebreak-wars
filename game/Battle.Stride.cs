using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// How one feels that a giant is large: earth that a foot throws out of the ground, a shudder that runs away from it, dust out of its joints, water that runs off its legs for
// a long time, and a tremble in everything small before one sees it. Only for the eye. docs/giants-two.md.
public partial class Battle
{
    private readonly Dictionary<int, double> _soaked = []; // by slot: until when water runs off it
    private float _runs;

    private static readonly Color Clods = new(0.15f, 0.11f, 0.07f), Sift = new(0.50f, 0.45f, 0.38f, 0.5f), Runoff = new(0.80f, 0.88f, 0.91f, 0.75f);

    /// <summary>A foot has come down.</summary>
    private void Strides(int unit, Vector3 foot, bool heavy, bool wet)
    {
        float size = heavy ? 1.25f : 0.85f;
        Shock.Send(foot, heavy ? 0.055f : 0.034f, hot: false);
        if (wet)
        {
            // A wall of water all around the leg, and it closes over the foot with a jet.
            _plumes.Column(foot with { Y = WaterLevel }, 3.4f * size, 0.05f);
            for (int n = 0; n < 12; n++)
            {
                float turn = n * Mathf.Tau / 12 + foot.X;
                var way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                _plumes.Puff(Plumes.Of.Spray, foot with { Y = WaterLevel } + way * 4 * size, (way * 11 + Vector3.Up * _plumes.Any(8, 13)) * size, 1.5f * size, 1.5f * size, _plumes.Any(0.9f, 1.3f), Plumes.Foam with { A = 0.85f }, 0, 0, brake: 0.5f);
            }
            WaterMarks.Foam(foot with { Y = WaterLevel }, 7 * size, 5);
            return;
        }
        _plumes.Scatter(foot, 3.4f * size, 11 * size, heavy ? 18 : 10, Clods, 0.75f * size);
        // Dry earth is paler than the ground it comes from: so the dust is seen from the usual height. It is gone before the next step but one, or a giant would fight in a fog of its own.
        for (int n = 0; n < (heavy ? 15 : 12); n++)
        {
            float turn = n * Mathf.Tau / (heavy ? 15 : 12) + _plumes.Any(-0.2f, 0.2f);
            var way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            _plumes.Puff(Plumes.Of.Smoke, foot + way * 3 * size + Vector3.Up * 0.7f, (way * _plumes.Any(11, 17) + Vector3.Up * _plumes.Any(0.5f, 2.5f)) * size, 1.2f * size, 2.1f * size, _plumes.Any(1.1f, 1.9f), new Color(0.57f, 0.47f, 0.34f, 0.60f), 0, 0, brake: 1.5f);
        }
        for (int n = 0; n < (heavy ? 7 : 5); n++) _plumes.Puff(Plumes.Of.Smoke, foot + _plumes.Around(3 * size), Vector3.Up * _plumes.Any(6, 13) * size + _plumes.Around(3), 2.0f * size, 2.6f * size, _plumes.Any(1.5f, 2.4f), new Color(0.50f, 0.43f, 0.33f, 0.75f), -3, 0, brake: 0.9f);
        if (!heavy) Earths(foot);
        // The blow goes up through the leg, and the joints let go of what lay on them.
        for (int n = 0; n < (heavy ? 7 : 4); n++)
        {
            Vector3 from = Giants.PlaceOn(unit, new Vector3(_plumes.Any(-9, 9), _plumes.Any(-3, heavy ? 9 : 12), _plumes.Any(-9, 9)));
            _plumes.Puff(Plumes.Of.Smoke, from, Vector3.Down * _plumes.Any(5, 9), 0.9f * size, 1.5f * size, _plumes.Any(1.4f, 2.2f), Sift, -1.5f, 0.10f + 0.05f * n, brake: 0.5f);
            _plumes.Chip(from, new Vector3(_plumes.Any(-1.5f, 1.5f), -1, _plumes.Any(-1.5f, 1.5f)), new Vector3(0.9f, 0.10f, 0.6f) * _plumes.Any(0.4f, 1), heavy ? new Color(0.17f, 0.08f, 0.05f) : new Color(0.62f, 0.64f, 0.66f), 9, wait: 0.12f);
        }
        Foretells(foot, heavy);
    }

    /// <summary>The lighthouse stands on needles full of current: each of them lets a little of it into the ground.</summary>
    private void Earths(Vector3 foot)
    {
        float first = foot.X + foot.Z;
        for (int n = 0; n < 5; n++)
        {
            float turn = first + n * 1.257f, far = 8 + 3 * (n % 3);
            _effects.Lightning(foot + Vector3.Up * 2.5f, On(foot + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far) + Vector3.Up * 0.5f, 0.7f, 2);
        }
        _effects.Glow(foot + Vector3.Up * 2, 15, new Color(0.45f, 0.75f, 1.5f), 0.28f);
    }

    /// <summary>The walking island sets a leg down: a wave through the ground, earth as high as a house on land, and it is felt from twice as far away as a giant.</summary>
    private void IsleStrides(Vector3 foot, bool wet)
    {
        Shock.Send(foot, 0.10f, hot: false);
        if (!wet)
        {
            _plumes.Scatter(foot, 9, 20, 34, Clods, 1.7f);
            _plumes.Roll(foot, 15, new Color(0.42f, 0.35f, 0.27f, 0.45f), 0.1f, 26);
        }
        Foretells(_focus.Lerp(foot, 0.55f) with { Y = foot.Y }, true);
    }

    private readonly Dictionary<int, double> _beats = []; // by dock: its last beat

    /// <summary>Before it wakes its heart begins to beat: in the last part of the work the ground jumps under the dock, slowly at first and then faster, and whatever stands beside it jumps too.</summary>
    private void Stirs(int dock, bool heavy)
    {
        float near = (Now.Grows[dock] - 0.86f) / 0.14f;
        if (near <= 0 || Match.World.Tick < 2) return;
        if (_beats.TryGetValue(dock, out double last) && _clock - last is var gone && gone >= 0 && gone < Mathf.Lerp(4.2f, 1.3f, near)) return;
        _beats[dock] = _clock;
        Vector3 place = On(Now.Place[dock]);
        if ((place - _focus).Length() > 330) return;
        Shock.Send(place, 0.035f + 0.05f * near, hot: false);
        Quake(place, 0.10f + 0.22f * near);
        _plumes.Roll(place, 13, heavy ? new Color(0.38f, 0.29f, 0.22f, 0.38f) : new Color(0.72f, 0.78f, 0.82f, 0.34f), 0, 18);
        _effects.Glow(place + Vector3.Up * 3, 26 + 14 * near, (heavy ? new Color(1.1f, 0.40f, 0.10f) : new Color(0.35f, 0.62f, 1.1f)) * (0.35f + 0.5f * near), 0.5f);
        for (int n = 0; n < 4; n++) _effects.Hiss(place + new Vector3(13 * (n % 2 * 2 - 1), 2, 13 * (n / 2 * 2 - 1)), Vector3.Up * (6 + 5 * near), heavy ? 1.6f : 1.2f);
        Tread(place, 0.5f + 0.4f * near, 44);
    }

    /// <summary>It is not in the view yet, but near: with each of its steps dust jumps off the ground that one looks at, and what is small there shakes.</summary>
    private void Foretells(Vector3 foot, bool heavy)
    {
        float far = new Vector2(foot.X - _focus.X, foot.Z - _focus.Z).Length(), half = _zoom * 0.45f, much = Mathf.SmoothStep(half * 1.5f + 190, half * 1.5f + 30, far) * Mathf.SmoothStep(half * 1.3f, half * 1.7f, far) * (heavy ? 1 : 0.6f);
        if (much < 0.05f) return;
        _shock = Math.Max(_shock, 0.10f * much);
        for (int n = 0; n < 16 * much; n++)
        {
            Vector3 at = _focus + new Vector3(_plumes.Any(-half, half), 0, _plumes.Any(-half, half) * 0.7f);
            float bed = BedAt(at.X, at.Z);
            if (bed < WaterLevel - 0.2f) _effects.Tear(at with { Y = WaterLevel }, Vector3.Up * 0.2f, true);
            else _plumes.Puff(Plumes.Of.Smoke, at with { Y = bed + 0.3f }, Vector3.Up * _plumes.Any(2, 5), 0.8f, 1.6f, _plumes.Any(0.7f, 1.2f), new Color(0.50f, 0.43f, 0.33f, 0.45f), 0, far / 340 + _plumes.Any(0, 0.12f));
        }
        for (int i = 0; i < Now.Count; i++)
            if (Now.Alive[i] && Now.Kind[i] is Mover.Foot or Mover.Land or Mover.Hover && Now.Within[i] < 0 && (Now.Place[i] - _focus) with { Y = 0 } is var away && away.LengthSquared() < half * half * 1.5f) _units.Passes(i, foot, 0.22f * much);
    }

    /// <summary>In every picture of one that is awake: water runs off the legs that were in the sea, and a little sand trickles out of the joints of one that walks on land.</summary>
    private void RunsOff(GiantView giant, bool slender, float level, float delta)
    {
        if (delta <= 0) return;
        int i = giant.Slot;
        bool stands = false;
        for (int n = 0; n < giant.Feet.Length && !stands; n++) stands = n != giant.LostLeg && giant.Feet[n].To.Y < level - 1;
        if (stands) _soaked[i] = _clock + 14;
        float wet = _soaked.TryGetValue(i, out double until) ? Mathf.Clamp((float)(until - _clock) / 14, 0, 1) : 0;
        if (wet <= 0 || (Now.Place[i] - _focus).Length() > 330) return;
        for (_runs += delta * 46 * wet; _runs > 1; _runs--)
        {
            int leg = (int)(_plumes.Any(0, 1) * giant.Feet.Length) % giant.Feet.Length;
            if (leg == giant.LostLeg) continue;
            // From a leg in the air it pours, from one that stands it only runs down.
            Vector3 foot = Giants.FootOf(i, leg), hip = Giants.PlaceOn(i, Vector3.Zero);
            bool up = foot.Y > giant.Feet[leg].To.Y + 1;
            if (!up && _plumes.Any(0, 1) < 0.6f) continue;
            Vector3 at = foot.Lerp(hip, _plumes.Any(0.06f, up ? 0.5f : 0.35f)) + new Vector3(_plumes.Any(-2, 2), 1, _plumes.Any(-2, 2)) * (slender ? 0.7f : 1.2f);
            if (at.Y < level + 0.5f) continue;
            _plumes.Puff(Plumes.Of.Spray, at, Vector3.Down * _plumes.Any(3, 6), (up ? 1.0f : 0.6f) * (slender ? 0.8f : 1.1f), 0.7f, _plumes.Any(0.7f, 1.1f), Runoff, -9, brake: 0.2f);
            _plumes.Chip(at, new Vector3(_plumes.Any(-1, 1), _plumes.Any(-4, -1), _plumes.Any(-1, 1)), Vector3.One * _plumes.Any(0.14f, 0.32f), Plumes.Foam, Plumes.Drop, 0, 0.6f);
        }
    }
}
