using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A wheel of a model, in m from its middle, for the side with x above 0. The other side has the same.</summary>
/// <param name="Steers">How far it turns to the side in a curve: 1 for those in front, 0 for those that only roll.</param>
public readonly record struct Wheel(float X, float Y, float Z, float Radius, float Steers);

/// <param name="Wide">How far the wheels or belts are from the middle.</param>
/// <param name="Belts">It runs on tracks.</param>
public sealed record Rolls(float Wide, bool Belts, Wheel[] Wheels);

// What drives is heavy: the body sits on springs over its wheels, and each of them, each belt, aerial and turret moves by itself. The rules know
// nothing of it: the unit is where they say, only its picture leans. How it works: docs/weight.md.
public partial class UnitModels
{
    /// <summary>What the springs of one unit do now. Angles in radians: Pitch is the nose down, Roll the top to the left. Whip and Shove are to the side and ahead, in m.</summary>
    private struct Heft
    {
        public Vector3 Place, Up;           // in the last picture
        public float Heading, Climbs;
        public float Speed, Slow, Turn;     // m/s ahead, the same a moment later, and radians in a second
        public float Pitch, PitchPace, Roll, RollPace, Heave, HeavePace;
        public Vector2 Whip, WhipPace, Shove, ShovePace;
        public float Left, Right, Steer;    // how far each side has rolled, in m, and how the front wheels stand
        public float Asleep;                // of what has rotors: 1 when they stand still
        public bool Rests, Long, Calm;
        public (float Pitch, float Roll, float Heave, float Side, float Ahead) Drawn;
        public float Skirt;                 // of what glides: 0 it lies on its skirt, 1 it is full of air
        public float Bend;                  // how much higher the ground is at both ends than in the middle, in m
        public int Model;
        public double Seen;
    }

    /// <summary>What does not change of a model: how fast it rocks, how soft it is, how much of that dies away, and what it rolls on. Large is less than 1 for a long one, which leans less.</summary>
    private sealed record Springs(float Beat, float Soft, float Damp, bool Glides, bool Hangs, float Large, float Half, float Wide, float Gives, Rolls? Rolls);

    private readonly Springs?[] _springs = new Springs?[Models.Length];
    private const int Many = 260;           // vehicles: with more of them each is worked out in every second picture, except from near
    private int _riding, _rode, _picture;
    private float _bend; // of the unit that is drawn now
    /// <summary>How high the ground is at a place. Without it all ground is flat.</summary>
    public Func<float, float, float>? Ground { get; set; }
    private float _soon, _slowly, _steers; // how far something follows in this picture: they are the same for all

    private Springs SpringsOf(UnitType type, Model model)
    {
        int m = ModelOf(type);
        if (_springs[m] is { } known) return known;
        Rolls? rolls = _rolls.GetValueOrDefault(type.Model);
        bool glides = type.Mover == Mover.Hover && rolls is not { Wheels.Length: > 0 } && !model.Strides;
        // Whoever is high and short is soft, a flat tank is stiff.
        // And what is heavy is slow in all of it, a scout is quick.
        float beat = Beat(model) * (glides ? 0.7f : Math.Clamp(1.22f - type.Health / 5200f, 0.74f, 1.16f));
        return _springs[m] = new Springs(beat, Math.Clamp(2.2f * model.High / model.Long, 0.75f, 1.5f), 2 * beat * (glides ? 0.30f : rolls is { Belts: true } ? 0.25f : 0.21f), glides, model.File == "magnet-crane", Math.Clamp(9.5f / model.Long, 0.42f, 1.1f), HalfOf(rolls) * model.Scale, (rolls?.Wide ?? 1) * model.Scale, rolls is not { Belts: false, Wheels.Length: > 0 } ? 0.40f : Math.Clamp(0.55f * rolls.Wheels.Max(w => w.Radius) * model.Scale, 0.2f, 0.4f), rolls); // no text
    }

