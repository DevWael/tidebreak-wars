using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where a hull meets the sea: foam that breathes, a wet edge, and the dark body of a submarine under the surface. docs/air-sea-guns.md
public sealed partial class Sailing
{
    private Throng _lines = null!;
    private readonly Dictionary<string, Hull> _awash = [];
    internal int Lines => _lines.Count;

    private void MakeLines(Landscape land)
    {
        _everywhere = Landscape.Field(land, new Vector3(-50, -20, -50), new Vector3(600, 120, 600));
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://hull_line.gdshader"), RenderPriority = 2 }; // over the bodies of Sailing.Below.cs
        paint.Tell("sea_foam", GD.Load<Texture2D>("res://assets/terrain/sea_foam.webp"));
        _lines = Throng.Under(this, new PlaneMesh { Size = Vector2.One }, paint, _everywhere, GeometryInstance3D.ShadowCastingSetting.Off);
    }

    /// <summary>A hull where the water cuts it; of a submarine that has gone down so far its tower, without the gun and the fin that stand out too.</summary>
    private Hull CutAt(UnitType type, float deep)
    {
        if (deep < 0.5f) return HullOf(type);
        string key = $"{type.Model}{deep:F0}";
        if (_awash.TryGetValue(key, out Hull known)) return known;
        Hull hull = HullOf(type);
        string file = $"res://assets/units/{type.Model}.glb";
        if (ResourceLoader.Exists(file) && UnitModels.LoadLevels(file)[2] is ArrayMesh shape)
        {
            float at = 1.2f + deep, wide = 0, stem = float.MinValue, stern = float.MaxValue;
            foreach (Vector3 point in shape.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                if (point.Y > at + 0.1f && point.Y < at + 2.2f && Math.Abs(point.X) < 1.5f && Math.Abs(point.Z) < 5.2f) (wide, stem, stern) = (Math.Max(wide, Math.Abs(point.X)), Math.Max(stem, point.Z), Math.Min(stern, point.Z));
            if (wide > 0.2f && stem - stern > 1) hull = hull with { Wide = wide * 0.8f, Stem = stem, Stern = stern };
        }
        return _awash[key] = hull;
    }

    /// <summary>The line around a hull that floats.</summary>
    /// <param name="deep">How far it has gone down, in m.</param>
    public void Line(int unit, UnitType type, Vector3 place, float heading, float level, float deep)
    {
        if (!Dressing.Shows) return;
        Hull hull = CutAt(type, deep);
        float all = hull.Stem - hull.Stern, middle = (hull.Stem + hull.Stern) / 2, half = all / 2;
        var way = new Vector3(Mathf.Sin(heading), 0, Mathf.Cos(heading));
        float wide = 2 * (hull.Wide + 3.6f), along = 2 * half + 7;
        _lines.Put(new Transform3D(new Basis(Vector3.Up, heading) * Basis.FromScale(new Vector3(wide, 1, along)), new Vector3(place.X, level + 0.06f, place.Z) + way * middle), new Color(_pace[unit], unit * 0.618f % 1, 0.5f + Math.Clamp(_turn[unit] * 16, -0.5f, 0.5f), BrakesOf(unit)), new Color(hull.Wide, half, -half, Math.Clamp(deep / 2, 0, 1)));
    }
}
