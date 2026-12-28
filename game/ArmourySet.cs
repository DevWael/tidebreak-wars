using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The hall of the armoury around its pieces: great steel ribs over the quay with lamps in them, painted bays on the ground, a line of light along
/// the edge of the water, and the flags of the countries. The land and the sea under it are the map "armoury".
/// </summary>
public sealed partial class ArmourySet : Node3D
{
    private const float Deck = ArmouryPlan.Deck, Back = 121, Front = ArmouryPlan.Edge + 1.5f, High = 74, Step = 38;
    private readonly List<Vector3> _lamps = [];
    private readonly StandardMaterial3D _lit = new() { AlbedoColor = new Color("fff1d2"), EmissionEnabled = true, Emission = new Color("ffdca0"), EmissionEnergyMultiplier = 3.2f, ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel };
    private readonly List<StandardMaterial3D> _rims = [];
    private readonly float _from, _to;

    public ArmourySet(ArmouryPlan plan, float from, float to)
    {
        (_from, _to) = (from, to);
        var steel = new StandardMaterial3D { AlbedoColor = new Color("5b6873"), Metallic = 0.55f, Roughness = 0.42f };
        var dark = new StandardMaterial3D { AlbedoColor = new Color("2b3138"), Metallic = 0.4f, Roughness = 0.6f };
        var brass = new StandardMaterial3D { AlbedoColor = new Color("b98a3c"), Metallic = 0.7f, Roughness = 0.35f };
        (Shape ribs, Shape front) = (new Shape(), new Shape()); // the front ones step aside when one looks in from the water
        var shoes = new Shape();
        var bulbs = new Shape();
        // Each rib is an arch of two chords with struts between them.
        const int parts = 26;
        int count = (int)MathF.Round((to - from) / Step);
        float step = (to - from) / count;
        for (int n = 0; n <= count; n++)
        {
            float x = from + n * step;
            for (int k = 0; k < parts; k++)
            {
                (Vector3 a, Vector3 b) = (Arch(x, k / (float)parts, 0), Arch(x, (k + 1f) / parts, 0));
                (Vector3 c, Vector3 d) = (Arch(x, k / (float)parts, -3.4f), Arch(x, (k + 1f) / parts, -3.4f));
                float slim = Mathf.Lerp(1.3f, 0.7f, Mathf.SmoothStep(0.62f, 0.9f, k / (float)parts)); // where one stands and looks they are thinner
                Shape part = k >= parts * 0.62f ? front : ribs;
                part.Bar(a, b, slim, slim * 0.4f);
                part.Bar(c, d, slim * 0.7f, slim * 0.3f);
                part.Bar(k % 2 == 0 ? a : c, k % 2 == 0 ? d : b, slim * 0.22f, slim * 0.22f);
            }
            foreach (float z in (ReadOnlySpan<float>)[Back, Front])
            {
                shoes.Block(new Vector3(x, Deck + (z == Front ? -2.2f : 0.8f), z == Front ? z + 0.8f : z), z == Front ? new Vector3(2.2f, 5.4f, 2.6f) : new Vector3(3.4f, 1.6f, 4));
            }
            foreach (float part in (ReadOnlySpan<float>)[0.24f, 0.38f, 0.5f, 0.62f, 0.76f])
            {
                Vector3 hangs = Arch(x, part, -5.6f);
                (part > 0.62f ? front : ribs).Bar(hangs + Vector3.Up * 2.2f, hangs + Vector3.Up * 0.3f, 0.16f, 0.16f);
                shoes.Block(hangs + Vector3.Up * 0.35f, new Vector3(3.2f, 0.5f, 3.2f));
                bulbs.Block(hangs, new Vector3(2.5f, 0.28f, 2.5f));
                _lamps.Add(hangs);
            }
        }
        // Beams from rib to rib.
        foreach (float part in (ReadOnlySpan<float>)[0.12f, 0.31f, 0.5f, 0.69f, 0.88f]) (part > 0.62f ? front : ribs).Bar(Arch(from, part, -0.4f), Arch(to, part, -0.4f), 0.8f, 0.8f);
        // The edge of the quay: a kerb, bollards and a line of light.
        shoes.Block(new Vector3((from + to) / 2, Deck + 0.18f, ArmouryPlan.Edge - 0.6f), new Vector3(to - from + 30, 0.42f, 1.1f));
        bulbs.Block(new Vector3((from + to) / 2, Deck + 0.03f, ArmouryPlan.Edge - 2.0f), new Vector3(to - from + 30, 0.05f, 0.16f));
        shoes.Block(new Vector3((from + to) / 2, Deck - 5.4f, ArmouryPlan.Edge + 0.35f), new Vector3(to - from + 30, 10.8f, 0.9f));
        var posts = new Shape();
        for (float x = from + 7; x < to; x += 14) { posts.Block(new Vector3(x, Deck + 0.75f, ArmouryPlan.Edge - 1.1f), new Vector3(0.7f, 1.1f, 0.7f)); posts.Block(new Vector3(x, Deck + 1.35f, ArmouryPlan.Edge - 1.1f), new Vector3(1.15f, 0.28f, 1.15f)); }
        // The floor, and a low stand with a line of light for whoever is not a building.
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(to - from + 34, ArmouryPlan.Edge - 40) }, Position = new Vector3((from + to) / 2, Deck + 0.02f, (ArmouryPlan.Edge + 40) / 2), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://armoury_floor.gdshader") } });
        (Shape blue, Shape red, Shape white) = (new Shape(), new Shape(), new Shape());
        foreach (ArmouryPiece piece in plan.Pieces)
        {
            if (piece.Kind is not (ArmouryKind.Soldiers or ArmouryKind.Vehicles or ArmouryKind.Defences or ArmouryKind.Buildings)) continue;
            bool building = piece.Type.IsBuilding;
            Vector2 half = building ? new Vector2(piece.Type.Wide + 1.2f, piece.Type.Deep + 1.2f) : piece.Kind == ArmouryKind.Soldiers ? new Vector2(2.9f, 2.9f) : new Vector2(piece.Size * 0.29f + 1.1f, piece.Size * 0.5f + 1.3f);
            Vector3 at = piece.Home with { Y = Deck };
            if (!building) shoes.Block(at + Vector3.Up * ArmouryPlan.Stand / 2, new Vector3(half.X * 2, ArmouryPlan.Stand, half.Y * 2));
            float high = building ? 0.05f : ArmouryPlan.Stand * 0.55f;
            Shape rim = piece.IsNato ? blue : red;
            for (int side = -1; side <= 1; side += 2)
            {
                rim.Block(at + new Vector3(0, high, side * (half.Y + 0.03f)), new Vector3(half.X * 2 + 0.2f, 0.12f, 0.12f));
                rim.Block(at + new Vector3(side * (half.X + 0.03f), high, 0), new Vector3(0.12f, 0.12f, half.Y * 2 + 0.2f));
            }
        }
        // Painted lines between the bays.
        foreach ((float a, float b) in plan.Reach.Values) foreach (float x in (ReadOnlySpan<float>)[a - 3, b + 3]) white.Block(new Vector3(x, Deck + 0.03f, 163), new Vector3(0.28f, 0.03f, 92));
        white.Block(new Vector3((from + to) / 2, Deck + 0.03f, 212.4f), new Vector3(to - from, 0.03f, 0.22f));
        foreach ((Shape rim, Color colour) in new[] { (blue, new Color("4fb4ff")), (red, new Color("ff6a2c")) })
        {
            var paint = new StandardMaterial3D { AlbedoColor = colour, EmissionEnabled = true, Emission = colour, EmissionEnergyMultiplier = 1 };
            _rims.Add(paint);
            MeshInstance3D node = rim.Node(paint);
            node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(node);
        }
        AddChild(white.Node(new StandardMaterial3D { AlbedoColor = new Color("b9b4a2"), Roughness = 0.8f }));
        AddChild(ribs.Node(steel));
        _frontPaint = (StandardMaterial3D)steel.Duplicate();
        AddChild(_front = front.Node(_frontPaint));
        AddChild(shoes.Node(dark));
        AddChild(posts.Node(brass));
        MeshInstance3D lit = bulbs.Node(_lit);
        lit.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(lit);