    /// <summary>How far the last wheel is from the middle.</summary>
    private static float HalfOf(Rolls? rolls) => rolls is { Wheels.Length: > 0 } ? rolls.Wheels.Max(w => Math.Abs(w.Z)) : 1;

    private const float Round = 32;         // m: after this way every wheel stands as at the beginning, so that a few numbers are enough to tell it
    private const float WeightEnds = 420;   // m from the eye: farther away nobody sees a body lean
    private const float Pivot = 0.5f;       // m: the body leans around a line at the axles. Under the ground, and the fenders go aside from their wheels
    private readonly Heft[] _heft = new Heft[Snapshot.Capacity];
    private readonly float[] _turretPace = new float[Snapshot.Capacity];
    private readonly double[] _hurries = new double[Snapshot.Capacity];
    private readonly bool _tells = RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility"; // there the numbers of a unit are too short for more than one thing. Then wheels lean with the body
    /// <summary>Off for pictures of how it was before.</summary>
    public static bool Weighs { get; set; } = !OS.GetCmdlineUserArgs().Contains("--stiff");

    /// <summary>Which moving part a corner belongs to for whoever breaks a model: wheels and belts to the hull, an aerial to what it stands on. The numbers are those of tools/blender/rolls.py and limbs.py.</summary>
    public static int PartOf(float told) => told > 129.5f ? told is > 139.5f and < 149.5f ? 1 : 0 : told < 19.5f ? Mathf.FloorToInt(told + 0.5f) : told < 79.5f || told is > 109.5f and < 119.5f ? 0 : 1;

    /// <summary>Who was not drawn for longer than this, in s of the match, begins anew. A picture is longer when the match runs faster.</summary>
    private float Lately => Math.Max(0.3f, _delta * 2.5f);

    private void TellRolls(string file, float scale, ShaderMaterial paint)
    {
        paint.SetShaderParameter("size", scale);
        paint.SetShaderParameter("pivot", Pivot);
        if (!_rolls.TryGetValue(file, out Rolls? rolls)) return;
        var wheels = new Vector4[24];
        var steers = new float[24];
        for (int n = 0; n < rolls.Wheels.Length; n++)
        {
            Wheel wheel = rolls.Wheels[n];
            // Whole turns in one round of the way: it slips by a few percent at most.
            (wheels[n], steers[n]) = (new Vector4(wheel.X, wheel.Y, wheel.Z, Mathf.Round(Round / (Mathf.Tau * wheel.Radius * scale))), wheel.Steers);
        }
        paint.SetShaderParameter("wheels", wheels);
        paint.SetShaderParameter("steers", steers);
        paint.SetShaderParameter("round_way", Round);
        paint.SetShaderParameter("half_way", HalfOf(rolls));
    }

    /// <summary>A turret begins slowly and ends slowly. After a shot it hurries, so that the barrel is where the shot left.</summary>
    private void TurnTurret(int unit, Model model, float wanted, bool aims)
    {
        if (!Weighs)
        {
            _turret[unit] = Mathf.Wrap(Mathf.RotateToward(_turret[unit], wanted, (aims ? 3.5f : 1.2f) * _delta), -Mathf.Pi, Mathf.Pi);
            return;
        }
        if (_delta <= 0) return;
        if (_clock < _hurries[unit])
        {
            // It is nearly there, and swings a little too far.
            _turretPace[unit] = Math.Clamp(Mathf.AngleDifference(_turret[unit], wanted) * 3, -1.5f, 1.5f);
            _turret[unit] = Mathf.Wrap(Mathf.LerpAngle(_turret[unit], wanted, 1 - Mathf.Exp(-22 * _delta)), -Mathf.Pi, Mathf.Pi);
            return;
        }
        bool looks = !aims && _looks[unit] != 0;
        float most = aims ? 3.5f : looks ? 0.45f : 1.2f, push = (aims ? 11f : looks ? 0.8f : 3) * Math.Clamp(9 / model.Long, 0.5f, 1.4f);
        Swing(ref _turret[unit], ref _turretPace[unit], wanted, most, push, _delta);
    }

