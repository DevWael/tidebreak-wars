using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Draws the weapons of mass destruction at work: the target area that everybody sees, what is on its way, the hit and what
/// it leaves behind. It only reads the snapshot. Everything follows the ticks of the match.
/// </summary>
public sealed partial class StrikeView(Terrain terrain, Effects effects) : Node3D
{
    private static readonly Color Danger = new("ff2a12"), Poison = new("9fae35");

    private sealed class Seen(int number)
    {
        public readonly int Number = number;
        public Spot? Target, Fallout;
        public MeshInstance3D? Missile;
        public NuclearBlast? Blast;
        public float Struck = -1, Poisoned;
        public int Hits;
        public Vector3 Place;
    }

    private readonly List<Seen> _all = [];
    private readonly Mesh _missile = UnitModels.LoadLevels("res://assets/powers/missile.glb")[0];
    private StandardMaterial3D? _paint;

    /// <summary>The flash on the screen, 0 to 1, how much the camera shakes, and how quiet everything else is after a blast.</summary>
    public float Flash { get; private set; }
    public float Shake { get; private set; }
    public float Hush { get; private set; }

    /// <summary>Buildings whose doors are open now, by slot.</summary>
    public HashSet<int> Open { get; } = [];

    private StandardMaterial3D Skin => _paint ??= new StandardMaterial3D
    {
        AlbedoTexture = GD.Load<Texture2D>("res://assets/powers/missile_colour.webp"), Roughness = 0.4f, Metallic = 0.2f,
        NormalEnabled = true, NormalTexture = GD.Load<Texture2D>("res://assets/powers/missile_detail.webp"),
    };

    /// <param name="tick">The tick of the picture, with its part.</param>
    /// <param name="focus">What the camera looks at.</param>
    public void Draw(Snapshot now, float tick, float level, Camera3D camera, Vector3 focus, float delta)
    {
        Flash = Shake = Hush = 0;
        Open.Clear();
        foreach (StrikeState strike in now.Strikes)
        {
            Seen seen = _all.Find(s => s.Number == strike.Number) ?? Meet(strike);
            float age = (tick - strike.Start) / Tide.TicksPerSecond, warning = strike.Power.Warning / (float)Tide.TicksPerSecond;
            seen.Place = strike.Places[0];
            if (strike.Done == 0) Warn(seen, strike, age, warning, level);
            else seen.Target?.Hide();
            if (strike.Power.Nuclear) Fly(seen, strike, age, warning, level, delta);
            if (strike.Done > seen.Hits)
            {
                seen.Hits = strike.Done;
                seen.Struck = (strike.Start + strike.Power.Warning) / (float)Tide.TicksPerSecond;
                bool wet = level > seen.Place.Y + 0.4f;
                AddChild(seen.Blast = new NuclearBlast(terrain, effects, seen.Place, strike.Power.Outer / 64_000f, seen.Struck, wet));
                if (!wet) terrain.Trails.Stain(seen.Place, strike.Power.Inner / 1000f * 1.5f, false, 235);
            }
            if (strike.Power.Fallout > 0 && strike.Done > 0)
            {
                if (seen.Fallout == null) AddChild(seen.Fallout = new Spot(terrain, Spot.Kind.Fallout, Poison));
                float since = age - warning, left = strike.Power.FalloutLasts / (float)Tide.TicksPerSecond - since;
                seen.Fallout.Show(seen.Place, 0, strike.Power.Fallout / 1000f, level, Mathf.Clamp((since - 4) / 5, 0, 1) * Mathf.Clamp(left / 6, 0, 1), washed: strike.Washed);
            }
        }
        for (int n = _all.Count - 1; n >= 0; n--)
        {
            Seen seen = _all[n];
            bool works = now.Strikes.Any(s => s.Number == seen.Number);
            if (!works) { seen.Target?.Hide(); seen.Fallout?.Hide(); if (seen.Blast == null) seen.Missile?.Hide(); }
            if (seen.Blast != null && !seen.Blast.Show(tick / Tide.TicksPerSecond, level, camera.GlobalPosition, delta)) { seen.Blast.QueueFree(); seen.Blast = null; }
            if (seen.Blast != null)
            {
                float age = tick / Tide.TicksPerSecond - seen.Struck, far = (seen.Place - focus).Length();
                float near = Mathf.Clamp(1.25f - far / 420, 0.12f, 1);
                Flash = Math.Max(Flash, NuclearBlast.FlashAt(age) * near);
                // The ground shakes when the shock arrives.
                float late = age - far / 340;
                if (late > 0) Shake = Math.Max(Shake, near * (3.2f * Mathf.Exp(-late / 0.9f) + 0.7f * Mathf.Exp(-late / 4)));
                Hush = Math.Max(Hush, age < 0 ? 0 : age < 7 ? 1 : 1 - (age - 7) / 5);
            }
            if (works || seen.Blast != null) continue;
            seen.Target?.QueueFree(); seen.Fallout?.QueueFree(); seen.Missile?.QueueFree();
            _all.RemoveAt(n);
        }
    }

