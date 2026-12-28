using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A stream of lava, from the first glow to the black rock that is left of it. One sheet of triangles as large as all of it
/// will be: the shader lifts each point when the lava gets there. How high it is and when it comes is what the rules say.
/// </summary>
public sealed partial class LavaModel : Node3D
{
    private readonly float _thickens;               // seconds from the first lava at a place to its whole height
    private readonly ShaderMaterial _paint;
    private readonly Landscape _land;
    private readonly (int Point, float Old, float Top, float When)[] _points;
    private readonly float _from, _until;
    /// <summary>Places where the lava ends up over the sea or the flats, with the second in which it comes, for the steam.</summary>
    public readonly (Vector3 Place, float When)[] Shore;
    /// <summary>All of it in a loose order, with the second in which it comes: for smoke, fire and trees.</summary>
    public readonly (Vector3 Place, float When)[] Field;

    public LavaModel(Upheaval one, WildPlace plan, Map map, Landscape land, string shader = "lava", float thickens = 7)
    {
        (_paint, _thickens) = (new ShaderMaterial { Shader = GD.Load<Shader>($"res://{shader}.gdshader") }, thickens);
        (_land, _from, _until) = (land, one.From / (float)Tide.TicksPerSecond, one.Until / (float)Tide.TicksPerSecond);
        var cells = new Dictionary<(int, int), (float Top, float When)>();
        for (int n = 0; n < one.Cells.Length; n++) cells[(one.Cells[n] % map.Width, one.Cells[n] / map.Width)] = (one.Tops[n] / 1000f, one.When[n] / (float)Tide.TicksPerSecond);
        // One more ring around it, a little below the ground, so that its edge goes into the earth.
        var all = new Dictionary<(int X, int Z), (float Top, float When)>(cells);
        for (int ring = 0; ring < 2; ring++)
            foreach (((int x, int z), (float _, float when)) in all.ToArray())
                for (int n = 0; n < 9; n++)
                    if ((x + n % 3 - 1, z + n / 3 - 1) is var beside && !all.ContainsKey(beside)) all[beside] = (land.HeightAt(beside.Item1 * 2 + 1, beside.Item2 * 2 + 1) - 0.7f, when + 0.8f);
        var number = new Dictionary<(int, int), int>();
        var (places, normals, along, times, tones) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Vector2>(), new List<Color>());
        foreach (((int x, int z), (float top, float when)) in all)
        {
            number[(x, z)] = places.Count;
            float px = x * 2 + 1, pz = z * 2 + 1, old = land.HeightAt(px, pz);
            places.Add(new Vector3(px, top, pz));
            float Top(int dx, int dz) => all.TryGetValue((x + dx, z + dz), out var there) ? Math.Max(there.Top, land.HeightAt(px + dx * 2, pz + dz * 2)) : land.HeightAt(px + dx * 2, pz + dz * 2);
            normals.Add(new Vector3(Top(-1, 0) - Top(1, 0), 4, Top(0, -1) - Top(0, 1)).Normalized());
            (float run, Vector2 way, float core) = Along(plan, px, pz);
            along.Add(way);
            times.Add(new Vector2(when, core));
            tones.Add(new Color(Math.Clamp((old + 20) / 80, 0, 1), Math.Clamp(new Vector2(px - plan.Peak[0], pz - plan.Peak[1]).Length() / 100, 0, 1), Math.Clamp(run / 600, 0, 1)));
        }
        var corners = new List<int>();
        foreach ((int x, int z) in all.Keys)
            if (number.TryGetValue((x + 1, z), out int b) && number.TryGetValue((x, z + 1), out int c) && number.TryGetValue((x + 1, z + 1), out int d)) corners.AddRange([number[(x, z)], b, c, b, d, c]);
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = places.ToArray();
        data[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        data[(int)Mesh.ArrayType.TexUV] = along.ToArray();
        data[(int)Mesh.ArrayType.TexUV2] = times.ToArray();
        data[(int)Mesh.ArrayType.Color] = tones.ToArray();
        data[(int)Mesh.ArrayType.Index] = corners.ToArray();
        var mesh = new ArrayMesh();
        Handed.Surface(mesh, data);
        _paint.SetShaderParameter("begins", _from);
        _paint.SetShaderParameter("ends", _until);
        _paint.SetShaderParameter("thickens", _thickens);
        AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.On });

        // The same surface for every metre, for whoever stands on it.
        var points = new List<(int, float, float, float)>();
        foreach ((int x, int z) in cells.Keys)
            for (int n = 0; n < 4; n++)
            {
                int mx = x * 2 + n % 2, mz = z * 2 + n / 2;
                float fx = (mx + 0.5f - 1) / 2, fz = (mz + 0.5f - 1) / 2, old = land.HeightAt(mx + 0.5f, mz + 0.5f);
                int cx = Mathf.FloorToInt(fx), cz = Mathf.FloorToInt(fz);
                float Of(int dx, int dz) => all.TryGetValue((cx + dx, cz + dz), out var there) ? there.Top : old;
                float top = Mathf.Lerp(Mathf.Lerp(Of(0, 0), Of(1, 0), fx - cx), Mathf.Lerp(Of(0, 1), Of(1, 1), fx - cx), fz - cz);
                if (top > old) points.Add((land.PointAt(mx, mz), old, top, cells[(x, z)].When));
            }
        _points = [.. points];
        var random = new Random(9);
        Field = [.. cells.OrderBy(_ => random.Next()).Select(c => (new Vector3(c.Key.Item1 * 2 + 1, c.Value.Top, c.Key.Item2 * 2 + 1), c.Value.When))];
        Shore = [.. Field.Where(f => land.HeightAt(f.Place.X, f.Place.Z) < Landscape.FloodLine - 1).Take(500)];
    }

    /// <summary>How far along the nearest stream a place is, in m, where it flows there, and how much it belongs to its middle.</summary>
    private static (float Run, Vector2 Way, float Core) Along(WildPlace plan, float x, float z)
    {
        (float run, float core, float least) = (0, 0, float.MaxValue);
        Vector2 flows = Vector2.Zero;
        var at = new Vector2(x, z);
        foreach (Bend[] stream in plan.Streams)
        {
            float gone = 0;
            for (int n = 0; n + 1 < stream.Length; n++)
            {
                Vector2 a = new(stream[n].X, stream[n].Z), b = new(stream[n + 1].X, stream[n + 1].Z), way = b - a;
                float part = Mathf.Clamp((at - a).Dot(way) / way.LengthSquared(), 0, 1), far = at.DistanceTo(a + way * part), half = Mathf.Lerp(stream[n].Half, stream[n + 1].Half, part);
                flows += way.Normalized() * Mathf.Exp(-far * far / 300);           // so it turns softly from one piece to the next
                float reach = far / half;
                if (reach < least) { least = reach; run = gone + part * way.Length() + (stream == plan.Streams[0] ? 0 : 300); }
                core = Math.Max(core, Mathf.Clamp(1.12f - reach, 0, 1) * (stream == plan.Streams[0] ? 1 : 0.72f));
                gone += way.Length();
            }
        }
        return (run, flows.LengthSquared() > 0.0001f ? flows.Normalized() : Vector2.Right, core);
    }

    /// <summary>How high the lava stands at a point, from 0 to 1, so many seconds after it came. The same as in lava.gdshader.</summary>
    private float Risen(float since) => since <= 0 ? 0 : Mathf.SmoothStep(-1.5f, _thickens, since);

    private float _raisedAt = float.NegativeInfinity, _shownAt = float.NegativeInfinity;

    /// <param name="now">Seconds of the match.</param>
    /// <returns>Whether the ground has got its last height just now.</returns>
    public bool Show(float now, float level)
    {
        Visible = now > _from - 0.1f;
        _paint.SetShaderParameter("now", now);
        _paint.SetShaderParameter("level", level);
        if (!Visible) return false;
        // What stands on the ground asks once a second is enough; the shore of the sea follows more slowly.
        bool last = now >= _until + 1 && _raisedAt < _until + 1;
        if (last || now < _until && now - _raisedAt >= 1)
        {
            foreach ((int point, float old, float top, float when) in _points) if (now - _from > when) _land.Raise(point, Mathf.Lerp(old, top, Risen(now - _from - when)));
            _raisedAt = now;
        }
        if (last || now - _shownAt >= 30 && now < _until) { _land.ShowRaised(); _shownAt = now; } // each time is a large picture for the graphics card
        return last;
    }
}
