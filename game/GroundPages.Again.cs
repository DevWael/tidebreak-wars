using System.Text.RegularExpressions;
using Godot;

namespace TidebreakWars.Game;

public sealed partial class GroundPages
{
    /// <summary>Development only: reads the painter and the shaders of ground and sea anew and paints every page again, so that a change is seen within seconds. See Views.cs, --serve.</summary>
    public static void Again()
    {
        static string Whole(string name) => Regex.Replace(System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://" + name)), "^#include \"(?:res://)?(.+?)\".*$", m => Whole(m.Groups[1].Value), RegexOptions.Multiline);
        foreach (string name in (ReadOnlySpan<string>)["sea.gdshaderinc", "clouds.gdshaderinc", "ground_whole.gdshaderinc", "water.gdshader", "ground_pages.gdshader", "building.gdshader", "wall.gdshader", "scenery.gdshader", "land.gdshader"])
        {
            string code = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://" + name));
            if (name.EndsWith("inc")) GD.Load<ShaderInclude>("res://" + name).Code = code; else GD.Load<Shader>("res://" + name).Code = code;
        }
        string painter = Whole("ground_paint.glsl").Replace("#[compute]", "");
        RenderingServer.CallOnRenderThread(Callable.From(() =>
        {
            if (_card is not { } card) return;
            RDShaderSpirV made = card.ShaderCompileSpirVFromSource(new RDShaderSource { Language = RenderingDevice.ShaderLanguage.Glsl, SourceCompute = painter.TrimStart() });
            if (made.CompileErrorCompute.Length > 0) { GD.PrintErr(made.CompileErrorCompute); return; }
            _shader = card.ShaderCreateFromSpirV(made);
            _pipeline = card.ComputePipelineCreate(_shader);
        }));
        _owner?._there.Clear();
        if (_owner != null) _owner._first = true;
    }
}