        static Vector3 Arch(float x, float part, float inward)
        {
            float angle = Mathf.Pi * (1 - part), middle = (Back + Front) / 2, half = (Front - Back) / 2 + inward, high = High + inward;
            // A little steeper than an ellipse, like the ribs of a ship.
            float c = Mathf.Cos(angle), s = Math.Max(0, Mathf.Sin(angle));
            return new Vector3(x, Deck + high * MathF.Pow(s, 0.78f), middle + half * Math.Sign(c) * MathF.Pow(MathF.Abs(c), 0.86f));
        }
    }

    private readonly MultiMesh _shade = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new PlaneMesh { Size = Vector2.One } };

    /// <summary>The dark under a hull and under feet, where no light comes. Without it they seem to float.</summary>
    public void Ground(ArmouryPlan plan)
    {
        ArmouryPiece[] those = [.. plan.Pieces.Where(p => p.Kind is ArmouryKind.Vehicles or ArmouryKind.Soldiers)];
        if (_shade.InstanceCount == 0)
        {
            _shade.InstanceCount = those.Length;
            AddChild(new MultiMeshInstance3D { Multimesh = _shade, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(_from - 20, 0, 40), new Vector3(_to - _from + 40, 20, 220)), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://armoury_shade.gdshader") } });
        }
        for (int n = 0; n < those.Length; n++)
        {
            ArmouryPiece one = those[n];
            bool feet = one.Kind == ArmouryKind.Soldiers;
            Vector2 wide = feet ? new Vector2(5.2f, 4.4f) : new Vector2(one.Size * 0.56f + 2.6f, one.Size + 2.8f);
            _shade.SetInstanceTransform(n, new Transform3D(new Basis(Vector3.Up, one.Heading) * Basis.FromScale(new Vector3(wide.X, 1, wide.Y)), one.Place + Vector3.Up * 0.05f));
        }
    }

    private readonly MeshInstance3D _front;
    private readonly StandardMaterial3D _frontPaint;

    /// <summary>Whoever looks from the water straight into the hall would have the front ribs before his eyes. They dissolve, and only their shadows stay.</summary>
    public void StepAside(Vector3 eye, Vector3 ahead)
    {
        float there = 1 - Mathf.SmoothStep(224, 231, eye.Z) * Mathf.SmoothStep(0.5f, 0.72f, -ahead.Z);
        (_front.CastShadow, _frontPaint.Transparency) = (there < 0.02f ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.On, there > 0.98f ? BaseMaterial3D.TransparencyEnum.Disabled : BaseMaterial3D.TransparencyEnum.AlphaHash);
        if (there is > 0.02f and < 0.98f) _frontPaint.AlbedoColor = _frontPaint.AlbedoColor with { A = there };
    }

    /// <summary>The light of the lamps on what stands below, when it is dark.</summary>
    public void Shine(NightView? night)
    {
        float dark = night?.Dark ?? 0;
        _lit.EmissionEnergyMultiplier = 0.6f + 3.4f * Mathf.SmoothStep(0.1f, 0.6f, dark);
        foreach (StandardMaterial3D rim in _rims) rim.EmissionEnergyMultiplier = 0.7f + 2.6f * Mathf.SmoothStep(0.05f, 0.6f, dark);
        if (night == null || dark < 0.1f) return;
        foreach (Vector3 lamp in _lamps) night.Glow(lamp with { Y = Deck }, 24, new Color(1f, 0.80f, 0.52f) * 0.34f);
        for (float x = _from; x < _to; x += 16) night.Glow(new Vector3(x, Deck, ArmouryPlan.Edge - 2), 13, new Color(1f, 0.82f, 0.55f) * 0.30f);
    }

    /// <summary>Boxes and bars, put together into one shape.</summary>
    private sealed class Shape
    {
        private readonly List<Vector3> _points = [], _faces = [];

        public void Block(Vector3 middle, Vector3 size) => Put(new Transform3D(Basis.FromScale(size), middle));

        public void Bar(Vector3 from, Vector3 to, float wide, float thick)
        {
            Vector3 along = to - from, across = Math.Abs(along.X) > Math.Abs(along.Y) + Math.Abs(along.Z) ? Vector3.Back : Vector3.Right, up = along.Cross(across).Normalized();
            Put(new Transform3D(new Basis(across * wide, up * thick, along), (from + to) / 2));
        }

        private void Put(Transform3D where)
        {
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 face = Vector3.Zero, a = Vector3.Zero, b = Vector3.Zero;
                    (face[axis], a[(axis + 1) % 3], b[(axis + 2) % 3]) = (side * 0.5f, 0.5f, 0.5f * side);
                    Vector3[] corners = [where * (face - a - b), where * (face - a + b), where * (face + a + b), where * (face + a - b)];
                    Vector3 looks = (corners[1] - corners[0]).Cross(corners[2] - corners[0]).Normalized(), out_ = where.Basis * face;
                    bool turned = looks.Dot(out_) > 0; // the front of a face is where its corners go round with the clock
                    foreach (int n in turned ? (ReadOnlySpan<int>)[0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3]) { _points.Add(corners[n]); _faces.Add(out_.Normalized()); }
                }
        }

        public MeshInstance3D Node(Material paint)
        {
            var parts = new Godot.Collections.Array();
            parts.Resize((int)Mesh.ArrayType.Max);
            (parts[(int)Mesh.ArrayType.Vertex], parts[(int)Mesh.ArrayType.Normal]) = (_points.ToArray(), _faces.ToArray());
            var mesh = new ArrayMesh();
            Handed.Surface(mesh, parts);
            return new MeshInstance3D { Mesh = mesh, MaterialOverride = paint };
        }
    }
}