    /// <summary>Something heavy turns to an angle: it begins slowly, and brakes in time.</summary>
    /// <param name="most">Radians in a second.</param>
    /// <param name="push">How fast it gets faster.</param>
    public static void Swing(ref float at, ref float pace, float wanted, float most, float push, float delta)
    {
        // In short steps: at a high speed of the game a picture is a quarter of a second, and it would swing for ever.
        for (float rest = Math.Min(delta, 1); rest > 1e-5f; rest -= 0.03f)
        {
            float dt = Math.Min(rest, 0.03f);
            float left = Mathf.AngleDifference(at, wanted), goes = Mathf.Sign(left) * Math.Min(most, Mathf.Sqrt(1.6f * push * Math.Abs(left)));
            pace = Mathf.MoveToward(pace, goes, push * dt);
            float step = pace * dt;
            if (Math.Abs(left) < 0.004f && Math.Abs(pace) < 0.3f || Math.Abs(step) > Math.Abs(left) && step * left > 0 && Math.Abs(pace) < push * 0.06f) (step, pace) = (left, 0);
            at = Mathf.Wrap(at + step, -Mathf.Pi, Mathf.Pi);
        }
    }

    /// <summary>Who is nearly gone stands crooked: a wheel or a track is broken. In radians.</summary>
    private readonly float[] _lists = new float[Snapshot.Capacity];

    /// <summary>What a shot or a hit does to a body: it goes into its springs, and the whole unit gives way a little.</summary>
    /// <param name="way">Where it is pushed, in the world.</param>
    /// <param name="strong">How far it leans, in radians.</param>
    public void Push(int unit, UnitType type, Vector3 way, float strong)
    {
        if (strong > 0 && Find(type, out int m)) Push(unit, m, way, strong);
    }

    private void Push(int unit, int m, Vector3 way, float strong)
    {
        if (!Weighs || Models[m].Style != "") return;
        ref Heft it = ref _heft[unit];
        if (_clock - it.Seen > Lately) return;
        float to = Mathf.Atan2(way.X, way.Z) - it.Heading, beat = Beat(Models[m]);
        it.Calm = false;
        it.PitchPace += Mathf.Cos(to) * strong * beat * 1.35f;
        it.RollPace -= Mathf.Sin(to) * strong * beat * 1.2f;
        it.HeavePace -= strong * 2.2f;
        it.ShovePace += new Vector2(Mathf.Sin(to), Mathf.Cos(to)) * strong * 48;
        it.WhipPace -= new Vector2(Mathf.Sin(to), Mathf.Cos(to)) * strong * 60;
        // A volley of many may not turn it over.
        (it.PitchPace, it.RollPace, it.ShovePace, it.WhipPace) = (Math.Clamp(it.PitchPace, -1.1f, 1.1f), Math.Clamp(it.RollPace, -1.1f, 1.1f), it.ShovePace.LimitLength(5), it.WhipPace.LimitLength(7));
    }

    /// <summary>Its own shot throws it back: a long gun on a light truck most.</summary>
    private void Recoils(int unit, UnitType type, Vector3 target)
    {
        if (type.Guns.FirstOrDefault() is not { } gun || gun.Flight is Flight.Beam or Flight.Flame or Flight.Lightning or Flight.Drone or Flight.Instant) return;
        Push(unit, type, _pose[unit].Origin - target, Math.Clamp(0.58f * gun.Damage * Math.Min(4, gun.Volley) / Math.Max(1, type.Health), 0.008f, 0.095f));
    }