    private Seen Meet(StrikeState strike)
    {
        var seen = new Seen(strike.Number);
        _all.Add(seen);
        return seen;
    }

    private void Warn(Seen seen, StrikeState strike, float age, float warning, float level)
    {
        if (seen.Target == null) AddChild(seen.Target = new Spot(terrain, Spot.Kind.Target, Danger));
        // It beats faster and faster.
        float left = Math.Max(0, warning - age), beat = 0.5f + 0.5f * Mathf.Cos(age * Mathf.Tau * (0.8f + 2.2f * Mathf.Clamp(1 - left / 8, 0, 1)));
        seen.Target.Show(seen.Place, strike.Power.Inner / 1000f, strike.Power.Outer / 1000f, level, (0.55f + 0.45f * beat) * Mathf.Clamp(age * 3, 0, 1), age * 0.7f);
    }

    private const float Ignites = 1.3f, Falls = 2.6f;

    /// <summary>The doors slide open, the missile climbs out of sight, and at the end it falls on its target.</summary>
    private void Fly(Seen seen, StrikeState strike, float age, float warning, float level, float delta)
    {
        if (seen.Missile == null) AddChild(seen.Missile = new MeshInstance3D { Mesh = _missile, MaterialOverride = Skin, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, Visible = false });
        if (strike.From >= 0 && age is > 0 and < 7) Open.Add(strike.From);
        MeshInstance3D missile = seen.Missile;
        missile.Visible = false;
        if (age < 9 && strike.Source is { } silo)
        {
            float up = Math.Max(0, age - Ignites), rise = up * up * 4.5f * (1 + up * 0.35f), speed = up * 9 * (1 + up * 0.5f);
            if (age > Ignites - 0.6f && rise < 60) effects.Gush(silo + Vector3.Up * 1.5f, 6.5f, delta);
            if (rise > 520) return;
            // It leans a little towards the target when it is high.
            Vector3 aim = (seen.Place - silo) with { Y = 0 }, lean = aim.Normalized() * Mathf.SmoothStep(40, 420, rise) * 46;
            Vector3 way = (Vector3.Up * Math.Max(1, speed) + aim.Normalized() * speed * 0.11f * Mathf.SmoothStep(20, 160, rise)).Normalized();
            Vector3 at = silo + Vector3.Up * (rise - 13.2f + 2.2f * Mathf.Clamp(age / Ignites, 0, 1)) + lean;
            missile.Visible = age > 0.35f;
            missile.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)), at);
            if (up > 0) effects.Exhaust(at, way, speed, 1.35f, delta);
        }
        else if (age > warning - Falls && age < warning)
        {
            float left = warning - age;
            Vector3 way = new Vector3(0.22f, -1, 0.10f).Normalized(), at = seen.Place - way * left * 260;
            missile.Visible = true;
            missile.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)), at - way * 14);
            effects.Streak(at - way * 14, way, delta);
        }
    }
}
