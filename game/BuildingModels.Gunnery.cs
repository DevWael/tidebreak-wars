using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// How each gun of a base looks round, comes up, fires and goes back to its rest: docs/strongholds.md. For the eye only: the rules know when a shot leaves, and it always leaves then.
public partial class BuildingModels
{
    /// <summary>How a gun moves. Each has a way of its own, so that one knows it by it.</summary>
    /// <param name="Y">The joint around which its barrel or its head tilts, in m of the model.</param>
    /// <param name="Part">From which part of the model on it tilts: see heads.py.</param>
    /// <param name="Built">How far up it looks in the file, in radians.</param>
    /// <param name="Rest">How far up it looks when nobody comes.</param>
    /// <param name="Turns">How fast it turns at most, in radians a second, and how quickly it gets there.</param>
    /// <param name="Lifts">How fast it comes up.</param>
    /// <param name="Back">How long the barrel needs to come forward again after a shot, in s.</param>
    /// <param name="Pairs">Its barrels fire one after the other.</param>
    /// <param name="Lobs">It shoots high over everything: the nearer, the steeper.</param>
    /// <param name="Over">How much higher than its target it looks when that is as far away as it can shoot: a shell falls on its way.</param>
    private sealed record Manner(float Y, float Z, int Part, float Built, float Rest, float Low, float High, float Turns, float Push, float Lifts, float Back = 0.6f, bool Pairs = false, bool Lobs = false, float Over = 0);

    private static readonly Dictionary<string, Manner> Manners = new()
    {
        // NATO: motors. They start quickly and stop without a swing.
        ["concord-sentinel"] = new(3.4f, 1.4f, 2, 0, -0.15f, -0.25f, 0.45f, 3.0f, 9, 0.9f, 0.9f, Over: 0.12f),
        ["concord-skyguard"] = new(3.55f, -0.35f, 2, 0.30f, 0.10f, 0.05f, 1.15f, 4.2f, 16, 1.6f, 0.5f),
        ["lens-tower"] = new(9.3f, 0.15f, 2, 0, 0.42f, -0.30f, 0.45f, 1.5f, 2.2f, 0.5f),
        ["pulse-array"] = new(5.4f, -0.1f, 2, 0, 0.45f, -0.10f, 0.45f, 1.9f, 3.4f, 0.6f),
        ["vanishing-gun"] = new(3.0f, 1.7f, 2, 0, -0.06f, -0.12f, 0.35f, 2.4f, 5, 0.8f, 1.3f, Over: 0.14f),
        ["iron-watch"] = new(3.7f, 1.6f, 2, 0, 0.30f, -0.15f, 0.55f, 2.2f, 6, 0.8f, 0.45f, Pairs: true),
        ["harpoon-pier"] = new(3.5f, 0.5f, 2, 0, 0.22f, -0.16f, 0.25f, 1.6f, 3, 0.5f),
        ["field-turret"] = new(1.68f, 0.7f, 2, 0, -0.10f, -0.15f, 0.35f, 3.6f, 14, 1.4f, 0.35f, Over: 0.12f),
        ["fort-gun"] = new(2.5f, 0, 2, 0, -0.09f, -0.10f, 0.35f, 1.3f, 2.4f, 0.42f, 1.4f, Over: 0.15f),
        // The Soviet Union: wheels and men. They need a while, and swing once at the end.
        ["ironward-pillbox"] = new(3.4f, 1.7f, 2, 0, -0.10f, -0.14f, 0.30f, 1.5f, 3.0f, 0.5f, 1.3f, Over: 0.14f),
        ["ironward-flak"] = new(9.1f, 0.9f, 2, 0, -0.04f, -0.05f, 1.25f, 2.6f, 7, 1.1f, 0.32f, Pairs: true),
        ["siege-mortar"] = new(1.7f, -0.3f, 2, 1.25f, 0.42f, 0.85f, 1.38f, 0.8f, 1.1f, 0.35f, 2.2f, Lobs: true),
        ["fire-gate"] = new(4.2f, 0, 2, 0, -0.06f, -0.20f, 0.20f, 2.8f, 10, 1.2f),
        ["winter-tower"] = new(9.2f, 0, 2, 0, 0.35f, -0.28f, 0.40f, 1.4f, 2.6f, 0.5f),
        ["firework-battery"] = new(1.1f, -1.2f, 1, 0, 0, 0.16f, 0.42f, 1.8f, 4, 0.5f, 0.3f, Over: 0.34f),
        ["pharos"] = new(16.7f, 0, 2, 0, 0.55f, -0.38f, 0.50f, 1.0f, 1.2f, 0.4f),
        ["tunnel-gun"] = new(5.7f, 3.1f, 2, 0, -0.08f, -0.14f, 0.28f, 1.6f, 3.2f, 0.5f, 1.2f, Over: 0.14f),
    };

