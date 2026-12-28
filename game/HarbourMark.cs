using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// A harbour on the ground: a wide ring in the colour of whoever holds it, buoys on the ring, and a stone pier in the
/// middle that stays dry at high water, with a light that is seen from far. One that does not count is dark and has no ring.
/// </summary>
public partial class HarbourMark : Node3D
{
    private const float Radius = Match.HarbourRadius / 1000f, RingWide = 5, Pier = 4.2f, Tall = 46;
    private const int Buoys = 10;
    private static readonly Color Unowned = new("f4f1e2");
    private static StandardMaterial3D? _stone, _cap, _iron;
    private readonly ShaderMaterial _ring = new() { Shader = GD.Load<Shader>("res://vent_ring.gdshader"), RenderPriority = 1 };
    private readonly ShaderMaterial _beam = new() { Shader = GD.Load<Shader>("res://beam.gdshader"), RenderPriority = 2 };
    private readonly StandardMaterial3D _lamp = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
    private readonly MeshInstance3D _band, _light;
    private readonly OmniLight3D _glow;
    private readonly List<(Node3D Buoy, float Ground)> _buoys = [];
    /// <summary>The top of the pier, above the middle of the harbour.</summary>
    private readonly float _top;

    /// <summary>Where the flag of its holder stands.</summary>
    public Vector3 FlagPole => Position + new Vector3(2.6f, _top, 2.6f);
    /// <summary>The colour of its lamp, or null when it is dark.</summary>
    public Color? Shines => _glow.Visible ? _glow.LightColor : null;
    /// <summary>What it shows, for the self-test: nothing, the ring of the harbour that counts, or that of the next one.</summary>
    public string State { get; private set; } = ""; // no text

    public HarbourMark(Vector3 place, Landscape land, ShaderMaterial buoys)
    {
        Position = place;
        _stone ??= new StandardMaterial3D { AlbedoColor = new Color("8d8a82"), Roughness = 0.95f };
        _cap ??= new StandardMaterial3D { AlbedoColor = new Color("d8cfb8"), Roughness = 0.8f };
        _iron ??= new StandardMaterial3D { AlbedoColor = new Color("2f4350"), Metallic = 0.5f, Roughness = 0.5f };
        float low = Math.Min(-1, Enumerable.Range(0, 8).Min(n => land.HeightAt(place.X + Mathf.Sin(n * Mathf.Pi / 4) * Pier, place.Z + Mathf.Cos(n * Mathf.Pi / 4) * Pier)) - place.Y - 1);
        _top = Math.Max(3, Tide.FloodLevel / 1000f + 1.6f - place.Y);
        Put(new CylinderMesh { TopRadius = Pier, BottomRadius = Pier * 1.12f, Height = _top - low, RadialSegments = 12, Rings = 0 }, _stone, (_top + low) / 2);
        Put(new CylinderMesh { TopRadius = Pier + 0.35f, BottomRadius = Pier + 0.35f, Height = 0.7f, RadialSegments = 12, Rings = 0 }, _cap, _top);
        // An iron frame with the lamp on it, slim enough to see through.
        for (int leg = 0; leg < 4; leg++)
        {
            float turn = leg * Mathf.Pi / 2 + Mathf.Pi / 4;
            Vector3 foot = new(Mathf.Sin(turn) * 1.9f, _top, Mathf.Cos(turn) * 1.9f), head = new(Mathf.Sin(turn) * 0.7f, _top + 9, Mathf.Cos(turn) * 0.7f);
            MeshInstance3D bar = Put(new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.22f, Height = foot.DistanceTo(head), RadialSegments = 6, Rings = 0 }, _iron, 0);
            bar.Position = (foot + head) / 2;
            bar.Quaternion = new Quaternion(Vector3.Up, (head - foot).Normalized());
        }
        Put(new CylinderMesh { TopRadius = 1.5f, BottomRadius = 1.5f, Height = 0.4f, RadialSegments = 10, Rings = 0 }, _iron, _top + 9);
        Put(new CylinderMesh { TopRadius = 0.85f, BottomRadius = 0.85f, Height = 1.9f, RadialSegments = 10, Rings = 0 }, _lamp, _top + 10.1f);
        Put(new CylinderMesh { TopRadius = 0.1f, BottomRadius = 1.4f, Height = 1.1f, RadialSegments = 10, Rings = 0 }, _iron, _top + 11.6f);
        AddChild(_glow = new OmniLight3D { Position = Vector3.Up * (_top + 10), OmniRange = 34, LightEnergy = 3 });
        AddChild(_light = new MeshInstance3D { Position = Vector3.Up * (_top + Tall / 2), Mesh = new CylinderMesh { TopRadius = 5, BottomRadius = 3.4f, Height = Tall, RadialSegments = 20, Rings = 1, CapTop = false, CapBottom = false, Material = _beam }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2000 });
        AddChild(_band = new MeshInstance3D { Mesh = Band(place, land), MaterialOverride = _ring, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2000, CustomAabb = new Aabb(new Vector3(-Radius, -8, -Radius), new Vector3(2 * Radius, 20, 2 * Radius)) });
        Mesh buoy = UnitModels.LoadLevels("res://assets/scenery/buoy.glb")[0];
        for (int n = 0; n < Buoys; n++)
        {
            float turn = (n + 0.5f) * Mathf.Tau / Buoys, x = Mathf.Sin(turn) * (Radius + 1.5f), z = Mathf.Cos(turn) * (Radius + 1.5f);
            var floats = new MeshInstance3D { Mesh = buoy, MaterialOverride = buoys, Position = new Vector3(x, 0, z), Scale = Vector3.One * 1.3f };
            AddChild(floats);
            _buoys.Add((floats, land.HeightAt(place.X + x, place.Z + z) - place.Y));
        }

