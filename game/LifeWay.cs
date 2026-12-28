using Godot;

namespace TidebreakWars.Game;

/// <summary>A way over the land or the sea that somebody goes again and again, as a row of places.</summary>
public sealed class LifeWay
{
    private readonly Vector3[] _points;
    private readonly float[] _far; // how long the way is up to each point
    public float Length => _far[^1];
    public Vector3 Start => _points[0];
    public Vector3 End => _points[^1];
    public ReadOnlySpan<Vector3> Points => _points;
    /// <summary>The lowest and the highest ground under it, in m: when the sea covers it, and when a boat can pass.</summary>
    public readonly float Lowest, Highest;
    /// <summary>The bridges that it needs.</summary>
    public readonly int[] Bridges;

    public LifeWay(Vector3[] points, float lowest, float highest, int[]? bridges = null)
    {
        (_points, Lowest, Highest, Bridges) = (points, lowest, highest, bridges ?? []);
        _far = new float[points.Length];
        for (int n = 1; n < points.Length; n++) _far[n] = _far[n - 1] + new Vector2(points[n].X - points[n - 1].X, points[n].Z - points[n - 1].Z).Length();
    }

    /// <summary>The place so many m along it, and where it leads there.</summary>
    /// <param name="heading">0 is along Z, as with units.</param>
    public Vector3 At(float far, out float heading)
    {
        far = Math.Clamp(far, 0, Length);
        int n = Array.BinarySearch(_far, far);
        n = Math.Clamp(n < 0 ? ~n - 1 : n, 0, Math.Max(0, _points.Length - 2));
        if (_points.Length < 2) { heading = 0; return _points[0]; }
        Vector3 a = _points[n], b = _points[n + 1], way = b - a;
        float part = _far[n + 1] > _far[n] ? (far - _far[n]) / (_far[n + 1] - _far[n]) : 0;
        heading = Mathf.Atan2(way.X, way.Z);
        return a + way * part;
    }

    /// <summary>Makes a soft line out of steps from cell to cell.</summary>
    public static List<Vector2> Soft(List<Vector2> line, int rounds = 2)
    {
        if (line.Count > 4) // every second one is enough, and the corners of the cells go
        {
            var few = new List<Vector2> { line[0] };
            for (int n = 1; n < line.Count - 1; n++) if (n % 2 == 0) few.Add((line[n - 1] + line[n] * 2 + line[n + 1]) / 4);
            few.Add(line[^1]);
            line = few;
        }
        for (int round = 0; round < rounds && line.Count > 2; round++)
        {
            var soft = new List<Vector2> { line[0] };
            for (int n = 0; n < line.Count - 1; n++)
            {
                if (n > 0) soft.Add(line[n].Lerp(line[n + 1], 0.25f));
                if (n < line.Count - 2) soft.Add(line[n].Lerp(line[n + 1], 0.75f));
            }
            soft.Add(line[^1]);
            line = soft;
        }
        return line;
    }
}
