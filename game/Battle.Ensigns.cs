using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The flag of its country at the stern of a ship: docs/air-sea-guns.md. As everywhere it is whole, the right way round, and gone before a ship burns badly (docs/countries.md).
public partial class Battle
{
    private const int MostEnsigns = 10;
    private const float EnsignSize = 0.34f;
    private readonly Dictionary<string, Vector3?> _poles = [];
    private int _ensigns;

    /// <summary>Call it for each ship that is drawn.</summary>
    private void DrawEnsign(int i, UnitType type, Vector3 place)
    {
        if (!Dressing.Shows || _zoom > 120 || _ensigns >= MostEnsigns || type.IsSnare || type.Speed == 0 || Now.Depths[i] != Depth.None || Now.Health[i] <= 0.35f || !Camera.IsPositionInFrustum(place)) return;
        if (!_poles.TryGetValue(type.Model, out Vector3? stern)) _poles[type.Model] = stern = PoleOn(type);
        if (stern is not { } at) return;
        _ensigns++;
        _flags.Draw(Nation.Find(Match.Setup.Players[Now.Player[i]].Country), _units.On(i, at), EnsignSize);
    }

    /// <summary>The middle of the deck at the stern, or null for a boat that is too small for a flag.</summary>
    private Vector3? PoleOn(UnitType type)
    {
        Sailing.Hull hull = _sailing.HullOf(type);
        string file = $"res://assets/units/{type.Model}.glb"; // no text
        if (hull.Long < 14 || !ResourceLoader.Exists(file) || UnitModels.LoadLevels(file)[2] is not ArrayMesh shape) return null;
        float high = 0, back = hull.Stern + 0.9f;
        foreach (Vector3 point in shape.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
            if (Math.Abs(point.Z - back) < 1.4f && Math.Abs(point.X) < hull.Wide && point.Y < 5) high = Math.Max(high, point.Y);
        return high < 1.3f ? null : new Vector3(0, high - 0.15f, back);
    }
}
