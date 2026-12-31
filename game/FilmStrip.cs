using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the film of a replay without the menus. --match-film=FILE shows it, for example with --write-movie. With --strip=FOLDER it saves
/// pictures instead: --each=N of every shot (one is usual), the title and the end. --only=2,5 takes only these stages, --plan says only what it would be.
/// --shot=... saves every picture of one shot, for the film behind the first screen: see Whole. --eye=X,Y,Z,X,Y,Z,FOV;X,Y,Z,X,Y,Z,FOV puts its camera there by hand: where it stands and what
/// it looks at, at the beginning and at the end. --pick=0-47 or --pick=30 saves only these pictures. --png keeps every point as it was drawn. Pictures that are there are not drawn again.
/// Start it with --fixed-fps 20: then a film takes as long as its pictures need, and is the same each time. See tools/film.sh.
/// </summary>
public sealed partial class FilmStrip(Main main) : Node
{
    private static string? Option(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
    private bool _over;

    public override async void _Ready()
    {
        ProcessPriority = -20;
        int code = 0;
        try { await Run(); }
        catch (Exception problem) { GD.PrintErr(problem); code = 1; }
        System.Environment.Exit(code); // it only takes pictures, so nothing has to be put away
    }

    private async Task Run()
    {
        (ReplayHead head, Tape tape) = Read(Option("match-film")!);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        // --scenes=KIND,TICK,X,Z;... in m, in the order of the match: Opening for a place, Hero for who is there.
        FilmWork.Wanted = Option("scenes")?.Split(';').Select(o => o.Split(',')).Select(o => new TidebreakWars.Film.Scene(Enum.Parse<TidebreakWars.Film.SceneKind>(o[0]), o[1].ToInt(), o[2].ToInt() * 1000, o[3].ToInt() * 1000, 5000)).ToArray();
        // Nothing of the way there is worth a drawing.
        if (Option("strip") != null) RenderingServer.RenderLoopEnabled = false;
        main.FilmForPictures(head, tape, () => _over = true);
        while (main.Film == null) { if (_over) throw new InvalidOperationException("There is no film."); await Frame(); }
        FilmWork work = main.FilmWork!;
        GD.Print($"ready to begin after {clock.Elapsed.TotalSeconds:F1} s");
        if (Option("strip") is not { } folder) { while (!_over) await Frame(); return; }
        main.Film.ProcessMode = ProcessModeEnum.Disabled; // it begins when everything is known
        while (work.Ready < work.Stages.Length && !work.Failed) await Frame();
        main.Film.ProcessMode = ProcessModeEnum.Inherit;
        if (work.Failed) throw new InvalidOperationException(work.Wrong);
        GD.Print($"all ready after {clock.Elapsed.TotalSeconds:F1} s");
        Say(work);
        if (OS.GetCmdlineUserArgs().Contains("--plan")) return;
        if (Option("shot") is { } shot) { await Whole(work, folder, [.. shot.Split(',').Select(o => o.ToFloat())]); return; }
        int each = Option("each")?.ToInt() ?? 1;
        int[]? only = Option("only")?.Split(',').Select(o => o.ToInt()).ToArray();
        var wanted = new List<(double At, string Name)>();
        for (int s = 0; s < work.Stages.Length; s++)
        {
            FilmStage stage = work.Stages[s];
            double at = stage.Begins;
            for (int n = 0; n < stage.Shots.Length; n++)
            {
                double seconds = Math.Min(stage.Shots[n].Seconds, stage.Lasts);
                bool last = s == work.Stages.Length - 1 && n == stage.Shots.Length - 1;
                if (last) seconds = work.LastBlow - at + 0.8;
                if (only == null || only.Contains(s)) for (int k = 0; k < each; k++) wanted.Add((at + seconds * (k + (each == 1 ? 0.55 : 0.4)) / each, $"{s:D2}-{n}-{k}-{stage.Scene.Kind}-{stage.Shots[n].Kind}")); // no text
                at += seconds;
            }
        }
        if (only == null || only.Contains(0)) wanted.Add((work.MusicAt + 1.8, "00-9-0-Title")); // no text
        if (only == null || only.Contains(work.Stages.Length - 1)) wanted.Add((Math.Min(work.LastBlow + 4, work.Over - 1.1), "99-0-0-Result")); // no text
        FilmShow film = main.Film!;
        RenderingServer.RenderLoopEnabled = true;
        GetViewport().Disable3D = true;
        foreach ((double at, string name) in wanted.OrderBy(w => w.At))
        {
            // What lies between two pictures is played, but not drawn: 0.4 s before the picture the drawing begins, for the shadows and the smoothing.
            if (at - film.Now > 6 && only != null) film.SkipTo(work.Stages[work.Stages.Count(s => s.Begins <= at) - 1].Begins + 0.01);
            RenderingServer.RenderLoopEnabled = false;
            while (!_over && film.Now < at - 0.08) await Frame();
            RenderingServer.RenderLoopEnabled = true;
            GetViewport().Disable3D = false;
            while (!_over && film.Now < at) await Frame();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using Image picture = Hdr.Plain(GetViewport().GetTexture().GetImage());
            picture.SaveWebp($"{folder}/{name}.webp", true, 0.9f);
            GetViewport().Disable3D = true;
            GD.Print($"{name} after {clock.Elapsed.TotalSeconds:F1} s, putting up the scene took {film.Times[^1].Battle:F2} and {film.Times[^1].All - film.Times[^1].Battle:F2} s");
        }
    }

    /// <summary>Every picture of one shot. The numbers: stage, shot, seconds, speed of the match, how far aside, and optionally the seconds from its beginning at which it starts.</summary>
    private async Task Whole(FilmWork work, string folder, float[] wanted)
    {
        FilmStage stage = work.Stages[(int)wanted[0]];
        FilmShow film = main.Film!;
        Viewport view = GetViewport();
        view.Disable3D = true; // the switch of the render loop alone does not keep a battle from being drawn
        SameLuck(1);
        Battle.WaitsForTicks = true;
        film.SkipTo(stage.Begins + stage.Shots[..(int)wanted[1]].Sum(s => s.Seconds) + 0.05);
        do await Frame(); while (film.Stage != (int)wanted[0]);
        for (int n = 0; n < 10; n++) await Frame();
        FilmShot shot = stage.Shots[(int)wanted[1]].Longer(wanted[2], wanted[3]);
        if (Option("eye")?.Split(';').Select(e => e.Split(',').Select(o => o.ToFloat()).ToArray()).ToArray() is { } eyes) shot = shot.From(PlaceOf(eyes[0]), PlaceOf(eyes[^1]));
        film.Hold(shot, wanted[4]);
        for (int n = 0; n < 12; n++) await Frame();
        int every = Math.Max(1, Option("every")?.ToInt() ?? 1);
        int[] pick = Option("pick")?.Split('-').Select(o => o.ToInt()).ToArray() ?? [0, int.MaxValue];
        bool exact = OS.GetCmdlineUserArgs().Contains("--png");
        RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.High, false);
        RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Circle);
        Terrain.FarShadows = true;
        RenderingServer.DirectionalShadowAtlasSetSize(16384, true);
        view.UseDebanding = true; // the evening sky is one long soft change of colour
        view.Scaling3DScale = 1;  // as many points as the window has, also when that is more than the settings allow
        AddChild(Whole());
        // Wind and waves follow the clock of the engine, which has run for a different time in each run until here. It begins again where this setting says, so for a moment that is at once.
        const string rolls = "rendering/limits/time/time_rollover_secs"; // no text
        Variant usual = ProjectSettings.GetSetting(rolls, 3600.0);
        RenderingServer.RenderLoopEnabled = true;
        ProjectSettings.SetSetting(rolls, 0.0001);
        await Frame();
        await Frame();
        ProjectSettings.SetSetting(rolls, usual);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double ends = film.InShot + wanted[2]; // it has already moved for a moment, so that nothing jumps in the first picture
        Eye eye = main.FilmWork!.Show.Eye!.Value;
        GD.Print($"camera at {eye.Place} looks at {eye.Target}, fov {eye.Fov:F1}, sharp {eye.Sharp:F0}");
        RenderingServer.RenderLoopEnabled = true; // without the third dimension that costs nothing, and the clock of the shaders goes on
        string end = exact ? "png" : "jpg";
        // What is there from an earlier run is not drawn again. A picture gets its name only when it is whole.
        bool Wanted(int n) => n % every == 0 && n >= pick[0] && n <= pick[^1] && !File.Exists($"{folder}/{n:D4}.{end}");
        for (int n = 0; film.InShot < ends - 0.001 && n <= pick[^1]; n++)
        {
            // The picture before it is drawn too: the shadows and what follows the camera need a moment.
            view.Disable3D = !Wanted(n) && !Wanted(n + 1);
            if (view.Disable3D) { await Frame(); continue; }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!Wanted(n)) continue;
            using Image picture = view.GetTexture().GetImage();
            string half = $"{folder}/half-{n:D4}.{end}";
            if (exact) picture.SavePng(half); else picture.SaveJpg(half, 0.96f);
            File.Move(half, $"{folder}/{n:D4}.{end}", true);
            GD.Print($"{n:D4} after {clock.Elapsed.TotalSeconds:F1} s");
        }
        eye = main.FilmWork.Show.Eye!.Value;
        GD.Print($"camera at {eye.Place} looks at {eye.Target}, fov {eye.Fov:F1}, sharp {eye.Sharp:F0}");
    }

    /// <summary>
    /// Something far away that is thinner than a point can give a point with a huge or broken number, and the glow makes a large white disc of it for one picture. Such
    /// a point gets the colour of those beside it before the glow comes. All others stay as they are.
    /// </summary>
    private static MeshInstance3D Whole() => new()
    {
        Mesh = new QuadMesh { Size = Vector2.One * 2 }, CustomAabb = new Aabb(Vector3.One * -1e5f, Vector3.One * 2e5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        MaterialOverride = new ShaderMaterial
        {
            RenderPriority = 127,
            Shader = new Shader
            {
                Code = """
                    shader_type spatial;
                    render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
                    uniform sampler2D screen : hint_screen_texture, filter_nearest, repeat_disable;
                    bool sound(vec3 c) { return min(c.r, min(c.g, c.b)) > -0.5 && max(c.r, max(c.g, c.b)) < 1000.0 && (floatBitsToUint(c.r + c.g + c.b) & 0x7f800000u) != 0x7f800000u; }
                    void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }
                    void fragment() {
                    	ivec2 at = ivec2(FRAGCOORD.xy), last = textureSize(screen, 0) - 1;
                    	if (sound(texelFetch(screen, at, 0).rgb)) discard;
                    	vec3 sum = vec3(0.0);
                    	float all = 0.0;
                    	for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) {
                    		vec3 c = texelFetch(screen, clamp(at + ivec2(x, y), ivec2(0), last), 0).rgb;
                    		if (sound(c)) { sum += c; all += 1.0; }
                    	}
                    	ALBEDO = sum / max(all, 1.0);
                    }
                    """, // no text
            },
        },
    };

    /// <summary>
    /// From here on smoke and spray fall as in every other run, so that a shot can be drawn in pieces and on several computers. The common dice of C# cannot
    /// be given a beginning, so its numbers are written into it: only on this thread, and only here.
    /// </summary>
    private static void SameLuck(ulong seed)
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        GD.Seed(seed);
        Random.Shared.Next(); // now this thread has its own
        object dice = Random.Shared.GetType().GetField("t_random", all)?.GetValue(null) ?? throw new InvalidOperationException("The dice of this .NET are made in another way."); // no text
        for (int n = 0; n < 4; n++) dice.GetType().GetField($"_s{n}", all)!.SetValue(dice, seed * 0x9E3779B97F4A7C15 + (ulong)n * 0xBF58476D1CE4E5B9 + 1);
    }

    private static Eye PlaceOf(float[] o) => new(new Vector3(o[0], o[1], o[2]), new Vector3(o[3], o[4], o[5]), o[6], 0);

    private static void Say(FilmWork work)
    {
        GD.Print($"worked out after {string.Join(", ", work.Times.Select(t => $"{t:F1}"))} s, of which {work.Takes:F1} s for playing the scenes again");
        GD.Print($"{GC.GetTotalMemory(true) / 1e6:F0} MB in use, of which {work.Stages.Sum(s => s.StateSize) / 1e6:F0} MB are the scenes and {work.Show.Timeline.Memory / 1e6:F0} MB the minutes of the replay");
        GD.Print($"{FilmPage.NameOf(work.Script!.Name)}: {work.Over:F1} s, music {work.Score!.Piece.File} from {work.Score.Entrance}, last blow at {work.LastBlow:F1}");
        for (int s = 0; s < work.Stages.Length; s++)
        {
            FilmStage stage = work.Stages[s];
            GD.Print($"{s,2} {stage.Begins,5:F1} +{stage.Lasts,4:F1} {stage.Scene.Kind}{(stage.Leaves ? " (leaves)" : "")} at {Look.Minutes(stage.Scene.Tick)}: {string.Join(", ", stage.Shots.Select(shot => $"{shot.Kind} {shot.Seconds:F1} s ({shot.Worth:F0})"))}");
        }
    }

    /// <summary>A replay that was made by another build of the same rules: for development that is enough.</summary>
    internal static (ReplayHead, Tape) Read(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        (_, ReplayHead? front) = ReplayFile.Front(new MemoryStream(file));
        (SaveTrouble trouble, ReplayHead? found, Tape? tape) = ReplayFile.Open(file, front?.Build ?? "");
        return tape != null ? (found!, tape) : throw new InvalidOperationException($"{path}: {trouble}");
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
