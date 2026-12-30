using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// Which things are drawn for the first time in a picture that made a shader ready. The engine only counts them, so with --shaders the tree is gone through after each
/// picture, and each mixture of a shader, a shape as it is written down and a way to draw it is told once. It takes milliseconds: only together with --drawn.
/// </summary>
public partial class Firsts
{
    private readonly HashSet<string> _known = [];
    private static readonly RenderingServer.RenderingInfo[] Made = [RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsCanvas];
    private static readonly string[] Sorts = ["mesh", "surface", "draw", "canvas"]; // no text
    private readonly ulong[] _made = new ulong[Made.Length];
    private int _late, _waited; // after the first picture of the match, and those of any picture that were only missed when it was drawn
    private static bool Names => _drawn && OS.GetCmdlineUserArgs().Contains("--shaders"); // no text

    /// <summary>What this picture has that none before it had.</summary>
    private string New()
    {
        var made = new List<string>();
        for (int n = 0; n < Made.Length; n++)
        {
            ulong now = RenderingServer.GetRenderingInfo(Made[n]);
            if (now != _made[n] && _all.Count > 1) _late += (int)(now - _made[n]);
            if (now != _made[n] && n == 2) _waited += (int)(now - _made[n]);
            if (now != _made[n]) made.Add($"{Sorts[n]} {now - _made[n]}"); // no text
            _made[n] = now;
        }
        var fresh = new List<string>();
        Look(GetTree().Root, fresh);
        if (made.Count == 0) return "";
        return $"{string.Join(", ", made)}: {string.Join(" | ", fresh.Take(12))}{(fresh.Count > 12 ? $" and {fresh.Count - 12} more" : "")}"; // no text
    }

    // --most=6: a test that fails when a match makes more than so many after its first picture, or when the engine misses any only while it draws. See tools/shaders.sh.
    private void Judge(string part, int most)
    {
        bool well = _all.Count > 20 && _late <= most && _waited == 0;
        GD.Print($"SHADERS {(well ? "PASS" : "FAIL")} {part}: {_late} after the first picture, at most {most}; {_waited} missed while drawing, at most 0; {_all.Count} pictures"); // no text
    }

    private void Look(Node node, List<string> fresh)
    {
        if (node is Node3D { Visible: false } or CanvasItem { Visible: false }) return;
        if (node is GeometryInstance3D drawn && drawn is not MultiMeshInstance3D { Multimesh.VisibleInstanceCount: 0 }) Look(drawn, fresh);
        else if (node is CanvasItem { Material: { } paint } flat) Tell($"{flat.GetClass()} {Of(paint)}", node, fresh); // no text
        for (int n = 0, count = node.GetChildCount(); n < count; n++) Look(node.GetChild(n), fresh);
    }

    private void Look(GeometryInstance3D drawn, List<string> fresh)
    {
        MultiMesh? many = (drawn as MultiMeshInstance3D)?.Multimesh;
        Mesh? shape = many?.Mesh ?? (drawn as MeshInstance3D)?.Mesh;
        string how = $"{(many == null ? "one" : "many")}{(drawn.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off ? "" : $" shadow {drawn.CastShadow}")}{(drawn.Transparency > 0 ? " fading" : "")}{(drawn.MaterialOverlay is { } over ? $" over it {Of(over)}" : "")}"; // no text
        for (int n = 0, count = shape?.GetSurfaceCount() ?? 0; n < count; n++)
        {
            Material? paint = drawn.MaterialOverride ?? (drawn as MeshInstance3D)?.GetSurfaceOverrideMaterial(n) ?? shape!.SurfaceGetMaterial(n);
            Tell($"{Of(paint)}, {(shape is ArrayMesh made ? $"{made.SurfaceGetPrimitiveType(n)} {(long)made.SurfaceGetFormat(n):x}" : shape!.GetClass())}, {how}", drawn, fresh); // no text
        }
        if (shape == null) Tell($"{drawn.GetClass()} {Of(drawn.MaterialOverride)}, {how}", drawn, fresh);
    }

    private void Tell(string what, Node node, List<string> fresh) { if (_known.Add(what)) fresh.Add($"{node.GetPath().ToString().Split('/')[^1]} <{node.GetParent()?.GetType().Name}>: {what}"); }

    private static string Of(Material? paint) => paint switch
    {
        ShaderMaterial { Shader: { } shader } => shader.ResourcePath is { Length: > 0 } path ? path.GetFile() : $"made {(uint)shader.Code.GetHashCode():x} of {shader.Code.Length}", // no text
        BaseMaterial3D plain => $"plain {plain.ShadingMode} {plain.CullMode} {plain.Transparency} {plain.BlendMode} depth {plain.DepthDrawMode}{(plain.NoDepthTest ? " no test" : "")}{(plain.EmissionEnabled ? " shines" : "")}{(plain.VertexColorUseAsAlbedo ? " colours" : "")}{(plain.VertexColorIsSrgb ? " srgb" : "")}{(plain.AlbedoTexture != null ? " picture" : "")} {plain.BillboardMode} {plain.SpecularMode} metal {plain.Metallic > 0}", // no text
        null => "no paint", // no text
        _ => paint.GetClass(),
    };

    // Each support power of the first player, one after the other, in the middle of the picture.
    private async Task Gifts()
    {
        Match match = _battle.Match;
        Vector2 at = new(_battle.StartView.X, _battle.StartView.Z);
        match.GiveBoons(0, 100_000, Enum.GetValues<BoonKind>());
        Look(at);
        await Wait(1);
        foreach (BoonKind kind in Enum.GetValues<BoonKind>())
        {
            _what = $"{kind}"; // no text
            _battle.SkipTo(match.World.Tick);
            int cell = match.World.Map.CellAt((int)(at.X * 1000), (int)(at.Y * 1000));
            if (match.WhyNotBoon(0, kind, cell) is var lack && lack != BoonLack.None) { GD.Print($"  {kind} cannot be used: {lack}"); continue; }
            match.Give(new Command(0, OrderKind.UseBoon, cell, -1, [], Type: (int)kind));
            Boon boon = Boon.Of(kind);
            await Wait((boon.Delay + Math.Min(boon.Lasts, 200)) / (double)Tide.TicksPerSecond + 4);
        }
    }

    // Each kind of weather, from far and near.
    private async Task Air()
    {
        foreach (WeatherKind kind in Enum.GetValues<WeatherKind>().Where(k => k != WeatherKind.Clear))
        {
            _what = $"{kind}"; // no text
            WeatherView.Forced = (kind, 60, false);
            foreach (float far in new[] { 300f, 120f }) { _battle.LookFrom(new Vector2(_battle.StartView.X, _battle.StartView.Z), far, 0); await Wait(2.5); }
        }
        WeatherView.Forced = null;
    }
}
