using Godot;

namespace TidebreakWars.Game;

/// <summary>The round tent of a general with taste: striped silk, a carpet before the door and a lantern inside. When somebody looks in, the curtains fly open and the light falls out.</summary>
public partial class TentModel : Node3D
{
    private const int Panels = 14;
    private const float Wide = 5.4f, Wall = 3.3f, Top = 8.4f, Eave = 6.3f;
    private readonly Node3D[] _curtains = new Node3D[2];
    private readonly StandardMaterial3D _lantern = new() { AlbedoColor = new Color(1, 0.75f, 0.4f), EmissionEnabled = true, Emission = new Color(1, 0.62f, 0.25f), EmissionEnergyMultiplier = 1.2f };
    private readonly MeshInstance3D _pennant;
    private float _open;
    private double _clock;

    /// <summary>How wide the door is open, from 0 to 1, for the light on the ground at night.</summary>
    public float Bright => 0.35f + 0.65f * _open;

    /// <param name="number">The tents of one camp do not look alike.</param>
    public TentModel(int number)
    {
        (Color one, Color two) = (number % 3) switch { 0 => (new Color(0.10f, 0.42f, 0.44f), new Color(0.90f, 0.84f, 0.70f)), 1 => (new Color(0.56f, 0.11f, 0.16f), new Color(0.90f, 0.72f, 0.36f)), _ => (new Color(0.24f, 0.18f, 0.44f), new Color(0.86f, 0.80f, 0.72f)) };
        StandardMaterial3D silk = Cloth(one), pale = Cloth(two), gold = new() { AlbedoColor = new Color(0.86f, 0.64f, 0.24f), Metallic = 0.5f, Roughness = 0.35f }, wood = new() { AlbedoColor = new Color(0.30f, 0.19f, 0.10f), Roughness = 0.8f };
        // The walls and the roof in stripes. Two panels are missing: that is the door, which looks at the camera.
        foreach (int colour in (ReadOnlySpan<int>)[0, 1])
        {
            var cloth = new SurfaceTool();
            cloth.Begin(Mesh.PrimitiveType.Triangles);
            for (int n = colour; n < Panels; n += 2)
            {
                float from = Turn(n), to = Turn(n + 1);
                if (n is not (0 or Panels - 1)) Square(cloth, At(from, Wide, 0), At(to, Wide, 0), At(to, Wide * 0.97f, Wall), At(from, Wide * 0.97f, Wall));
                // The roof hangs a little between its edge and its top, as cloth does, and ends in a hem.
                Square(cloth, At(from, Eave, Wall - 0.9f), At(to, Eave, Wall - 0.9f), At(to, Eave, Wall), At(from, Eave, Wall));
                Square(cloth, At(from, Eave, Wall), At(to, Eave, Wall), At(to, Wide * 0.42f, Wall + 2.1f), At(from, Wide * 0.42f, Wall + 2.1f));
                Square(cloth, At(from, Wide * 0.42f, Wall + 2.1f), At(to, Wide * 0.42f, Wall + 2.1f), At(to, 0.12f, Top), At(from, 0.12f, Top));
            }
            cloth.GenerateNormals();
            AddChild(new MeshInstance3D { Mesh = cloth.Commit(), MaterialOverride = colour == 0 ? silk : pale });
        }
        for (int side = 0; side < 2; side++)
        {
            float turn = Turn(side == 0 ? -1 : 1), way = side == 0 ? 1 : -1;
            Node3D curtain = _curtains[side] = new Node3D { Position = At(turn, Wide, 0), Rotation = new Vector3(0, turn, 0) };
            for (int fold = 0; fold < 4; fold++) Part(curtain, new BoxMesh { Size = new(0.62f, Wall, 0.12f) }, fold % 2 == 0 ? silk : pale, new(way * (0.3f + fold * 0.58f), Wall / 2, fold % 2 * 0.14f));
            AddChild(curtain);
            Part(this, new CylinderMesh { TopRadius = 0.13f, BottomRadius = 0.13f, Height = Wall + 0.4f, RadialSegments = 8 }, wood, At(turn, Wide + 0.25f, 0) + new Vector3(0, Wall / 2, 0));
        }
        // Inside: a bed that somebody makes every morning, a low table and the lantern.
        Part(this, new CylinderMesh { TopRadius = Wide, BottomRadius = Wide, Height = 0.08f, RadialSegments = 28 }, Cloth(new Color(0.44f, 0.12f, 0.12f)), new(0, 0.06f, 0));
        Part(this, new BoxMesh { Size = new(3.6f, 0.9f, 2.0f) }, pale, new(-0.6f, 0.5f, -2.2f));
        Part(this, new BoxMesh { Size = new(0.9f, 0.35f, 1.5f) }, gold, new(-1.9f, 1.1f, -2.2f));
        Part(this, new SphereMesh { Radius = 0.5f, Height = 1.1f }, _lantern, new(0, Wall - 0.5f, 1.2f));
        // The carpet before the door, with its border, and cushions on it.
        Part(this, new BoxMesh { Size = new(3.4f, 0.08f, 5.2f) }, gold, new(0, 0.10f, Wide + 1.9f));
        Part(this, new BoxMesh { Size = new(3.0f, 0.10f, 4.8f) }, Cloth(new Color(0.50f, 0.10f, 0.13f)), new(0, 0.12f, Wide + 1.9f));
        Part(this, new BoxMesh { Size = new(1.5f, 0.12f, 1.5f) }, Cloth(new Color(0.10f, 0.20f, 0.38f)), new(0, 0.14f, Wide + 1.9f), new(0, Mathf.Pi / 4, 0));
        for (int n = 0; n < 3; n++) Part(this, new SphereMesh { Radius = 0.55f, Height = 0.6f }, n == 1 ? gold : silk, new(2.5f + n * 0.35f, 0.3f, Wide + 0.9f + n * 1.15f));
        // Ropes and pegs, the golden ball, and a pennant.
        for (int n = 1; n < Panels; n += 2)
        {
            Vector3 high = At(Turn(n), Eave, Wall), low = At(Turn(n), Eave + 2.4f, 0), way = high - low;
            if (n is 1 or Panels - 1) continue;
            AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = way.Length(), RadialSegments = 5 }, MaterialOverride = pale, Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, way.Normalized())), (high + low) / 2) });
        }
        Part(this, new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = 2.6f, RadialSegments = 6 }, wood, new(0, Top + 1.1f, 0));
        Part(this, new SphereMesh { Radius = 0.42f, Height = 0.84f }, gold, new(0, Top + 0.2f, 0));
        AddChild(_pennant = new MeshInstance3D { Mesh = new PrismMesh { Size = new(0.9f, 2.2f, 0.06f), LeftToRight = 0.5f }, MaterialOverride = silk, Position = new(0, Top + 2, 0) });
        Lay(0);
    }

    /// <summary>Every frame.</summary>
    public void Show(Transform3D where, bool open, float delta)
    {
        Transform = where;
        _clock += delta;
        float to = Mathf.MoveToward(_open, open ? 1 : 0, delta * 1.6f);
        if (to != _open) Lay(to);
        // It hangs from its pole and waves: a prism that lies on its side.
        float wave = Mathf.Sin((float)_clock * 3.1f + where.Origin.X) * 0.25f;
        _pennant.Basis = new Basis(Vector3.Up, 0.9f + wave) * new Basis(Vector3.Back, -Mathf.Pi / 2);
        _pennant.Position = new Vector3(0, Top + 2, 0) + _pennant.Basis.Y * 1.1f;
    }

    private void Lay(float open)
    {
        _open = open;
        float far = Mathf.SmoothStep(0, 1, open);
        // The cloth is pushed together at its post.
        foreach (Node3D curtain in _curtains) curtain.Scale = new Vector3(Mathf.Lerp(1, 0.22f, far), 1, Mathf.Lerp(1, 2.2f, far));
        _lantern.EmissionEnergyMultiplier = Mathf.Lerp(1.2f, 4.5f, far);
    }

    private static float Turn(int panel) => panel * Mathf.Tau / Panels;
    private static Vector3 At(float turn, float far, float high) => new(Mathf.Sin(turn) * far, high, Mathf.Cos(turn) * far);
    private static void Square(SurfaceTool on, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { foreach (Vector3 corner in (ReadOnlySpan<Vector3>)[a, c, b, a, d, c]) on.AddVertex(corner); }
    private static StandardMaterial3D Cloth(Color colour) => new() { AlbedoColor = colour, Roughness = 0.75f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
    private static void Part(Node3D on, Mesh mesh, Material paint, Vector3 place, Vector3 turn = default) => on.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, Position = place, Rotation = turn });
}
