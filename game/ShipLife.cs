using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What a ship does while it waits, besides its crew (Dressing.cs). All places are in m of its model: x > 0 is port, z goes ahead.</summary>
/// <param name="Funnels">Where its smoke comes out, and how thick it is there.</param>
/// <param name="Coal">0 pale steam, 1 the smoke of coal.</param>
/// <param name="Drains">How far ahead of the middle water runs out of its side; below 0 on starboard. The side itself is read from the model.</param>
/// <param name="Talks">From where it talks to other ships with a lamp.</param>
public sealed record ShipWays(Vector4[]? Funnels = null, float Coal = 0, (float Z, bool Port)[]? Drains = null, Vector3? Talks = null, int Birds = 0, Vector3[]? Sheds = null);

/// <summary>
/// Water that runs out of ships and off hulls that leave the sea, and the birds that follow some of them. One drawing for all streams, one for all birds.
/// All of it is for the eye: no rule knows of it. Who does what is in the table below, and Battle.ShipLife.cs calls it. docs/ships.md
/// </summary>
public sealed partial class ShipLife : Node3D
{
    public static readonly Dictionary<string, ShipWays> Ways = new()
    {
        ["lamplighter"] = new(Drains: [(-5.2f, true), (-2.4f, false)], Talks: new(2.1f, 7.1f, 0.6f)),
        ["coxswain"] = new(Drains: [(-3.2f, true), (-4.4f, false)]),
        ["dovecote"] = new(Drains: [(-3.6f, true), (5.2f, false)], Talks: new(1.7f, 7.9f, 5.4f), Birds: 5),
        ["beeline"] = new(Drains: [(-9.4f, true), (-4.6f, false)], Talks: new(1.5f, 7.9f, -12.6f)),
        ["seawall"] = new(Drains: [(-9.0f, true), (-5.4f, false)], Talks: new(1.5f, 7.6f, -7.2f)),
        ["drawbridge"] = new([new(-1.75f, 6.3f, -8.3f, 0.7f)], 0.2f, [(-6.6f, true), (-7.2f, false)], new(1.6f, 7.1f, -6.1f)),
        ["ricochet"] = new([new(0, 5.2f, -8.0f, 0.5f)], 0),
        ["saltkeep"] = new([new(-1.9f, 6.9f, -7.4f, 0.55f)], 0.15f, [(-4.4f, true), (6.2f, false)]),
        ["hearthlight"] = new([new(1.72f, 8.6f, -7.6f, 0.9f), new(-1.72f, 8.6f, -7.6f, 0.9f)], 0.35f, [(-3.2f, true), (-9.6f, false)]),
        ["groundswell"] = new([new(1.25f, 8.3f, -10.4f, 1.15f), new(-1.25f, 8.3f, -10.4f, 1.15f)], 1, [(-5.6f, true), (-8.2f, false), (6.4f, true)], new(2.6f, 10.4f, -3.9f)),
        ["bristler"] = new([new(0, 5.3f, -8.9f, 0.8f)], 0.7f, [(-5.8f, true), (3.4f, false)]),
        ["splinter"] = new([new(1.6f, 2.3f, -7.9f, 0.5f), new(-1.6f, 2.3f, -7.9f, 0.5f)], 0.8f, [(-3.6f, true), (-3.0f, false)]),
        ["oxcart"] = new([new(2.9f, 7.3f, -9.2f, 1.1f), new(-2.9f, 7.3f, -9.2f, 1.1f)], 1, [(-4.6f, true), (-6.2f, false)]),
        ["black-ice"] = new([new(0, 9.0f, -11.2f, 1.1f)], 0.55f, [(-6.4f, true), (-8.8f, false)]),
        ["ninelink"] = new([new(0, 4.2f, -7.8f, 0.55f)], 0.5f, [(-8.6f, true), (1.0f, false), (8.6f, true)]),
        ["noonday"] = new(Drains: [(-3.6f, true), (-5.2f, false)]),
        ["night-net"] = new(Drains: [(-7.2f, true)], Sheds: [new(4.3f, 3.1f, -4.6f), new(-4.3f, 3.1f, -2.6f), new(4.2f, 3.0f, -1.0f), new(-4.2f, 3.0f, 0.4f)]),
        ["lenj"] = new([new(-0.9f, 6.5f, -8.4f, 0.5f)], 0.3f, [(-5.0f, true), (-6.4f, false)], Birds: 6),
        ["lenj-boat"] = new([new(0, 1.5f, -2.5f, 0.28f)], 0.7f),
        ["pike"] = new([new(0.7f, 3.6f, -9.2f, 0.6f)], 0.9f, [(-4.6f, true)]),
        ["moray"] = new(Drains: [(-4.6f, true)]),
    };

    private readonly Throng _streams, _birds;
    private readonly Dictionary<string, Vector3[]> _outlets = [], _rims = [];
    private double _clock;
    internal int Streams => _streams.Count;
    internal int Birds => _birds.Count;

