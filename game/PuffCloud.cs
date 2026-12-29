using Godot;

namespace TidebreakWars.Game;

/// <summary>A cloud of large puffs that moves in its own way: a storm, a sandstorm. Each picture says where they all are.</summary>
public sealed partial class PuffCloud : MultiMeshInstance3D
{
    /// <summary>Four numbers from 0 to 1 that stay the same for a puff.</summary>
    public readonly record struct Puff(float A, float B, float C, float D);

    private readonly Puff[] _puffs;
    // Far puffs are drawn before near ones, or the cloud has no depth.
    private readonly List<(float Far, Transform3D Where, Color Colour, Color Kind)> _drawn;

    public PuffCloud(int count, int seed, Landscape land)
    {
        var random = new Random(seed);
        _puffs = [.. Enumerable.Range(0, count).Select(_ => new Puff(random.NextSingle(), random.NextSingle(), random.NextSingle(), random.NextSingle()))];
        _drawn = new(count);
        ShaderMaterial paint = Effects.PuffPaint();
        paint.SetShaderParameter("clears", true);
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = paint }, InstanceCount = count, VisibleInstanceCount = 0 };
        CastShadow = ShadowCastingSetting.Off;
        CustomAabb = Landscape.Field(land, new Vector3(-300, -50, -300), new Vector3(1400, 400, 1400));
    }

    /// <param name="put">For each puff its place, its size and its colour.</param>
    /// <param name="turn">How far the puffs have turned around themselves.</param>
    public void Show(Vector3 eye, float turn, Func<Puff, (Vector3 At, float Size, Color Colour)> put)
    {
        _drawn.Clear();
        foreach (Puff p in _puffs)
        {
            (Vector3 at, float size, Color colour) = put(p);
            if (colour.A < 0.01f) continue;
            _drawn.Add((at.DistanceSquaredTo(eye), new Transform3D(new Basis(Vector3.Right * size, Vector3.Up, Vector3.Back), at), colour, new Color(2, 0.16f, p.D, p.D * 6.28f + turn * (p.D - 0.5f))));
        }
        _drawn.Sort((a, b) => b.Far.CompareTo(a.Far));
        for (int n = 0; n < _drawn.Count; n++)
        {
            Multimesh.SetInstanceTransform(n, _drawn[n].Where);
            Multimesh.SetInstanceColor(n, _drawn[n].Colour);
            Multimesh.SetInstanceCustomData(n, _drawn[n].Kind);
        }
        Multimesh.VisibleInstanceCount = _drawn.Count;
    }
}
