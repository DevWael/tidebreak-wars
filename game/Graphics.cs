using Godot;

namespace TidebreakWars.Game;

public enum Quality { Low, Medium, High }

/// <summary>
/// How much work the graphics card gets. The player chooses a level and the game remembers it. If the computer cannot
/// keep up, the game goes down one step at a time and says so. It never goes up again by itself, so it cannot swing.
/// </summary>
public partial class Graphics : Node
{
    public static Quality Level { get; private set; } = Quality.High;
    /// <summary>Tests and pictures switch this off, so that they always show the same thing.</summary>
    public static bool Adapts { get; set; } = true;
    /// <summary>How many of the pixels of the window the 3D picture has, along each side. The panels are always sharp.</summary>
    public static float Scale { get; private set; } = 1;
    /// <summary>False leaves out the smoothing of edges. Development only.</summary>
    public static bool Smooth { get; set; } = true;
    public static event Action? Changed;
    /// <summary>The level went down by itself; the text tells the player.</summary>
    public static event Action<string>? Lowered;

    // From best to fastest. No step draws more pixels than the one before, so going down always helps.
    private static readonly (Quality Level, float Scale)[] Steps =
        [(Quality.High, 1), (Quality.High, 0.85f), (Quality.Medium, 0.85f), (Quality.Medium, 0.72f), (Quality.Low, 0.7f), (Quality.Low, 0.58f)];
    private const int MostPixels = 3840 * 2160; // a Mac set to "More Space" draws more than its screen can show
    private const double Measure = 2;           // seconds
    private static string _file = "user://graphics.cfg";
    private static bool _wentDown, _keep;
    private static float? _fixed; // the scale from --scale, for every level

    private readonly double[] _frames = new double[1000];
    private int _count, _slow;
    private double _time, _rest = 4; // the first seconds of a match are loading, not playing

    /// <summary>The level the player chose, now or in an earlier game.</summary>
    public static void Load(string? file = null)
    {
        _file = file ?? _file;
        using var settings = new ConfigFile();
        Quality chosen = Quality.High;
        if (settings.Load(_file) == Error.Ok && Enum.TryParse(settings.GetValue("graphics", "level", "").AsString(), out Quality saved) && Enum.IsDefined(saved)) chosen = saved;
        Set(chosen);
    }

    public static void Choose(Quality level)
    {
        // Setting it back up after the game went down means "leave it like this", at least until the next start.
        if (_wentDown && level > Level) _keep = true;
        using var settings = new ConfigFile();
        settings.SetValue("graphics", "level", level.ToString());
        settings.Save(_file);
        Set(level);
    }

    /// <summary>
    /// Development only: --quality=Medium shows that level, --scale=0.3 draws a smaller 3D picture and --rough leaves
    /// out the smoothing of edges, which takes minutes without a graphics card.
    /// </summary>
    public static void ReadOptions(string[] options)
    {
        foreach (string option in options)
            if (option.StartsWith("--quality=")) Set(Enum.Parse<Quality>(option[10..]));
            else if (option.StartsWith("--scale=")) Set(Level, _fixed = option[8..].ToFloat());
            else if (option == "--rough") Smooth = false;
    }

    /// <param name="scale">Left out: the normal one for this level.</param>
    public static void Set(Quality level, float? scale = null)
    {
        Level = level;
        Scale = scale ?? _fixed ?? Steps.First(s => s.Level == level).Scale;
        Changed?.Invoke();
    }

    public override void _EnterTree()
    {
        Changed += Apply;
        GetViewport().SizeChanged += FitScreen;
        Apply();
    }

    public override void _ExitTree()
    {
        Changed -= Apply;
        GetViewport().SizeChanged -= FitScreen;
    }

    private void Apply()
    {
        Viewport view = GetViewport();
        bool modern = RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
        view.Msaa3D = !Smooth ? Viewport.Msaa.Disabled : Level switch { Quality.High => Viewport.Msaa.Msaa4X, Quality.Medium => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        // Low has no true smoothing. This cheap one still hides most of the steps along edges.
        view.ScreenSpaceAA = Smooth && modern && Level == Quality.Low ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        // Both enlarge a smaller picture with sharp edges. Apple's own way only works on a Mac.
        view.Scaling3DMode = !modern ? Viewport.Scaling3DModeEnum.Bilinear : RenderingServer.GetCurrentRenderingDriverName() == "metal" ? Viewport.Scaling3DModeEnum.MetalfxSpatial : Viewport.Scaling3DModeEnum.Fsr;
        FitScreen();
        RenderingServer.DirectionalShadowAtlasSetSize(Level == Quality.Low ? 2048 : 4096, true);
        view.AnisotropicFilteringLevel = !Smooth ? Viewport.AnisotropicFiltering.Disabled : Level == Quality.Low ? Viewport.AnisotropicFiltering.Anisotropy2X : Viewport.AnisotropicFiltering.Anisotropy4X;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Level == Quality.High && Smooth ? RenderingServer.ShadowQuality.SoftMedium : RenderingServer.ShadowQuality.SoftVeryLow);
    }

    /// <summary>
    /// The window counts real pixels, also on a Retina screen. But when a Mac has a Retina and a normal screen, Godot
    /// draws twice as many pixels along each side as the normal screen has. Those are left out here.
    /// </summary>
    private void FitScreen()
    {
        Vector2I window = GetWindow().Size;
        float most = MathF.Sqrt(MostPixels / (float)Math.Max(1, window.X * window.Y));
        float shown = OS.GetName() == "macOS" ? DisplayServer.ScreenGetScale() / DisplayServer.ScreenGetMaxScale() : 1;
        float scale = Mathf.Clamp(Math.Min(Scale * shown, most), 0.1f, 1);
        Viewport view = GetViewport();
        if (!Mathf.IsEqualApprox(view.Scaling3DScale, scale)) view.Scaling3DScale = scale;
    }

    public override void _Process(double delta)
    {
        if (!Adapts || _keep) return;
        if (!GetWindow().HasFocus()) { Rest(2); _slow = 0; return; } // the system slows a game down in the background
        if (_rest > 0) { _rest -= Math.Min(delta, 0.1); return; }
        _time += delta;
        _frames[_count++] = delta;
        if (_time < Measure && _count < _frames.Length) return;

        // The slowest frames do not count: they come from loading or from another program.
        Array.Sort(_frames, 0, _count);
        int counted = _count - Math.Max(1, _count / 20);
        double sum = 0;
        for (int n = 0; n < counted; n++) sum += _frames[n];
        double rate = counted / Math.Max(sum, 0.001), wanted = Wanted();
        Rest(0);
        FitScreen(); // the window may be on another screen now
        // Slow twice in a row, so that one bad moment changes nothing.
        _slow = counted > 0 && rate < wanted ? _slow + 1 : 0;
        if (_slow < 2) return;
        _slow = 0;
        GoDown(rate < wanted / 2 ? 2 : 1);
        Rest(1.5); // the change itself takes a moment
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
        return Math.Min(58, 0.87 * (screen > 0 ? screen : 60));
    }

    private static void GoDown(int steps)
    {
        int now = Array.FindLastIndex(Steps, s => s.Level == Level && s.Scale >= Scale - 0.01f), next = Math.Min(now + steps, Steps.Length - 1);
        if (now < 0 || next == now) return;
        bool lower = Steps[next].Level < Level;
        _wentDown |= lower;
        Set(Steps[next].Level, Steps[next].Scale);
        if (lower) Lowered?.Invoke($"Graphics are now {Level}, to keep the game smooth. Press Esc to change them");
    }
}
