using Godot;

namespace TidebreakWars.Game;

// What all machines share: the grain of paint, steel, cloth and wood from near, and the signs of their crews. docs/vehicle-skins.md
public partial class UnitModels
{
    private const string SkinFile = "res://assets/units/skin.webp", SignsFile = "res://assets/units/signs.webp";
    /// <summary>Read before the first battle: see Ahead.cs.</summary>
    internal static readonly string[] Shared = [SkinFile, SignsFile];

    internal static void TellSkin(ShaderMaterial paint)
    {
        paint.SetShaderParameter("skin_map", Ahead.Load<Texture2D>(SkinFile));
        paint.SetShaderParameter("signs_map", Ahead.Load<Texture2D>(SignsFile));
    }

    // ---- Signs ----

    private static readonly Dictionary<string, Mesh> _signsOf = [];
    private static readonly Dictionary<Shader, Shader> _signShaders = [];
    private readonly Throng?[] _signs = new Throng?[Models.Length];

    /// <summary>The signs have a shape and a paint of their own, because theirs throws points away: tools/blender/signs.py. They are drawn on the two near levels only.</summary>
    private void LoadSigns(int m, ShaderMaterial paint)
    {
        if (!_signsOf.TryGetValue($"res://assets/units/{Models[m].File}.glb", out Mesh? shape)) return;
        var own = (ShaderMaterial)paint.Duplicate();
        if (!_signShaders.TryGetValue(paint.Shader, out Shader? shader)) _signShaders[paint.Shader] = shader = new Shader { Code = ForSigns(paint.Shader.Code) };
        own.Shader = shader;
        _signs[m] = Add(shape, own, GeometryInstance3D.ShadowCastingSetting.Off);
    }

    internal static string ForSigns(string code) => code.Replace("shader_type spatial;", "shader_type spatial;\n#define SIGNS"); // no text
}
