using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Mines on the ground and in the water: a flat round box with a plate on it, and a ball with horns that bobs on the waves. The small lamp has the colour of whoever laid it.</summary>
public partial class MineModels : Node3D
{
    private readonly MultiMesh _land, _sea, _lamps;

    public MineModels(Landscape land)
    {
        var iron = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Metallic = 0.35f, Roughness = 0.6f };
        var light = new StandardMaterial3D { VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _land = Crowd(LandMine(), iron, land);
        _sea = Crowd(SeaMine(), iron, land);
        _lamps = Crowd(new SphereMesh { Radius = 0.34f, Height = 0.68f, RadialSegments = 10, Rings = 5 }, light, land);
    }

    private MultiMesh Crowd(Mesh mesh, Material paint, Landscape land)
    {
        var crowd = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = 128, VisibleInstanceCount = 0 };
        AddChild(new MultiMeshInstance3D { Multimesh = crowd, MaterialOverride = paint, CustomAabb = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600)) });
        return crowd;
    }

    /// <summary>How many are drawn now, for the self-test.</summary>
    public int Shown => _lamps.VisibleInstanceCount;

    public void Show(IReadOnlyList<MineView> mines, float level, double clock)
    {
        int onLand = 0, atSea = 0, lamps = 0;
        foreach (MineView mine in mines)
        {
            MultiMesh crowd = mine.Sea ? _sea : _land;
            int n = mine.Sea ? atSea++ : onLand++;
            Crowds.MakeRoom(crowd, n);
            Crowds.MakeRoom(_lamps, lamps);
            float beat = mine.Place.X * 0.7f + mine.Place.Z * 0.3f, bob = mine.Sea ? level - 0.5f + 0.22f * Mathf.Sin((float)clock * 1.3f + beat) : mine.Place.Y;
            var place = new Vector3(mine.Place.X, bob, mine.Place.Z);
            crowd.SetInstanceTransform(n, new Transform3D(mine.Sea ? Basis.FromEuler(new Vector3(0.12f * Mathf.Sin((float)clock + beat), beat, 0.1f * Mathf.Cos((float)clock * 0.9f + beat))) : new Basis(Vector3.Up, beat), place));
            crowd.SetInstanceColor(n, new Color("3a4148").SrgbToLinear());
            // It blinks once in two seconds, and all the time in its last half minute.
            bool lit = (clock + beat) % (mine.Left < 0.034f ? 0.4 : 2) < (mine.Left < 0.034f ? 0.2 : 1.3);
            Color lamp = mine.Friend ? Sides.ColourOf(mine.Player) : Look.Danger;
            _lamps.SetInstanceTransform(lamps, new Transform3D(Basis.FromScale(Vector3.One * (lit ? mine.Sea ? 1.5f : 1.2f : 0.7f)), place + Vector3.Up * (mine.Sea ? 1.75f : 0.75f)));
            _lamps.SetInstanceColor(lamps++, (lit ? lamp.Lightened(0.15f) : lamp.Darkened(0.5f)).SrgbToLinear());
        }
        (_land.VisibleInstanceCount, _sea.VisibleInstanceCount, _lamps.VisibleInstanceCount) = (onLand, atSea, lamps);
    }

    private static ArrayMesh LandMine()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Turn(tool, [(1.35f, -0.2f), (1.35f, 0.28f), (1.1f, 0.42f), (0.6f, 0.42f), (0.55f, 0.66f), (0, 0.66f)], 14, Vector3.Zero, Basis.Identity);
        return tool.Commit();
    }

    private static ArrayMesh SeaMine()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Turn(tool, [(0, -1.5f), (0.9f, -1.15f), (1.4f, -0.5f), (1.5f, 0), (1.4f, 0.5f), (0.9f, 1.15f), (0, 1.5f)], 14, Vector3.Zero, Basis.Identity);
        for (int n = 0; n < 9; n++)
        {
            Vector3 way = n == 8 ? Vector3.Up : new Vector3(Mathf.Sin(n * Mathf.Tau / 8), n % 2 == 0 ? 0.15f : 0.95f, Mathf.Cos(n * Mathf.Tau / 8)).Normalized();
            Vector3 side = Math.Abs(way.Y) > 0.99f ? Vector3.Right : way.Cross(Vector3.Up).Normalized();
            Turn(tool, [(0.2f, 0), (0.16f, 0.6f), (0, 0.66f)], 6, way * 1.35f, new Basis(side, way, side.Cross(way)));
        }
        return tool.Commit();
    }

    /// <summary>A body that is round about its axis, from its outline.</summary>
    private static void Turn(SurfaceTool tool, (float Wide, float High)[] outline, int around, Vector3 at, Basis turn)
    {
        for (int k = 0; k + 1 < outline.Length; k++)
            for (int n = 0; n < around; n++)
            {
                Vector3 a = On(outline[k], n), b = On(outline[k + 1], n), c = On(outline[k + 1], n + 1), d = On(outline[k], n + 1);
                Face(a, b, c);
                Face(a, c, d);
            }
        return;

        Vector3 On((float Wide, float High) point, int n) { float angle = n * Mathf.Tau / around; return at + turn * new Vector3(point.Wide * Mathf.Sin(angle), point.High, point.Wide * Mathf.Cos(angle)); }
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = (c - a).Cross(b - a);
            if (normal.LengthSquared() < 1e-9f) return;
            // The outside is away from the axis, or up.
            Vector3 middle = (a + b + c) / 3 - at;
            if (normal.Dot(middle) < 0) (b, c, normal) = (c, b, -normal);
            foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[a, b, c]) { tool.SetNormal(normal.Normalized()); tool.SetColor(Colors.White); tool.AddVertex(corner); }
        }
    }
}
