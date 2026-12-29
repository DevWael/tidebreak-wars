using Godot;

namespace TidebreakWars.Game;

public partial class Terrain
{
    private static Shader? _mirror;

    // A shader that looks at the finished picture makes the engine copy it for everybody, so the sea has two: the usual one, and the same with the mirror in it.
    private void SetMirror()
    {
        Shader wanted = Video.Get(Setting.Water) == 2 ? MirrorSea : GD.Load<Shader>("res://water.gdshader");
        if (_water.Shader != wanted) _water.Shader = wanted;
    }

    /// <summary>The sea with what stands at it. The part of its own is in mirror.gdshaderinc.</summary>
    internal static Shader MirrorSea => _mirror ??= new Shader
    {
        Code = GD.Load<Shader>("res://water.gdshader").Code
            .Replace("varying vec3 place;", "varying vec3 place;\n#include \"res://mirror.gdshaderinc\"\n")
            .Replace("\t// HERE THE MIRROR", """
                if (foam < 0.9 && iced < 0.5 && covered <= 0.0 && fog.y > 0.02 && depth > 0.02) {
                    vec3 calm_up = normalize(vec3(lean.x * 0.10, 1.0, lean.y * 0.10));
                    vec4 lies = mirrored(VERTEX, mat3(VIEW_MATRIX) * reflect(way, calm_up), fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))), PROJECTION_MATRIX, INV_PROJECTION_MATRIX);
                    float share = lies.a * 0.62 * (1.0 - foam) * (1.0 - iced) * (1.0 - mist) * smoothstep(0.02, 0.35, depth) * (1.0 - 0.7 * weather.w) * mix(0.3, 1.0, fog.y);
                    ALBEDO *= 1.0 - share;
                    EMISSION = mix(EMISSION, lies.rgb * vec3(0.72, 0.86, 0.90), share);
                    ALPHA = max(ALPHA, share);
                }
            """),
    };
}
