using Godot;

namespace TidebreakWars.Game;

public enum Quality { Low, Medium, High, Ultra }

/// <summary>
/// Turns the picture settings of the player into work for the graphics card. If the computer cannot keep up, it goes
/// down at once to what it can draw and says so. It never goes up again by itself, so it cannot swing.
/// </summary>
public partial class Graphics : Node
{
    /// <summary>The preset, or nothing when the player mixed their own.</summary>
    public static Quality? Level => Video.Preset < 0 ? null : (Quality)Video.Preset;
    /// <summary>Tests and pictures switch this off, so that they always show the same thing.</summary>
    public static bool Adapts { get; set; } = true;
    /// <summary>Tests and pictures choose their own window.</summary>
    public static bool OwnsWindow { get; set; } = true;
    /// <summary>True while the player is choosing settings: nothing changes by itself then.</summary>
    public static bool Holds { get; set; }
    /// <summary>How many of the pixels of the window the 3D picture has, along each side. The panels are always sharp.</summary>
    public static float Scale { get; private set; } = 1;
    /// <summary>False leaves out the smoothing of edges. Development only.</summary>
    public static bool Smooth { get; set; } = true;
    /// <summary>The level went down by itself; the text tells the player.</summary>
    public static event Action<string>? Lowered;

    private const double Measure = 1.5;         // seconds
    private const float Step = 0.85f;           // one step down in resolution
    private static bool _keep;
    private static float? _fixed;               // the scale from --scale, for every level
    private static readonly Setting[] _window = [Setting.Mode, Setting.WindowSize, Setting.Monitor];
    private static int[] _shown = [];           // the window as it was last set; the same for every scene
    private int _change;

    private readonly double[] _frames = new double[1000];
    private int _count, _slow, _waits;
    private ulong _compiled;
    private double _time, _rest = LoadingTime;
    private const double LoadingTime = 3; // the first seconds of a match are loading, not playing

    /// <summary>
    /// Development only: --quality=Medium shows that preset, --set=Water:0,Shadows:1 changes single settings,
    /// --scale=0.3 draws a smaller 3D picture and --rough leaves out the smoothing of edges, which takes minutes
    /// without a graphics card.
    /// </summary>
    public static void ReadOptions(string[] options)
    {
        foreach (string option in options)
            if (option.StartsWith("--quality=")) Set(Enum.Parse<Quality>(option[10..]), _fixed);
            else if (option.StartsWith("--scale=")) _fixed = option[8..].ToFloat();
            else if (option == "--rough") Smooth = false;
            else if (option.StartsWith("--set="))
                foreach (string[] pair in option[6..].Split(',').Select(p => p.Split(':'))) Video.Set(Enum.Parse<Setting>(pair[0]), int.Parse(pair[1]), save: false);
    }

    /// <summary>Uses a preset without remembering it. For measuring and tests.</summary>
    /// <param name="scale">Left out: the normal one for this level.</param>
    public static void Set(Quality level, float? scale = null)
    {
        _fixed = scale;
        Video.SetPreset((int)level, save: false);
    }

    // Setting it back up after the game went down means "leave it like this", at least until the next start.
    private static void Listen(Setting? setting, bool wasLowered)
    {
        if (setting == Setting.KeepSmooth) _keep = false; else _keep |= wasLowered;
    }

    public override void _EnterTree()
    {
        Video.Changed += Apply;
        Video.Chose += Listen;
        GetViewport().SizeChanged += FitScreen;
        Apply();
    }

    public override void _ExitTree()
    {
        Video.Changed -= Apply;
        Video.Chose -= Listen;
        GetViewport().SizeChanged -= FitScreen;
    }

