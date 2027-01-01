using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// What turns on a building starts and stops like something heavy, a gun shakes the house under it, and lights flicker before they go out: docs/weight.md.
public partial class BuildingModels
{
    private struct Bulk
    {
        public float TurretPace, Turns, Pace, Swing;    // the turret, the dish or fan, and the crane
        public Vector2 Tilt, TiltPace;                  // around x and z, in radians
        public double Seen;
        public double Went;                             // when its power went
        public double Worked;                           // when it made something last
        public bool Asleep;
        public float Load;                              // how far its great weapon is loaded
        public float Before;                            // where its clock was in the last picture
        public float Sag;                               // 1 when it hangs down for want of power
    }

    private readonly Bulk[] _bulk = new Bulk[Snapshot.Capacity];
    private readonly float[] _wants = new float[Snapshot.Capacity];

    /// <summary>How far its great weapon is loaded, for the eye: BuildingLife.cs. Say it before the building is drawn.</summary>
    public void Load(int slot, float part) => _wants[slot] = part;
    public float LoadOf(int slot) => _bulk[slot].Load;
    /// <summary>The clock of what moves on it, from 0 to a full round in radians: now, and in the last picture.</summary>
    public (float Now, float Before) ClockOf(int slot) => (_bulk[slot].Turns, _bulk[slot].Before);

    /// <summary>What its moving parts do in this picture. Call it once for each building.</summary>
    /// <param name="spins">The angle of what turns by itself.</param>
    /// <returns>How the whole leans, or nothing.</returns>
    private Basis? Heave(int slot, Model model, float wanted, bool aims, bool asleep, bool works, bool unpowered, out float spins)
    {
        ref Bulk it = ref _bulk[slot];
        bool isNew = it.Seen == 0 || _clock - it.Seen > Math.Max(0.5, _delta * 2.5);
        if (isNew) it = new Bulk { Asleep = asleep, Went = -9, Sag = unpowered ? 1 : 0, Load = _wants[slot] };
        else it.Load = Mathf.MoveToward(it.Load, _wants[slot], _delta * 0.25f); // after the strike it does not fall shut
        it.Seen = _clock + 1e-6;
        if (model.Moves is 0 or 4 && !asleep) UnitModels.Swing(ref _turret[slot], ref it.TurretPace, wanted, aims ? 3 : 0.6f, aims ? 9 : 1.5f, _delta);
        if (it.Asleep != asleep) (it.Asleep, it.Went) = (asleep, _clock);
        if (works) it.Worked = _clock;
        if (model.Swings)
        {
            // The crane goes to its work and back, and never jumps.
            float to = works ? 0.45f * Mathf.Sin((float)_clock * 0.35f + slot) : Mathf.Pi + (BuildingLife.Shows && !asleep ? 0.22f * Mathf.Sin((float)_clock * 0.17f + slot) : 0);
            if (isNew) it.Swing = to;
            UnitModels.Swing(ref it.Swing, ref it.Pace, to, 0.5f, 0.35f, _delta);
            spins = Mathf.PosMod(it.Swing, Mathf.Tau);
            it.Before = it.Turns = (float)(_clock % Mathf.Tau);
        }
        else
        {
            BuildingLife.Pace own = BuildingLife.PaceOf(model.File);
            if (it.Turns == 0) (it.Turns, it.Pace) = (0.01f + slot * 0.7f % Mathf.Tau, asleep ? 0 : Mathf.Lerp(own.Calm, own.Busy, it.Load));
            it.Before = it.Turns;
            // A great wheel needs seconds until it turns, and seconds until it stands.
            it.Pace = Mathf.MoveToward(it.Pace, asleep ? 0 : Mathf.Lerp(own.Calm, own.Busy, works ? 1 : it.Load), _delta * (asleep ? 0.28f : 0.45f));
            spins = it.Turns = Math.Max(1e-6f, Mathf.PosMod(it.Turns + it.Pace * _delta, Mathf.Tau));
        }
        if (it.Tilt == Vector2.Zero && it.TiltPace == Vector2.Zero) return null;
        for (float left = Math.Min(_delta, 0.1f); left > 1e-5f; left -= 0.017f)
        {
            float step = Math.Min(left, 0.017f);
            it.TiltPace -= (it.Tilt * 520 + it.TiltPace * 9) * step;
            it.Tilt += it.TiltPace * step;
        }
        if (it.Tilt.LengthSquared() + it.TiltPace.LengthSquared() * 0.002f < 1e-8f) it.Tilt = it.TiltPace = Vector2.Zero;
        return new Basis(Vector3.Right, it.Tilt.X) * new Basis(Vector3.Back, it.Tilt.Y);
    }

    /// <summary>A gun without power sinks slowly and swings once at the end. With power it rises quickly.</summary>
    private float Sag(int slot, bool unpowered)
    {
        ref Bulk it = ref _bulk[slot];
        it.Sag = _clock < 1 ? unpowered ? 1 : 0 : Mathf.MoveToward(it.Sag, unpowered ? 1 : 0, _delta / (unpowered ? 1.4f : 0.7f));
        return Mathf.SmoothStep(0, 1, it.Sag) + (unpowered ? 0.12f * Mathf.Sin(it.Sag * Mathf.Pi) * it.Sag : 0);
    }

    /// <summary>Whether somebody needs the gate of a building: LifeView.NeedsGate.</summary>
    public Func<int, bool>? Gates { get; set; }

    /// <summary>A gate stays open for a moment after the work, for what comes out.</summary>
    private bool LetsOut(int slot, bool works) => works || Gates?.Invoke(slot) == true || _bulk[slot].Worked > 0 && _clock - _bulk[slot].Worked < 3.5;

    /// <summary>Whether its lights are out. In the first second without power they come back once or twice.</summary>
    private bool IsDim(int slot, bool asleep)
    {
        double since = _clock - _bulk[slot].Went;
        return since is > 0.12 and < 0.2 or > 0.42 and < 0.62 && _clock > 2 ? !asleep : asleep;
    }

    /// <summary>It is pushed: by its own gun, or by what hits it. A large house hardly feels it.</summary>
    /// <param name="way">In the world.</param>
    /// <param name="strong">1 for a tank gun.</param>
    public void Push(int slot, UnitType type, Vector3 way, float strong)
    {
        if (!Has(type)) return;
        float small = Math.Clamp(10 / Models[_models[type.Model]].Long, 0.25f, 1.4f), to = Mathf.Atan2(way.X, way.Z) - _pose[slot].Basis.GetEuler().Y;
        ref Bulk it = ref _bulk[slot];
        it.TiltPace = (it.TiltPace + new Vector2(Mathf.Cos(to), -Mathf.Sin(to)) * strong * small * small * 0.42f).LimitLength(0.8f);
    }
}
