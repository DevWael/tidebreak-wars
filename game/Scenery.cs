using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Trees, rocks, wrecks and buildings. Nothing here blocks a unit in the rules, so big things only stand where no
/// unit can go: on cliff edges and outside the map. On the battlefield there are only pebbles and small plants.
/// </summary>
public partial class Scenery : Node3D
{
    private const int Piece = 96; // m; objects of one piece of the world are drawn together
    private readonly Landscape _land;
    private readonly Random _random = new(1961);
    private readonly Dictionary<(string Name, bool Small, int X, int Z), List<(Transform3D Where, float Shade)>> _placed = [];
    private static readonly HashSet<string> Trees = ["palm", "pine", "shrub", "pine-scorched"];

    public Scenery(Landscape land)
    {
        _land = land;
        AddCliffs();
        AddFlats();
        AddIslands();
        AddLandmarks();
        Build();
    }

    private float Any(float from, float to) => from + (to - from) * _random.NextSingle();
    private bool Chance(double part) => _random.NextDouble() < part;

    /// <param name="sink">How deep it stands in the ground, in m.</param>
    private void Put(string name, float x, float z, float size = 1, float? turn = null, float sink = 0, float lean = 0, float? height = null)
    {
        var place = new Vector3(x, (height ?? _land.HeightAt(x, z)) - sink, z);
        var basis = new Basis(Vector3.Up, turn ?? Any(0, Mathf.Tau));
        if (lean > 0) basis = new Basis(new Vector3(Any(-1, 1), 0, Any(-1, 1.01f)).Normalized(), Any(0, lean)) * basis;
        var key = (name, size < 0.45f, Mathf.FloorToInt(x / Piece), Mathf.FloorToInt(z / Piece));
        if (!_placed.TryGetValue(key, out var list)) _placed[key] = list = [];
        list.Add((new Transform3D(basis.Scaled(Vector3.One * size), place), Any(0.82f, 1.1f)));
    }

    private float Slope(float x, float z) => 1 - _land.NormalAt(x, z, 1.5f).Y;

    // Boulders on the cliffs, trees along the top. Seen from the map this is the steep edge where nobody drives.
    private void AddCliffs()
    {
        for (float z = 1; z < Landscape.MapHigh; z += 2)
            for (float x = 1; x < Landscape.MapWide; x += 2)
            {
                float px = x + Any(-1, 1), pz = z + Any(-1, 1), height = _land.HeightAt(px, pz), slope = Slope(px, pz);
                if (slope > 0.22f)
                {
                    if (Chance(0.13)) Put(Chance(0.55) ? "boulder" : "rocks", px, pz, Any(0.45f, 1.0f), sink: 0.5f, lean: 0.5f);
                }
                else if (height > 5.5f && NearCliff(px, pz, 5.5f) && !NearRamp(px, pz))
                {
                    float grove = Landscape.Noise(px, pz, 24, 40);
                    if (Chance(grove > 0.02f ? 0.17 : 0.03)) Put("pine", px, pz, Any(0.95f, 1.5f), sink: 0.15f);
                    else if (Chance(0.08)) Put("shrub", px, pz, Any(0.8f, 1.4f));
                }
                else if (height is > 1.2f and < 2.2f && NearCliff(px, pz, 4) && !NearRamp(px, pz))
                {
                    if (Chance(0.035)) Put("palm", px, pz, Any(0.8f, 1.2f), sink: 0.1f, lean: 0.12f);
                    else if (Chance(0.03)) Put("shrub", px, pz, Any(0.6f, 1));
                }
            }
    }

    private bool NearCliff(float x, float z, float reach)
    {
        for (int n = 0; n < 8; n++)
        {
            (float sin, float cos) = MathF.SinCos(n * Mathf.Tau / 8);
            if (Math.Abs(_land.HeightAt(x + cos * reach, z + sin * reach) - _land.HeightAt(x, z)) > 2.6f) return true;
        }
        return false;
    }

