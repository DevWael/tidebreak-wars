using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Houses that have been shot down. The models stay where they are: the walls sink into themselves and turn black, and stones lie around.
public partial class Scenery
{
    private readonly List<(MultiMesh Group, int Number, Transform3D Where, Vector3 Middle)> _solid = [];
    private Task<ILookup<Vector2I, (MultiMesh Group, int Number, Transform3D Where, Vector3 Middle)>> _at = null!; // the same by place
    private Mesh? _rubble;
    private ShaderMaterial? _dust;

    /// <summary>Everything that the first house to fall needs is made while the match loads.</summary>
    private void PrepareToFall()
    {
        _at = Beside.Run(() => _solid.ToLookup(o => new Vector2I((int)o.Where.Origin.X, (int)o.Where.Origin.Z)));
        _rubble = Stone();
        _dust = Paint("boulder");
        _dust.SetShaderParameter("colour_map", Handed.Texture(Image.CreateFromData(1, 1, false, Image.Format.Rgba8, [128, 116, 100, 0])));
        _dust.SetShaderParameter("detail_map", Handed.Texture(Image.CreateFromData(1, 1, false, Image.Format.Rgba8, [128, 128, 225, 0])));
    }

    /// <summary>Puts out the lamps behind the windows of the house at a place, or lights them again.</summary>
    public void Dim(Vector3 place, bool dark)
    {
        foreach ((MultiMesh group, int n, _, _) in _at.Result[new Vector2I((int)place.X, (int)place.Z)]) group.SetInstanceColor(n, group.GetInstanceColor(n) with { A = dark ? 0 : 1 });
    }

    /// <summary>Takes one thing out of the picture while its pieces are drawn in its place, or puts it back.</summary>
    internal void Hide(Landscape.Thing thing, bool gone)
    {
        foreach ((MultiMesh group, int n, Transform3D where, Vector3 middle) in _at.Result[new Vector2I((int)thing.X, (int)thing.Z)])
            if (Math.Abs(where.Origin.X - thing.X) + Math.Abs(where.Origin.Z - thing.Z) < 0.02f) group.SetInstanceTransform(n, new Transform3D(gone ? Basis.FromScale(Vector3.One * 0.001f) : where.Basis, where.Origin - middle));
    }

    /// <summary>One thing fell with its house. For the light on the ground.</summary>
    internal event Action<Vector3>? Collapsed;

    /// <summary>Everything that stands on the ground of a house falls together.</summary>
    public void Fall(Map map, int number)
    {
        House house = map.Houses[number];
        var dice = new Random(number * 7919 + 5);
        // Only what stands around it is asked, and not everything on the map.
        (int Low, int High) across = (house.Cells.Min(map.CentreX) / 1000 - 3, house.Cells.Max(map.CentreX) / 1000 + 3), down = (house.Cells.Min(map.CentreY) / 1000 - 3, house.Cells.Max(map.CentreY) / 1000 + 3);
        foreach ((MultiMesh group, int n, Transform3D where, Vector3 middle) in Enumerable.Range(down.Low, down.High - down.Low + 1).SelectMany(z => Enumerable.Range(across.Low, across.High - across.Low + 1).SelectMany(x => _at.Result[new Vector2I(x, z)])))
        {
            Vector3 at = where.Origin;
            // Or it is a round tower: its middle is a court and belongs to nobody.
            if (map.HouseAt(map.CellAt((int)(at.X * 1000), (int)(at.Z * 1000))) is var owner && owner != number && (owner >= 0 || Math.Abs(at.X - house.X / 1000f) + Math.Abs(at.Z - house.Y / 1000f) >= 3)) continue;
            Collapsed?.Invoke(at);
            var lean = new Basis(new Vector3(dice.NextSingle() - 0.5f, 0, dice.NextSingle() - 0.4f).Normalized(), 0.10f + 0.10f * dice.NextSingle());
            group.SetInstanceTransform(n, new Transform3D(lean * Basis.FromScale(new Vector3(0.96f, 0.22f, 0.96f)) * where.Basis, at - middle + Vector3.Down * 0.15f));
            group.SetInstanceColor(n, new Color(0.38f, 0, 1));
        }
        // Stones on top and in front of it.
        int count = Math.Min(70, house.Cells.Length * 2);
        var stones = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = _rubble, InstanceCount = count };
        Vector3 centre = Snapshot.OnGround(map, house.Windows[0]) with { X = house.X / 1000f, Z = house.Y / 1000f };
        for (int n = 0; n < count; n++)
        {
            int cell = n % 3 == 0 ? house.Doors[dice.Next(house.Doors.Length)] : house.Cells[dice.Next(house.Cells.Length)];
            Vector3 at = Snapshot.OnGround(map, cell) + new Vector3(dice.NextSingle() * 2.4f - 1.2f, 0, dice.NextSingle() * 2.4f - 1.2f);
            float size = 0.35f + 0.9f * dice.NextSingle() * dice.NextSingle(), high = map.HouseAt(cell) == number ? 0.4f + 1.1f * dice.NextSingle() : 0.1f;
            stones.SetInstanceTransform(n, new Transform3D(Basis.FromEuler(new Vector3(dice.NextSingle() * 3, dice.NextSingle() * 6, dice.NextSingle() * 3)).Scaled(Vector3.One * size), at - centre + Vector3.Up * high));
            stones.SetInstanceColor(n, new Color(0.55f + 0.5f * dice.NextSingle(), 0, 0));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = stones, MaterialOverride = _dust, Position = centre, VisibilityRangeEnd = 420, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
}
