using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Air, foam and fire under water, for a camera that is down there: the wake of a screw, the trail of a torpedo, a charge that goes off, the last breath of a
/// ship. One call. A piece is written once, when it is born; the graphics card does the rest. See docs/under-sea.md.
/// </summary>
public sealed partial class Bubbles : MultiMeshInstance3D
{
    private const int Most = 5000;
    private enum Kind { Air, Cloud, Fire, Mist, Sand }
    private readonly MultiMesh _all;
    private readonly OmniLight3D _light = new() { OmniRange = 34, LightEnergy = 0, LightColor = new Color(0.75f, 0.95f, 1), OmniAttenuation = 1.2f, Visible = false };
    private double _lit = -100, _burst = -100;
    private readonly ShaderMaterial _bends = new() { Shader = GD.Load<Shader>("res://pulse.gdshader"), RenderPriority = 99 };
    private readonly MeshInstance3D _pulse;
    private int _next;
    private readonly Random _dice = new(11);
    public ShaderMaterial Paint { get; }

    public Bubbles(ShaderMaterial paint)
    {
        Paint = paint;
        _all = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2) }, InstanceCount = Most };
        for (int n = 0; n < Most; n++) _all.SetInstanceCustomData(n, new Color(-1000, 1, 0, 0));
        (Multimesh, MaterialOverride, CastShadow, ExtraCullMargin) = (_all, paint, ShadowCastingSetting.Off, 16384);
        AddChild(_light);
        AddChild(_pulse = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(2, 2) }, MaterialOverride = _bends, CastShadow = ShadowCastingSetting.Off, ExtraCullMargin = 16384, Visible = false });
    }

    private float Any(float from, float to) => from + (to - from) * _dice.NextSingle();
    private Vector3 Ball() { Vector3 at; do at = new Vector3(Any(-1, 1), Any(-1, 1), Any(-1, 1)); while (at.LengthSquared() > 1); return at; }

    private void Put(Kind kind, double born, Vector3 place, Vector3 speed, float size, float life)
    {
        _all.SetInstanceTransform(_next, new Transform3D(new Basis(speed, Vector3.Up, Vector3.Back), place));
        _all.SetInstanceCustomData(_next, new Color((float)born, life, size, (int)kind + 0.98f * _dice.NextSingle()));
        _next = (_next + 1) % Most;
    }

    /// <summary>Behind something that moves: foam that hangs in the water, and air that climbs out of it.</summary>
    /// <param name="way">How fast the water leaves it.</param>
    public void Wake(double born, Vector3 from, Vector3 to, Vector3 way, float wide)
    {
        int steps = Math.Clamp((int)(from.DistanceTo(to) / (0.20f + 0.35f * wide)) + 1, 1, 14);
        for (int n = 0; n < steps; n++)
        {
            Vector3 at = from.Lerp(to, (n + _dice.NextSingle()) / steps);
            Put(Kind.Mist, born, at + Ball() * wide * 0.4f, way + Ball() * 0.5f, wide * Any(0.35f, 0.75f), Any(1.0f, 3.0f));
            for (int k = 0; k < 2; k++) Put(Kind.Air, born, at + Ball() * wide * 0.8f, way * 0.6f + Ball() * 0.9f, Any(0.02f, 0.07f) * (0.6f + wide), Any(1.5f, 4));
        }
    }

    /// <summary>A charge or a torpedo goes off: light, a front that bends the picture, a torn cloud of gas that goes up, and the sand that it throws up from the floor.</summary>
    /// <param name="floor">The height of the ground there.</param>
    public void Burst(double born, Vector3 place, float might, float floor)
    {
        Put(Kind.Fire, born, place, Vector3.Zero, 4.6f * might, 0.42f);
        Put(Kind.Fire, born + 0.05, place + Ball() * 0.7f, Vector3.Zero, 3.0f * might, 0.55f);
        (_burst, _pulse.Position) = (born, place);
        _bends.Tell("reach", 17 * might);
        for (int n = 0; n < 34; n++) { Vector3 way = Ball().Normalized(); Put(Kind.Cloud, born + 0.03, place + way * 0.5f, way * Any(6, 13) * might, Any(1.0f, 2.2f) * might, Any(1.6f, 4.2f)); }
        // The nearer the floor, the more sand: it runs away over the ground in a ring and hangs there.
        for (int n = 0, all = (int)(26 * Math.Clamp(1.4f - (place.Y - floor) / 7, 0, 1)); n < all; n++)
        {
            float angle = n * Mathf.Tau / all + Any(-0.2f, 0.2f);
            var out_ = new Vector3(Mathf.Cos(angle), 0.05f, Mathf.Sin(angle));
            Put(Kind.Sand, born + 0.08 + Any(0, 0.12f), new Vector3(place.X, floor + 0.4f, place.Z) + out_ * 1.5f, out_ * Any(5, 13) * might, Any(0.9f, 1.9f), Any(3, 6.5f));
        }
        for (int n = 0; n < 24; n++) Put(Kind.Cloud, born + 0.15 + n * 0.06, place + Ball() * 1.2f * might, Vector3.Up * Any(4, 10) + Ball() * 2, Any(0.9f, 1.8f) * might, Any(2, 4.5f));
        for (int n = 0; n < 190; n++) { Vector3 way = Ball(); Put(Kind.Air, born + Any(0, 0.5f), place + way, way * Any(4, 17) * might, Any(0.03f, 0.16f), Any(2, 6)); }
        _light.Position = place;
        _lit = born;
    }

    /// <summary>Air that leaves something that sinks or breathes.</summary>
    public void Breath(double born, Vector3 place, float wide, float size)
    {
        Put(Kind.Air, born, place + Ball() * wide, Ball() * 0.6f, Any(0.3f, 1) * size, Any(3, 7));
        if (_dice.NextSingle() < 0.16f) Put(Kind.Cloud, born, place + Ball() * wide, Vector3.Up * 0.6f, wide * 0.5f + size * 3, Any(2, 3.5f));
    }

    public void Shine(double now)
    {
        float gone = (float)(now - _burst) / 0.34f;
        if (_pulse.Visible = gone is > 0 and < 1) _bends.Tell("part", gone);
        float age = (float)(now - _lit), strong = age is < 0 or > 0.5f ? 0 : 14 * Mathf.Pow(1 - age / 0.5f, 2);
        if (_light.Visible = strong > 0) _light.LightEnergy = strong;
    }
}
