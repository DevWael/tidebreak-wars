using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Slag of the Domna that is in the air: the one great mass out of its ladle, the rocks out of its chimneys, and every drop that they lose or that splashes out of them.
/// All are one drawing (molten.gdshader). A drop flies by itself from its birth and tells where it falls. Only for the eye. docs/giants-two.md.
/// </summary>
public sealed partial class SlagView : Node3D
{
    private record struct Drop(Vector3 From, Vector3 Way, float Size, float Own, double Born, float Flies, bool Marks);
    private const int Most = 260;
    private const float Falls = 15;  // m/s², a little less than it is: so they hang in the air for a moment
    private readonly List<Drop> _drops = [];
    private readonly Throng _all;
    private readonly Func<float, float, float> _ground;
    private double _clock;
    private float _own;

    /// <param name="ground">The height of the ground or of the sea at a place.</param>
    public SlagView(Landscape land, Func<float, float, float> ground)
    {
        _ground = ground;
        var mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 20, Rings = 11 };
        _all = Throng.Under(this, mesh, new ShaderMaterial { Shader = GD.Load<Shader>("res://molten.gdshader") }, Landscape.Field(land, new Vector3(-50, -30, -50), new Vector3(600, 250, 600)), GeometryInstance3D.ShadowCastingSetting.Off);
    }

    public int Count => _drops.Count;

    public void Begin(double clock)
    {
        if (clock < _clock - 1) _drops.Clear(); // another battle, or a jump back in a replay
        _clock = clock;
        _all.Begin();
    }

    /// <summary>One that somebody else leads. Call it in every picture.</summary>
    /// <param name="way">How it flies, in m/s: it is pulled long in that direction.</param>
    /// <param name="skin">0 for one that is all light, 1 for a rock that glows in its cracks.</param>
    public void Put(Vector3 place, Vector3 way, float size, float hot, float own, float age, float skin)
    {
        float speed = way.Length(), longer = 1 + Math.Min(0.9f, speed / 60) * (1 - 0.6f * skin);
        Vector3 z = speed > 0.1f ? way / speed : Vector3.Forward, x = (Math.Abs(z.Y) > 0.98f ? Vector3.Right : Vector3.Up.Cross(z)).Normalized();
        // It turns around itself on its way.
        var turn = new Basis(x, z.Cross(x), z) * new Basis(Vector3.Back, age * (1.5f + own));
        _all.Put(new Transform3D(turn * Basis.FromScale(new Vector3(size, size, size * longer)), place), Colors.White, new Color(hot, own, age, skin));
    }

    /// <summary>A drop that flies by itself.</summary>
    /// <param name="marks">It leaves a mark where it falls.</param>
    public void Throw(Vector3 from, Vector3 way, float size, bool marks, double wait = 0)
    {
        if (_drops.Count >= Most) return;
        float flies = 1, low = _ground(from.X, from.Z);
        for (int n = 0; n < 3; n++)
        {
            flies = (way.Y + Mathf.Sqrt(Math.Max(0, way.Y * way.Y + 2 * Falls * Math.Max(0, from.Y - low)))) / Falls;
            low = _ground(from.X + way.X * flies, from.Z + way.Z * flies);
        }
        _drops.Add(new Drop(from, way, size, _own = (_own + 0.618f) % 1, _clock + wait, Math.Clamp(flies, 0.05f, 5), marks));
    }

    /// <param name="lands">Called once for each drop that falls and leaves a mark: where, and how large it was.</param>
    public void End(Action<Vector3, float> lands)
    {
        for (int n = _drops.Count - 1; n >= 0; n--)
        {
            Drop drop = _drops[n];
            float age = (float)(_clock - drop.Born);
            if (age < 0) continue;
            if (age < drop.Flies)
            {
                Vector3 way = drop.Way + Vector3.Down * Falls * age;
                // It cools as it flies, the small ones first.
                float hot = Mathf.Clamp(1.05f - age * 0.30f / (0.4f + drop.Size), 0.35f, 1);
                Put(drop.From + drop.Way * age + Vector3.Down * Falls / 2 * age * age, way, drop.Size * Math.Min(1, age * 8 + 0.3f), hot, drop.Own, age, Math.Min(0.7f, age * 0.35f));
                continue;
            }
            _drops[n] = _drops[^1];
            _drops.RemoveAt(_drops.Count - 1);
            if (!drop.Marks || age > drop.Flies + 0.5f) continue;
            Vector3 at = drop.From + drop.Way * drop.Flies;
            lands(at with { Y = _ground(at.X, at.Z) }, drop.Size);
        }
        _all.End();
    }
}
