using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Where something can be put on a model, in m from its middle, already as large as it is drawn. The left side is the same as the right one.</summary>
/// <param name="Half">Half its width.</param>
/// <param name="Front">Where its hull begins and ends, without the gun.</param>
/// <param name="RearTop">On top, near the end, a little to the side. FrontTop is the same near the front.</param>
/// <param name="Middle">On top, in the middle of its length and halfway to the side: the wing of an aircraft.</param>
/// <param name="Side">How far the side is from the middle, as high as the wheels end.</param>
public readonly record struct Mount(float Half, float Front, float Rear, Vector3 RearTop, Vector3 FrontTop, Vector3 Middle, float Side, float Low)
{
    public float Long => Front - Rear;
    /// <summary>How large a part should be on it: 1 on a usual tank.</summary>
    public float Size => Mathf.Clamp(Long / 8.5f, 0.6f, 1.7f);
}

// Finds places for parts on the models by itself, so that a new model needs no numbers for them.
public partial class UnitModels
{
    private static readonly Dictionary<string, Mount> _mounts = [];

    public static Mount MountOf(UnitType type) => _mounts.TryGetValue(type.Model, out Mount known) ? known : Measured(type); // by itself: what the other one needs for its searching is made as soon as it is called

    private static Mount Measured(UnitType type)
    {
        if (!Find(type, out int m)) return new Mount(1.5f, 4, -4, new(1, 2, -3), new(1, 2, 3), new(1, 2, 0), 1.5f, 1);
        Godot.Collections.Array parts = ((ArrayMesh)LoadLevels($"res://assets/units/{type.Model}.glb")[2]).SurfaceGetArrays(0);
        Vector3[] points = [.. parts[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(p => p * Models[m].Scale)];
        int[] corners = parts[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (Models[m].Bears < 99)
        {
            Vector2[] part = parts[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            corners = [.. corners.Where((_, n) => PartOf(part[corners[n - n % 3]].X) <= Models[m].Bears)];
            points = [.. corners.Select(c => points[c])];
            corners = [.. Enumerable.Range(0, points.Length)];
        }
        float half = points.Max(p => Math.Abs(p.X)), high = points.Max(p => p.Y);
        Vector3[] sides = [.. points.Where(p => Math.Abs(p.X) > half * (type.Mover == Mover.Air ? 0 : 0.55f))]; // a gun lies in the middle
        float front = sides.Max(p => p.Z), rear = sides.Min(p => p.Z), length = front - rear, low = Math.Min(high * 0.36f, 1.5f * Models[m].Scale);
        return _mounts[type.Model] = new Mount(half, front, rear, Top(half * 0.52f, rear + length * 0.13f), Top(half * 0.52f, front - length * 0.16f), Top(half * 0.5f, (front + rear) / 2), Aside(low), low);

        // The highest point there, or on the nearest place of the same distance from the middle where there is one.
        Vector3 Top(float x, float z)
        {
            for (int step = 0; step < 24; step++)
            {
                float at = z + (step % 2 == 0 ? 1 : -1) * (step + 1) / 2 * length * 0.04f;
                if (Highest(p => new Vector2(p.X, p.Z), p => p.Y, new Vector2(x, at)) is { } y) return new Vector3(x, y, at);
            }
            return new Vector3(x, high * 0.6f, z);
        }

        float Aside(float y) => Highest(p => new Vector2(p.Z, p.Y), p => p.X, new Vector2((front + rear) / 2, y)) ?? half;

        float? Highest(Func<Vector3, Vector2> flat, Func<Vector3, float> up, Vector2 at)
        {
            float? best = null;
            for (int n = 0; n + 2 < corners.Length; n += 3)
            {
                (Vector3 a, Vector3 b, Vector3 c) = (points[corners[n]], points[corners[n + 1]], points[corners[n + 2]]);
                (Vector2 u, Vector2 v, Vector2 w) = (flat(b) - flat(a), flat(c) - flat(a), at - flat(a));
                float whole = u.Cross(v);
                if (Math.Abs(whole) < 1e-6f) continue;
                float s = w.Cross(v) / whole, t = u.Cross(w) / whole;
                if (s < 0 || t < 0 || s + t > 1) continue;
                float here = up(a) + s * (up(b) - up(a)) + t * (up(c) - up(a));
                if (best == null || here > best) best = here;
            }
            return best;
        }
    }

    /// <summary>How each one of a unit stands, as it was last drawn: one place for a vehicle, and one for every soldier of a squad.</summary>
    public IEnumerable<Transform3D> PosesOf(int unit, UnitType type, int figures, Func<float, float, float>? ground)
    {
        if (!Find(type, out int m)) yield break;
        if (Models[m].Style != "") { foreach (Transform3D chest in ChestsOf(unit, type, m, figures)) yield return chest; yield break; }
        Transform3D pose = _pose[unit];
        if (type.Figures == 1 && !Models[m].Walks) { yield return pose; yield break; }
        float heading = Mathf.Atan2(pose.Basis.Z.X, pose.Basis.Z.Z);
        for (int n = 0; n < Math.Min(figures, MostFigures); n++) yield return new Transform3D(pose.Basis, PlaceInSquad(unit, n, type.Figures, Models[m].Apart, pose.Origin, heading, ground));
    }

    /// <summary>How much larger than life a soldier is drawn.</summary>
    public static float ScaleOf(UnitType type) => Find(type, out int m) ? Models[m].Scale : 1;
}