    /// <summary>It is hit: it gives way to where the shot was going.</summary>
    public void Struck(int unit, UnitType type, Vector3 way, float damage)
    {
        float strong = 2.3f * damage / Math.Max(1, type.Health);
        if (strong > 0.008f && way != Vector3.Zero) Push(unit, type, way, Math.Min(strong, 0.17f));
    }

    /// <summary>Something went up near by: everybody around it is pushed away.</summary>
    private void Shake(Vector3 place, float size)
    {
        float far = 7 + 9 * size;
        for (int unit = 0; unit < _heft.Length; unit++)
        {
            if (_clock - _heft[unit].Seen > Lately || _heft[unit].Model < 0) continue;
            Vector3 way = (_heft[unit].Place - place) with { Y = 0 };
            float off = way.Length();
            if (off > 0.5f && off < far) Push(unit, _heft[unit].Model, way, Math.Min(0.075f, 0.07f * size) * (1 - off / far) * Math.Clamp(9 / Models[_heft[unit].Model].Long, 0.4f, 1.3f));
        }
    }

    /// <summary>How fast a unit drives, in m/s, how hard it starts, brakes or turns, from 0 to 1, and how fast it turns to the left, in radians in a second.</summary>
    public (float Speed, float Jerks, float Turn) DrivesHow(int unit)
    {
        ref Heft it = ref _heft[unit];
        return (Math.Abs(it.Speed), Math.Clamp(Math.Abs(it.Speed - it.Slow) / 7 + Math.Abs(it.Turn) * 0.28f, 0, 1), it.Turn);
    }

    /// <summary>It stands on its legs with its engine off: the rotors run down, and up again before it leaves.</summary>
    /// <param name="long_">It has many engines, and they start one after the other.</param>
    public void Rests(int unit, bool rests, bool long_ = false) => (_heft[unit].Rests, _heft[unit].Long) = (rests, long_);

    private float Awake(int unit)
    {
        ref Heft it = ref _heft[unit];
        if (!Weighs || !it.Rests && it.Asleep <= 0) return 1;
        it.Asleep = Mathf.MoveToward(it.Asleep, it.Rests ? 1 : 0, _delta / (it.Rests ? 3.2f : it.Long ? 3.6f : 1.1f));
        return (1 - it.Asleep) * (1 - it.Asleep);
    }

    /// <summary>How fast it rocks: a small one quickly, a land battleship slowly. In radians in a second.</summary>
    private static float Beat(Model model) => Mathf.Tau * Math.Clamp(1.35f * Mathf.Sqrt(8.5f / model.Long), 0.75f, 1.7f);

