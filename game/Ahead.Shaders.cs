using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>
/// The graphics card wants every shader made ready for itself, and that takes much longer than everything else between START and the first picture: always in the
/// first match after an installation, and a part of it each time the game starts. What a match draws is needed at once then, and what comes later, a big weapon or
/// a ghost ship, stops the picture in the moment in which it is seen for the first time. Behind the menu runs a picture of 16 x 16 points with a camera, a sun and
/// everything that shaders ask for. Whatever stands in its world and is hidden is never drawn, but the engine makes its shaders ready beside the menu.
/// </summary>
public static partial class Ahead
{
    private const int Between = 6; // pictures from one to the next, so that the menu keeps moving
    private static SubViewport? _view;
    private static Node3D? _hidden;
    private static Queue<Func<Node>>? _things;
    private static readonly List<Resource> _paints = []; // as long as they are held the engine keeps what it has made
    private static int _pause;
    private static bool _warm;

    /// <summary>How many shaders the engine has made ready so far that a picture has to wait for. The faster ones that it makes afterwards for things that are there already do not count: nobody waits for those.</summary>
    public static ulong Shaders => Made(RenderingServer.RenderingInfo.PipelineCompilationsMesh) + Made(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + Made(RenderingServer.RenderingInfo.PipelineCompilationsDraw) + Made(RenderingServer.RenderingInfo.PipelineCompilationsCanvas);
    private static ulong Made(RenderingServer.RenderingInfo how) => RenderingServer.GetRenderingInfo(how);

    private const string Edges = "rendering/anti_aliasing/quality/msaa_3d"; // no text
    private static long _edges = -1;

    /// <summary>
    /// The engine makes shaders ready ahead for one anti-aliasing only: that which stands in the project. With any other, each thing needed one or two more in the moment
    /// in which it was seen for the first time, however long it had been prepared, and the picture waited for them. So the project says what the player has chosen. When
    /// that changes, the engine makes those of all things that are there again, beside the drawing. Asked with each picture: it only looks at a number.
    /// </summary>
    public static void SameEdges(Viewport view)
    {
        long now = (long)view.Msaa3D;
        if (now == _edges) return;
        bool first = _edges < 0;
        _edges = now;
        if ((long)ProjectSettings.GetSetting(Edges) != now) ProjectSettings.SetSetting(Edges, now);
        if (first) return;
        Leave();
        (_things, _warm) = (null, false); // the little picture had made those of before
    }

    // What a match does not have from its beginning. The rest comes with the models below.
    private static readonly string[] Files =
    [
        "ground", "ground_pages", "water", "plant", "scenery", "undergrowth", "undergrowth_ears", "ring", "beam", "vent_ring", "legs", "ghost", "wall", "wall_ghost", "surf", "gull", "wade", "steps", "above", "scar", "water_mark", "weather", "rain", "spot", "spot_over",
        "shaft", "night_beam", "strike_mark", "wave", "surge", "whirl", "swirl", "ash", "lava", "slide", "cinders", "oil_fire", "flag", "life", "companion", "giant", "molten", "dome", "shell", "cloud_ring", "chip", "hull_wave", "hull_line", "hull_below", "runoff", "chalk", "behind_panels", // no text
    ];

    /// <summary>One thing more, from time to time.</summary>
    /// <returns>Whether there is more.</returns>
    private static bool WarmMore(Node main, bool rests)
    {
        if (_warm) return false;
        if (_things == null)
        {
            // Without a renderer, and with the simple one, there is nothing to be made. Tests and tools have no time for it: only a player gives the program no words of his own.
            string[] words = OS.GetCmdlineUserArgs();
            if (words.Length > 0 && !words.Any(w => w.StartsWith("--loads=") || w.StartsWith("--firsts=")) || DisplayServer.GetName() == "headless" || RenderingServer.GetCurrentRenderingMethod() == "gl_compatibility" || words.Contains("--cold")) { _warm = true; return false; }
            _things = new(Things());
        }
        if (!rests) return true;
        if (_view == null)
        {
            main.AddChild(_view = View(main.GetViewport()));
            _view.AddChild(_hidden = new Node3D { Visible = false });
            GroundPages.Prepare();
            GroundLight.Prepare();
        }
        if (++_pause % Between != 0) return true;
        if (_things.TryDequeue(out Func<Node>? thing))
        {
            Doing = $"shaders, {_things.Count} left"; // no text
            try { Hide(thing()); }
            catch (Exception problem) { GD.PushWarning($"A shader could not be made ahead: {problem.Message}"); } // no text; it comes when it is needed
            return true;
        }
        if (_pause % 100 != 0) return true; // the last ones are still made
        _warm = true;
        Leave();
        return false;
    }

    /// <summary>A match begins, or all is done: the little picture goes. What was made stays, and the next menu goes on with the rest.</summary>
    private static void Leave()
    {
        if (_view != null && GodotObject.IsInstanceValid(_view)) _view.QueueFree();
        (_view, _hidden) = (null, null);
    }

    private static SubViewport View(Viewport like)
    {
        // As in the match, or the engine would make others: they depend on the smoothing of edges, the sky and the shadows.
        var view = new SubViewport { Size = new Vector2I(16, 16), OwnWorld3D = true, Msaa3D = like.Msaa3D, UseHdr2D = like.UseHdr2D, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        view.AddChild(new Camera3D { Position = new Vector3(0, 10, 10), RotationDegrees = new Vector3(-45, 0, 0), Current = true });
        view.AddChild(new DirectionalLight3D { ShadowEnabled = Video.Has(Setting.Shadows), RotationDegrees = new Vector3(-44, -92, 0), DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits, DirectionalShadowBlendSplits = true });
        // In one round the engine makes the glow in steps that a picture so small does not have, and draws into nothing. No shader of a thing depends on it there.
        view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { RadianceSize = Sky.RadianceSizeEnum.Size128, ProcessMode = Sky.ProcessModeEnum.Quality, SkyMaterial = new ProceduralSkyMaterial() },
                AmbientLightSource = Godot.Environment.AmbientSource.Sky, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Aces,
                AdjustmentEnabled = true, SsaoEnabled = Video.Has(Setting.Shade), GlowEnabled = Video.Has(Setting.Glow) && !Graphics.InOneRound,
            },
        });
        return view;
    }

    /// <summary>Everything in it gets one place in its list, far too small to see.</summary>
    private static void Hide(Node thing)
    {
        _hidden!.AddChild(thing);
        foreach (Node one in thing.FindChildren("*", "GeometryInstance3D", true, false).Append(thing))
        {
            if (one is not GeometryInstance3D drawn) continue;
            drawn.Visible = true;
            if (drawn.MaterialOverride is { } paint) Keep(paint);
            Mesh? shape = (drawn as MeshInstance3D)?.Mesh ?? (drawn as MultiMeshInstance3D)?.Multimesh?.Mesh;
            for (int n = 0; n < (shape?.GetSurfaceCount() ?? 0); n++) if (shape!.SurfaceGetMaterial(n) is { } own) Keep(own);
            if (drawn is not MultiMeshInstance3D { Multimesh: { Mesh: not null } many }) continue;
            (many.InstanceCount, many.VisibleInstanceCount) = (1, 1);
            many.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 0.0001f), Vector3.Zero));
        }
    }

    // Of a paint of our own only the shader, because the pictures in it are large.
    private static void Keep(Material paint)
    {
        Resource? kept = paint is ShaderMaterial { Shader: { } shader } ? shader : paint is StandardMaterial3D ? paint : null;
        if (kept != null && !_paints.Contains(kept)) _paints.Add(kept);
    }

    private static IEnumerable<Func<Node>> Things()
    {
        // One of each kind is enough: a tank, a squad and a building have all shaders of their kind.
        string[] few = ["halberd", "riflemen", "concord-power"]; // no text
        yield return () => new UnitModels(null, false, few);
        yield return () => new UnitModels(null, false, few).Dissolving();
        yield return () => new BuildingModels(null, few);
        yield return () => new UpgradeModels();
        // What breaks has the same paint with some lines more, and its shape says which piece it belongs to.
        foreach (string file in (string[])["unit", "building"]) // no text
            yield return () => new MeshInstance3D
            {
                Mesh = new CutModel(CutModel.Read(UnitModels.LoadLevels("res://assets/units/halberd.glb"), 1), new CutModel.Manner(1.5f, 2, 0.16f, Whole: true)).Shape,
                MaterialOverride = new ShaderMaterial { Shader = Breakage.TornOf(GD.Load<Shader>($"res://{file}.gdshader")) },
            };
        // A building that is put together where it stands. Without this the first one of a match held up the way in by 15 ms.
        yield return () => new MeshInstance3D { Mesh = RiseModel.Small(), MaterialOverride = new ShaderMaterial { Shader = BuildingModels.RisingShader } };
        foreach (string file in Files)
            yield return () =>
            {
                var both = new Node3D();
                var paint = new ShaderMaterial { Shader = GD.Load<Shader>($"res://{file}.gdshader") };
                // The shapes that the program makes, and those from the files of models: the engine makes a shader once for each way in which a shape is written down.
                Mesh made = new PlaneMesh { Size = Vector2.One * 0.01f }, model = UnitModels.LoadLevels("res://assets/units/halberd.glb")[3]; // no text
                foreach (Mesh mesh in (Mesh[])(file is "hull_below" or "ghost" or "scenery" or "plant" or "giant" or "life" or "companion" or "shell" or "chip" ? [made, model] : [made])) both.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint });
                return both;
            };
        // People are written down in a way of their own.
        yield return () => new MeshInstance3D { Mesh = LifeModels.Near(LifeKind.Man), MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://life.gdshader") } };
        yield return () => BlastLook.Model("bomber"); // no text; the paint of a file
        foreach (StandardMaterial3D paint in Plain()) yield return () => new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One * 0.01f }, MaterialOverride = paint };
        if (Hdr.Fits && !Hdr.On) yield return Hdr.Flat; // whoever switches it on in a match waits for nothing
        // Those that stand on a land last: by now one is there.
        yield return OnLand(land => new DomeModels(land));
        yield return OnLand(land => new VehicleModels(land));
        yield return OnLand(land => new Effects(land));
        yield return OnLand(land => new MissileModels(land));
        yield return OnLand(land => new Plumes(land));

        static Func<Node> OnLand(Func<Landscape, Node> make) => () => IsIdle ? make(Landscape.Of(MatchChoice.Map)) : new Node3D(); // while a land is worked out nobody waits for it
    }

    /// <summary>The paints without a shader of their own: of parachutes, rods, rockets, crates, gold and lamps. Each mixture of these switches is a shader.</summary>
    private static IEnumerable<StandardMaterial3D> Plain()
    {
        const BaseMaterial3D.CullModeEnum both = BaseMaterial3D.CullModeEnum.Disabled;
        const BaseMaterial3D.TransparencyEnum clear = BaseMaterial3D.TransparencyEnum.Alpha;
        const BaseMaterial3D.ShadingModeEnum flat = BaseMaterial3D.ShadingModeEnum.Unshaded;
        yield return new() { Roughness = 0.5f };
        yield return new() { Roughness = 0.5f, CullMode = both };
        yield return new() { Roughness = 0.5f, CullMode = both, Transparency = clear };
        yield return new() { Roughness = 0.5f, EmissionEnabled = true };
        yield return new() { Roughness = 0.5f, EmissionEnabled = true, Transparency = clear };
        yield return new() { VertexColorUseAsAlbedo = true };
        yield return new() { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true };
        yield return new() { VertexColorUseAsAlbedo = true, CullMode = both };
        yield return new() { VertexColorUseAsAlbedo = true, EmissionEnabled = true };
        yield return new() { VertexColorUseAsAlbedo = true, EmissionEnabled = true, VertexColorIsSrgb = true };
        yield return new() { VertexColorUseAsAlbedo = true, ShadingMode = flat };
        yield return new() { ShadingMode = flat };
    }
}