    /// <summary>What a gun has before it.</summary>
    /// <param name="Way">The direction in the world.</param>
    /// <param name="Up">How far up, in radians.</param>
    /// <param name="Far">How far it is, compared with how far the gun reaches.</param>
    /// <param name="Reaches">It can be shot at. Otherwise the gun only follows it, and its barrel stays down: so one sees which guns count.</param>
    public readonly record struct Sight(float Way, float Up, float Far, bool Reaches);

    private struct Gunner
    {
        public Sight? Sees;
        public float Lift, Pace, Heat, Mans, Lean, Last, Up;   // how far up it is and how fast it goes; how hot; how many of its crew are at their places; how crooked it stands; where it looked last
        public double Saw, Looked;
        public Vector3 From;                                    // where the last hit came from, seen from it
        public int Shots, Volley;
        public float Gap;
    }

    private readonly Gunner[] _gunners = new Gunner[Snapshot.Capacity];

    /// <summary>What it looks at now, or nothing. Say it before the building is drawn.</summary>
    public void Look(int slot, Sight? sees) => _gunners[slot].Sees = sees;
    /// <summary>How hot its barrel is, 0 to 1.</summary>
    public float HeatOf(int slot) => _gunners[slot].Heat;
    /// <summary>How many shots it has fired: for the cases that lie beside it.</summary>
    public int ShotsOf(int slot) => _gunners[slot].Shots;
    /// <summary>Whether its crew is at the gun, 0 to 1.</summary>
    public float MannedOf(int slot) => _gunners[slot].Mans;
    /// <summary>How far up it looks now, in radians.</summary>
    public float LiftOf(int slot) => _gunners[slot].Lift;
    /// <summary>Whether it has a gun that comes up.</summary>
    public bool Aims(UnitType type) => Manners.ContainsKey(type.Model);
    /// <summary>Where its gun looks now, seen from the building.</summary>
    public float TurnOf(int slot) => _turret[slot];
    /// <summary>For the self-test: another building stands there now.</summary>
    internal void Forget(int slot) { _gunners[slot] = default; _gunners[slot].Looked = -99; _fired[slot] = -10; _turret[slot] = 0; }
    /// <summary>How high the joint of its barrel is, in m.</summary>
    public float JointOf(UnitType type) => Manners.TryGetValue(type.Model, out Manner? manner) ? manner.Y : 3;
    /// <summary>The end of its barrel, where it is now.</summary>
    public Vector3 MouthOf(int slot, UnitType type) => At(slot, type, 1);
    /// <summary>The other end, where the empty cases come out.</summary>
    public Vector3 BreechOf(int slot, UnitType type) => At(slot, type, 0);

    private Vector3 At(int slot, UnitType type, float along)
    {
        Model model = Models[_models[type.Model]];
        Vector3 end = model.Ring + model.Muzzle;
        if (MannerOf(model) is { } manner) end = Lifted(manner, _gunners[slot].Lift, new Vector3(end.X * along, Mathf.Lerp(manner.Y, end.Y, along), Mathf.Lerp(manner.Z - 0.6f, end.Z, along)));
        return _pose[slot] * (model.Ring + new Basis(Vector3.Up, _turret[slot]) * (end - model.Ring));
    }