    public ShipLife(Aabb field)
    {
        _streams = Throng.Under(this, Strip(), new ShaderMaterial { Shader = Ahead.Load<Shader>("res://runoff.gdshader"), RenderPriority = 2 }, field, GeometryInstance3D.ShadowCastingSetting.Off);
        _birds = Throng.Under(this, SeaLife.GullShape(), new ShaderMaterial { Shader = Ahead.Load<Shader>("res://gull.gdshader") }, field);
    }

    private bool _measured; // one model in a picture at most: reading one takes some ms
    public void Begin(float delta) { _measured = false; _clock += delta; _streams.Begin(); _birds.Begin(); }
    public void End() { _streams.End(); _birds.End(); }

    private static float Luck(int seed) { float s = Mathf.Sin(seed * 12.9898f) * 43758.547f; return s - MathF.Floor(s); }

    /// <summary>Water out of the side. A pump runs for some seconds and rests, each in its own time.</summary>
    public void Drains(int unit, UnitType type, ShipWays ways, in Transform3D pose, float level)
    {
        if (ways.Drains == null) return;
        Vector3[] outlets = OutletsOf(type, ways);
        for (int n = 0; n < outlets.Length; n++)
        {
            float own = Luck(unit * 7 + n * 3), round = (float)((_clock / (11 + 6 * own) + own) % 1), runs = Mathf.SmoothStep(0, 0.06f, round) * Mathf.SmoothStep(0.72f, 0.62f, round);
            if (runs < 0.02f) continue;
            Vector3 at = pose * outlets[n], out_ = pose.Basis.X * Math.Sign(outlets[n].X);
            float falls = at.Y - level;
            if (falls < 0.15f) continue;
            Stream(at, Mathf.Atan2(out_.X, out_.Z), falls, runs, own, 0.55f + 0.45f * Mathf.Sqrt(falls), true);
        }
    }

    /// <summary>One stream of water.</summary>
    /// <param name="turn">Where it leaps to, as a heading.</param>
    /// <param name="jet">Out of a pipe. Otherwise a curtain of drops.</param>
    public void Stream(Vector3 at, float turn, float falls, float much, float own, float leaps, bool jet) =>
        _streams.Put(new Transform3D(new Basis(Vector3.Up, turn), at), new Color(jet ? 1 : 0, 0, 0), new Color(falls, much, own, leaps));

    /// <summary>Wet nets and hulls that came out of the sea drip, most at first.</summary>
    /// <param name="much">From 1, just out of the water, to 0.</param>
    /// <param name="ground">How high lies what the drops fall on.</param>
    public void Sheds(int unit, in Transform3D pose, ReadOnlySpan<Vector3> rim, float much, Func<Vector3, float> ground)
    {
        for (int n = 0; n < rim.Length; n++)
        {
            float own = Luck(unit * 5 + n), here = much * (0.55f + 0.45f * Mathf.Sin((float)_clock * (0.7f + own) + own * 20)) * Mathf.SmoothStep(own * 0.5f, own * 0.5f + 0.2f, much);
            if (here < 0.05f) continue;
            Vector3 at = pose * rim[n], out_ = pose.Basis * new Vector3(rim[n].X, 0, rim[n].Z * 0.25f);
            float falls = at.Y - ground(at);
            if (falls is > 0.12f and < 9) Stream(at, Mathf.Atan2(out_.X, out_.Z), falls, here, own, 0.10f, false);
        }
    }

    /// <summary>Places around a hull, low on its side, from which water runs off.</summary>
    public Vector3[] RimOf(UnitType type)
    {
        if (_rims.TryGetValue(type.Model, out Vector3[]? known)) return known;
        if (_measured) return [];
        float half = UnitModels.LengthOf(type) / 2, high = type.Mover == Mover.Ship ? 1.9f : 0.95f;
        int count = Math.Clamp((int)(half * 0.9f), 3, 9);
        var rim = new List<Vector3>();
        float[] sides = SidesOf(type, high, [.. Enumerable.Range(0, count).Select(n => half * (1.7f * (n + 0.5f) / count - 0.85f))]);
        for (int n = 0; n < count; n++)
        {
            float z = half * (1.7f * (n + 0.5f) / count - 0.85f), x = sides[n];
            if (x > 0.3f) { rim.Add(new(x + 0.05f, high, z)); rim.Add(new(-x - 0.05f, high, z + 0.4f)); }
        }
        return _rims[type.Model] = [.. rim];
    }

    private Vector3[] OutletsOf(UnitType type, ShipWays ways)
    {
        if (_outlets.TryGetValue(type.Model, out Vector3[]? known)) return known;
        if (_measured) return [];
        float[] places = [.. ways.Drains!.Select(d => d.Z)], sides = SidesOf(type, 2.1f, places), low = SidesOf(type, 1.4f, places); // what hangs over the side is no side
        return _outlets[type.Model] = [.. ways.Drains!.Select((d, n) => (d, X: low[n] > 0.3f ? Math.Min(sides[n], low[n] + 0.4f) : sides[n])).Where(d => d.X > 0.3f).Select(d => new Vector3((d.X + 0.02f) * (d.d.Port ? 1 : -1), 2.1f, d.d.Z))];
    }

