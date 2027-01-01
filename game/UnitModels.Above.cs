using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// By what one knows the small ones from the usual height: one broad sign for each kind, which lies flat above him or is light on the ground (above.gdshader). It grows out of
/// nothing from 120 m on, so from near he is only himself. Nobody gets larger in the rules. All signs are one drawing. docs/soldiers-two.md
/// </summary>
public partial class UnitModels
{
    /// <param name="Kind">Its number in above.gdshader: 1 to 3 are light on the ground.</param>
    /// <param name="Wide">From its middle to its edge, in m.</param>
    /// <param name="High">Over the ground, and how far ahead of him, in m.</param>
    /// <param name="Tilts">How far it turns up towards who looks from the south, in radians.</param>
    private readonly record struct Sign(int Kind, float Wide, float High = 0, float Ahead = 0, float Tilts = 0);
    private static readonly Dictionary<string, Sign> Known = new()
    {
        ["illusionist"] = new(1, 4.2f), ["hacker"] = new(2, 3.2f), ["cracker"] = new(3, 3.3f), ["mesmer"] = new(4, 1.3f, 4.5f, 1.3f, 0.3f), ["falconer"] = new(5, 3.1f, 7), ["longshot"] = new(6, 1.75f, 3.2f),
        ["summit-guard"] = new(7, 1.5f, 3.3f, -0.5f), ["blade-dancer"] = new(8, 1.9f, 2.9f, -0.3f), ["conscripts"] = new(9, 0.62f, 3.75f), ["fledgling"] = new(10, 2.6f, 0.6f),
    };
    private Throng? _above;
    // Made when it is asked for: the list of models stands in another file, and which of the two comes first is not said.
    private static Sign?[]? _signsKept;
    private static Sign?[] SignOf => _signsKept ??= [.. Models.Select(m => Known.TryGetValue(m.File, out Sign sign) ? sign : (Sign?)null)];

    private static float FromAbove(float far) => Mathf.SmoothStep(120, 185, far);

    private void BeginAbove()
    {
        _above ??= Add(new PlaneMesh { Size = new Vector2(2, 2) }, new ShaderMaterial { Shader = GD.Load<Shader>("res://above.gdshader"), RenderPriority = 1 }, GeometryInstance3D.ShadowCastingSetting.Off);
        _above.Begin();
    }

    /// <summary>How much of its sign is seen of this kind at a place now, from 0 to 1. Asked once for a squad.</summary>
    private float SignAt(int m, Vector3 at) => SignOf[m] == null || Close ? 0 : FromAbove((at - _eye).Length());

    /// <summary>His sign, when somebody looks from so high that it helps.</summary>
    /// <param name="there">How much of it: SignAt.</param>
    private void Mark(int m, float there, Vector3 at, float faces, Color side, float own, bool lies)
    {
        if (SignOf[m] is not { } sign) return;
        float clock = (float)(_clock % 3600);
        Vector3 place = at + Vector3.Up * (lies ? 1.1f : sign.High > 0 ? sign.High : 0.15f) + Turned(Vector3.Back, faces) * sign.Ahead;
        if (sign.Kind == 5) // it circles over her
        {
            float turn = clock * 0.9f + own * Mathf.Tau;
            (place, faces) = (place + Turned(Vector3.Back, turn) * 2.4f, turn + Mathf.Pi / 2);
        }
        var turned = new Basis(Vector3.Up, faces);
        if (sign.Tilts != 0) turned = new Basis(Vector3.Right, sign.Tilts) * turned;
        _above!.Put(new Transform3D(turned * Basis.FromScale(Vector3.One * sign.Wide), place), side, new Color(sign.Kind, there, clock, own));
    }
}
