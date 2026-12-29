using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// What the air does around a nuclear blast: two shells of mist that flash up around the ball and are gone, a flat ring in the
/// clouds high above that opens outwards, and embers and ash that fall for a while. It follows the clock of the match.
/// </summary>
public sealed partial class NuclearSky : Node3D
{
    private static readonly int[] Flakes = [120, 260, 460]; // by the Effects setting
    private static readonly SphereMesh _ball = new() { Radius = 1, Height = 2, RadialSegments = 48, Rings = 20 };
    private static readonly PlaneMesh _sheet = new() { Size = new Vector2(2, 2) };
    private static readonly QuadMesh _flake = new() { Size = new Vector2(2, 2) };
    private readonly MeshInstance3D[] _shells = [Thing(_ball, "shell"), Thing(_ball, "shell")], _rings = [Thing(_sheet, "cloud_ring"), Thing(_sheet, "cloud_ring")];
    private readonly MultiMeshInstance3D _ash;
    private readonly float _size;

    private static MeshInstance3D Thing(Mesh mesh, string shader) => new() { Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>($"res://{shader}.gdshader"), RenderPriority = 4 } };
    private static void Set(GeometryInstance3D thing, string name, Variant value) => ((ShaderMaterial)thing.MaterialOverride).SetShaderParameter(Telling.Name(name), value);

    public NuclearSky(float size, int seed)
    {
        _size = size;
        foreach (MeshInstance3D thing in (ReadOnlySpan<MeshInstance3D>)[.. _shells, .. _rings]) AddChild(thing);
        Set(_shells[1], "thick", 5f);
        for (int n = 0; n < 2; n++) Set(_rings[n], "seed", 0.37f * n + seed % 100 * 0.013f);
        var dice = new Random(seed);
        int count = (int)(Flakes[Video.Get(Setting.Effects)] * Math.Min(1.3f, size));
        var flakes = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = _flake, InstanceCount = count };
        for (int n = 0; n < count; n++) { flakes.SetInstanceTransform(n, Transform3D.Identity); flakes.SetInstanceCustomData(n, new Color(dice.NextSingle(), dice.NextSingle(), dice.NextSingle(), dice.NextSingle())); }
        AddChild(_ash = new MultiMeshInstance3D { Multimesh = flakes, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-130, -5, -130) * size, new Vector3(320, 120, 260) * size), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://cinders.gdshader"), RenderPriority = 4 } });
        Set(_ash, "high", 62 * size);
        Set(_ash, "reach", 74 * size);
        Set(_ash, "ends", NuclearBlast.Lasts - 14);
    }

    /// <param name="run">How far the shock has run, in m.</param>
    /// <param name="heat">How hot the ball still is, 0 to 1.</param>
    public void Show(float age, float run, float heat)
    {
        // The first shell is wide and thin, the second one follows it, smaller and brighter.
        for (int n = 0; n < 2; n++)
        {
            float own = age - 0.22f - 0.30f * n, reach = (n == 0 ? Math.Min(run * 0.80f, 122 * _size) : Math.Min(run * 0.50f, 74 * _size)), seen = Mathf.SmoothStep(0, 0.22f, own) * Mathf.SmoothStep(1.05f, 0.30f, own);
            _shells[n].Visible = seen > 0.01f;
            if (seen <= 0.01f) continue;
            _shells[n].Scale = new Vector3(reach, reach * (n == 0 ? 0.62f : 0.80f), reach);
            Set(_shells[n], "strength", seen * (n == 0 ? 0.80f : 1.05f));
        }
        for (int n = 0; n < 2; n++)
        {
            float own = age - 0.9f - 1.3f * n, part = own / (n == 0 ? 8 : 7), wide = (n == 0 ? 118 : 66) * _size;
            _rings[n].Visible = part is > 0 and < 1;
            if (!_rings[n].Visible) continue;
            _rings[n].Position = Vector3.Up * (n == 0 ? 82 : 98) * _size;
            _rings[n].Scale = new Vector3(wide, 1, wide);
            Set(_rings[n], "open", 0.14f + 0.84f * (1 - (1 - part) * (1 - part) * (1 - part)));
            Set(_rings[n], "strength", Mathf.SmoothStep(0, 0.07f, part) * Mathf.SmoothStep(1, 0.25f, part) * (n == 0 ? 0.50f : 0.62f));
            Set(_rings[n], "lit", 0.9f * heat);
        }
        _ash.Visible = age > 2.5f;
        Set(_ash, "age", age);
    }
}
