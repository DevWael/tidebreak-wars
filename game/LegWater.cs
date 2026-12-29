using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>What the sea does around the six legs of the walking island: it piles up before them and runs off behind them, and a wave runs from every foot that comes down.</summary>
public sealed partial class LegWater : Node3D
{
    private const int Across = 40, Along = 48;
    private const float Reach = 60, Behind = 68; // m
    private readonly MeshInstance3D[] _legs = new MeshInstance3D[6];
    private readonly float[] _go = new float[6], _landed = new float[6];

    public LegWater()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        // Fine around the leg, wide at the edge.
        static float Far(int n, int of) { float part = n * 2f / of - 1; return Math.Sign(part) * Mathf.Pow(Math.Abs(part), 1.6f); }
        for (int z = 0; z <= Along; z++) for (int x = 0; x <= Across; x++) { float deep = Far(z, Along); tool.AddVertex(new Vector3(Far(x, Across) * Reach, 0, deep * (deep < 0 ? Behind : Reach))); }
        for (int z = 0; z < Along; z++) for (int x = 0; x < Across; x++) foreach (int k in (ReadOnlySpan<int>)[0, 1, Across + 1, 1, Across + 2, Across + 1]) tool.AddIndex(z * (Across + 1) + x + k);
        ArrayMesh flat = tool.Commit();
        for (int n = 0; n < 6; n++)
        {
            var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://leg_water.gdshader"), RenderPriority = 1 };
            paint.SetShaderParameter("foam_map", GD.Load<Texture2D>("res://assets/terrain/foam.webp"));
            paint.SetShaderParameter("luck", n * 1.7f);
            AddChild(_legs[n] = new MeshInstance3D { Mesh = flat, MaterialOverride = paint, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-Reach, -1, -Behind, 2 * Reach, 8, Reach + Behind) });
            _landed[n] = 99;
        }
    }

    /// <summary>A foot came down here, in the sea.</summary>
    public void Land(IsleModel isle, Vector3 place)
    {
        int next = 0;
        for (int n = 1; n < 6; n++) if (Flat(isle.FootOf(n) - place) < Flat(isle.FootOf(next) - place)) next = n;
        _landed[next] = 0;
        static float Flat(Vector3 way) => new Vector2(way.X, way.Z).LengthSquared();
    }

    public void Draw(IsleView isle, IsleModel it, float level, Func<float, float, float> bed, float delta)
    {
        // It leans against the sea with every leg while it walks. When it stands, the sea alone runs past.
        float wanted = isle.FellAt > 0 || isle.State == IsleState.Sleeps ? 0 : isle.State is IsleState.Walks or IsleState.Tramples ? 1 : 0.55f;
        for (int n = 0; n < 6; n++)
        {
            _landed[n] = Math.Min(99, _landed[n] + delta);
            Vector3 foot = it.FootOf(n), knee = it.KneeOf(n);
            float deep = level - bed(foot.X, foot.Z);
            bool there = isle.State != IsleState.Sleeps && isle.Lost[IslePlan.FirstLeg + n] == 0 && isle.FellAt == 0 && deep > 0.6f && knee.Y > level + 4;
            // A foot in the air leaves the sea alone.
            float touches = there ? Mathf.SmoothStep(9, 3, foot.Y - level) * Mathf.SmoothStep(0.6f, 4, deep) : 0;
            _go[n] = delta <= 0 ? wanted * touches : Mathf.Lerp(_go[n], wanted * touches, 1 - Mathf.Exp(-2.2f * delta));
            MeshInstance3D leg = _legs[n];
            if (!(leg.Visible = (there || _landed[n] < 6) && (_go[n] > 0.02f || _landed[n] < 6))) continue;
            Vector3 at = knee.Y > foot.Y + 1 ? foot.Lerp(knee, Mathf.Clamp((level - foot.Y) / (knee.Y - foot.Y), 0, 1)) : foot;
            leg.Transform = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(isle.Face.X, isle.Face.Y)), new Vector3(at.X, level + 0.2f, at.Z));
            var paint = (ShaderMaterial)leg.MaterialOverride;
            paint.SetShaderParameter("go", _go[n]);
            paint.SetShaderParameter("landed", _landed[n]);
        }
    }
}