    /// <summary>How a unit on wheels, tracks or air stands on its springs now. Call it once for each in every picture.</summary>
    /// <param name="turn">How the ground lets it stand.</param>
    /// <returns>Where the body is. Wheels and belts stay on the ground: the shader is told by <see cref="Told"/> how to put them back.</returns>
    private Transform3D Ride(int unit, UnitType type, Model model, Vector3 place, Basis turn, float heading, float burnt)
    {
        ref Heft it = ref _heft[unit];
        _riding++;
        Vector3 went = place - it.Place;
        float away = place.DistanceTo(_eye), dt = _delta;
        if (_rode > Many && away > 120)
        {
            if ((unit + _picture) % 2 == 0 && _clock - it.Seen < Lately && went.LengthSquared() < 64) { (_drawn, _bend) = ((it.Drawn.Pitch, it.Drawn.Roll, it.Drawn.Heave), it.Bend); return Leaning(turn, place, it.Drawn.Side, it.Drawn.Ahead); }
            dt = _delta * 2;
        }
        Vector3 up = turn.Y;
        if (_clock - it.Seen > Lately || went.LengthSquared() > 64) it = new Heft { Model = ModelOf(type), Up = up, Heading = heading, Left = unit * 7 % Round, Right = unit * 7 % Round };
        else if (!_edges.See(place, model.Long + 6))
        {
            // Nobody looks: it only remembers how fast it is, so that it comes into view as it should be.
            float pace = dt > 0 ? new Vector2(went.X, went.Z).Length() / dt : it.Speed;
            it = new Heft { Model = it.Model, Up = up, Heading = heading, Speed = pace, Slow = pace, Left = it.Left, Right = it.Right, Skirt = pace > 0.5f ? 1 : it.Skirt };
        }
        else if (went == Vector3.Zero && it.Calm && heading == it.Heading && up == it.Up)
        {
            // It stands, and nothing moves on it any more: most of an army does.
            it.Seen = _clock;
            (_drawn, _bend) = (default, it.Bend);
            it.Drawn = default;
            return new Transform3D(turn, place);
        }
        else if (dt > 0)
        {
            Springs own = SpringsOf(type, model);
            Rolls? rolls = own.Rolls;
            (bool glides, float soft, float beat, float damp) = (own.Glides, own.Soft, own.Beat, own.Damp);
            Vector3 ahead = new(Mathf.Sin(heading), 0, Mathf.Cos(heading));
            float quick = _soon;
            float before = it.Speed, drives = went.X * ahead.X + went.Z * ahead.Z;
            it.Speed = Mathf.Lerp(it.Speed, drives / dt, quick);
            it.Slow = Mathf.Lerp(it.Slow, it.Speed, _slowly);
            it.Turn = Mathf.Lerp(it.Turn, Mathf.AngleDifference(it.Heading, heading) / dt, quick);
            float inner = Mathf.AngleDifference(it.Heading, heading) * (rolls?.Wide ?? 0) * model.Scale;
            it.Left = Mathf.PosMod(it.Left + drives - inner, Round);    // the side with x above 0
            it.Right = Mathf.PosMod(it.Right + drives + inner, Round);
            if (rolls is { Belts: false })
            {
                float curve = Math.Abs(it.Speed) < 0.4f ? Math.Clamp(it.Turn, -0.5f, 0.5f) : Mathf.Atan(it.Turn * model.Long * 0.45f / Math.Max(1.5f, Math.Abs(it.Speed)));
                it.Steer = Mathf.Lerp(it.Steer, Math.Clamp(curve, -0.6f, 0.6f), _steers);
            }
            float full = Math.Max(3, type.Speed * Tide.TicksPerSecond / 1000f), pushed = (it.Speed - it.Slow) / full, leans = Math.Clamp(it.Turn * it.Speed / 7, -1.3f, 1.3f);
            float pitch = -(glides ? 0.34f : rolls is { Belts: true } ? 0.38f : 0.31f) * soft * own.Large * pushed - (glides ? 0.035f * Math.Clamp(it.Speed / full, 0, 1) : 0), roll = (glides ? -0.17f : 0.30f * soft * own.Large) * leans;
            float sinks = glides ? SkirtOf(ref it, dt) : 0.11f * Math.Min(1, Math.Abs(pushed)); // it digs in when it pulls away, and when it brakes
            // On rough ground it is never quite still while it drives.
            float runs = Math.Clamp(Math.Abs(it.Speed) / 6, 0, 1), way = it.Left * Mathf.Tau * 4 / Round;
            if (!glides && runs > 0.02f && away < 140)
            {
                pitch += runs * 0.006f * (Mathf.Sin(way * 1.0f + unit) + 0.7f * Mathf.Sin(way * 1.75f + unit * 2.3f));
                roll += runs * 0.007f * (Mathf.Sin(way * 1.25f + unit * 1.7f) + 0.6f * Mathf.Sin(way * 2 + unit));
            }
            // The ground lifts the wheels first and the body a moment later.
            float nose = (up - it.Up).Dot(ahead), side = (up - it.Up).Dot(new Vector3(ahead.Z, 0, -ahead.X));
            it.Pitch -= Math.Clamp(nose, -0.05f, 0.05f) * 0.55f;
            it.Roll += Math.Clamp(side, -0.05f, 0.05f) * 0.55f;
            float climbs = Mathf.Lerp(it.Climbs, went.Y / dt, quick);
            it.HeavePace -= Math.Clamp((climbs - it.Climbs) * 0.4f, -0.5f, 0.5f);
            it.Climbs = climbs;
            var pull = new Vector2(it.Turn * it.Speed * dt * 0.5f, it.Speed - before);
            it.WhipPace -= pull * 0.9f + new Vector2(it.RollPace, -it.PitchPace) * -1.2f * dt * beat;
            if (glides) it.ShovePace += Coasts(pull, it.Speed, full, dt);
            bool hangs = own.Hangs;
            float sways = hangs ? 2.6f : 12, dies = hangs ? 0.7f : 2.6f;
            Vector2 rests = hangs ? Vector2.Zero : new Vector2(0.03f * Mathf.Sin((float)_clock * 1.9f + unit), -0.022f * it.Speed);
            for (float left = Math.Min(dt, 0.5f); left > 1e-5f; left -= 0.017f)
            {
                float step = Math.Min(left, 0.017f);
                it.PitchPace -= ((it.Pitch - pitch) * beat * beat + it.PitchPace * damp) * step;
                it.Pitch += it.PitchPace * step;
                it.RollPace -= ((it.Roll - roll - _lists[unit]) * beat * beat + it.RollPace * damp) * step;
                it.Roll += it.RollPace * step;
                it.HeavePace -= ((it.Heave + sinks) * beat * beat * 1.6f + it.HeavePace * damp * 1.2f) * step;
                it.Heave += it.HeavePace * step;
                it.ShovePace -= (glides ? it.Shove * 11 + it.ShovePace * 2.9f : it.Shove * 95 + it.ShovePace * 13) * step;
                it.Shove += it.ShovePace * step;
                it.WhipPace -= ((it.Whip - rests) * sways * sways + it.WhipPace * dies) * step;
                it.Whip += it.WhipPace * step;
            }
            it.Whip = it.Whip.LimitLength(0.48f);
            if (rolls is { Wheels.Length: > 0 } && Ground != null && away < 260)
            {
                // Over a crest the first and the last wheel hang down, and in a hollow they are pushed up.
                Vector3 end = turn.Z * own.Half, front = place + end, back = place - end;
                float bend = Math.Clamp((Ground(front.X, front.Z) - front.Y + Ground(back.X, back.Z) - back.Y) / 2, -0.30f, 0.09f); // up there is the mudguard
                it.Bend = Mathf.Lerp(it.Bend, bend, _soon);
            }
            // An aerial sways a little for ever, but that is only seen from near.
            it.Calm = away > 45 && !model.Strides && Math.Abs(it.Speed) + Math.Abs(it.Turn) + Math.Abs(it.Pitch) + Math.Abs(it.Roll) + Math.Abs(it.Heave) + Math.Abs(it.PitchPace) + Math.Abs(it.RollPace) + Math.Abs(it.HeavePace) + it.Shove.LengthSquared() < 0.003f && Math.Abs(it.Steer) < 0.6f;
        }
        (it.Place, it.Up, it.Heading, it.Seen) = (place, up, heading, _clock);
        // From the usual height it is drawn stronger, or nobody would see it, and at the end it fades out.
        float seen = Mathf.SmoothStep(WeightEnds, WeightEnds * 0.75f, away) * (1 + 1.1f * Mathf.SmoothStep(40, 190, away));
        if (seen <= 0) { it.Pitch = it.Roll = it.Heave = 0; _drawn = default; _bend = 0; it.Drawn = default; return new Transform3D(turn, place); }
        bool floats = _springs[it.Model] is { Glides: true };
        float most = Math.Min(floats ? 0.26f : 0.2f, (floats ? 0.15f : 0.095f) * seen); // farther, and the belts would come through the fenders. From far away nobody sees that
        (_drawn.Pitch, _drawn.Roll, _drawn.Heave) = (Math.Clamp(it.Pitch * seen, -most, most), Math.Clamp(it.Roll * seen, -1.35f * most, 1.35f * most), Math.Clamp(it.Heave * seen, floats ? -0.24f : -0.10f, 0.12f));
        // No corner rises farther than its wheel can hang down. A long one leans less for that, and from far away nobody sees the gap.
        if (away < 190 && (_drawn.Pitch != 0 || _drawn.Roll != 0) && _springs[it.Model] is { Glides: false } holds)
        {
            float rises = Math.Abs(_drawn.Pitch) * holds.Half + Math.Abs(_drawn.Roll) * holds.Wide, gives = holds.Gives * Mathf.Lerp(1, 2, Mathf.SmoothStep(60, 190, away));
            if (rises > gives) (_drawn.Pitch, _drawn.Roll) = (_drawn.Pitch * gives / rises, _drawn.Roll * gives / rises);
        }
        _bend = it.Bend;
        Trembles(unit);
        if (model.Strides) Shifts(unit);
        float push = Math.Min(seen, 1.5f);
        it.Drawn = (_drawn.Pitch, _drawn.Roll, _drawn.Heave, it.Shove.X * push, it.Shove.Y * push);
        return Leaning(turn, place, it.Drawn.Side, it.Drawn.Ahead);
    }

