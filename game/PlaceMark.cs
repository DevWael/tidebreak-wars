using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The ring on the ground around a place to capture, in the colour of whoever holds or takes it. The building and the flag are drawn with all others.</summary>
public partial class PlaceMark : Node3D
{
    private static readonly Color Unowned = new("e8eef0");
    private readonly ShaderMaterial _ring = new() { Shader = GD.Load<Shader>("res://vent_ring.gdshader"), RenderPriority = 1 };

    private readonly MeshInstance3D _border;

    public PlaceMark(Vector3 place, Landscape land)
    {
        Position = place;
        const float reach = Match.LandmarkRadius / 1000f;
        AddChild(Warm.Up(_border = new MeshInstance3D { Mesh = VentModel.Border(place, land), MaterialOverride = _ring, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-reach, -5, -reach), new Vector3(2 * reach, 15, 2 * reach)) }));
    }

    public void Show(PlaceView place, float level, double clock, bool ringed)
    {
        _border.Layers = ringed || place.Taker >= 0 || place.Contested ? 1u : 0; // as at a vent
        bool changes = place.Taker >= 0;
        _ring.Tell("colour", changes ? Sides.Light(place.Taker) : place.Holder >= 0 ? Sides.LightOf(place.Owner) : Unowned);
        _ring.Tell("taken", changes ? place.Taken : place.Holder >= 0 ? 1f : 0f);
        _ring.Tell("level", level - Position.Y);
        _ring.Tell("pulse", place.Contested ? 0.5f + 0.5f * Mathf.Sin((float)clock * 10) : 0);
    }
}
