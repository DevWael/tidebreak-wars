using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Machines on four legs: a foot that carries holds the ground, and the knee bends over it. How they look is worked out in unit.gdshader; here is only where each is
// in its step. docs/motion-two.md
public partial class UnitModels
{
    private struct Walk
    {
        public Vector3 Place;
        public float Heading, Goes, Turns, Shifts;
        public double Seen, Next;
    }

    private readonly Walk[] _walks = new Walk[Snapshot.Capacity];
    private const float Carries = 0.6f; // the part of a step in which a foot stands
    public static bool Walks(UnitType type) => _models.TryGetValue(type.Model, out int m) && Models[m].Strides;
    /// <summary>A foot comes down: where, and how large it is.</summary>
    public Action<Vector3, float>? Treads { get; set; }

    /// <summary>Its step follows its way, so that no foot slides, whether it goes ahead or turns on the spot.</summary>
    private void Stride(int unit, Model model, Vector3 place, float heading)
    {
        ref Walk it = ref _walks[unit];
        Vector3 went = place - it.Place;
        float turned = Mathf.AngleDifference(it.Heading, heading), dt = _delta;
        bool other = _clock - it.Seen > Lately || went.LengthSquared() > 64;
        (it.Place, it.Heading, it.Seen) = (place, heading, _clock);
        if (other) { (it.Goes, it.Turns, it.Shifts, it.Next) = (0, 0, 0, _clock + 0.5 + unit * 0.37 % 2); _spin[unit] = 0; return; }
        if (dt <= 0) return;
        float ahead = went.X * Mathf.Sin(heading) + went.Z * Mathf.Cos(heading), size = model.Scale, reach = new Vector2(model.Ankle.X, model.Ankle.Z).Length() * size;
        float way = ahead, round = turned * reach, all = Math.Abs(way) + Math.Abs(round), before = _spin[unit] / Mathf.Tau;
        bool walks = all / dt > 0.25f;
        // Short steps when it is slow, long ones in a hurry.
        float soon = 1 - Mathf.Exp(-7 * dt), much = walks ? Math.Clamp(all / dt / 4, 0.45f, 1) : 0;
        it.Goes = Mathf.Lerp(it.Goes, walks ? way / Math.Max(all, 0.0001f) * much : 0, soon);
        it.Turns = Mathf.Lerp(it.Turns, walks ? round / Math.Max(all, 0.0001f) * much : 0, soon);
        if (walks || Math.Abs(it.Goes) + Math.Abs(it.Turns) > 0.1f)
        {
            float whole = 2 * model.Steps * size * Math.Max(0.45f, much) / Carries;
            _spin[unit] = Mathf.PosMod(_spin[unit] + (way < -0.4f * all ? -1 : 1) * Math.Max(all, walks ? 0 : 1.5f * dt) / whole * Mathf.Tau, Mathf.Tau);
            (it.Shifts, it.Next) = (0, _clock + 0.9);
            float now = _spin[unit] / Mathf.Tau;
            if (Treads == null || !_edges.See(place, model.Long)) return;
            // Two feet across from each other come down together.
            for (int pair = 0; pair < 2; pair++)
                if (pair == 0 ? Math.Abs(now - before) > 0.5f : Math.Abs(now - before) < 0.5f && now >= 0.5f != before >= 0.5f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * model.Ankle.X, z = (pair == 0 ? side : -side) * model.Ankle.Z + model.Steps * it.Goes;
                        Treads(_pose[unit] * (new Vector3(x, 0, z) * size), size);
                    }
            return;
        }
        (it.Goes, it.Turns) = (0, 0);
        // At rest it puts one foot down anew from time to time. Which one it is stands in the same number.
        if (it.Shifts > 0)
        {
            it.Shifts = Math.Max(0, it.Shifts - dt / 0.9f);
            int leg = (int)(it.Next * 7) % 4;
            _spin[unit] = it.Shifts > 0 ? (leg + 1 - it.Shifts) * Mathf.Tau / 4 : 0;
            if (it.Shifts <= 0) { Treads?.Invoke(_pose[unit] * (new Vector3(leg % 2 == 0 ? model.Ankle.X : -model.Ankle.X, 0, leg < 2 ? model.Ankle.Z : -model.Ankle.Z) * size), size * 0.7f); it.Next = _clock + 2.2 + 2.6 * Random.Shared.NextDouble(); }
        }
        else if (_clock > it.Next) it.Shifts = 1;
        else _spin[unit] = 0;
    }

    /// <summary>Its step as unit.gdshader reads it: where it is in it, plus 10 for each eighth of how far it goes ahead, plus 90 for each half of how far it turns.</summary>
    private float GaitOf(int unit)
    {
        ref Walk it = ref _walks[unit];
        int goes = (int)MathF.Round(Math.Abs(it.Goes) * 8), turns = (int)MathF.Round(Math.Clamp(it.Turns * 2, -2, 2));
        return Math.Min(_spin[unit], 6.28f) + 10 * (Math.Min(goes, 8) + 9 * (turns < 0 ? turns + 5 : turns));
    }

    /// <summary>What stands on legs is never quite still: it shifts its weight from one to the next, and the feet stay where they are.</summary>
    private void Shifts(int unit)
    {
        float t = (float)(_clock % 1000) + unit * 1.7f;
        _drawn.Roll += 0.020f * Mathf.Sin(t * 0.83f);
        _drawn.Pitch += 0.014f * Mathf.Sin(t * 0.61f + 1);
        _drawn.Heave += 0.05f * Mathf.Sin(t * 1.15f);
    }
}