    /// <summary>The ramps and the way to them stay open. See Map.Shape for the numbers.</summary>
    private static bool NearRamp(float x, float z)
    {
        if (z > Landscape.MapHigh / 2f) (x, z) = (Landscape.MapWide - x, Landscape.MapHigh - z);
        return x > 168 && x < 224 && Math.Abs(z - 91) < 22 || z > 158 && z < 210 && Math.Abs(x - 101) < 22;
    }

    // Small enough to drive over: pebbles, coral in the pools, tufts of green.
    private void AddFlats()
    {
        for (int n = 0; n < 5200; n++)
        {
            float x = Any(2, Landscape.MapWide - 2), z = Any(2, Landscape.MapHigh - 2), height = _land.HeightAt(x, z);
            if (Slope(x, z) > 0.12f) continue;
            float patch = Landscape.Noise(x, z, 31, 23) + 0.4f * Landscape.Noise(x, z, 9, 21); // the reefs of the ground
            if (height > 4) { if (Chance(0.05) && !NearRamp(x, z)) Put("shrub", x, z, Any(0.3f, 0.44f)); }
            else if (height < 1.2f && height > -1.5f)
            {
                if (patch > 0.36f && Chance(0.5)) Put(Chance(0.6) ? "rocks" : "boulder", x, z, Any(0.12f, 0.3f), sink: 0.05f, lean: 0.4f);
                else if (height < 0.05f && Chance(0.35)) Put("coral", x, z, Any(0.25f, 0.42f), sink: 0.1f);
                else if (Chance(0.05)) Put("rocks", x, z, Any(0.08f, 0.16f), sink: 0.03f);
            }
            else if (height < -1.5f && Chance(0.4)) Put(Chance(0.6) ? "coral" : "rocks", x, z, Any(0.6f, 1.2f), sink: 0.2f);
            else if (height > 1.2f && Chance(0.12)) Put(Chance(0.5) ? "rocks" : "shrub", x, z, Any(0.12f, 0.3f), sink: 0.03f);
        }
    }

    private void AddIslands()
    {
        foreach ((float ix, float iz, float radius, float top) in Landscape.Islands)
            for (int n = 0; n < radius * radius * 0.10f; n++)
            {
                float turn = Any(0, Mathf.Tau), away = radius * 1.35f * MathF.Sqrt(_random.NextSingle()), x = ix + MathF.Cos(turn) * away, z = iz + MathF.Sin(turn) * away;
                if (x > -5 && x < Landscape.MapWide + 5 && z > -5 && z < Landscape.MapHigh + 5) continue;
                float height = _land.HeightAt(x, z), slope = Slope(x, z);
                if (slope > 0.2f) { if (Chance(0.75)) Put(Chance(0.5) ? "boulder" : "rocks", x, z, Any(0.7f, 1.6f), sink: 0.6f, lean: 0.5f); }
                else if (height > 3.6f) { if (Chance(Landscape.Noise(x, z, 20, 41) > -0.1f ? 0.8 : 0.12)) Put(Chance(0.85) ? "pine" : "shrub", x, z, Any(1, 1.7f), sink: 0.15f); }
                else if (height > 0.9f) { if (Chance(0.10)) Put(Chance(0.6) ? "palm" : "rocks", x, z, Any(0.8f, 1.2f), sink: 0.15f, lean: 0.12f); }
                else if (height > -4 && Chance(0.12)) Put("rocks", x, z, Any(0.8f, 2), sink: 0.5f, lean: 0.4f);
            }
    }

