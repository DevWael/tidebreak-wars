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
        _flags.Draw(Nation.Find(Match.Setup.Players[Now.Player[i]].Country), _units.On(i, at), EnsignSize, pace: type.Mover == Mover.Ship ? 1.6f * _sailing.PaceOf(i) - 0.6f : 0);
    }

    /// <summary>The middle of the deck at the stern, or null for a boat that is too small for a flag.</summary>
    private Vector3? PoleOn(UnitType type)
    {
        Sailing.Hull hull = _sailing.HullOf(type);
        string file = $"res://assets/units/{type.Model}.glb"; // no text
        if (hull.Long < 14 || !ResourceLoader.Exists(file) || UnitModels.LoadLevels(file)[2] is not ArrayMesh shape) return null;
        // The pole stands on whatever lies under it: planks, a rail or a frame over the stern. From the stern forward, the first firm place.
        Godot.Collections.Array lists = shape.SurfaceGetArrays(0);
        Vector3[] points = lists[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        int[] corners = lists[(int)Mesh.ArrayType.Index].AsInt32Array();
        for (float back = hull.Stern + 0.7f; back < hull.Stern + 4; back += 0.25f)
        {
            float high = Under(points, corners, new Vector2(0.02f, back));
            if (high is > 1.3f and < 6) return new Vector3(0.02f, high - 0.1f, back);
        }
        return null;
    }

    /// <summary>The highest side of a shape under a point, in m, or -1.</summary>
    private static float Under(Vector3[] points, int[] corners, Vector2 at)
    {
        float high = -1;
        for (int n = 0, all = corners.Length > 0 ? corners.Length : points.Length; n + 2 < all; n += 3)
        {
            (Vector3 a, Vector3 b, Vector3 c) = corners.Length > 0 ? (points[corners[n]], points[corners[n + 1]], points[corners[n + 2]]) : (points[n], points[n + 1], points[n + 2]);
            float whole = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
            if (Math.Abs(whole) < 1e-6f) continue;
            float u = ((at.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (at.Y - a.Z)) / whole, v = ((b.X - a.X) * (at.Y - a.Z) - (at.X - a.X) * (b.Z - a.Z)) / whole;
            if (u >= 0 && v >= 0 && u + v <= 1) high = Math.Max(high, a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y));
        }
        return high;
    }
}
