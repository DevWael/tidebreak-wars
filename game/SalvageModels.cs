using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// What lies on the seabed for whoever comes first: the salvage fields, with fewer heaps the more is taken, and what is
/// left of lost units. The sea covers them, so a wreck of a ship comes into view when the water goes.
/// </summary>
public partial class SalvageModels : Node3D
{
    private const int Heaps = 7;
    private const float Long = 8.3f;      // of the model, in m
    private const float FinerAbove = 110; // points on the screen that a heap is long
    private readonly Throng _near, _far, _shadows;
    private readonly Vector3[] _places;
    private readonly Landscape _land;
    private readonly Edges _edges = new();

    public SalvageModels(Map map, Landscape land)
    {
        _land = land;
        _places = [.. map.Salvage.Select(cell => Snapshot.OnGround(map, cell))];
        Mesh[] levels = UnitModels.LoadLevels("res://assets/scenery/salvage.glb");
        ShaderMaterial paint = Scenery.Paint("salvage");
        paint.SetShaderParameter("tint", new Vector3(1.35f, 1.15f, 0.85f)); // rust and brass, to stand out from the sand
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        _near = Throng.Under(this, levels[2], paint, field, GeometryInstance3D.ShadowCastingSetting.Off, more: false);
        _far = Throng.Under(this, levels[3], paint, field, GeometryInstance3D.ShadowCastingSetting.Off, more: false);
        _shadows = Throng.Under(this, levels[3], paint, field, GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, more: false);
    }

    public Vector3 PlaceOf(int field) => _places[field];

    /// <summary>Lava lies over these fields now.</summary>
    public Func<Vector3, bool>? Buried { get; set; }

    /// <summary>The land has changed.</summary>
    public void Reground(Map map) { for (int f = 0; f < _places.Length; f++) _places[f] = Snapshot.OnGround(map, map.Salvage[f]); }

    /// <param name="left">What is left in each field, from 0 to 1.</param>
    /// <param name="wrecks">Where wrecks lie that can be collected.</param>
    public void Show(Camera3D camera, ReadOnlySpan<float> left, List<Vector3> wrecks)
    {
        _edges.Look(camera);
        foreach (Throng group in (ReadOnlySpan<Throng>)[_near, _far, _shadows]) group.Begin();
        for (int f = 0; f < _places.Length; f++)
        {
            if (left[f] <= 0 || Buried?.Invoke(_places[f]) == true || !_edges.See(_places[f], 9 + Slack)) continue;
            for (int n = 0; n < Heaps; n++)
            {
                // Each heap is worth a part of the field and sinks into the sand while that part is taken.
                float heap = Math.Clamp(left[f] * Heaps - n, 0, 1);
                if (heap <= 0) break;
                float angle = f * 1.3f + n * 2.4f, far = n == 0 ? 0 : 5.2f + 3.2f * (n % 2);
                Put(_places[f].X + far * Mathf.Sin(angle), _places[f].Z + far * Mathf.Cos(angle), angle * 2, 0.62f + 0.07f * (n * 5 % 4), 1.6f * (1 - heap));
            }
        }
        foreach (Vector3 place in wrecks) Put(place.X, place.Z, place.X * 3.1f + place.Z, 0.42f, 0);
        foreach (Throng group in (ReadOnlySpan<Throng>)[_near, _far, _shadows]) group.End();
    }

    private const float Slack = 12; // m; the shadow of something beside the picture can still lie in it

    private void Put(float x, float z, float turn, float size, float sunk)
    {
        var place = new Vector3(x, _land.HeightAt(x, z) - sunk, z);
        if (!_edges.See(place, Long * size + Slack)) return;
        var where = new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * size), place);
        (_edges.PointsOf(place, Long * size) > FinerAbove ? _near : _far).Put(where, new Color(1, 0, 0));
        _shadows.Put(where, new Color(1, 0, 0));
    }
}
