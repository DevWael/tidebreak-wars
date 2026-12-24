using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The nuclear missile: it climbs out of its silo, falls on its target, and leaves a cloud and fallout.</summary>
public sealed partial class MissileStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float Ignites = 1.3f, Falls = 2.6f;
    private static readonly Color Poison = new("9fae35");

    private readonly Mesh _model = UnitModels.LoadLevels("res://assets/powers/missile.glb")[0];
    private MeshInstance3D? _missile;
    private Spot? _fallout;
    private NuclearBlast? _blast;
    private float _struck;
    private bool _hit;

    private static StandardMaterial3D Skin() => new()
    {
        AlbedoTexture = GD.Load<Texture2D>("res://assets/powers/missile_colour.webp"), Roughness = 0.4f, Metallic = 0.2f,
        NormalEnabled = true, NormalTexture = GD.Load<Texture2D>("res://assets/powers/missile_detail.webp"),
    };

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = 0;
        Power power = strike.Power;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(power.Warning);
        Vector3 place = strike.Places[0];
        Opens = !over && age is > 0 and < 7;
        if (over && !_hit) _missile?.Hide(); else Fly(strike, place, age, warning, at.Delta);
        if (strike.Done > 0 && !_hit)
        {
            _hit = true;
            _struck = Seconds(strike.Start + power.Warning);
            bool wet = at.Level > place.Y + 0.4f;
            AddChild(_blast = new NuclearBlast(Terrain, Effects, place, power.Outer / 64_000f, _struck, wet));
            if (!wet) Terrain.Trails.Stain(place, power.Inner / 1000f * 1.5f, false, 235);
        }
        if (over) _fallout?.Hide();
        else if (power.Fallout > 0 && strike.Done > 0)
        {
            if (_fallout == null) AddChild(_fallout = new Spot(Terrain, Spot.Kind.Fallout, Poison));
            float since = age - warning, left = Seconds(power.FalloutLasts) - since;
            _fallout.Show(place, 0, power.Fallout / 1000f, at.Level, Mathf.Clamp((since - 4) / 5, 0, 1) * Mathf.Clamp(left / 6, 0, 1), washed: strike.Washed);
        }
        if (_blast != null && !_blast.Show(at.Now, at.Level, at.Camera.GlobalPosition, at.Delta)) { _blast.QueueFree(); _blast = null; }
        if (_blast == null) return false;
        float gone = at.Now - _struck, far = (place - at.Focus).Length(), near = Nearness(place, at.Focus);
        Flash = NuclearBlast.FlashAt(gone) * near;
        // The ground shakes when the shock arrives.
        float late = gone - far / 340;
        if (late > 0) Shake = near * (3.2f * Mathf.Exp(-late / 0.9f) + 0.7f * Mathf.Exp(-late / 4));
        Hush = gone < 0 ? 0 : gone < 7 ? 1 : Math.Max(0, 1 - (gone - 7) / 5);
        return true;
    }

    /// <summary>The doors slide open, the missile climbs out of sight, and at the end it falls on its target.</summary>
    private void Fly(StrikeState strike, Vector3 place, float age, float warning, float delta)
    {
        if (_missile == null) AddChild(_missile = new MeshInstance3D { Mesh = _model, MaterialOverride = Skin(), Visible = false });
        _missile.Visible = false;
        if (age < 9 && strike.Source is { } silo)
        {
            float up = Math.Max(0, age - Ignites), rise = up * up * 4.5f * (1 + up * 0.35f), speed = up * 9 * (1 + up * 0.5f);
            if (age > Ignites - 0.6f && rise < 60) Effects.Gush(silo + Vector3.Up * 1.5f, 6.5f, delta);
            if (rise > 520) return;
            // It leans a little towards the target when it is high.
            Vector3 aim = (place - silo) with { Y = 0 }, lean = aim.Normalized() * Mathf.SmoothStep(40, 420, rise) * 46;
            Vector3 way = (Vector3.Up * Math.Max(1, speed) + aim.Normalized() * speed * 0.11f * Mathf.SmoothStep(20, 160, rise)).Normalized();
            Vector3 at = silo + Vector3.Up * (rise - 13.2f + 2.2f * Mathf.Clamp(age / Ignites, 0, 1)) + lean;
            _missile.Visible = age > 0.35f;
            _missile.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)), at);
            if (up > 0) Effects.Exhaust(at, way, speed, 1.35f, delta);
        }
        else if (age > warning - Falls && age < warning)
        {
            float left = warning - age;
            Vector3 way = new Vector3(0.22f, -1, 0.10f).Normalized(), at = place - way * left * 260;
            _missile.Visible = true;
            _missile.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way)), at - way * 14);
            Effects.Streak(at - way * 14, way, delta);
        }
    }
}
