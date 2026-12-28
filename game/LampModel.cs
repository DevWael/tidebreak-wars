using Godot;

namespace TidebreakWars.Game;

/// <summary>A lamp for somebody who is 60 m high: a tripod as high as a house, with a round lantern on it. It burns warm for the player, and cold for the others.</summary>
public partial class LampModel : Node3D
{
    private readonly StandardMaterial3D _glass = new() { AlbedoColor = new Color(0.25f, 0.24f, 0.2f), Roughness = 0.2f, EmissionEnabled = true, EmissionEnergyMultiplier = 0 };
    private readonly Node3D _head;
    private double _clock;

    /// <summary>How bright it is now, from 0 to 1, and in which colour, for the light on the ground at night.</summary>
    public float Bright { get; private set; }
    public Color Colour { get; private set; } = Gold;
    /// <summary>Where the light is.</summary>
    public Vector3 Heart => _head.GlobalPosition;
    private static readonly Color Gold = new(1f, 0.68f, 0.28f), Cold = new(0.45f, 0.80f, 1f);

    public LampModel()
    {
        StandardMaterial3D iron = Paint(0.13f, 0.14f, 0.16f, 0.5f), brass = Paint(0.72f, 0.54f, 0.22f, 0.3f), stone = Paint(0.50f, 0.49f, 0.46f, 0.95f);
        const float high = 9.5f;
        Part(this, new CylinderMesh { TopRadius = 3.1f, BottomRadius = 3.5f, Height = 0.9f, RadialSegments = 24 }, stone, new(0, 0.3f, 0));
        for (int n = 0; n < 3; n++)
        {
            float turn = n * Mathf.Tau / 3;
            var foot = new Vector3(Mathf.Sin(turn) * 2.5f, 0.7f, Mathf.Cos(turn) * 2.5f);
            Bar(foot, new Vector3(foot.X * 0.16f, high - 1.4f, foot.Z * 0.16f), 0.22f, iron);
            Vector3 one = foot.Lerp(new Vector3(0, high, 0), 0.38f), next = new Vector3(Mathf.Sin(turn + Mathf.Tau / 3) * 2.5f, 0.7f, Mathf.Cos(turn + Mathf.Tau / 3) * 2.5f).Lerp(new Vector3(0, high, 0), 0.38f);
            Bar(one, next, 0.12f, iron);
        }
        AddChild(_head = new Node3D { Position = new(0, high, 0) });
        Part(_head, new CylinderMesh { TopRadius = 1.75f, BottomRadius = 1.45f, Height = 0.4f, RadialSegments = 20 }, brass, new(0, -1.55f, 0));
        Part(_head, new SphereMesh { Radius = 1.9f, Height = 3.8f, RadialSegments = 24, Rings = 12 }, _glass, Vector3.Zero);
        for (int n = 0; n < 6; n++)
        {
            float turn = n * Mathf.Tau / 6;
            Part(_head, new BoxMesh { Size = new(0.12f, 2.6f, 0.12f) }, iron, new(Mathf.Sin(turn) * 1.95f, -0.4f, Mathf.Cos(turn) * 1.95f), new(0, turn, 0));
        }
        Part(_head, new CylinderMesh { TopRadius = 0.2f, BottomRadius = 1.1f, Height = 0.8f, RadialSegments = 20 }, brass, new(0, 2.0f, 0));
        Part(_head, new SphereMesh { Radius = 0.3f, Height = 0.6f }, brass, new(0, 2.6f, 0));
        AddChild(_halo = new MeshInstance3D { Mesh = new QuadMesh { Size = new(26, 26) }, MaterialOverride = _glow, Position = new(0, high, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        Scale = Vector3.One * 1.35f;
    }

    // A soft round light around the lantern, so that it is seen from far above.
    private readonly MeshInstance3D _halo;
    private readonly StandardMaterial3D _glow = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
        AlbedoTexture = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(1, 0.5f), Width = 128, Height = 128, Gradient = new Gradient { Offsets = [0, 0.12f, 0.35f, 1], Colors = [Colors.White, new Color(0.7f, 0.7f, 0.7f), new Color(0.16f, 0.16f, 0.16f), Colors.Black] } },
    };

    private void Bar(Vector3 from, Vector3 to, float thick, Material paint)
    {
        Vector3 way = to - from, side = way.Cross(Vector3.Up).Normalized();
        AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = thick * 0.8f, BottomRadius = thick, Height = way.Length(), RadialSegments = 8 }, MaterialOverride = paint, Transform = new Transform3D(new Basis(side, way.Normalized(), side.Cross(way.Normalized())), (from + to) / 2) });
    }

    private static StandardMaterial3D Paint(float r, float g, float b, float rough) => new() { AlbedoColor = new Color(r, g, b), Roughness = rough, Metallic = rough < 0.55f ? 0.4f : 0 };
    private static void Part(Node3D on, Mesh mesh, Material paint, Vector3 place, Vector3 turn = default) => on.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, Position = place, Rotation = turn });

    /// <summary>Every frame.</summary>
    /// <param name="burns">0: it is dark, 1: for the player, 2: for the others.</param>
    public void Show(int burns, float delta)
    {
        _clock += delta;
        Bright = Mathf.MoveToward(Bright, burns > 0 ? 1 : 0, delta * 1.5f);
        if (burns > 0) Colour = burns == 2 ? Cold : Gold;
        float flame = Bright * (0.92f + 0.08f * Mathf.Sin((float)_clock * 9 + Position.X));
        _halo.Visible = flame > 0.02f;
        _glow.AlbedoColor = new Color(Colour.R, Colour.G, Colour.B) * flame;
        _glass.Emission = Colour;
        _glass.EmissionEnergyMultiplier = 6 * flame;
        _glass.AlbedoColor = new Color(0.25f, 0.24f, 0.2f).Lerp(Colour, Bright);
    }
}
