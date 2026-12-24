using Godot;

namespace TidebreakWars.Game;

public enum Quality { Low, Medium, High }

/// <summary>
/// How much work the graphics card gets. The game starts at High. If it cannot keep up it first draws the battle
/// at a lower resolution and then drops a level, so a weak computer still plays smoothly.
/// </summary>
public partial class Graphics : Node
{
    public static Quality Level { get; private set; } = Quality.High;
    /// <summary>Tests and pictures switch this off, so that they always show the same thing.</summary>
    public static bool Adapts { get; set; } = true;
    public static float Scale { get; private set; } = 1;
    /// <summary>Development only: smoothing edges takes minutes without a graphics card.</summary>
    public static bool Smooth { get; set; } = true;
    public static event Action? Changed;

    private const double Wanted = 52; // frames a second
    private double _time;
    private int _frames, _slow;

    public static void Set(Quality level, float scale = 1)
    {
        Level = level;
        Scale = scale;
        Changed?.Invoke();
    }

    public override void _EnterTree()
    {
        Changed += Apply;
        Apply();
    }

    public override void _ExitTree() => Changed -= Apply;

    private void Apply()
    {
        Viewport view = GetViewport();
        view.Msaa3D = !Smooth ? Viewport.Msaa.Disabled : Level switch { Quality.High => Viewport.Msaa.Msaa4X, Quality.Medium => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled };
        view.Scaling3DScale = Scale * Level switch { Quality.High => 1, Quality.Medium => 0.85f, _ => 0.7f };
        RenderingServer.DirectionalShadowAtlasSetSize(Level == Quality.Low ? 2048 : 4096, true);
        view.AnisotropicFilteringLevel = !Smooth ? Viewport.AnisotropicFiltering.Disabled : Level == Quality.Low ? Viewport.AnisotropicFiltering.Anisotropy2X : Viewport.AnisotropicFiltering.Anisotropy4X;
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Level == Quality.High && Smooth ? RenderingServer.ShadowQuality.SoftMedium : RenderingServer.ShadowQuality.SoftVeryLow);
    }

    public override void _Process(double delta)
    {
        if (!Adapts || !GetWindow().HasFocus()) { _time = _frames = 0; return; }
        _time += delta;
        _frames++;
        if (_time < 2) return;
        double rate = _frames / _time;
        _time = _frames = 0;
        // Two slow measurements in a row, so that one hiccup changes nothing.
        _slow = rate < Wanted ? _slow + 1 : 0;
        if (_slow < 2) return;
        _slow = 0;
        if (Scale > 0.75f) Set(Level, Scale - 0.15f);
        else if (Level > Quality.Low) Set(Level - 1);
    }
}