    // Everything here is outside the map.
    private void AddLandmarks()
    {
        Put("lighthouse", 226, -36, 1.15f, 0.4f, 0.3f);
        Put("lighthouse", 214, 438, 1.15f, 3.5f, 0.3f);
        Put("shipwreck", 92, -56, 1.2f, 2.1f, 1.2f, 0.15f);
        Put("shipwreck", 536, 268, 1.2f, 0.7f, 1.0f, 0.15f);
        Put("shipwreck", 74, 452, 1.1f, 4.4f, 1.2f, 0.15f);
        Put("tide-station", -20, 214, 1.2f, 1.6f, height: -1.6f);
        Put("tide-station", 468, 186, 1.2f, 4.7f, height: -1.6f);
        Put("pier", 462, 332, 1.3f, 1.57f, height: -0.6f);
        Put("pier", -16, 68, 1.3f, 1.57f, height: -0.6f);
        Put("fishing-hut", -33, 60, 1.2f, 1.2f, height: 0.4f);
        Put("fishing-hut", 480, 340, 1.2f, 4.4f, height: 0.4f);
        Put("fishing-hut", 238, -24, 1.1f, 0.2f, height: 0.2f);
        Put("salvage", 356, -70, 1.3f);
        Put("tank-wreck", -34, 318, 1, 0.8f, 0.4f, 0.1f);
        Put("tank-wreck", 380, 462, 1, 2.8f, 0.4f, 0.1f);
        Put("salvage", 544, 292, 1.2f);
        for (int n = 0; n < 5; n++) Put("pine-scorched", -34 + Any(-9, 9), 322 + Any(-9, 9), Any(0.8f, 1.1f));
        foreach ((float x, float z) in ((float, float)[])[(-28, 74), (-30, 66), (476, 326), (232, -30), (220, 430)]) Put(Chance(0.5) ? "crates" : "drums", x, z, 1, sink: 0.05f);
    }

    private void Build()
    {
        foreach (string name in _placed.Keys.Select(k => k.Name).Distinct().Order())
        {
            Mesh[] levels = UnitModels.LoadLevels($"res://assets/scenery/{name}.glb");
            ShaderMaterial paint = Paint(name);
            if (OS.GetCmdlineUserArgs().Contains("--times")) GD.Print($"{name}: {_placed.Where(p => p.Key.Name == name).Sum(p => p.Value.Count)} x {string.Join(' ', levels.Select(l => l.GetFaces().Length / 3))}");
            float size = levels[0].GetAabb().GetLongestAxisSize();
            foreach (var group in _placed.Where(p => p.Key.Name == name))
            {
                // The coarse shapes are for objects that are small on the screen. Pebbles never need more.
                if (group.Key.Small) { AddGroup(group.Value, levels[Trees.Contains(name) ? 4 : 3], paint, 0, 330, false); continue; }
                float middle = Trees.Contains(name) ? 100 : size * 11, far = Trees.Contains(name) ? 200 : size * 24;
                AddGroup(group.Value, levels[Trees.Contains(name) ? 2 : 1], paint, 0, middle, true);
                AddGroup(group.Value, levels[Trees.Contains(name) ? 3 : 2], paint, middle, far, true);
                AddGroup(group.Value, levels[Trees.Contains(name) ? 4 : 3], paint, far, 0, true);
            }
        }
    }

    public static ShaderMaterial Paint(string name)
    {
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://scenery.gdshader") };
        paint.SetShaderParameter("colour_map", GD.Load<Texture2D>($"res://assets/scenery/{name}_colour.webp"));
        paint.SetShaderParameter("detail_map", GD.Load<Texture2D>($"res://assets/scenery/{name}_detail.webp"));
        paint.SetShaderParameter("sway", name switch { "palm" => 0.35f, "pine" => 0.14f, "shrub" => 0.10f, _ => 0f });
        if (name is "pine") paint.SetShaderParameter("tint", new Vector3(1.05f, 1.1f, 0.85f));
        return paint;
    }

    private void AddGroup(List<(Transform3D Where, float Shade)> objects, Mesh mesh, Material paint, float from, float to, bool shadow)
    {
        // The group stands in the middle of its objects, because its distance decides which level is drawn.
        Vector3 middle = objects.Aggregate(Vector3.Zero, (sum, o) => sum + o.Where.Origin) / objects.Count;
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = objects.Count };
        for (int n = 0; n < objects.Count; n++)
        {
            group.SetInstanceTransform(n, objects[n].Where with { Origin = objects[n].Where.Origin - middle });
            group.SetInstanceColor(n, new Color(objects[n].Shade, 0, 0));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, Position = middle, VisibilityRangeBegin = from, VisibilityRangeEnd = to, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
