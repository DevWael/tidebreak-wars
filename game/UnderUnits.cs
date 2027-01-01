using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The soft dark ground under machines and soldiers, and the pale water around hulls: under_unit.gdshader. The rules know nothing of it.
/// From the usual height a hull in the colour of the ground was hard to find, and this is what parts the two everywhere: docs/clear-two.md.
/// </summary>
public sealed partial class UnderUnits : Node3D
{
    private readonly Throng _land, _sea;

    public UnderUnits(Landscape? land)
    {
        Aabb field = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(740, 180, 676));
        _land = Of(false, -2); // below smoke, rings and foam
        _sea = Of(true, 1);

        Throng Of(bool sea, int order)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://under_unit.gdshader"), RenderPriority = order };
            paint.SetShaderParameter("sea", sea);
            if (sea) paint.SetShaderParameter("sea_foam", GD.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
            return Throng.Under(this, new PlaneMesh { Size = Vector2.One }, paint, field, GeometryInstance3D.ShadowCastingSetting.Off);
        }
    }

    public void Begin() { _land.Begin(); _sea.Begin(); }

    /// <param name="wide">Half the width of the body, in m.</param>
    /// <param name="half">Half its length.</param>
    /// <param name="reach">How far it goes beyond the body.</param>
    public void Put(bool sea, Vector3 place, in Basis turn, float wide, float half, float reach, float strong, Color side = default) =>
        (sea ? _sea : _land).Put(new Transform3D(turn * Basis.FromScale(new Vector3(2 * (wide + reach), 1, 2 * (half + reach))), place), side, new Color(wide, half, reach, strong));

    public void End() { _land.End(); _sea.End(); }
}

public partial class Battle
{
    private UnderUnits _under = null!;

    /// <summary>Who stands on the land darkens it, and who swims or wades deep makes the water pale. Not in the air, and not under the sea.</summary>
    private void Parts(int i, UnitType type, Vector3 place, float heading, in Basis turn, float level)
    {
        float ground = _terrain.Land.HeightAt(place.X, place.Z), half = UnitModels.LengthOf(type) * 0.5f, deep = level - ground;
        bool foot = Now.Kind[i] == Mover.Foot;
        if (deep > 0.5f)
        {
            if (place.Y > level + 1.5f || Now.Depths[i] == Depth.Under || type.IsSnare || Now.OnIce[i]) return;
            (float wide, float along) = foot ? (half * 0.3f, half * 0.3f) : Now.Kind[i] == Mover.Ship ? (_sailing.HullOf(type).Wide * 0.7f, half * 0.75f) : (half * 0.42f, half * 0.8f);
            _under.Put(true, new Vector3(place.X, level + 0.06f, place.Z), new Basis(Vector3.Up, heading), wide, along, foot ? 2.2f : 1.8f + half * 0.35f, foot ? 0.5f : 0.75f,
                foot || Now.Kind[i] == Mover.Ship ? default : Paint.Of(Now.Team[i], Now.Player[i]) with { A = Mathf.SmoothStep(0.25f, 0.7f, (level - place.Y) / UnitModels.HeightOf(type)) });
        }
        else if (place.Y > ground + 2.5f) return;
        else if (foot) _under.Put(false, place, turn, half * 0.3f, half * 0.3f, 2.3f, 0.38f);
        else _under.Put(false, place, turn, half * 0.42f, half * 0.85f, 1.4f + half * 0.50f, 0.68f);
    }
}
