using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The Monsoon: black clouds gather and turn, rain falls, and lightning strikes at random under them.</summary>
public sealed partial class LightningStrike(Terrain terrain, Effects effects) : StrikeLook(terrain, effects)
{
    private const float High = 74, Joints = 9;
    private readonly PuffCloud _cloud = new(150, 5, terrain.Land);
    private readonly OmniLight3D _light = new() { OmniRange = 150, OmniAttenuation = 0.8f, LightColor = new Color("b9d4ff"), Visible = false };
    private readonly List<Shaft> _links = [];
    private readonly ShaderMaterial _drops = new() { Shader = GD.Load<Shader>("res://rain.gdshader"), RenderPriority = 3 };
    private MultiMeshInstance3D? _rain;
    private int _landed;

    public override bool Draw(StrikeState strike, bool over, in Moment at)
    {
        Flash = Shake = Hush = 0;
        Opens = !over;
        float age = at.Now - Seconds(strike.Start), warning = Seconds(strike.Power.Warning), since = age - warning, lasts = Seconds(strike.Power.Lasts), wide = strike.Power.Reach / 1000f;
        Vector3 middle = strike.Places[0];
        if (_rain == null) Begin(middle, wide);
        float clock = at.Now, thick = Mathf.SmoothStep(0.5f, warning * 0.8f, age) * Mathf.SmoothStep(lasts + 6, lasts, since), grown = 0.45f + 0.55f * Mathf.SmoothStep(0, warning, age);
        // Lightning lights the cloud up from inside.
        float last = strike.Landed.Length > 0 ? at.Now - Seconds(strike.Landed[^1].Tick) : 10, lit = 1.5f * Mathf.Exp(-last / 0.09f) + 0.5f * Mathf.Exp(-Math.Abs(last - 0.16f) / 0.04f);
        Vector3 struck = strike.Landed.Length > 0 ? new Vector3(strike.Landed[^1].X / 1000f, High, strike.Landed[^1].Y / 1000f) : middle;
        _cloud.Show(at.Camera.GlobalPosition, at.Now * 0.4f, p =>
        {
            // Most of it turns around an open middle, so that both players see what happens under it.
            float ring = 0.35f + 0.65f * Mathf.Sqrt(p.B), reach = ring * wide * 1.12f * grown, turn = p.A * Mathf.Tau + clock * 0.22f * (1.3f - 0.8f * p.B);
            Vector3 place = middle + new Vector3(Mathf.Cos(turn) * reach, High + 13 * p.C + 5 * Mathf.Sin(clock * 0.5f + p.D * 9), Mathf.Sin(turn) * reach);
            float shine = lit * Mathf.Exp(-place.DistanceTo(struck) / 26);
            Color colour = new Color(0.085f, 0.100f, 0.125f).Lerp(new Color(0.27f, 0.30f, 0.34f), p.C * 0.8f) + new Color(0.75f, 0.85f, 1.1f) * shine;
            return (place, 10 + 8 * p.D, colour with { A = (0.10f + 0.34f * Mathf.SmoothStep(0.55f, 1, ring)) * thick });
        });
        _drops.SetShaderParameter("strength", Mathf.SmoothStep(warning - 4, warning, age) * Mathf.SmoothStep(lasts + 3, lasts, since));
        _drops.SetShaderParameter("floor_y", Math.Max(middle.Y, at.Level));

        for (; _landed < strike.Landed.Length; _landed++)
        {
            Hit hit = strike.Landed[_landed];
            float gone = at.Now - Seconds(hit.Tick), ground = Terrain.Land.HeightAt(hit.X / 1000f, hit.Y / 1000f);
            var place = new Vector3(hit.X / 1000f, Math.Max(ground, at.Level), hit.Y / 1000f);
            if (gone > 0.6f) continue;
            Fork(place, hit.Tick);
            Effects.Strike(place, at.Level > ground + 0.3f);
            if (at.Level <= ground) Terrain.Trails.Stain(place, 3.5f, false, 230);
        }
        float now = last < 0.34f ? Mathf.Exp(-last / 0.12f) + (last is > 0.14f and < 0.2f ? 0.7f : 0) : 0;
        foreach (Shaft link in _links) link.Visible = now > 0.05f && link.HasMeta("on");
        if (now > 0.05f) foreach (Shaft link in _links) if (link.HasMeta("on")) link.Bright(now * 2.4f);
        (_light.Visible, _light.LightEnergy, _light.Position) = (now > 0.05f, 16 * now, struck with { Y = 26 });
        Flash = 0.13f * now * Nearness(struck with { Y = 0 }, at.Focus, 240);
        Shake = 0.8f * now * Nearness(struck with { Y = 0 }, at.Focus, 200);
        Hum("rain", middle, 0.8f * thick, 1, at);
        return !over || since < lasts + 6 && strike.Done > 0;
    }

    private void Begin(Vector3 middle, float wide)
    {
        AddChild(_cloud);
        AddChild(_light);
        const int count = 900;
        var drops = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh { Size = new Vector2(0.09f, 3.4f), Material = _drops }, InstanceCount = count };
        var random = new Random(3);
        for (int n = 0; n < count; n++)
        {
            float turn = random.NextSingle() * Mathf.Tau, reach = Mathf.Sqrt(random.NextSingle()) * wide;
            drops.SetInstanceTransform(n, new Transform3D(Basis.Identity, middle + new Vector3(Mathf.Cos(turn) * reach, random.NextSingle() * High, Mathf.Sin(turn) * reach)));
        }
        _drops.SetShaderParameter("high", High);
        AddChild(_rain = new MultiMeshInstance3D { Multimesh = drops, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(middle - new Vector3(100, 20, 100), new Vector3(200, 140, 200)) });
    }

    /// <summary>A crooked line from the cloud to the ground, with two branches that end in the air.</summary>
    private void Fork(Vector3 place, int seed)
    {
        var random = new Random(seed);
        float Off(float reach) => (random.NextSingle() - 0.5f) * 2 * reach;
        foreach (Shaft link in _links) link.RemoveMeta("on");
        int used = 0;
        Vector3 from = place + new Vector3(Off(14), High - place.Y, Off(14)), start = from;
        for (int n = 1; n <= Joints; n++)
        {
            Vector3 to = n == Joints ? place : start.Lerp(place, n / Joints) + new Vector3(Off(4.5f), Off(2), Off(4.5f));
            Link(from, to, 0.85f);
            if (n is 3 or 5)
            {
                Vector3 side = to, way = new Vector3(Off(1), -0.8f, Off(1)).Normalized();
                for (int b = 0; b < 4; b++) { Vector3 next = side + way * 7 + new Vector3(Off(3), Off(1), Off(3)); Link(side, next, 0.45f - b * 0.08f); side = next; }
            }
            from = to;
        }

        void Link(Vector3 a, Vector3 b, float thick)
        {
            if (used == _links.Count) { var link = new Shaft(new Color("9cc4ff")); _links.Add(link); AddChild(link); }
            _links[used].Show(a, b, thick, 1);
            _links[used++].SetMeta("on", true);
        }
    }
}
