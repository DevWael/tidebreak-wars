using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws the weapons of mass destruction at work: the target area that everybody sees, and for each strike the look of its
/// weapon. It only reads the snapshot.
/// </summary>
public sealed partial class StrikeView(Terrain terrain, Effects effects, Plumes plumes) : Node3D
{
    private static readonly Color Danger = new("ff2a12");

    private sealed class Seen(StrikeState first, StrikeLook look, TargetArea target, LaunchLook? launch)
    {
        public StrikeState Last = first;
        public readonly StrikeLook Look = look;
        public readonly TargetArea Target = target;
        public readonly LaunchLook? Launch = launch;
    }

    private readonly List<Seen> _all = [];
    /// <summary>In a film nobody is warned: no red areas.</summary>
    public bool Plain { get; set; }

    /// <summary>The flash on the screen, 0 to 1, how much the camera shakes, and how quiet everything else is after a blast.</summary>
    public float Flash { get; private set; }
    public float Shake { get; private set; }
    public float Hush { get; private set; }
    /// <summary>How much the battle holds its breath before a blow, 0 to 1.</summary>
    public float Held { get; private set; }
    /// <summary>How dark it gets for something great that is no strike: a giant that wakes, a main building that goes. 0 to 1.</summary>
    public float Dusk { get; set; }

    /// <summary>Buildings whose doors are open now, by slot.</summary>
    public HashSet<int> Open { get; } = [];
    /// <summary>What a building at work turns to, and whether it has just fired, by slot.</summary>
    public Dictionary<int, (Vector3 Target, bool Fired)> Turned { get; } = [];

    public override void _EnterTree() => Shock.Clear();
    public override void _ExitTree() => Shock.Clear();

    /// <summary>Places where something was shot down since the last picture.</summary>
    public List<Vector3> Bangs { get; } = [];

    /// <param name="tick">The tick of the picture, with its part.</param>
    /// <param name="focus">What the camera looks at.</param>
    public void Draw(Snapshot now, float tick, float level, Camera3D camera, Vector3 focus, float delta)
    {
        Flash = Shake = Hush = Held = 0;
        float dazzle = Dusk;
        Open.Clear();
        Turned.Clear();
        Bangs.Clear();
        foreach (StrikeState strike in now.Strikes)
        {
            if (_all.Find(s => s.Last.Number == strike.Number) is { } known) { known.Last = strike; continue; }
            var seen = new Seen(strike, Marked(StrikeLook.For(strike.Power, terrain, effects)), new TargetArea(terrain, Danger), LaunchLook.Is(strike.Power) ? new LaunchLook(strike.Power) : null);
            AddChild(seen.Look);
            AddChild(seen.Target);
            if (seen.Launch != null) AddChild(seen.Launch);
            _all.Add(seen);
        }
        var moment = new Moment(now, tick / Tide.TicksPerSecond, level, camera, focus, delta);
        for (int n = _all.Count - 1; n >= 0; n--)
        {
            Seen seen = _all[n];
            StrikeState strike = seen.Last;
            bool over = now.Strikes.All(s => s.Number != strike.Number), left = seen.Look.Draw(strike, over, moment);
            seen.Launch?.Draw(strike, over, moment, plumes, effects);
            if (Plain || over || tick >= strike.Start + strike.Power.Warning + strike.Power.Lasts) seen.Target.Hide(); else Warn(seen, tick, level, camera.GlobalRotation.Y);
            Flash = Math.Max(Flash, seen.Look.Flash);
            Shake = Math.Max(Shake, seen.Look.Shake);
            float breath = over ? 0 : Breath(strike, tick) * StrikeLook.Nearness(strike.At, focus);
            dazzle = Math.Max(dazzle, Math.Max(seen.Look.Dazzle, 0.62f * breath));
            Hush = Math.Max(Hush, Math.Max(seen.Look.Hush, 0.9f * breath));
            Held = Math.Max(Held, breath);
            if (seen.Look.Opens && strike.From >= 0) Open.Add(strike.From);
            if (seen.Look.Target is { } target && strike.From >= 0) Turned[strike.From] = (target, seen.Look is GunStrike { Fired: true });
            foreach (Vector3 place in seen.Look.Bangs) Bangs.Add(place);
            seen.Look.Bangs.Clear();
            if (!over || left) continue;
            seen.Look.QueueFree();
            seen.Target.QueueFree();
            seen.Launch?.QueueFree();
            _all.RemoveAt(n);
        }
        terrain.Dazzle(dazzle * (Settings.Has(Habit.BrightFlashes) ? 1 : 0.2f));
        _marks?.Show(moment.Now, level);
    }

    /// <summary>The breath before the blow: in the last moment it gets dark and quiet around the place, 0 to 1. Only before the first hit, so nothing flickers.</summary>
    private static float Breath(StrikeState strike, float tick)
    {
        float left = (strike.Start + strike.Power.Warning - tick) / Tide.TicksPerSecond;
        return strike.Done > 0 || left < -0.15f ? 0 : Mathf.SmoothStep(1.7f, 0.35f, left);
    }

    private StrikeMarks? _marks;
    /// <summary>Digs a hole of so many m: the holes belong to the battle.</summary>
    public Action<Vector3, float> Digs { get; set; } = (_, _) => { };

    private StrikeLook Marked(StrikeLook look)
    {
        (look.Marks, look.Plumes, look.Dig) = (Marks, plumes, Digs);
        return look;
    }

    /// <summary>Behind the loading screen: the first blow of a match must not be the moment in which its shapes, its materials and its part of the program are made.</summary>
    public void Rehearse()
    {
        NuclearBlast blast = NuclearBlast.Ahead(terrain, effects, new Vector3(0, -90, 0), 1, false, 0);
        AddChild(blast);
        blast.QueueFree();
        WaveStrike.Warm();
    }

    /// <summary>What great blows leave on the ground.</summary>
    public StrikeMarks Marks
    {
        get
        {
            // Beside this node, not in it: what the strikes leave on the ground outlasts them.
            if (_marks == null) AddSibling(_marks = new StrikeMarks(terrain));
            return _marks;
        }
    }

    /// <summary>It beats faster and faster until the first hit, and then stays, faint, as long as more is to come.</summary>
    private static void Warn(Seen seen, float tick, float level, float yaw)
    {
        StrikeState strike = seen.Last;
        float age = (tick - strike.Start) / Tide.TicksPerSecond, left = Math.Max(0, strike.Power.Warning / (float)Tide.TicksPerSecond - age);
        float beat = 0.5f + 0.5f * Mathf.Cos(age * Mathf.Tau * (0.8f + 2.2f * Mathf.Clamp(1 - left / 8, 0, 1)));
        float strength = strike.Done == 0 ? (0.55f + 0.45f * beat) * Mathf.Clamp(age * 3, 0, 1) : strike.Power.Works is Works.Wave or Works.Storm ? 0.14f : strike.Power.Aim == Aim.Steered ? 0.6f : 0.30f;
        seen.Target.Show(strike.Power, strike.Places, strike.Start + strike.Power.Warning, level, strength, age * 0.7f, strike.Power.Aim == Aim.Steered ? strike.At : null,
            strike.Done == 0 && left > 0 ? left / (strike.Power.Warning / (float)Tide.TicksPerSecond) : -1, yaw);
    }
}
