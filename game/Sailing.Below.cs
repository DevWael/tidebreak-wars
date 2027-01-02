using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Submarines, and machines that the sea has covered: their body seen through the water. Only those that the picture knows are drawn, so nothing here tells of a hidden one. docs/ships.md
public sealed partial class Sailing
{
    private readonly Dictionary<string, Throng> _bodies = [];
    private ShaderMaterial? _below;
    private Aabb _everywhere;
    internal int Bodies => _bodies.Values.Sum(b => b.Count);

    /// <summary>The body under the surface.</summary>
    /// <param name="where">How its model stands.</param>
    public void Below(int unit, UnitType type, in Transform3D where, float level, Color side)
    {
        if (!_bodies.TryGetValue(type.Model, out Throng? all))
        {
            if (_below == null) (_below = new ShaderMaterial { Shader = Ahead.Load<Shader>("res://hull_below.gdshader"), RenderPriority = 1 }).Tell("sea_foam", GD.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
            all = _bodies[type.Model] = Throng.Under(this, UnitModels.LoadLevels($"res://assets/units/{type.Model}.glb")[3], _below, _everywhere, GeometryInstance3D.ShadowCastingSetting.Off);
            all.Begin();
        }
        all.Put(where, side, new Color(level, unit * 0.618f % 1, type.Mover == Mover.Ship ? HullOf(type).Stem : 99)); // no arrow on the bow of a tank
    }
}