    private Transform3D Leaning(Basis turn, Vector3 place, float aside, float ahead)
    {
        // First to the side, then ahead. The angles are small, so the first two terms are exact enough.
        float sp = _drawn.Pitch * (1 - _drawn.Pitch * _drawn.Pitch / 6), cp = 1 - _drawn.Pitch * _drawn.Pitch / 2, sr = _drawn.Roll * (1 - _drawn.Roll * _drawn.Roll / 6), cr = 1 - _drawn.Roll * _drawn.Roll / 2;
        var lean = new Basis(new Vector3(cr, cp * sr, sp * sr), new Vector3(-sr, cp * cr, sp * cr), new Vector3(0, -sp, cp));
        return new Transform3D(turn * lean, place + turn * (new Vector3(aside, Pivot + _drawn.Heave, ahead) - lean.Y * Pivot));
    }

    private (float Pitch, float Roll, float Heave) _drawn; // of the unit that is drawn now

    /// <summary>What the shader is told of wheels, belts and aerials. It lies in the same eight numbers as the colour and the moving parts: each of them holds
    /// a whole number twice over what it held before. See the head of unit.gdshader.</summary>
    private (Color Colour, Color Pose) Told(int unit, Color colour, Color pose)
    {
        if (!_tells) return (colour, pose);
        ref Heft it = ref _heft[unit];
        static int In(float value, float one, int room) => Mathf.PosMod((int)MathF.Round(value / one), room);
        static int Signed(float value, float one, int half) => Mathf.PosMod(Math.Clamp((int)MathF.Round(value / one), -half + 1, half - 1), half * 2);
        colour.R += 2 * In(it.Left, Round / 4096, 4096);
        colour.G += 2 * In(it.Right, Round / 4096, 4096);
        colour.B += 2 * (Signed(it.Whip.X, 0.0156f, 32) + 64 * Signed(it.Whip.Y, 0.0078f, 64));
        int slot = unit + 1; // which one it is, for what it remembers: UnitModels.Alive.cs
        colour.A += 32 * (Signed(_drawn.Heave, 0.001f, 128) + 256 * Signed(it.Steer, 0.0125f, 64) + 32768 * (slot % 16));
        pose.R += 8 * (slot / 16);
        pose.G += 2 * Signed(_drawn.Roll, 0.0004f, 512);
        pose.A += 2 * (Signed(_drawn.Pitch, 0.0004f, 512) + 1024 * Signed(_bend, 0.03f, 16));
        return (colour, pose);
    }
}
