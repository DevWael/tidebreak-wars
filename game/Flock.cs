using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Now and then birds cross the view, far over the units and far under the eye: a cloud of starlings that turns like one body, a wedge of geese, a string of
/// flamingos, white egrets. Each coast has its own. They come from outside the view and leave it, make no sound and never come while it storms or by night. docs/sky-alive.md
/// </summary>
public partial class Flock : Node3D
{
    private enum Kind { Cloud, Wedge, String, Loose }
    private const int Most = 150;
    private const float Wide = 115; // m from the middle of a flock: none of it is farther away, in any bend
    private const float High = 30, From = 300; // m over the ground, and m from the middle of the view where they begin
    private readonly Throng _birds;
    private readonly Landscape _land;
    private readonly Kind _kind;
    private readonly Random _dice = new(11);
    private readonly Vector3[] _own = new Vector3[Most];
    /// <summary>For pictures: a flock is always in the middle of the view.</summary>
    private static readonly bool _always = OS.GetCmdlineUserArgs().Contains("--flock");
    private Vector3 _start, _way;
    private float _gone = -1, _wait = 14, _bends, _ground;

    public Flock(Landscape land, string coast)
    {
        _land = land;
        _kind = coast switch { "fjords" or "white-sea" or "ember" => Kind.Wedge, "nile-delta" or "salt-coast" => Kind.String, "great-delta" or "malacca" or "coral" or "sunken" => Kind.Loose, _ => Kind.Cloud }; // no text
        ArrayMesh shape = SeaLife.GullShape();
        // The same bird in another coat: it is painted in its corners.
        (Color body, Color tips) = _kind switch
        {
            Kind.Cloud => (new Color(0.055f, 0.050f, 0.060f), new Color(0.03f, 0.03f, 0.04f)), Kind.Wedge => (new Color(0.30f, 0.27f, 0.23f), new Color(0.07f, 0.06f, 0.06f)),
            Kind.String => (new Color(0.92f, 0.56f, 0.54f), new Color(0.78f, 0.20f, 0.16f)), _ => (new Color(0.92f, 0.93f, 0.90f), new Color(0.86f, 0.87f, 0.84f)),
        };
        Godot.Collections.Array parts = shape.SurfaceGetArrays(0);
        Color[] colours = parts[(int)Mesh.ArrayType.Color].AsColorArray();
        Vector2[] joints = parts[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        for (int n = 0; n < colours.Length; n++) colours[n] = (joints[n].X > 1.5f ? tips : body).SrgbToLinear();
        parts[(int)Mesh.ArrayType.Color] = colours;
        var own = new ArrayMesh();
        Handed.Surface(own, parts);
        _birds = Throng.Under(this, own, new ShaderMaterial { Shader = Ahead.Load<Shader>("res://gull.gdshader") }, Landscape.Field(land, new Vector3(-400, -50, -400), new Vector3(800, 300, 800)), GeometryInstance3D.ShadowCastingSetting.Off);
        for (int n = 0; n < Most; n++)
        {
            // By lot, and thickest in the middle: in an even order one sees the pattern from above.
            Vector3 luck = new(_dice.NextSingle() * 2 - 1, _dice.NextSingle() * 2 - 1, _dice.NextSingle() * 2 - 1);
            _own[n] = luck / Math.Max(0.3f, luck.Length()) * Mathf.Pow(_dice.NextSingle(), 0.62f);
        }
    }

    /// <summary>For pictures and tests: they come now.</summary>
    public void Comes() => _wait = 0;
    public bool Flies => _gone >= 0;
    public int Count => _birds.Count;

    /// <param name="calm">Day, and no storm.</param>
    /// <param name="view">What the camera sees.</param>
    public void Show(Vector3 focus, float zoom, bool calm, float delta, Edges view)
    {
        _birds.Begin();
        if (_always && calm) (_wait, _gone) = (0, -1);
        if (_gone < 0 && (_wait -= delta) <= 0 && calm && zoom < 420)
        {
            float turn = _dice.NextSingle() * Mathf.Tau;
            _way = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
            _start = focus with { Y = 0 } - _way * From + new Vector3(_way.Z, 0, -_way.X) * (_dice.NextSingle() * 110 - 55);
            (_gone, _bends, _ground) = (_always ? From : 0, _dice.NextSingle() * Mathf.Tau, _land.HeightAt(focus.X, focus.Z));
        }
        if (_gone >= 0)
        {
            _gone += delta * (_kind == Kind.Cloud ? 15 : _kind == Kind.Wedge ? 14 : 10);
            _ground = Mathf.Lerp(_ground, Math.Max(0, _land.HeightAt(_start.X + _way.X * _gone, _start.Z + _way.Z * _gone)), 1 - Mathf.Exp(-0.5f * delta));
            if (_gone > From * 2 + 80) (_gone, _wait) = (-1, 55 + 60 * _dice.NextSingle());
            else if (view.See(Along(_gone) with { Y = _ground + High }, Wide)) Put(zoom); // most of their way lies outside the view
        }
        _birds.End();
    }

    private Vector3 Along(float far) => _start + _way * far + new Vector3(_way.Z, 0, -_way.X) * ((_kind == Kind.Cloud ? 26 : 12) * Mathf.Sin(far / 46 + _bends) + (_kind == Kind.Cloud ? 9 * Mathf.Sin(far / 17 + _bends * 2) : 0));

    private void Put(float zoom)
    {
        int all = _kind switch { Kind.Cloud => Most, Kind.Wedge => 21, Kind.String => 24, _ => 17 };
        // From high above they are a little larger than life, or they would be dust.
        float size = (_kind == Kind.Cloud ? 0.34f : _kind == Kind.Wedge ? 0.85f : 0.95f) * Mathf.Lerp(1, 1.7f, Mathf.SmoothStep(60, 240, zoom)), time = _gone / 12;
        float long_ = 15 + 7 * Mathf.Sin(time * 0.9f), wide = 10 + 5 * Mathf.Sin(time * 1.3f + 2), high = 5 + 2.5f * Mathf.Sin(time * 1.1f + 4);
        for (int n = 0; n < all; n++)
        {
            float luck = n * 0.377f % 1;
            Vector3 off = _kind switch
            {
                Kind.Cloud => new Vector3(_own[n].X * wide + 1.4f * Mathf.Sin(time * 3.1f + n), _own[n].Y * high, (_own[n].Z + 0.5f * _own[n].X * Mathf.Sin(time * 0.7f)) * long_ + 1.4f * Mathf.Sin(time * 2.3f + n * 1.7f)),
                Kind.Wedge => new Vector3(((n + 1) / 2) * 1.9f * (n % 2 == 0 ? 1 : -1) * (n % 2 == 0 ? 1 : 0.8f), 0.3f * Mathf.Sin(time * 2 + n), -((n + 1) / 2) * 2.1f - 0.3f * Mathf.Sin(time * 1.4f + n * 2)),
                Kind.String => new Vector3(0.6f * Mathf.Sin(n * 0.7f + time * 1.2f), 0.8f * Mathf.Sin(n * 0.55f - time * 1.5f), -n * 2.5f),
                _ => new Vector3((luck - 0.5f) * 26, 3 * Mathf.Sin(n * 2.1f + time), (n * 0.618f % 1 - 0.5f) * 30 + 2 * Mathf.Sin(time + n)),
            };
            // Each follows the way at its own place on it, so that a turn runs through all of them like a wave.
            float far = _gone + off.Z;
            Vector3 middle = Along(far), ahead = (Along(far + 0.6f) - Along(far - 0.6f)).Normalized(), side = new(ahead.Z, 0, -ahead.X);
            float curve = (Along(far + 5) - middle).Normalized().Cross((middle - Along(far - 5)).Normalized()).Y;
            Vector3 at = (middle + side * (off.X + off.Y * curve * 6)) with { Y = _ground + High + off.Y };
            Basis turn = Basis.LookingAt(-ahead, Vector3.Up) * new Basis(Vector3.Back, Math.Clamp(curve * 5, -0.9f, 0.9f));
            float glides = _kind is Kind.Cloud or Kind.Wedge ? 0.8f : 0.35f + 0.5f * Mathf.SmoothStep(-0.3f, 0.3f, Mathf.Sin(time * 0.9f + n * 0.5f));
            _birds.Put(new Transform3D(turn.Scaled(Vector3.One * size * (0.9f + 0.2f * luck)), at), Colors.White, new Color(glides, (time * (_kind == Kind.Cloud ? 42 : 17) + n * 2.4f) % Mathf.Tau, 0, 0));
        }
    }
}
