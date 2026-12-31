using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// A Mac with a very large screen has more points than anybody sees: 6720 x 3780 are 25 million, and the panels, the enlarging and
/// the system paint all of them in every picture. There the game asks for half of them along each side, and the system makes the
/// window large. Godot decides this when the program begins and never again (allow_hidpi), so it stands in a file that is read
/// before the window opens, and the first start on such a screen begins once more by itself. See docs/speed.md.
/// </summary>
public static class WindowPoints
{
    private const string Allowed = "display/window/dpi/allow_hidpi", File = "user://window.cfg"; // named in project.godot too
    private const double Most = 3840 * 2160 * 1.05; // a screen with more than this is a very large one

    /// <summary>Every point of the screen is drawn.</summary>
    public static bool All => ProjectSettings.GetSetting(Allowed, true).AsBool();
    // Development only, for tools/begin-again.sh: TIDEBREAK_SCREEN=6720x3780 is a Mac with this screen.
    private static readonly Vector2I? MadeUp = OS.GetEnvironment("TIDEBREAK_SCREEN").Split('x') is [var wide, var high] ? new Vector2I(wide.ToInt(), high.ToInt()) : null;
    internal static bool OnMac => OS.GetName() == "macOS" || MadeUp != null;
    private static float Scale => MadeUp != null ? All ? 2 : 1 : DisplayServer.ScreenGetMaxScale();

    /// <summary>This screen has so many points that it matters. The settings show the switch only then.</summary>
    public static bool Matters => (OnMac || Keys.IsMac) && (!OnMac || Fewer(Screen(), Scale, All, false));

    /// <summary>Whether half of the points along each side are enough.</summary>
    /// <param name="screen">Its size as the engine tells it: real points, or half of them when it draws half.</param>
    /// <param name="scale">Real points for each point of the desktop. When the engine draws half of them it does not know, and it is 2 on every Mac that has such a screen.</param>
    public static bool Fewer(Vector2I screen, float scale, bool all, bool wantsAll)
    {
        if (all && scale < 1.5f) return false; // no point of the desktop has more than one: nothing to leave out
        double points = screen.X * (double)screen.Y * (all ? 1 : 4);
        return !wantsAll && points > Most;
    }

    /// <summary>The speed test tries other numbers and decides at its end.</summary>
    public static bool Rests { get; set; }

    private static Vector2I Screen() => MadeUp is { } size ? All ? size : size / 2 : DisplayServer.ScreenGetSize(Math.Clamp(Video.Get(Setting.Monitor), 0, Math.Max(0, DisplayServer.GetScreenCount() - 1)));

    /// <summary>Writes down how the next start draws. True: it is something else than what the file said, and than this start does.</summary>
    public static bool Keep()
    {
        if (Rests || !OnMac || DisplayServer.GetName() == "headless") return false;
        bool all = !Fewer(Screen(), Scale, All, Video.Has(Setting.SharpText));
        return Write(File, all) && all != All;
    }

    /// <summary>False: it is there already, or it cannot be written. So a start that changes nothing can never begin itself again and again.</summary>
    internal static bool Write(string path, bool all)
    {
        using var file = new ConfigFile();
        if (file.LoadWhole(path) ? file.GetValue("display", "window/dpi/allow_hidpi", true).AsBool() == all : all) return false;
        file.SetValue("display", "window/dpi/allow_hidpi", all);
        return file.SaveWhole(path);
    }

    private const string Pictures = "rendering_device/vsync/frame_queue_size";

    /// <summary>How many pictures may be on their way to the screen from the next start on. 2 is what the engine does by itself.</summary>
    public static bool Queue(int count)
    {
        using var file = new ConfigFile();
        if (!file.LoadWhole(File) && count == 2) return true;
        if (count == 2) { if (!file.HasSectionKey("rendering", Pictures)) return true; file.EraseSectionKey("rendering", Pictures); }
        else file.SetValue("rendering", Pictures, count);
        return file.SaveWhole(File);
    }

    /// <summary>For the speed test: the next start draws like this.</summary>
    public static bool Begin(bool all, int pictures)
    {
        if (!Queue(pictures)) return false;
        Write(File, all);
        using var file = new ConfigFile();
        file.LoadWhole(File);
        return file.GetValue("display", "window/dpi/allow_hidpi", true).AsBool() == all && file.GetValue("rendering", Pictures, 2).AsInt32() == pictures;
    }

    /// <summary>Ends the program and begins it again when it has to draw another number of points.</summary>
    public static bool BeginAgain(SceneTree tree)
    {
        if (!Keep())
        {
            if (MadeUp != null) GD.Print(All ? "GAME WITH ALL POINTS" : "GAME WITH FEWER POINTS"); // no text
            return false;
        }
        Again(tree);
        return true;
    }

    /// <summary>Ends the program and begins the same game once more, with what it was started with.</summary>
    /// <param name="clean">Without the arguments of the game: the speed test keeps in a file what it needs.</param>
    internal static void Again(SceneTree tree, bool clean = false)
    {
        // The engine has used up the word for its other renderer, and both ways to draw that are tried have to stay what they are: docs/speed.md.
        string[] engine = OS.GetCmdlineArgs(), own = OS.GetCmdlineUserArgs();
        if (RenderingServer.GetCurrentRenderingMethod() == "mobile" && !engine.Contains("--rendering-method")) engine = ["--rendering-method", "mobile", .. engine];
        string[] with = Same(OS.HasFeature("editor") ? ProjectSettings.GlobalizePath("res://") : null, engine, clean ? [.. own.Where(a => a == "--gather")] : own); // no text
        if (MadeUp != null) GD.Print($"BEGINS AGAIN: {string.Join(' ', with)}"); // no text
        OS.SetRestartOnExit(true, with);
        Beside.Quit(tree);
    }

    /// <summary>
    /// The arguments for the same game. From a checkout the folder has to be told, and first: without it the engine shows its list of
    /// projects. An exported game knows its own. What the engine has used itself, such as --resolution, nobody can tell any more.
    /// </summary>
    internal static string[] Same(string? folder, string[] engine, string[] own)
    {
        var with = new List<string>();
        if (folder != null) with.AddRange(["--path", folder]);
        for (int n = 0; n < engine.Length; n++) if (engine[n] == "--path") n++; else with.Add(engine[n]);
        if (own.Length > 0) with.AddRange(["++", .. own]);
        return [.. with];
    }
}
