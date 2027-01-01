using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The wheels of jets. They fold down when one is nearly home, stand on its field, and fold up when it has left. One drawing for all of them. docs/sky-alive.md</summary>
public partial class Undercarriage : Node3D
{
    /// <param name="At">Where the leg begins under the belly, in m of what is drawn.</param>
    /// <param name="Radius">Of its wheel.</param>
    private readonly record struct Leg(Vector3 At, float Radius);

    private const float Stands = 1.3f; // m: so far is the middle of a jet over its field
    private const float Seen = 150;    // m from the eye: from higher up a wheel is less than a point
    private static Leg[] Three(float nose, float noseY, float wide, float back, float y, float radius) => [new(new(0, noseY, nose), radius * 0.8f), new(new(wide, y, back), radius), new(new(-wide, y, back), radius)];
    private static readonly Dictionary<string, Leg[]> Legs = new()
    {
        ["kestrel"] = Three(3.2f, -0.22f, 1.05f, -1.3f, -0.30f, 0.36f), ["comet"] = Three(4.1f, -0.75f, 1.55f, -0.5f, -0.35f, 0.42f), ["swallow"] = Three(2.5f, -0.25f, 1.25f, -0.9f, -0.35f, 0.34f),
        ["arrow"] = Three(3.4f, -0.20f, 1.35f, -3.2f, -0.45f, 0.38f), ["nightjar"] = Three(2.4f, -0.25f, 1.7f, -1.0f, -0.20f, 0.38f), ["ghost"] = Three(2.2f, -0.25f, 2.1f, -1.0f, -0.20f, 0.38f),
        ["night-owl"] = Three(1.9f, -0.55f, 1.25f, -0.4f, -0.55f, 0.34f), ["blizzard"] = Three(3.7f, -0.55f, 2.9f, -0.7f, 0.15f, 0.50f),
    };

    private readonly Throng _legs, _wheels;
    private Vector3 _eye;

    public Undercarriage(Landscape land)
    {
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        var iron = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0.35f, Roughness = 0.6f };
        _legs = Throng.Under(this, new BoxMesh { Size = Vector3.One }, iron, field, GeometryInstance3D.ShadowCastingSetting.Off, more: false);
        _wheels = Throng.Under(this, new CylinderMesh { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 14, Rings = 1 }, iron, field, GeometryInstance3D.ShadowCastingSetting.Off, more: false);
    }

    public static bool Has(UnitType type) => Legs.ContainsKey(type.Model);

    public void Begin(Vector3 eye) { _eye = eye; _legs.Begin(); _wheels.Begin(); }
    public void End() { _legs.End(); _wheels.End(); }

    /// <param name="out_">0 folded away, 1 down.</param>
    /// <param name="presses">How far its weight presses them together, in m.</param>
    public void Draw(UnitType type, Transform3D pose, float out_, float presses)
    {
        if (out_ <= 0.02f || !Legs.TryGetValue(type.Model, out Leg[]? legs) || pose.Origin.DistanceSquaredTo(_eye) > Seen * Seen) return;
        for (int n = 0; n < legs.Length; n++)
        {
            Leg leg = legs[n];
            // One after the other, as the oil gets there.
            float down = Mathf.SmoothStep(0, 1, Math.Clamp(out_ * 1.35f - 0.12f * n, 0, 1));
            if (down <= 0) continue;
            float length = Math.Max(0.34f, Stands + leg.At.Y - leg.Radius - presses);
            Transform3D hinge = pose * new Transform3D(new Basis(Vector3.Right, (1 - down) * (n == 0 ? -1.75f : 1.75f)), leg.At);
            _legs.Put(hinge * new Transform3D(Basis.FromScale(new Vector3(0.13f, length, 0.13f)), new Vector3(0, -length / 2, 0)), new Color(0.56f, 0.57f, 0.58f));
            _legs.Put(hinge * new Transform3D(new Basis(Vector3.Right, 0.55f) * Basis.FromScale(new Vector3(0.07f, length * 0.9f, 0.07f)), new Vector3(0, -length * 0.42f, -0.22f * length)), new Color(0.40f, 0.41f, 0.42f));
            // The lid of its bay hangs beside it.
            _legs.Put(hinge * new Transform3D(Basis.FromScale(new Vector3(0.04f, length * 0.62f, leg.Radius * 1.5f)), new Vector3(n == 2 ? -0.24f : 0.24f, -length * 0.34f, 0)), new Color(0.62f, 0.64f, 0.66f));
            var axle = new Basis(Vector3.Back, Mathf.Pi / 2);
            foreach (float side in n == 0 ? (ReadOnlySpan<float>)[0] : [-0.13f, 0.13f])
            {
                _wheels.Put(hinge * new Transform3D(axle * Basis.FromScale(new Vector3(leg.Radius, n == 0 ? 0.20f : 0.17f, leg.Radius)), new Vector3(side, -length, 0)), new Color(0.045f, 0.045f, 0.048f));
                _wheels.Put(hinge * new Transform3D(axle * Basis.FromScale(new Vector3(leg.Radius * 0.52f, n == 0 ? 0.22f : 0.19f, leg.Radius * 0.52f)), new Vector3(side, -length, 0)), new Color(0.60f, 0.61f, 0.62f));
            }
        }
    }
}
