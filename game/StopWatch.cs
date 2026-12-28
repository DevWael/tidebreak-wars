using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Writes down when the graphics card reaches a place in its work, so that the time falls into parts. The parts before the
/// first and after the last place are measured by Godot: see ViewportSetMeasureRenderTime.
/// </summary>
public sealed partial class StopWatch : CompositorEffect
{
    public static readonly EffectCallbackTypeEnum[] Places = [EffectCallbackTypeEnum.PreOpaque, EffectCallbackTypeEnum.PostOpaque, EffectCallbackTypeEnum.PreTransparent, EffectCallbackTypeEnum.PostTransparent];
    public static readonly string[] Parts = ["depth and normals", "shadows, ground and units", "sky", "water and effects", "glow, enlarging and panels"]; // no text
    private readonly string _name;

    public StopWatch() : this(0) { }
    public StopWatch(int place)
    {
        EffectCallbackType = Places[place];
        _name = $"place_{place}";
    }

    public override void _RenderCallback(int type, RenderData data) => RenderingServer.GetRenderingDevice().CaptureTimestamp(_name);

    /// <summary>The parts of the last picture that is finished, in ms, or nothing.</summary>
    public static double[]? Read(double[] into)
    {
        if (RenderingServer.GetRenderingDevice() is not { } card) return null;
        Array.Clear(into);
        int part = -1;
        ulong before = 0;
        uint count = card.GetCapturedTimestampsCount();
        for (uint n = 0; n < count; n++)
        {
            string name = card.GetCapturedTimestampName(n);
            bool begins = name.StartsWith("vp_begin_"), ends = name.StartsWith("vp_end_"), place = name.StartsWith("place_");
            if (!begins && !ends && !place) continue;
            ulong now = card.GetCapturedTimestampGpuTime(n);
            if (begins) part = 0;
            else if (part >= 0 && now >= before) into[ends ? into.Length - 1 : name[^1] - '0'] += (now - before) / 1e6;
            before = now;
            if (ends) return into;
        }
        return null;
    }
}