    private void Apply()
    {
        Rest(3); // the change itself takes a moment
        Viewport view = GetViewport();
        bool modern = RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
        int edges = Smooth ? Video.Get(Setting.Smoothing) : 0;
        view.Msaa3D = edges switch { 2 => Viewport.Msaa.Msaa2X, 3 => Viewport.Msaa.Msaa4X, 4 => Viewport.Msaa.Msaa8X, _ => Viewport.Msaa.Disabled };
        view.ScreenSpaceAA = edges == 1 && modern ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        // Both enlarge a smaller picture with sharp edges. Apple's own way only works on a Mac.
        view.Scaling3DMode = !modern || !Video.Has(Setting.Upscaling) ? Viewport.Scaling3DModeEnum.Bilinear
            : RenderingServer.GetCurrentRenderingDriverName() == "metal" ? Viewport.Scaling3DModeEnum.MetalfxSpatial : Viewport.Scaling3DModeEnum.Fsr;
        FitScreen();
        int shadows = Video.Get(Setting.Shadows);
        RenderingServer.DirectionalShadowAtlasSetSize(shadows switch { <= 1 => 2048, 4 => 8192, _ => 4096 }, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(!Smooth || shadows < 3 ? RenderingServer.ShadowQuality.SoftVeryLow
            : shadows == 3 ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.SoftHigh);
        view.AnisotropicFilteringLevel = !Smooth ? Viewport.AnisotropicFiltering.Disabled : Video.Get(Setting.Filtering) switch
            { 0 => Viewport.AnisotropicFiltering.Anisotropy2X, 1 => Viewport.AnisotropicFiltering.Anisotropy4X, 2 => Viewport.AnisotropicFiltering.Anisotropy8X, _ => Viewport.AnisotropicFiltering.Anisotropy16X };
        bool fine = Video.Get(Setting.Shade) == 2;
        RenderingServer.EnvironmentSetSsaoQuality(fine ? RenderingServer.EnvironmentSsaoQuality.High : RenderingServer.EnvironmentSsaoQuality.Medium, !fine, 0.5f, 2, 50, 300);

        Engine.MaxFps = Video.FrameLimit;
        GetWindow().ContentScaleFactor = Video.InterfaceScale;
        DisplayServer.WindowSetVsyncMode(Video.Has(Setting.VSync) ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        // Only when one of these changed: otherwise a window the player moved or resized would jump back.
        int[] wanted = [.. _window.Select(Video.Get)];
        if (!OwnsWindow || wanted.SequenceEqual(_shown)) return;
        _shown = wanted;
        SetWindow();
    }

    private async void SetWindow()
    {
        int change = ++_change;
        Window window = GetWindow();
        Window.ModeEnum mode = Video.Get(Setting.Mode) switch { 0 => Window.ModeEnum.Fullscreen, 1 => Window.ModeEnum.Maximized, _ => Window.ModeEnum.Windowed };
        int screen = Math.Min(Video.Get(Setting.Monitor), DisplayServer.GetScreenCount() - 1);
        bool moves = DisplayServer.GetScreenCount() > 1 && window.CurrentScreen != screen;
        if (window.Mode == Window.ModeEnum.Fullscreen && (moves || mode != Window.ModeEnum.Fullscreen))
        {
            window.Mode = Window.ModeEnum.Windowed;
            // A Mac shows an animation while it leaves full screen, and puts the old window back at its end.
            if (OS.GetName() == "macOS") await ToSignal(GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree() || change != _change) return; // a newer choice does the rest
        }
        if (moves)
        {
            window.Mode = Window.ModeEnum.Windowed;
            window.CurrentScreen = screen;
        }
        if (window.Mode != mode) window.Mode = mode;
        if (mode != Window.ModeEnum.Windowed) return;
        // Leave room for the title bar, or nobody could move the window.
        Rect2I room = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        Vector2I border = (window.GetSizeWithDecorations() - window.Size).Max(Vector2I.Zero);
        window.Size = Video.WindowSize.Min(room.Size - border);
        window.Position = room.Position + (room.Size - window.Size - border) / 2 + new Vector2I(border.X / 2, border.Y);
    }

    /// <summary>How many lines a window has, if it were 16 wide and 9 high with as many points.</summary>
    public static float LinesOf(Vector2I window) => MathF.Sqrt(Math.Max(1, window.X * (float)window.Y) * 9 / 16);

    /// <summary>
    /// The window counts real pixels, also on a Retina screen. But when a Mac has a Retina and a normal screen, Godot
    /// draws twice as many pixels along each side as the normal screen has. Those are left out here. A Mac set to "More
    /// Space" draws more than its screen can show, too, so there is a most for every window: see Video.Lines.
    /// </summary>
    private void FitScreen()
    {
        float window = LinesOf(GetWindow().Size), shown = OS.GetName() == "macOS" ? DisplayServer.ScreenGetScale() / DisplayServer.ScreenGetMaxScale() : 1;
        Video.Room = Math.Min(window * shown, Video.Lines[^1]);
        Scale = Mathf.Clamp(_fixed is { } part ? Math.Min(part * shown, Video.Room / window) : Video.DrawnLines / window, 0.1f, 1);
        Viewport view = GetViewport();
        if (!Mathf.IsEqualApprox(view.Scaling3DScale, Scale)) view.Scaling3DScale = Scale;
    }

    public override void _Process(double delta)
    {
        if (!Adapts || _keep || !Video.Has(Setting.KeepSmooth)) return;
        if (Holds || GetViewport().GetCamera3D() == null) { Rest(LoadingTime); _slow = 0; return; } // choosing settings, or a menu without a battle
        if (!GetWindow().HasFocus()) { Rest(2); _slow = 0; return; } // the system slows a game down in the background
        if (_rest > 0) { _rest -= Math.Min(delta, 0.1); return; }
        if (_count == 0) _compiled = Compiled();
        _time += delta;
        _frames[_count++] = delta;
        if (_time < Measure && _count < _frames.Length) return;

        // The slowest frames do not count: they come from loading or from another program.
        Array.Sort(_frames, 0, _count);
        int counted = _count - Math.Max(1, _count / 20);
        double sum = 0, middle = 1 / Math.Max(_frames[_count / 2], 0.0001);
        for (int n = 0; n < counted; n++) sum += _frames[n];
        double rate = counted / Math.Max(sum, 0.001), wanted = Wanted();
        bool compiles = _compiled != Compiled() && _waits < 4;
        _waits = compiles ? _waits + 1 : 0;
        Rest(compiles ? 1 : 0); // then this was no fair measurement
        if (compiles) return;
        FitScreen(); // the window may be on another screen now
        // A little too slow must happen twice in a row, so that one bad moment changes nothing. Far too slow is no moment.
        bool far = Math.Max(rate, middle) < 0.7 * wanted;
        _slow = counted > 0 && rate < wanted ? _slow + 1 : 0;
        if (_slow == 0 || _slow < 2 && !far) return;
        _slow = 0;
        double share = rate / wanted;
        // When a computer waits for the screen, a picture that is a little late is shown only at the next turn. Then it looks
        // twice as slow as it is.
        if (Video.Has(Setting.VSync) && share > 0.45) share = Math.Max(share, 0.75);
        GoDown((float)share);
        Rest(2); // the change itself takes a moment
    }

    private void Rest(double seconds)
    {
        _rest = seconds;
        _time = _count = 0;
    }

    /// <summary>58 frames a second, but never more than the screen shows: at 60 Hz the game cannot be faster than 60.</summary>
    private static double Wanted()
    {
        float screen = DisplayServer.ScreenGetRefreshRate();
        double wanted = Math.Min(58, 0.87 * (screen > 0 ? screen : 60));
        return Video.FrameLimit > 0 ? Math.Min(wanted, 0.87 * Video.FrameLimit) : wanted;
    }

    // How long an Apple M1 Pro works at a picture in version 0.13, in ms: always, and for each million points at each preset. What
    // counts here is only how they relate, which should be similar elsewhere. See docs/speed.md.
    private const float Always = 6.5f;
    // High took 9.5 with contact shading, which it does not have any more: 7.5 is an estimate until the next report.
    private static readonly float[] ForPoints = [4.2f, 7, 7.5f, 13];
    private static float Work(int level, float lines) => Always + ForPoints[level] * lines * lines * 16 / 9 / 1e6f;

    /// <summary>The best picture that a computer can draw in time: this preset or a lower one, with fewer lines.</summary>
    /// <param name="share">How fast it is now, as a part of what is wanted.</param>
    public static (int Level, float Lines) Easier(int level, float lines, float share)
    {
        float goal = Work(level, lines) * share * 0.95f;
        for (int next = level; next >= 0; next--)
        {
            // A preset with far fewer points than it is made for looks worse than the one below it.
            float most = next == level ? lines * Step : Math.Min(lines, Video.LinesOf(next)), least = next > 0 ? 0.72f * Video.LinesOf(next) : Video.FewestLines;
            for (float fewer = most; fewer >= least - 1; fewer *= Step) if (Work(next, fewer) <= goal) return (next, fewer);
        }
        return (0, Math.Min(lines, Video.FewestLines));
    }

    private static void GoDown(float share)
    {
        (int level, float fewer) = Easier(Video.Nearest, Video.DrawnLines, share);
        if (Video.LowerTo(level, fewer) != Video.Lowering.Settings) return;
        Lowered?.Invoke($"{(Level is { } now ? $"Graphics are now {now}" : "Some graphics settings are now lower")}, to keep the game smooth. Press Esc and open Settings to change them");
    }

    /// <summary>How often the graphics card had to get a new program. It works slower until that is ready.</summary>
    public static ulong Compiled() => RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw)
        + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh);
}
