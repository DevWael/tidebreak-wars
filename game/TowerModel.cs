using Godot;

namespace TidebreakWars.Game;

/// <summary>The fallen lighthouse of the old town stands up again: a magnet takes its three pieces one after the other, the foot, the middle and the lantern, and sets them on each other with two brass rings. Then its lamp goes on.</summary>
public partial class TowerModel : Node3D
{
    private sealed record Part(MeshInstance3D Shape, Vector3 Middle, Basis Straight, float Half, float Thick, float Stands, float From, float To);
    // As in tools/models/sunken.py: from where to where each piece lies, how thick it is, how far beside the line and turned. The last one goes up to the end of its dome.
    private static readonly (float From, float To, float Thick, float Side, float Turn)[] Pieces = [(-41.0f, -13.2f, 7.45f, 0, 0.8f), (-5.9f, 17.9f, 5.6f, 0.25f, -1.6f), (25.6f, 43.6f, 4.45f, -0.25f, 1.4f)];
    private static readonly float[] Cuts = [-9.5f, 21.8f];
    private const float Foot = -33, Overlap = 0.7f, Over = 5;
    private readonly List<Part> _parts = [];
    private readonly MeshInstance3D[] _rings = new MeshInstance3D[2];
    private readonly Node3D _light;
    private readonly StandardMaterial3D _glow, _ray;
    private float _up, _lamp;
    private bool _shown;

    /// <summary>Where the piece is that hangs in the air now, in the world, and how big it is, or null.</summary>
    public (Vector3 Place, float Size)? Hangs { get; private set; }
    /// <summary>A piece has just been set down here.</summary>
    public Vector3? Landed { get; private set; }
    /// <summary>How bright its lamp is, from 0 to 1, and where it burns.</summary>
    public float Bright => _lamp;
    public Vector3 Lamp => _light.GlobalPosition;

