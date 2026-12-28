using Godot;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Development only: the film of a replay without the menus. --match-film=FILE shows it, for example with --write-movie. With --strip=FOLDER it saves
/// pictures instead: --each=N of every shot (one is usual), the title and the end. --only=2,5 takes only these stages, --plan says only what it would be.
/// --shot=... saves every picture of one shot, for the film behind the first screen: see Whole.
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
            using Image picture = GetViewport().GetTexture().GetImage();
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
        film.SkipTo(stage.Begins + stage.Shots[..(int)wanted[1]].Sum(s => s.Seconds) + 0.05);
        do await Frame(); while (film.Stage != (int)wanted[0]);
        for (int n = 0; n < 10; n++) await Frame();
        film.Hold(stage.Shots[(int)wanted[1]].Longer(wanted[2], wanted[3]), wanted[4]);
        for (int n = 0; n < 12; n++) await Frame();
        RenderingServer.RenderLoopEnabled = true;
        int every = Math.Max(1, Option("every")?.ToInt() ?? 1);
        double ends = film.InShot + wanted[2]; // it has already moved for a moment, so that nothing jumps in the first picture
        for (int n = 0; film.InShot < ends - 0.001; n++)
        {
            // For a preview only the last ones before a picture are drawn: the smoothing over time needs them.
            RenderingServer.RenderLoopEnabled = every - n % every <= 7 || n % every == 0;
            if (!RenderingServer.RenderLoopEnabled) { await Frame(); continue; }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (n % every != 0) continue;
            using Image picture = GetViewport().GetTexture().GetImage();
            picture.SaveJpg($"{folder}/{n:D4}.jpg", 0.96f);
        }
    }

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