    /// <summary>How far its side is from the middle at some places and a height, read from the model.</summary>
    private float[] SidesOf(UnitType type, float y, float[] places)
    {
        _measured = true;
        var wide = new float[places.Length];
        string file = $"res://assets/units/{type.Model}.glb"; // no text
        if (!ResourceLoader.Exists(file) || UnitModels.LoadLevels(file)[3] is not ArrayMesh shape) return wide; // the coarse one is enough, and its lists are small
        float size = UnitModels.SizeOf(type);
        Godot.Collections.Array lists = shape.SurfaceGetArrays(0);
        Vector3[] points = lists[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] order = lists[(int)Mesh.ArrayType.Index].AsInt32Array();
        y /= size;
        // Where the line from the middle to the side leaves the last face.
        for (int n = 0; n + 2 < order.Length; n += 3)
        {
            (Vector3 a, Vector3 b, Vector3 c) = (points[order[n]], points[order[n + 1]], points[order[n + 2]]);
            float area = (b.Z - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (b.Y - a.Y);
            if (Math.Abs(area) < 1e-6f || Math.Min(a.Y, Math.Min(b.Y, c.Y)) > y || Math.Max(a.Y, Math.Max(b.Y, c.Y)) < y) continue;
            for (int k = 0; k < places.Length; k++)
            {
                float z = places[k] / size;
                float u = ((z - a.Z) * (c.Y - a.Y) - (c.Z - a.Z) * (y - a.Y)) / area, v = ((b.Z - a.Z) * (y - a.Y) - (z - a.Z) * (b.Y - a.Y)) / area;
                if (u >= 0 && v >= 0 && u + v <= 1) wide[k] = Math.Max(wide[k], (a.X + u * (b.X - a.X) + v * (c.X - a.X)) * size);
            }
        }
        return wide;
    }

    /// <summary>Birds that circle over a ship and hope for fish.</summary>
    /// <param name="calm">From 0 to 1. In a fight they go up and away.</param>
    public void Circle(int unit, int count, Vector3 over, float size, float calm, Color feathers)
    {
        if (calm <= 0.02f) return;
        for (int n = 0; n < count; n++)
        {
            float own = Luck(unit * 11 + n * 5), pace = (0.32f + 0.16f * own) * (n % 3 == 0 ? -1 : 1), turn = (float)(_clock * pace % Mathf.Tau) + own * Mathf.Tau, far = (5 + 6 * own) * (1 + 0.25f * Mathf.Sin((float)_clock * 0.21f + own * 9)) + (1 - calm) * 40;
            Vector3 at = over + new Vector3(Mathf.Sin(turn) * far, 3 + 5 * Luck(unit + n * 17) + 0.9f * Mathf.Sin((float)_clock * 0.6f + own * 12) + (1 - calm) * 20, Mathf.Cos(turn) * far * 0.8f);
            // It glides most of the time and beats its wings now and then.
            float beats = Mathf.SmoothStep(0.45f, 0.7f, Mathf.Sin((float)_clock * 0.5f + own * 30)), heads = turn + (pace > 0 ? 1 : -1) * Mathf.Pi / 2;
            Basis flies = new Basis(Vector3.Up, heads) * new Basis(Vector3.Back, (pace > 0 ? -1 : 1) * 0.35f) * Basis.FromScale(Vector3.One * size);
            _birds.Put(new Transform3D(flies, at), feathers, new Color(0.12f + 0.9f * beats, (float)(_clock * 11 + own * 40) % Mathf.Tau, 0));
        }
    }

    private static ArrayMesh Strip()
    {
        List<Vector3> points = [];
        List<Vector2> at = [], part = [];
        void Flat(int kind, int cross, int rows)
        {
            for (int r = 0; r < rows; r++)
                foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1)]) { points.Add(new(x - 0.5f, kind, (r + y) / (float)rows)); at.Add(new(x, (r + y) / (float)rows)); part.Add(new(kind, cross)); }
        }
        Flat(0, 0, 8);
        Flat(0, 1, 8);
        Flat(1, 0, 1);
        var lists = new Godot.Collections.Array();
        lists.Resize((int)Mesh.ArrayType.Max);
        (lists[(int)Mesh.ArrayType.Vertex], lists[(int)Mesh.ArrayType.Normal], lists[(int)Mesh.ArrayType.TexUV], lists[(int)Mesh.ArrayType.TexUV2]) = (points.ToArray(), points.Select(_ => Vector3.Up).ToArray(), at.ToArray(), part.ToArray());
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, lists);
        return mesh;
    }
}