    private static Manner? MannerOf(Model model) => Dressing.Shows ? Manners.GetValueOrDefault(model.File) : null;

    private static float Upwards(Manner manner, Sight sees) => manner.Lobs ? Mathf.Lerp(manner.High, manner.Low, Math.Clamp(sees.Far, 0, 1)) : Math.Clamp(sees.Up + manner.Over * Math.Min(1, sees.Far), manner.Low, manner.High);

    /// <summary>Where the gun wants to look, and how fast it goes there. First it turns, then the barrel comes up. After the fight it waits a moment, lets the barrel down and turns back.</summary>
    private (float Way, float Most, float Push) Mind(int slot, Manner manner, float heading, float rest, bool asleep)
    {
        ref Gunner it = ref _gunners[slot];
        float since = (float)(_clock - _fired[slot]);
        if (it.Looked == 0 || _clock - it.Looked > 1) it = it with { Lift = manner.Rest, Pace = 0, Mans = 0, Last = float.NaN, Saw = -99, Lean = -1, Shots = _clock - it.Looked > 20 ? 0 : it.Shots, Heat = 0 };
        it.Looked = _clock;
        float low = manner.Rest, way = rest, most = 0.6f, push = 1.5f;
        if (asleep) { it.Sees = null; it.Saw = -99; }
        if (it.Sees is { } sees)
        {
            (way, most, push) = (Mathf.Wrap(sees.Way - heading, -Mathf.Pi, Mathf.Pi), manner.Turns * (sees.Reaches ? 1 : 0.55f), manner.Push * (sees.Reaches ? 1 : 0.5f));
            if (sees.Reaches)
            {
                it.Saw = _clock;
                it.Up = Upwards(manner, sees);
                // Last of all the barrel: as long as the gun still turns it hangs.
                if (since < 1.5f || Math.Abs(Mathf.AngleDifference(_turret[slot], way)) < 0.30f) low = it.Up; else low = Math.Min(it.Lift, it.Up);
            }
            (it.Last, it.Saw) = (way, sees.Reaches ? _clock : it.Saw);
        }
        else if (_clock - it.Saw < 3.5 && !float.IsNaN(it.Last)) (way, low) = (it.Last + 0.10f * Mathf.Sin((float)_clock * 1.9f + slot), it.Up); // is there another one?
        else if (Math.Abs(it.Lift - manner.Rest) > 0.08f && !float.IsNaN(it.Last)) way = it.Last; // the barrel goes down first
        else if (_clock - it.Saw > 9) it.Last = float.NaN;
        UnitModels.Swing(ref it.Lift, ref it.Pace, low, manner.Lifts, manner.Lifts * 4, _delta);
        it.Mans = Mathf.MoveToward(it.Mans, !asleep && (it.Sees is not null || _clock - it.Saw < 6) ? 1 : 0, _delta * (it.Sees is not null ? 0.9f : 0.30f));
        it.Heat = Math.Max(0, it.Heat - _delta * (0.05f + 0.09f * it.Heat));
        it.Sees = null; // it is told anew for each picture
        return (way, most, push);
    }

    /// <summary>A coil, a mill and a loft have no barrel. Their light tells it: low at rest, it flickers when somebody is there but too far away, and burns when he can be hit.</summary>
    private bool Wakes(int slot, UnitType type, Manner? manner, bool asleep, float since, out float awake)
    {
        ref Gunner it = ref _gunners[slot];
        awake = 0;
        if (manner != null || type.Guns.Length == 0 || type.OnWater || !Dressing.Shows) return false;
        bool near = since < 2 || it.Sees is { Reaches: true }, far = it.Sees is { Reaches: false };
        it.Mans = Mathf.MoveToward(it.Mans, near && !asleep ? 1 : far && !asleep ? 0.3f : 0, _delta * (near ? 1.6f : 0.5f));
        it.Sees = null;
        awake = far ? Math.Clamp(it.Mans + 0.25f * Mathf.Sin((float)_clock * 9 + slot) * Mathf.Sin((float)_clock * 3.7f), 0, 0.9f) : it.Mans;
        return true;
    }