    public TowerModel()
    {
        var whole = (ArrayMesh)LandShapes.Levels("sunk-light")[1];
        ShaderMaterial stone = Scenery.Paint("sunk-light");
        float stands = -0.9f;
        for (int k = 0; k < Pieces.Length; k++)
        {
            (float from, float to, float thick, float side, float turn) = Pieces[k];
            var shape = new MeshInstance3D { Mesh = Cut(whole, k == 0 ? float.MinValue : Cuts[k - 1], k == 2 ? float.MaxValue : Cuts[k]), MaterialOverride = stone };
            AddChild(shape);
            float half = (to - from) / 2;
            _parts.Add(new Part(shape, new Vector3(side, 0.45f * thick, from + half), new Basis(Vector3.Up, -Mathf.DegToRad(turn)), half, thick, stands + half, 0.02f + k * 0.32f, 0.32f + k * 0.32f));
            stands += to - from - Overlap;
            if (k == 2) break;
            AddChild(_rings[k] = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = thick - 0.9f, OuterRadius = thick + 0.45f, Rings = 40, RingSegments = 10 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.88f, 0.66f, 0.26f), Metallic = 0.55f, Roughness = 0.3f }, Position = new Vector3(0, stands + Overlap / 2, Foot), Visible = false });
        }
        AddChild(_light = new Node3D { Position = new Vector3(0, stands - 6, Foot), Visible = false });
        var round = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(1, 0.5f), Width = 128, Height = 128, Gradient = new Gradient { Offsets = [0, 0.10f, 0.34f, 1], Colors = [Colors.White, new Color(0.75f, 0.7f, 0.6f), new Color(0.17f, 0.15f, 0.11f), Colors.Black] } };
        _glow = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, AlbedoTexture = round };
        _light.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(44, 44) }, MaterialOverride = _glow, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _ray = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled, VertexColorUseAsAlbedo = true };
        _light.AddChild(new MeshInstance3D { Mesh = Rays(), MaterialOverride = _ray, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>Two arms of light, one to each side, which get weaker with the distance.</summary>
    private static ArrayMesh Rays()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach (float way in (ReadOnlySpan<float>)[1, -1])
            for (int n = 0; n < 12; n++)
            {
                float a = n * Mathf.Tau / 12, b = (n + 1) * Mathf.Tau / 12;
                Vector3 At(float turn, float far) => new(way * far * 150, Mathf.Sin(turn) * (1.2f + far * 8) - far * 14, Mathf.Cos(turn) * (1.2f + far * 11));
                for (int part = 0; part < 4; part++)
                {
                    float near = part / 4f, far = (part + 1) / 4f;
                    Color one = new Color(1, 0.92f, 0.72f) * (0.34f * (1 - near) * (1 - near)), two = new Color(1, 0.92f, 0.72f) * (0.34f * (1 - far) * (1 - far));
                    foreach ((float turn, float at, Color colour) in (ReadOnlySpan<(float, float, Color)>)[(a, near, one), (b, near, one), (b, far, two), (a, near, one), (b, far, two), (a, far, two)])
                    {
                        tool.SetColor(colour);
                        tool.AddVertex(At(turn, at));
                    }
                }
            }
        return tool.Commit();
    }

    /// <summary>The triangles of a shape between two heights along it.</summary>
    private static ArrayMesh Cut(ArrayMesh whole, float from, float to)
    {
        Godot.Collections.Array lists = whole.SurfaceGetArrays(0);
        Vector3[] points = lists[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] all = lists[(int)Mesh.ArrayType.Index].AsInt32Array();
        var some = new List<int>();
        for (int n = 0; n + 2 < all.Length; n += 3)
            if ((points[all[n]].Z + points[all[n + 1]].Z + points[all[n + 2]].Z) / 3 is var z && z >= from && z < to) some.AddRange([all[n], all[n + 1], all[n + 2]]);
        lists[(int)Mesh.ArrayType.Index] = some.ToArray();
        var piece = new ArrayMesh();
        piece.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, lists);
        return piece;
    }

    /// <param name="up">How much of the work is done, from 0 to 1.</param>
    public void Show(float up, double clock, float delta)
    {
        // The match only counts in steps, and the first time the tower is where it has to be: a saved match goes on with it in the air.
        float before = _up;
        _up = _shown ? Mathf.MoveToward(_up, up, Math.Max(delta * 0.02f, Math.Abs(up - _up) * Math.Min(1, delta * 2.5f))) : up;
        (Hangs, Landed) = (null, null);
        foreach (Part part in _parts)
        {
            float t = Mathf.Clamp((_up - part.From) / (part.To - part.From), 0, 1);
            float angle = Mathf.SmoothStep(0.04f, 0.72f, t) * Mathf.Pi / 2, rise = Mathf.SmoothStep(0, 0.62f, t), aside = Mathf.SmoothStep(0.25f, 0.80f, t), down = Mathf.SmoothStep(0.84f, 1, t);
            // It leaves the ground before it turns, so that it does not dig in it.
            float high = Math.Max(Mathf.Lerp(part.Middle.Y, part.Stands + Over, rise), part.Middle.Y * Mathf.Cos(angle) + part.Half * Mathf.Sin(angle) * Math.Min(1, t * 8)) - Over * down * (rise < 1 ? 0 : 1);
            var middle = new Vector3(Mathf.Lerp(part.Middle.X, 0, aside), high, Mathf.Lerp(part.Middle.Z, Foot, aside));
            bool hangs = t is > 0 and < 1;
            float sway = hangs ? Mathf.Sin((float)clock * 1.3f) * 0.022f * Mathf.Sin(t * Mathf.Pi) : 0;
            // The side that lay in the mud turns away from the camera while it hangs.
            Basis turn = new Basis(Vector3.Forward, sway) * new Basis(Vector3.Up, aside * (Mathf.Pi - Rotation.Y)) * new Basis(Vector3.Right, -angle) * Basis.Identity.Slerp(part.Straight, rise);
            part.Shape.Transform = new Transform3D(turn, middle - turn * part.Middle);
            if (hangs && Visible) Hangs = (ToGlobal(middle), part.Thick);
            if (_shown && before < part.To && _up >= part.To) Landed = ToGlobal(middle + Vector3.Down * part.Half);
        }
        for (int n = 0; n < 2; n++)
        {
            float there = Mathf.Clamp((_up - _parts[n + 1].To) * 60, 0, 1);
            _rings[n].Visible = there > 0;
            _rings[n].Scale = new Vector3(1 + (1 - there) * 0.5f, 1.2f, 1 + (1 - there) * 0.5f);
        }
        _lamp = _shown ? Mathf.MoveToward(_lamp, _up >= 0.999f ? 1 : 0, delta * 0.6f) : _up >= 0.999f ? 1 : 0;
        _light.Visible = _lamp > 0;
        _light.Rotation = new Vector3(0, (float)(clock * 0.55 % Math.Tau), 0);
        _glow.AlbedoColor = new Color(1, 0.90f, 0.66f) * (_lamp * 1.15f);
        _ray.AlbedoColor = Colors.White * _lamp;
        _shown = true;
    }
}
