using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The Tsar Bomb: a giant aircraft crosses the map slowly, everybody can shoot at it, and then one bomb sinks down on a
/// parachute. When it is shot down it falls out of the sky, and nothing else happens.
/// </summary>
public sealed partial class BomberStrike(Terrain terrain, Effects effects) : BlastLook(terrain, effects)
{
    private const float Height = 92, Sinks = 6.5f, Size = 0.85f; // m, seconds, share of the model
    private static readonly SphereMesh _cloth = new() { Radius = 6.5f, Height = 8, IsHemisphere = true, RadialSegments = 20, Rings = 8 };

    private MeshInstance3D? _plane, _bomb, _chute;
    private readonly List<MeshInstance3D> _airscrews = [];
    private float _fell = -1, _turned;
    private Vector3 _last;
    private bool _crashed;

    private void Begin()
    {
        AddChild(_plane = Model("bomber"));
        AddChild(_bomb = Model("great-bomb"));
        AddChild(_chute = new MeshInstance3D { Mesh = _cloth, Visible = false, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("e9e4d6"), Roughness = 0.9f, CullMode = BaseMaterial3D.CullModeEnum.Disabled } });
        _plane.Scale = Vector3.One * Size;
        // Two airscrews that turn against each other on each engine.
        var blades = new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.05f, 0.06f, 0.55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        foreach ((float x, float z) in new[] { (8f, 4.2f), (-8f, 4.2f), (15.5f, 0.2f), (-15.5f, 0.2f) })
            for (int pair = 0; pair < 4; pair++)
            {
                var blade = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.45f, 6.4f, 0.08f) }, MaterialOverride = blades, Position = new Vector3(x, 0.6f, z + (pair < 2 ? 0 : 0.5f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                _airscrews.Add(blade);
                _plane.AddChild(blade);
            }
    }

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        if (_plane == null) Begin();
        Power power = strike.Power;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(power.Warning), left = warning - age;
        Opens = !over && age < 6;
        _turned += at.Delta * 23;
        for (int n = 0; n < _airscrews.Count; n++) _airscrews[n].Rotation = new Vector3(0, 0, (n % 4 < 2 ? 1 : -1) * _turned + n % 2 * Mathf.Pi / 2);

        bool lost = over && strike.Done == 0;
        if (lost && _fell < 0) _fell = at.Now;
        Vector3 from = strike.Home, target = strike.Places[0], way = ((target - from) with { Y = 0 }).Normalized();
        // The same way as in the rules. After the bomb it flies on, faster, to get away.
        float part = age / warning, extra = Math.Max(0, age - warning + Sinks);
        Vector3 here = from + (target - from) with { Y = 0 } * part + way * extra * extra * 1.1f;
        here.Y = Mathf.Lerp(8, Height, Mathf.SmoothStep(0, 9, age));
        float climb = 0.16f * Mathf.SmoothStep(0, 2, age) * Mathf.SmoothStep(9, 6, age), heading = Mathf.Atan2(way.X, way.Z);
        if (lost) return Fall(at, heading, way);
        _last = here;
        _plane!.Visible = age > 0 && here.X > -300 && here.X < Terrain.Land.MapWide + 300 && here.Z > -300 && here.Z < Terrain.Land.MapHigh + 300;
        _plane.Basis = new Basis(Vector3.Up, heading) * new Basis(Vector3.Right, -climb) * Basis.FromScale(Vector3.One * Size);
        _plane.Position = here;
        float hurt = 1 - strike.Health / (float)Math.Max(1, power.Health);
        if (_plane.Visible)
        {
            foreach (float x in (ReadOnlySpan<float>)[-15.5f, -8, 8, 15.5f]) if (GD.Randf() < at.Delta * 7) Effects.Vapour(_plane.Transform * new Vector3(x, 0.8f, -8));
            if (hurt > 0.25f) Effects.Burn(_plane.Transform * new Vector3(8, 1, 0), hurt, at.Delta * 2);
            if (hurt > 0.6f) Effects.Burn(_plane.Transform * new Vector3(-15.5f, 1, -4), hurt, at.Delta * 2);
        }
        // The bomb leaves the bay before the target and drifts there under its parachute.
        bool sinks = left < Sinks && left > 0;
        _bomb!.Visible = _chute!.Visible = sinks;
        if (sinks)
        {
            float down = 1 - left / Sinks;
            Vector3 release = from + (target - from) with { Y = 0 } * (1 - Sinks / warning) + Vector3.Up * (Height - 4);
            Vector3 bomb = release.Lerp(target + Vector3.Up * 5, down) with { Y = Mathf.Lerp(release.Y, target.Y + 5, Mathf.Pow(down, 1.15f)) };
            float sway = 0.12f * Mathf.Sin(age * 2.1f), open = Mathf.SmoothStep(0.03f, 0.2f, down);
            var lean = new Basis(Vector3.Back, sway);
            _bomb.Transform = new Transform3D(lean, bomb);
            _chute.Transform = new Transform3D(lean * Basis.FromScale(new Vector3(open, 0.4f + 0.6f * open, open)), bomb + lean * Vector3.Up * 13);
        }
        Hum("bomber", here, _plane.Visible ? 1 : 0, 4, at);
        return ShowBlasts(strike, at);
    }

    /// <summary>Shot down: it burns, rolls over and falls.</summary>
    private bool Fall(in Moment at, float heading, Vector3 way)
    {
        _bomb!.Hide();
        _chute!.Hide();
        Hum("bomber", _last, 0, 0, at);
        float age = at.Now - _fell;
        if (_crashed) { Shake = Math.Max(0, 1.5f * (1 - age / 6)) * Nearness(_last, at.Focus); return age < 7; }
        Vector3 here = _last + way * 16 * age + Vector3.Down * 5.5f * age * age;
        float ground = Math.Max(Terrain.Land.HeightAt(here.X, here.Z), at.Level);
        if (here.Y < ground)
        {
            _crashed = true;
            _plane!.Hide();
            _last = here with { Y = ground };
            _fell = at.Now;
            for (int n = -2; n <= 2; n++) Effects.Explode(_last + new Vector3(n * 7, 0, n * 3), 2);
            if (ground > at.Level) Terrain.Trails.Stain(_last, 18, false, 250); else Effects.Splash(_last, 5);
            return true;
        }
        _plane!.Transform = new Transform3D(new Basis(Vector3.Up, heading) * new Basis(Vector3.Right, Math.Min(0.8f, age * 0.25f)) * new Basis(Vector3.Back, age * 0.5f) * Basis.FromScale(Vector3.One * Size), here);
        for (int n = -1; n <= 1; n++) Effects.Burn(_plane.Transform * new Vector3(n * 9, 1, -2), 1, at.Delta * 3);
        return true;
    }
}