    /// <summary>How far back the barrel is, 0 to 1: it jumps back and comes forward slowly. And which of two it is.</summary>
    private (float Back, int Hand) Recoils(int slot, Manner manner, float since)
    {
        ref Gunner it = ref _gunners[slot];
        int shot = it.Gap > 0 ? Math.Clamp((int)(since / it.Gap), 0, Math.Max(0, it.Volley - 1)) : 0;
        float from = since - shot * it.Gap, back = from < 0.045f ? from / 0.045f : 1 - Mathf.SmoothStep(0.05f, manner.Back, from);
        return (Math.Clamp(back, 0, 1), manner.Pairs ? shot % 2 == 0 ? 1 : -1 : 0);
    }

    /// <summary>Who is nearly gone stands crooked: it leans away from where the last shots came from.</summary>
    private Basis Crooked(int slot, float burnt, float risen)
    {
        ref Gunner it = ref _gunners[slot];
        float to = risen < 1 ? 0 : Mathf.SmoothStep(0.40f, 0.68f, burnt) * 0.15f;
        it.Lean = it.Lean < 0 ? to : Mathf.MoveToward(it.Lean, to, _delta * 0.07f);
        if (it.Lean < 0.002f) return Basis.Identity;
        Vector3 away = it.From == Vector3.Zero ? new Vector3(Mathf.Sin(slot * 2.4f), 0, Mathf.Cos(slot * 2.4f)) : it.From;
        return new Basis(Vector3.Up.Cross(away).Normalized(), it.Lean);
    }

    /// <summary>The pose with what the shader has to know besides, in the length of its three directions: a thousandth of each, which nobody sees.</summary>
    private static Basis Telling3(Basis shape, float heat, float lift, int hand) => new(shape.X * (1 + heat * 0.001f), shape.Y * (1 + lift * 0.001f), shape.Z * (1 + hand * 0.001f));
    /// <summary>How far up the barrel is in a pose that was made in this way.</summary>
    public static float LiftIn(in Basis shape) => (shape.Y.Length() - 1) * 1000;

    private static Vector3 Lifted(Manner manner, float lift, Vector3 at)
    {
        var joint = new Vector3(0, manner.Y, manner.Z);
        return joint + new Basis(Vector3.Right, -(lift - manner.Built)) * (at - joint);
    }

    /// <summary>It fires: the gun lies on its target in this moment, and everything after it begins anew.</summary>
    private void Fires(int slot, Model model, UnitType type, Vector3 joint, Vector3 target)
    {
        if (MannerOf(model) is not { } manner) return;
        ref Gunner it = ref _gunners[slot];
        Vector3 way = target - joint;
        float far = new Vector2(way.X, way.Z).Length();
        if (type.Guns.FirstOrDefault() is not { } gun) return;
        it.Up = Upwards(manner, new Sight(0, Mathf.Atan2(way.Y, Math.Max(1, far)), far * 1000 / Math.Max(1, gun.Range), true));
        it.Lift = Mathf.MoveToward(it.Lift, it.Up, 0.5f);
        it.Pace = 0;
        (it.Volley, it.Gap) = (gun.Volley, gun.Spacing / (float)Tide.TicksPerSecond);
        it.Shots += gun.Volley;
        if (gun.Flight is Flight.Shell or Flight.Bolt or Flight.Lob) it.Heat = Math.Min(1, it.Heat + 0.10f + gun.Damage * gun.Volley / 1100f);
        (it.Saw, it.Last, it.Mans) = (_clock, _turret[slot], Math.Max(it.Mans, 0.8f));
    }

    /// <summary>Who shot at it last, seen from it.</summary>
    public void HitFrom(int slot, Vector3 away) => _gunners[slot].From = (away with { Y = 0 }).Normalized();
}
