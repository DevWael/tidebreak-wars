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
    private readonly MultiMesh _fields, _wrecks;
    private readonly Vector3[] _places;
    private readonly Landscape _land;

    public SalvageModels(Map map, Landscape land)
    {
        _land = land;
        _places = [.. map.Salvage.Select(cell => Snapshot.OnGround(map, cell))];
        Mesh[] levels = UnitModels.LoadLevels("res://assets/scenery/salvage.glb");
        ShaderMaterial paint = Scenery.Paint("salvage");
        paint.SetShaderParameter("tint", new Vector3(1.35f, 1.15f, 0.85f)); // rust and brass, to stand out from the sand
        _fields = Add(levels[2], paint, Math.Max(1, _places.Length * Heaps));
        _wrecks = Add(levels[2], paint, 90);
    }

    private MultiMesh Add(Mesh mesh, Material paint, int count)
    {
        var group = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = count, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = group, MaterialOverride = paint, CustomAabb = Landscape.Field(_land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
        return group;
    }

    public Vector3 PlaceOf(int field) => _places[field];

    /// <param name="left">What is left in each field, from 0 to 1.</param>
    /// <param name="wrecks">Where wrecks lie that can be collected.</param>
    public void Show(ReadOnlySpan<float> left, List<Vector3> wrecks)
    {
        int shown = 0;
        for (int f = 0; f < _places.Length; f++)
            for (int n = 0; n < Heaps; n++)
            {
                // Each heap is worth a part of the field and sinks into the sand while that part is taken.
                float heap = Math.Clamp(left[f] * Heaps - n, 0, 1);
                if (heap <= 0) break;
                float angle = f * 1.3f + n * 2.4f, far = n == 0 ? 0 : 5.2f + 3.2f * (n % 2);
                Put(_fields, shown++, _places[f].X + far * Mathf.Sin(angle), _places[f].Z + far * Mathf.Cos(angle), angle * 2, 0.62f + 0.07f * (n * 5 % 4), 1.6f * (1 - heap));
            }
        _fields.VisibleInstanceCount = shown;
        shown = 0;
        foreach (Vector3 place in wrecks) Put(_wrecks, shown++, place.X, place.Z, place.X * 3.1f + place.Z, 0.42f, 0);
        _wrecks.VisibleInstanceCount = shown;
    }

    private void Put(MultiMesh group, int index, float x, float z, float turn, float size, float sunk)
    {
        Crowds.MakeRoom(group, index);
        group.SetInstanceTransform(index, new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * size), new Vector3(x, _land.HeightAt(x, z) - sunk, z)));
        group.SetInstanceColor(index, new Color(1, 0, 0));
    }
}
