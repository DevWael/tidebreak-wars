using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Missiles that climb out of sight and fall on their targets: the nuclear missile out of its silo, with its fallout, and
/// the three of the Force de Frappe out of the back of the submarine.
/// </summary>
public sealed partial class MissileStrike(Terrain terrain, Effects effects) : BlastLook(terrain, effects)
{
    private const float Ignites = 1.3f, Falls = 2.6f, Between = 0.8f; // seconds
    private static readonly Color Poison = new("9fae35");

    private readonly List<MeshInstance3D> _missiles = [];
    private readonly HashSet<int> _risen = [];
    private Spot? _fallout;

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Power power = strike.Power;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(power.Warning);
        Opens = !over && age is > 0 and < 7;
        while (_missiles.Count < power.Shots) { MeshInstance3D missile = Model("missile"); _missiles.Add(missile); AddChild(missile); }
        for (int n = 0; n < power.Shots; n++)
        {
            float hits = warning + (power.Shots > 1 ? Seconds(power.Lasts) * n / (power.Shots - 1) : 0);
            _missiles[n].Visible = false;
            if ((!over || strike.Done > 0) && !(age > hits - 1 && WasStopped(strike, strike.Places[n]))) Fly(n, strike, age, hits, at);
        }
        ShowStopped(strike, new Vector3(0.22f, -1, 0.10f).Normalized() * 260, 3, at);
        if (over) _fallout?.Hide();
        else if (power.Fallout > 0 && strike.Done > 0)
        {
            if (_fallout == null) AddChild(_fallout = new Spot(Terrain, Spot.Kind.Fallout, Poison));
            float since = age - warning, left = Seconds(power.FalloutLasts) - since;
            _fallout.Show(strike.Places[0], 0, power.Fallout / 1000f, at.Level, Mathf.Clamp((since - 4) / 5, 0, 1) * Mathf.Clamp(left / 6, 0, 1), washed: strike.Washed);
        }
        return ShowBlasts(strike, at);
    }

    /// <summary>The doors slide open, the missile climbs out of sight, and at the end it falls on its target.</summary>
    private void Fly(int n, StrikeState strike, float age, float hits, in Moment moment)
    {
        MeshInstance3D missile = _missiles[n];
        Vector3 place = strike.Places[n];
        bool sea = strike.Power.Shots > 1;
        float size = sea ? 0.72f : 1, own = age - n * Between, delta = moment.Delta;
        if (own < 9 && strike.Source is { } home)
        {
            // They come out of the three tubes of the submarine: TUBES in tools/blender/models/nato_weapons.py.
            if (sea) home = home with { Y = moment.Level } + new Basis(Vector3.Up, BuildingModels.HeadingOf(strike.Turned)) * new Vector3(0, 2, 2.55f - 3.2f * n);
            float up = Math.Max(0, own - Ignites), rise = up * up * 4.5f * (1 + up * 0.35f), speed = up * 9 * (1 + up * 0.5f);
            if (own > Ignites - 0.6f && rise < 60)
            {
                if (!sea) Effects.Gush(home + Vector3.Up * 1.5f, 6.5f, delta);
                else if (_risen.Add(n)) for (int s = 0; s < 3; s++) Effects.Splash(home + Vector3.Up * s, 2.6f);
            }
            if (rise > 520 || own < 0) return;
            // It leans a little towards the target when it is high.
            Vector3 aim = ((place - home) with { Y = 0 }).Normalized(), lean = aim * Mathf.SmoothStep(40, 420, rise) * 46;
            Vector3 way = (Vector3.Up * Math.Max(1, speed) + aim * speed * 0.11f * Mathf.SmoothStep(20, 160, rise)).Normalized();
            Vector3 at = home + Vector3.Up * (rise - (13.2f - 2.2f * Mathf.Clamp(own / Ignites, 0, 1)) * (sea ? 1.15f : 1)) + lean;
            missile.Visible = own > 0.35f && (!sea || at.Y > moment.Level - 14);
            missile.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)).Scaled(Vector3.One * size), at);
            if (up > 0) Effects.Exhaust(at with { Y = Math.Max(at.Y, sea ? moment.Level : -100) }, way, speed, 1.35f * size, delta);
        }
        else if (age > hits - Falls && age < hits)
        {
            float left = hits - age;
            Vector3 way = new Vector3(0.22f, -1, 0.10f).Normalized(), at = place - way * left * 260;
            missile.Visible = true;
            missile.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)).Scaled(Vector3.One * size), at - way * 14 * size);
            Effects.Streak(at - way * 14 * size, way, delta);
        }
    }
}
