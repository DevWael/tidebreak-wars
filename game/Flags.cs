using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The flags on their poles, one on each command building. A flag always shows its front to the player, whole and the
/// right way round. It is not there while a building comes down on its ropes, burns badly or falls.
/// </summary>
public partial class Flags : Node3D
{
    private const float High = 4.4f, Pole = 9; // of the flag and its pole, in m
    private sealed record Drawn(Node3D Root, MeshInstance3D Cloth);
    private readonly List<Drawn> _poles = [];
    private readonly Dictionary<Nation, ShaderMaterial> _cloth = [];
    private readonly Shader _shader = GD.Load<Shader>("res://flag.gdshader");
    private readonly StandardMaterial3D _steel = new() { AlbedoColor = new Color("c8ced2"), Metallic = 0.5f, Roughness = 0.45f };
    private readonly CylinderMesh _pole = new() { TopRadius = 0.09f, BottomRadius = 0.16f, Height = Pole, RadialSegments = 8, Rings = 0 };
    private readonly PlaneMesh _sheet = new() { Size = Vector2.One, SubdivideWidth = 16, SubdivideDepth = 4, Orientation = PlaneMesh.OrientationEnum.Z };
    private static readonly StringName Pace = "pace";
    private int _next;
    private float _turn;

    /// <summary>Whether a type of building flies the flag.</summary>
    public static bool FliesOn(UnitType type) => type.Role == Role.Command;

    /// <summary>Where the pole stands on a building, from the middle of its floor. The Bastion has a pennant on its roof already, and the flag flies above it.</summary>
    public static Vector3 PlaceOn(UnitType type) => type.Model == "ironward-bastion" ? new(0, 22, 0) : new(type.Wide * 0.55f, 7.5f, type.Deep * 0.55f);

    public void Begin(Camera3D camera, float delta)
    {
        _next = 0;
        BeginPennants();
        // Towards the right of the screen, and a little back.
        float wanted = camera.GlobalBasis.GetEuler().Y - 0.25f;
        _turn = Mathf.LerpAngle(_turn, wanted, delta <= 0 ? 1 : 1 - Mathf.Exp(-6 * delta));
    }

    /// <param name="place">The foot of the pole.</param>
    /// <param name="size">1 for a command building.</param>
    /// <param name="hoist">How far the flag is up, from 0 at the foot of the pole to 1.</param>
    /// <param name="pace">Of a ship: -1 at rest, where it hangs, to 1 at full speed, where it stands stiff.</param>
    public void Draw(Nation? nation, Vector3 place, float size, float hoist = 1, float pace = 0)
    {
        if (nation == null) return;
        if (_next == _poles.Count)
        {
            var root = new Node3D();
            root.AddChild(new MeshInstance3D { Mesh = _pole, MaterialOverride = _steel, Position = Vector3.Up * Pole / 2 });
            var cloth = new MeshInstance3D { Mesh = _sheet, CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided };
            root.AddChild(cloth);
            AddChild(root);
            _poles.Add(new Drawn(root, cloth));
        }
        (Node3D stands, MeshInstance3D flag) = _poles[_next];
        if (!_cloth.TryGetValue(nation, out ShaderMaterial? paint))
        {
            _cloth[nation] = paint = new ShaderMaterial { Shader = _shader };
            paint.Tell("flag_map", nation.Flag);
            paint.Tell("phase", _cloth.Count * 1.7f);
        }
        float wide = High * nation.Flag.GetWidth() / nation.Flag.GetHeight();
        stands.Visible = true;
        stands.Transform = new Transform3D(new Basis(Vector3.Up, _turn) * Basis.FromScale(Vector3.One * size), place);
        flag.Transform = new Transform3D(Basis.FromScale(new Vector3(wide, High, 1)), new Vector3(wide / 2 + 0.1f, Mathf.Lerp(High / 2 + 0.3f, Pole - High / 2 - 0.2f, hoist), 0));
        flag.Visible = hoist > 0;
        flag.MaterialOverride = paint;
        flag.SetInstanceShaderParameter(Pace, pace);
        _next++;
    }

    public void End() { for (int n = _next; n < _poles.Count; n++) _poles[n].Root.Visible = false; EndPennants(); }
}