        MeshInstance3D Put(Mesh mesh, Material paint, float middle) { var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, Position = Vector3.Up * middle }; AddChild(part); return part; }
    }

    /// <summary>For a film: the ring and the beam are for players.</summary>
    public void Undress() => _band.Layers = _light.Layers = 0;

    /// <summary>A flat band that follows the ground; the shader of the vents lifts it to the water.</summary>
    private static ArrayMesh Band(Vector3 middle, Landscape land)
    {
        const int around = 200;
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int n = 0; n <= around; n++)
            for (int ring = 0; ring <= 2; ring++)
            {
                float turn = n * Mathf.Tau / around, part = ring / 2f, far = Radius - RingWide * (1 - part), x = Mathf.Sin(turn) * far, z = -Mathf.Cos(turn) * far;
                tool.SetUV(new Vector2(n / (float)around, part));
                tool.AddVertex(new Vector3(x, land.HeightAt(middle.X + x, middle.Z + z) - middle.Y, z));
            }
        for (int n = 0; n < around; n++)
            for (int ring = 0; ring < 2; ring++)
                foreach (int corner in (ReadOnlySpan<int>)[0, 1, 3, 1, 4, 3]) tool.AddIndex(n * 3 + ring + corner);
        return tool.Commit();
    }

    /// <param name="counts">This one counts now.</param>
    /// <param name="next">The harbour moves here soon.</param>
    public void Show(HarbourView harbour, bool counts, bool next, float level, double clock)
    {
        State = counts ? "counts" : next ? "next" : ""; // no text
        foreach ((Node3D buoy, float ground) in _buoys)
        {
            // Afloat they rock a little; on the dry ground they lie on their side.
            float water = level - Position.Y, turn = buoy.Position.X * 0.7f;
            bool afloat = water > ground + 0.4f;
            buoy.Position = buoy.Position with { Y = afloat ? water - 0.2f + 0.12f * Mathf.Sin((float)clock * 1.3f + turn) : ground };
            buoy.Rotation = afloat ? new Vector3(0.09f * Mathf.Sin((float)clock * 1.1f + turn), turn, 0.09f * Mathf.Cos((float)clock * 0.9f + turn)) : new Vector3(0.35f, turn, 0);
        }
        _band.Visible = _light.Visible = _glow.Visible = counts || next;
        float beat = 0.5f + 0.5f * Mathf.Sin((float)clock * 5);
        int holder = counts ? harbour.Holder : -1;
        Color colour = holder >= 0 ? Sides.Light(holder) : Unowned;
        _lamp.AlbedoColor = counts || next ? colour : new Color("4b565c");
        if (!_band.Visible) return;
        bool changes = counts && harbour.Taker >= 0 && harbour.Taken > 0;
        _ring.SetShaderParameter("colour", changes ? Sides.Light(harbour.Taker) : colour);
        _ring.SetShaderParameter("taken", changes ? harbour.Taken : holder >= 0 ? 1f : 0f);
        _ring.SetShaderParameter("level", level - Position.Y);
        _ring.SetShaderParameter("pulse", counts && harbour.Contested ? 0.5f + 0.5f * Mathf.Sin((float)clock * 10) : next ? beat * 0.6f : 0);
        _beam.SetShaderParameter("colour", colour);
        // Where units fight for it nothing may cover them.
        _beam.SetShaderParameter("strength", next ? 0.35f + 0.4f * beat : holder < 0 ? 0.55f : harbour.Contested ? 0.4f : 1f);
        _glow.LightColor = colour;
    }
}
