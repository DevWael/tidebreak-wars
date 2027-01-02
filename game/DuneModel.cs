using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A dune in its gate, as much of it as has come. The ground below stays as it is: the sheet rises out of it and sinks into it again.</summary>
public sealed partial class DuneModel : Node3D
{
    private readonly ShaderMaterial _paint = new() { Shader = GD.Load<Shader>("res://dune.gdshader") };
    private readonly Landscape _land;
    private readonly (int Point, float Old, float Top, float When)[] _points;
    private float _shown = -1;

    public DuneModel(Dune dune, Map map, Landscape land)
    {
        _land = land;
        DuneGate gate = dune.Gate;
        var tops = new Dictionary<(int X, int Z), float>();
        for (int n = 0; n < dune.Cells.Length; n++) tops[(dune.Cells[n] % map.Width, dune.Cells[n] / map.Width)] = dune.Tops[n] / 1000f;
        // Two more rings that go down into the earth.
        var all = new Dictionary<(int X, int Z), float>(tops);
        for (int ring = 0; ring < 2; ring++)
            foreach ((int x, int z) in all.Keys.ToArray())
                for (int n = 0; n < 9; n++)
                    if ((x + n % 3 - 1, z + n / 3 - 1) is var beside && !all.ContainsKey(beside)) all[beside] = land.HeightAt(beside.Item1 * 2 + 1, beside.Item2 * 2 + 1) - 0.25f - 0.5f * ring;
        float Behind(float x, float z) => ((x - gate.Place[0] / 1000f) * gate.Way[0] + (z - gate.Place[1] / 1000f) * gate.Way[1]) / 1000;
        float When(float x, float z) => Mathf.Clamp((Behind(x, z) + 54) / 90, 0, 1);
        var number = new Dictionary<(int, int), int>();
        var (places, normals, along, times, tones) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Vector2>(), new List<Color>());
        foreach (((int x, int z), float top) in all)
        {
            number[(x, z)] = places.Count;
            float px = x * 2 + 1, pz = z * 2 + 1, old = land.HeightAt(px, pz);
            float Top(int dx, int dz) => all.TryGetValue((x + dx, z + dz), out float there) ? Math.Max(there, land.HeightAt(px + dx * 2, pz + dz * 2)) : land.HeightAt(px + dx * 2, pz + dz * 2);
            places.Add(new Vector3(px, tops.ContainsKey((x, z)) ? Math.Max(top, old + 0.04f) : top, pz));
            normals.Add(new Vector3(Top(-1, 0) - Top(1, 0), 4, Top(0, -1) - Top(0, 1)).Normalized());
            along.Add(new Vector2(Behind(px, pz), 0));
            times.Add(new Vector2(When(px, pz), old));
            tones.Add(new Color(Mathf.Clamp((top - old) / 12, 0, 1), 0, 0));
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
        AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _paint });

        var points = new List<(int, float, float, float)>();
        foreach ((int x, int z) in tops.Keys)
            for (int n = 0; n < 4; n++)
            {
                int mx = x * 2 + n % 2, mz = z * 2 + n / 2;
                float fx = (mx - 0.5f) / 2, fz = (mz - 0.5f) / 2, old = land.HeightAt(mx + 0.5f, mz + 0.5f);
                int cx = Mathf.FloorToInt(fx), cz = Mathf.FloorToInt(fz);
                float Of(int dx, int dz) => all.TryGetValue((cx + dx, cz + dz), out float there) ? there : old;
                float top = Mathf.Lerp(Mathf.Lerp(Of(0, 0), Of(1, 0), fx - cx), Mathf.Lerp(Of(0, 1), Of(1, 1), fx - cx), fz - cz);
                if (top > old) points.Add((land.PointAt(mx, mz), old, top, When(mx + 0.5f, mz + 0.5f)));
            }
        _points = [.. points];
    }

    /// <param name="lies">How much of it lies there, from 0 to 1.</param>
    /// <returns>Whether the ground has got its last height just now.</returns>
    public bool Show(float lies, float now, bool storm)
    {
        Visible = lies > 0;
        _paint.Tell("raised", lies);
        _paint.Tell("blows", storm ? 1f : 0.12f);
        _paint.Tell("now", now);
        if (lies == _shown || _shown >= 0 && lies is > 0 and < 1 && Math.Abs(lies - _shown) < 0.04f) return false; // what stands on it asks for the height
        bool begins = _shown < 0;
        _shown = lies;
        foreach ((int point, float old, float top, float when) in _points) _land.Raise(point, Mathf.Lerp(old, top, Mathf.SmoothStep(0, 1, Mathf.Clamp(lies * 1.5f - when * 0.5f, 0, 1))));
        return !begins && lies is 0 or 1;
    }

    /// <summary>The land has its old heights again: a replay went back.</summary>
    public void Forget() => _shown = -1;
}
