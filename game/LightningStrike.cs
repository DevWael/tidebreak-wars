using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Monsoon: black clouds gather and turn, rain falls, and lightning strikes at random under them.</summary>
public sealed partial class LightningStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float High = 74;
    private readonly PuffCloud _cloud = new(135, 5, terrain.Land);
    private readonly OmniLight3D _light = new() { OmniRange = 150, OmniAttenuation = 0.8f, LightColor = new Color("b9d4ff"), Visible = false };
    private readonly Bolt _bolt = new(terrain.Land);
    private readonly ShaderMaterial _drops = new() { Shader = GD.Load<Shader>("res://rain.gdshader"), RenderPriority = 3 };
    private MultiMeshInstance3D? _rain;
    private int _landed, _soaked;
    private float _driven;

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = Dazzle = 0;
        Opens = !over;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(strike.Power.Warning), since = age - warning, lasts = Seconds(strike.Power.Lasts), wide = strike.Power.Reach / 1000f;
        Vector3 middle = strike.Places[0];
        if (_rain == null) Begin(middle, wide);
        float clock = at.Now, thick = Mathf.SmoothStep(0.5f, warning * 0.8f, age) * Mathf.SmoothStep(lasts + 6, lasts, since), grown = 0.45f + 0.55f * Mathf.SmoothStep(0, warning, age);
        // Lightning lights the cloud up from inside.
        float last = strike.Landed.Length > 0 ? at.Now - Seconds(strike.Landed[^1].Tick) : 10, lit = 1.6f * Mathf.Exp(-last / 0.16f); // no second flash: it must not flicker
        Vector3 struck = strike.Landed.Length > 0 ? new Vector3(strike.Landed[^1].X / 1000f, High, strike.Landed[^1].Y / 1000f) : middle;
        Vector3 eye = at.Camera.GlobalPosition;
        _cloud.Show(at.Camera.GlobalPosition, at.Now * 0.4f, p =>
        {
            // Most of it turns around an open middle, so that both players see what happens under it.
            float ring = 0.35f + 0.65f * Mathf.Sqrt(p.B), reach = ring * wide * 1.12f * grown, turn = p.A * Mathf.Tau + clock * 0.22f * (1.3f - 0.8f * p.B);
            Vector3 place = middle + new Vector3(Mathf.Cos(turn) * reach, High + 13 * p.C + 5 * Mathf.Sin(clock * 0.5f + p.D * 9), Mathf.Sin(turn) * reach);
            float shine = lit * Mathf.Exp(-place.DistanceTo(struck) / 26);
            Color colour = new Color(0.045f, 0.055f, 0.075f).Lerp(new Color(0.20f, 0.23f, 0.27f), p.C * 0.8f) + new Color(0.75f, 0.85f, 1.1f) * shine;
            // In the middle there are none: too thin to be seen, they were most of the 9 layers that this storm laid over the picture.
            // What would stand between the view and the place that is struck is thin.
            Vector3 behind = eye + (place - eye) * (Math.Max(1, eye.Y - middle.Y) / Math.Max(1, eye.Y - place.Y));
            float clear = Mathf.SmoothStep(0.75f, 1.2f, new Vector2(behind.X - middle.X, behind.Z - middle.Z).Length() / wide);
            return (place, 14 + 9 * p.D, colour with { A = Mathf.Max(0, 0.66f * Mathf.SmoothStep(0.60f, 1, ring) - 0.03f) * Mathf.Lerp(0.22f, 1, clear) * thick });
        });
        _drops.Tell("strength", Mathf.SmoothStep(warning - 4, warning, age) * Mathf.SmoothStep(lasts + 3, lasts, since));
        _drops.Tell("floor_y", Math.Max(middle.Y, at.Level));

        for (; _landed < strike.Landed.Length; _landed++)
        {
            Hit hit = strike.Landed[_landed];
            float gone = at.Now - Seconds(hit.Tick), ground = Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f);
            var place = new Vector3(hit.X / 1000f, Math.Max(ground, at.Level), hit.Y / 1000f);
            if (gone > 0.6f) continue;
            _bolt.Strike(place, High, hit.Tick);
            Effects.Strike(place, at.Level > ground + 0.3f);
            Effects.Glow(place + Vector3.Up * 3, 34, new Color(0.75f, 1.0f, 1.8f), 0.22f);
            Shock.Send(place, _landed == 0 ? 0.30f : 0.045f, at.Level <= ground);
            // The first one is as thick as a tower: it splits, and runs over the ground on all sides.
            if (_landed == 0)
                for (int n = 0; n < 6; n++)
                {
                    float turn = n * 1.05f + place.X, far = 12 + 5 * (n % 3);
                    Vector3 end = place + new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * far;
                    end.Y = Math.Max(Terrain.Land.HeightAt(end.X, end.Z), at.Level) + 0.6f;
                    Effects.Lightning(place + Vector3.Up * 2, end, 1, 3);
                    Effects.Lightning((place + (end - place) * 1.3f) with { Y = High }, place + Vector3.Up * 6, 1.2f, 2);
                }
            if (at.Level > ground + 0.3f) Plumes.Column(place, 3.4f); else { Effects.Explode(place, 1.3f); if (_landed % 2 == 0) Plumes.Fire(place, 1.7f, 26); }
            if (at.Level <= ground) { Terrain.Trails.Stain(place, 3.5f, false, 230); Marks.Burn(StrikeMarks.Kind.Star, place, 13, Seconds(hit.Tick), 80); Terrain.Scenery?.Fell(place, 9, true, 0.15f); }
        }
        // The rain stays: the ground under it is mud and puddles.
        if (since > 1 && !over)
            for (; _soaked < Math.Min(26, since * 2.2f); _soaked++)
            {
                float turn = _soaked * 2.4f, reach = wide * 0.9f * Mathf.Sqrt((_soaked + 0.5f) / 26);
                Vector3 wet = middle + new Vector3(Mathf.Sin(turn) * reach, 0, Mathf.Cos(turn) * reach);
                if (Terrain.Land.HeightAt(wet.X, wet.Z) > at.Level) Marks.Burn(StrikeMarks.Kind.Mud, wet, 11 + 5 * GD.Randf(), at.Now, 100);
            }
        float now = last < 0.6f ? Mathf.Exp(-last / 0.17f) : 0;
        _bolt.Show(last);
        (_light.Visible, _light.LightEnergy, _light.Position) = (now > 0.05f, 16 * now, struck with { Y = 26 });
        Flash = 0.13f * now * Nearness(struck with { Y = 0 }, at.Focus, 240);
        Shake = 0.8f * now * Nearness(struck with { Y = 0 }, at.Focus, 200);
        // It is dusk under it, and for a moment before each bolt the eye has got used to that.
        Dazzle = 0.66f * thick * Nearness(middle, at.Focus, 240) * (1 - 0.7f * now);
        // The storm drives water over the ground, round and round under the cloud.
        if (thick > 0.4f)
            for (_driven += at.Delta * 34 * thick; _driven > 1; _driven--)
            {
                float turn = GD.Randf() * Mathf.Tau, reach = wide * (0.35f + 0.65f * GD.Randf());
                Vector3 there = middle + new Vector3(Mathf.Cos(turn) * reach, 0, Mathf.Sin(turn) * reach);
                there.Y = Math.Max(Terrain.Land.HeightAt(there.X, there.Z), at.Level) + 1;
                Plumes.Puff(Plumes.Of.Smoke, there, new Vector3(-Mathf.Sin(turn), 0.04f, Mathf.Cos(turn)) * 22, 2.4f, 2.2f, 1.5f, new Color(0.60f, 0.68f, 0.76f, 0.20f), brake: 0.5f);
            }
        Hum("rain", middle, 0.8f * thick, 1, at);
        return !over || since < lasts + 6 && strike.Done > 0;
    }

    private void Begin(Vector3 middle, float wide)
    {
        AddChild(_cloud);
        AddChild(_light);
        AddChild(_bolt);
        const int count = 2200;
        var drops = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = new Vector2(0.10f, 6.5f), Material = _drops }, InstanceCount = count };
        var random = new Random(3);
        for (int n = 0; n < count; n++)
        {
            float turn = random.NextSingle() * Mathf.Tau, reach = Mathf.Sqrt(random.NextSingle()) * wide;
            drops.SetInstanceTransform(n, new Transform3D(Basis.Identity, middle + new Vector3(Mathf.Cos(turn) * reach, random.NextSingle() * High, Mathf.Sin(turn) * reach)));
        }
        _drops.Tell("high", High);
        AddChild(_rain = new MultiMeshInstance3D { Multimesh = drops, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(middle - new Vector3(100, 20, 100), new Vector3(200, 140, 200)) });
    }
}
