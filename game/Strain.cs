using System.Diagnostics;
using Godot;

namespace TidebreakWars.Game;

/// <summary>How long the game itself works at a picture before the drawing begins, and with what the engine adds, how busy the processor and the graphics card are.</summary>
public sealed class Strain
{
    private readonly Rid _view;
    private readonly SceneTree _tree;
    private ulong _began = Time.GetTicksUsec();

    /// <summary>ms of the last picture.</summary>
    public double Scripts { get; private set; }
    /// <summary>When the picture that is being made began, in microseconds.</summary>
    public ulong Began => _began;
    /// <summary>ms of the engine for getting ready what has changed.</summary>
    public static double Setup => RenderingServer.GetFrameSetupTimeCpu();
    /// <summary>ms of the engine for the drawing, and of the graphics card. They are those of some pictures ago.</summary>
    public double Drawing => RenderingServer.ViewportGetMeasuredRenderTimeCpu(_view);
    public double Card => RenderingServer.ViewportGetMeasuredRenderTimeGpu(_view);
    public double Processor => Math.Max(0, Scripts - Waited) + Setup + Drawing;
    /// <summary>ms that the last picture waited for the rules, at a high speed of the game. No setting of the picture helps there.</summary>
    public double Waited { get; private set; }

    private static long _waits; // ticks of the clock
    /// <summary>Waits for a tick of the rules, and notes for how long.</summary>
    public static bool Wait(Task step, TimeSpan most)
    {
        long from = Stopwatch.GetTimestamp();
        bool done = step.Wait(most);
        _waits += Stopwatch.GetTimestamp() - from;
        return done;
    }

    public Strain(SceneTree tree, Viewport view)
    {
        (_tree, _view) = (tree, view.GetViewportRid());
        RenderingServer.ViewportSetMeasureRenderTime(_view, true); // two marks in the work of the graphics card, no more
        _tree.ProcessFrame += Begin;
        RenderingServer.FramePreDraw += End;
    }

    public void Stop()
    {
        _tree.ProcessFrame -= Begin;
        RenderingServer.FramePreDraw -= End;
        RenderingServer.ViewportSetMeasureRenderTime(_view, false);
    }

    private void Begin() => (_began, _waits) = (Time.GetTicksUsec(), 0);
    private void End() => (Scripts, Waited) = ((Time.GetTicksUsec() - _began) / 1000.0, _waits * 1000.0 / Stopwatch.Frequency);
}
