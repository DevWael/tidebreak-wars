using Godot;

namespace TidebreakWars.Game;

public enum Quality { Low, Medium, High, Ultra }

/// <summary>
/// Turns the picture settings of the player into work for the graphics card. What a player chose stays: when a battle is too
/// slow it only loses a little that nobody misses, and gets it back. Where nobody ever chose anything, the game looks for the
/// right level by itself (see Easing), and changes it while nothing fights, because a change can hold up the picture.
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
    public static bool Holds { get; set { field = value; if (value) Video.GiveBack(); } }
    /// <summary>A battle goes on: a change that holds up the picture has to wait.</summary>
    public static bool Fights { get; set; }
    /// <summary>How many of the pixels of the window the 3D picture has, along each side. The panels are always sharp.</summary>
    public static float Scale { get; private set; } = 1;
    /// <summary>False leaves out the smoothing of edges. Development only.</summary>
    public static bool Smooth { get; set; } = true;
    /// <summary>The level went down by itself; the text tells the player.</summary>
    public static event Action<string>? Lowered;

    private const double Measure = 1.5;         // seconds
    // Pictures a second that a computer should reach where nobody chose anything. The owner calls 35 playable, and beauty counts too.
    private const double Aim = 40, Unplayable = 20; // below that a change in the middle of a battle is the smaller evil
    private const float Step = 0.85f;           // one step down in resolution
    private static float? _fixed;               // the scale from --scale, for every level
    private static readonly Setting[] _window = [Setting.Mode, Setting.WindowSize, Setting.Monitor];
    private static int[] _shown = [];           // the window as it was last set; the same for every scene
    private int _change;

    private readonly double[] _frames = new double[1000], _cards = new double[1000], _processors = new double[1000];
    private int _count, _slow, _waits;
    private Need? _due;                         // what a battle asked for, until it pauses or ends
    private static RenderingServer.ShadowQuality? _soft;
    private Strain? _strain;
    private static Viewport.Scaling3DModeEnum? _enlarges; // for tests
    private ulong _compiled;
    /// <summary>The other renderer of the engine, which draws solid and see-through things in one round: a trial, docs/speed.md.</summary>
    public static bool InOneRound { get; } = RenderingServer.GetCurrentRenderingMethod() == "mobile"; // no text
    /// <summary>A trial, off for everybody: --gather draws three quarters of the lines and gathers the rest from the pictures before. docs/speed.md</summary>
    private static readonly bool Gathers = OS.GetCmdlineUserArgs().Contains("--gather"); // no text
    private const float Fewer = 0.75f;
    private double _time, _waited, _rest = LoadingTime;
    private const double LoadingTime = 3; // the first seconds of a match are loading, not playing

    /// <summary>
    /// Development only: --quality=Medium shows that preset, --set=Water:0,Shadows:1 changes single settings,
    /// --enlarge=Fsr2 enlarges it in another way, --scale=0.3 draws a smaller 3D picture and --rough leaves out the smoothing of edges, which takes minutes
    /// without a graphics card.
    /// </summary>
    public static void ReadOptions(string[] options)
    {
        foreach (string option in options)
            if (option.StartsWith("--quality=")) Set(Enum.Parse<Quality>(option[10..]), _fixed);
            else if (option.StartsWith("--scale=")) _fixed = option[8..].ToFloat();
            else if (option.StartsWith("--enlarge=")) _enlarges = Enum.Parse<Viewport.Scaling3DModeEnum>(option[10..]);
            else if (option == "--rough") Smooth = false;
            else if (option.StartsWith("--set="))
                Also(option[6..]);
    }

    /// <summary>For development: other values than the preset has, as in Smoothing:2,Glow:0.</summary>
    internal static void Also(string values)
    {
        foreach (string[] pair in values.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(':'))) Video.Set(Enum.Parse<Setting>(pair[0]), int.Parse(pair[1]), save: false);
    }

    /// <summary>Uses a preset without remembering it. For measuring and tests.</summary>
    /// <param name="scale">Left out: the normal one for this level.</param>
    public static void Set(Quality level, float? scale = null)
    {
        _fixed = scale;
        Video.SetPreset((int)level, save: false);
    }

    public override void _EnterTree()
    {
        Video.Changed += Apply;
        GetViewport().SizeChanged += FitScreen;
        if (Adapts && DisplayServer.GetName() != "headless") _strain = new Strain(GetTree(), GetViewport()); // no text
        Video.GiveBack(); // of the battle before
        Apply();
    }

    public override void _ExitTree()
    {
        Video.Changed -= Apply;
        GetViewport().SizeChanged -= FitScreen;
        _strain?.Stop();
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
        // The renderer that draws everything in one round knows only Apple's.
        bool apple = RenderingServer.GetCurrentRenderingDriverName() == "metal"; // no text
        view.Scaling3DMode = !Video.Has(Setting.Upscaling) ? Viewport.Scaling3DModeEnum.Bilinear
            : apple ? Viewport.Scaling3DModeEnum.MetalfxSpatial : modern ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        if (Gathers && modern)
        {
            // It smooths the edges itself, over the last pictures.
            (view.Msaa3D, view.ScreenSpaceAA) = (Viewport.Msaa.Disabled, Viewport.ScreenSpaceAAEnum.Disabled);
            view.Scaling3DMode = apple ? Viewport.Scaling3DModeEnum.MetalfxTemporal : Viewport.Scaling3DModeEnum.Fsr2;
        }
        if (_enlarges is { } way) view.Scaling3DMode = way;
        Hdr.Apply(GetWindow());
        FitScreen();
        int shadows = Video.Get(Setting.Shadows);
        RenderingServer.DirectionalShadowAtlasSetSize(shadows switch { <= 1 => 2048, 4 => 8192, _ => 4096 }, true);
        // Even the same value throws away all finished programs of all 3D shaders, and the next picture waits until they are made again.
        RenderingServer.ShadowQuality soft = !Smooth || shadows < 3 ? RenderingServer.ShadowQuality.SoftVeryLow : shadows == 3 ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.SoftHigh;
        if (soft != _soft) RenderingServer.DirectionalSoftShadowFilterSetQuality(soft);
        _soft = soft;
        view.AnisotropicFilteringLevel = !Smooth ? Viewport.AnisotropicFiltering.Disabled : Video.Get(Setting.Filtering) switch
            { 0 => Viewport.AnisotropicFiltering.Anisotropy2X, 1 => Viewport.AnisotropicFiltering.Anisotropy4X, 2 => Viewport.AnisotropicFiltering.Anisotropy8X, _ => Viewport.AnisotropicFiltering.Anisotropy16X };
        bool fine = Video.Get(Setting.Shade) == 2;
        RenderingServer.EnvironmentSetSsaoQuality(fine ? RenderingServer.EnvironmentSsaoQuality.High : RenderingServer.EnvironmentSsaoQuality.Medium, !fine, 0.5f, 2, 50, 300);

        if (Engine.MaxFps != Video.FrameLimit) Engine.MaxFps = Video.FrameLimit;
        if (!Mathf.IsEqualApprox(GetWindow().ContentScaleFactor, Video.InterfaceScale)) GetWindow().ContentScaleFactor = Video.InterfaceScale;
        // Even the same value makes all pictures of the window anew, which holds up the battle.
        DisplayServer.VSyncMode waits = Video.Has(Setting.VSync) ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;
        if (DisplayServer.WindowGetVsyncMode() != waits) DisplayServer.WindowSetVsyncMode(waits);
        if (OwnsWindow) WindowPoints.Keep(); // for the next start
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
        _screen = Screen();
        float window = LinesOf(GetWindow().Size), shown = Pretended != null || OS.GetName() == "macOS" ? _screen.Scale / _screen.Sharpest : 1;
        Video.Room = Math.Min(window * shown, Video.Lines[^1]);
        Scale = Mathf.Clamp(_fixed is { } part ? Math.Min(part * shown, Video.Room / window) : Video.DrawnLines / window, 0.1f, 1);
        if (Gathers) Scale = Mathf.Max(0.1f, Scale * Fewer);
        Viewport view = GetViewport();
        if (!Mathf.IsEqualApprox(view.Scaling3DScale, Scale)) view.Scaling3DScale = Scale;
    }

    // A window that goes over to another screen can keep its size in points: then nobody says that anything has changed, and the picture would stay as sharp, or as
    // coarse, as the screen before wanted it. So the game looks for itself, twice a second.
    private (int Number, float Scale, float Sharpest) _screen;
    internal static (int, float, float)? Pretended; // a screen for the tests, which have only one
    private double _looked;
    private (int, float, float) Screen() => Pretended ?? (GetWindow().CurrentScreen, DisplayServer.ScreenGetScale(), DisplayServer.ScreenGetMaxScale());

    public override void _Notification(int what) { if (what == NotificationWMDpiChange && IsInsideTree()) FitScreen(); }

    public override void _Process(double delta)
    {
        Easing.Follow((float)delta);
        if ((_looked += delta) > 0.5) { _looked = 0; if (Screen() != _screen) FitScreen(); }
        if (!Adapts || !Video.Has(Setting.KeepSmooth)) return;
        if (!Holds && !Fights && _due is { } due) { _due = null; if (!Video.Picked) GoDown(due); return; }
        if (Holds || GetViewport().GetCamera3D() == null) { Rest(LoadingTime); _slow = 0; if (!Holds) Video.GiveBack(); return; } // choosing settings, or a menu without a battle
        if (!GetWindow().HasFocus()) { Rest(2); _slow = 0; return; } // the system slows a game down in the background
        if (_rest > 0) { _rest -= Math.Min(delta, 0.1); return; }
        if (_count == 0) _compiled = Compiled();
        _time += delta;
        (_cards[_count], _processors[_count]) = (_strain?.Card ?? 0, _strain?.Processor ?? 0);
        _waited += _strain?.Waited ?? 0;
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
        (float card, float processor) = (Middle(_cards), Middle(_processors));
        bool waits = _waited / _count > 2; // ms, for the rules: at 16x a slow tick holds up the pictures, and no setting helps
        Rest(compiles ? 1 : 0); // then this was no fair measurement
        if (compiles) return;
        FitScreen(); // the window may be on another screen now
        // A little too slow must happen twice in a row, so that one bad moment changes nothing. Far too slow is no moment.
        bool far = Math.Max(rate, middle) < 0.7 * wanted, late = counted > 0 && rate < wanted;
        (Slow who, float able, float ready) = Easing.Judge(late, (float)Turn(), (float)(1000 / rate), card, processor);
        _slow = late && !waits || who != 0 ? _slow + 1 : 0;
        if (_slow == 0 || _slow < 2 && !far) return;
        _slow = 0;
        // Late, but nobody is busy: it waits for the screen or another program. A plainer picture does not help there.
        if (who == Slow.Nothing) return;
        if (Video.Picked)
        {
            if (late) Video.LowerTo(Easing.Quieter(new Easing.Look(Video.Values, Video.DrawnLines)));
            return;
        }
        // When a computer waits for the screen, a picture that is a little late is shown only at the next turn. Then it looks
        // twice as slow as it is. Who was measured is known better.
        if (card <= 0 && Video.Has(Setting.VSync) && able > 0.45f) able = Math.Max(able, 0.75f);
        var need = new Need(able, ready, who, late);
        if (Fights && rate >= Unplayable) { if (_due is not { } known || need.Worse(known)) _due = need; return; }
        _due = null;
        GoDown(need);
        Rest(2); // the change itself takes a moment
    }

    private float Middle(double[] values)
    {
        Array.Sort(values, 0, _count);
        return (float)values[_count / 2];
    }

    /// <summary>ms for one picture, so that as many as it aims at are shown in a second, or as many as the screen or the player allows.</summary>
    private static double Turn()
    {
        float screen = DisplayServer.ScreenGetRefreshRate();
        double most = Math.Min(Aim, screen > 0 ? screen : 60);
        return 1000 / (Video.FrameLimit > 0 ? Math.Min(most, Video.FrameLimit) : most);
    }

    private void Rest(double seconds)
    {
        _rest = seconds;
        _time = _waited = _count = 0;
    }

    /// <summary>As many pictures a second as it aims at, but never more than the screen shows.</summary>
    private static double Wanted()
    {
        float screen = DisplayServer.ScreenGetRefreshRate();
        double wanted = Math.Min(Aim, 0.87 * (screen > 0 ? screen : 60));
        return Video.FrameLimit > 0 ? Math.Min(wanted, 0.87 * Video.FrameLimit) : wanted;
    }

    private static float Work(int level, float lines) => Easing.OfCard(new Easing.Look(Video.ValuesOf(level), lines));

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

    /// <summary>What a measurement says is too slow.</summary>
    /// <param name="Share">How much of its work the graphics card can do in time. Ready: the same of the processor.</param>
    private readonly record struct Need(float Share, float Ready, Slow Who, bool Late)
    {
        public bool Worse(Need other) => (Late, -Math.Min(Share, Ready)).CompareTo((other.Late, -Math.Min(other.Share, other.Ready))) > 0;
    }

    /// <summary>Takes something away from the one who is too slow. Before it is late only what nobody misses.</summary>
    private static void GoDown(Need need)
    {
        (float share, float ready, Slow who, bool late) = need;
        bool told = false;
        if (late && share < 0.7f && who.HasFlag(Slow.Card))
        {
            (int level, float fewer) = Easier(Video.Nearest, Video.DrawnLines, share);
            told = Video.LowerTo(level, fewer) == Video.Lowering.Settings;
        }
        else if (who.HasFlag(Slow.Card)) told = Take(false, share, late);
        if (who.HasFlag(Slow.Processor)) told |= Take(true, ready, late);
        if (!told) return;
        Lowered?.Invoke(Video.Preset is >= 0 and var now ? T($"Graphics lowered to {Video.NameOf(Video.Presets[now])}") : T("Graphics lowered"));
    }

    /// <summary>One or a few steps down. Tells whether one sees it.</summary>
    private static bool Take(bool processor, float share, bool late)
    {
        (Easing.Look look, Easing.Miss miss) = Easing.Lighter(new Easing.Look(Video.Values, Video.DrawnLines), Video.Wanted, share, processor, late ? Easing.Miss.Seen : Easing.Miss.Nobody);
        return Video.LowerTo(look) == Video.Lowering.Settings && miss == Easing.Miss.Seen;
    }

    /// <summary>What every change did before version 0.20, for the speed test: all programs of all 3D shaders are made again.</summary>
    internal static void ShadowsOnceMore() { if (_soft is { } soft) RenderingServer.DirectionalSoftShadowFilterSetQuality(soft); }

    /// <summary>How often the graphics card had to get a new program. It works slower until that is ready.</summary>
    public static ulong Compiled() => RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw)
        + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization) + RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh);
}
