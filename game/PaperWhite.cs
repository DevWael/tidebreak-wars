using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// White paint and light sand in the sun are bright, but they are no lamps. With HDR they would shine like the fire, so this small step before the curve lets them end at the
/// white of the panels: paper_white.glsl. It works only while the screen has room above white.
/// </summary>
public sealed partial class PaperWhite : CompositorEffect
{
    private static RenderingDevice? _card;
    private static Rid _shader, _pipeline;
    private readonly byte[] _given = new byte[16];
    private Rid _picture, _set;
    private float _exposure = 1, _limit = 1;

    public PaperWhite()
    {
        (EffectCallbackType, AccessResolvedColor, Enabled) = (EffectCallbackTypeEnum.PostTransparent, true, false);
        RenderingServer.CallOnRenderThread(Callable.From(Prepare));
    }

    /// <summary>How dark it is, 0 to 1. White and mint paint in the full sun has up to 3.2 times the light of white, and fire, whose heart gets more with HDR, 5 and more. At night no paint has much, but windows and lamps are weaker too.</summary>
    public static float Dark { get; set; }

    /// <param name="limit">See Hdr.LimitOf.</param>
    public void Set(bool works, float exposure, float limit) => (_exposure, _limit, Enabled) = (exposure, limit, works);

    // Once for the whole game, and before it is needed.
    private static void Prepare()
    {
        if (_card != null || RenderingServer.GetRenderingDevice() is not { } card) return;
        using var file = GD.Load<RDShaderFile>("res://paper_white.glsl");
        _shader = card.ShaderCreateFromSpirV(file.GetSpirV());
        if (!_shader.IsValid) return;
        _pipeline = card.ComputePipelineCreate(_shader);
        _card = card;
    }

    public override void _RenderCallback(int type, RenderData data)
    {
        if (_card is not { } card || data.GetRenderSceneBuffers() is not RenderSceneBuffersRD buffers) return;
        Vector2I size = buffers.GetInternalSize();
        if (size.X == 0 || size.Y == 0) return;
        Rid picture = buffers.GetColorLayer(0, false); // the one without "false" gives the picture before its edges are smoothed
        if (picture != _picture || !card.UniformSetIsValid(_set))
        {
            using var place = new RDUniform { UniformType = RenderingDevice.UniformType.Image, Binding = 0 };
            place.AddId(picture);
            (_picture, _set) = (picture, card.UniformSetCreate([place], _shader, 0)); // it goes with the picture
        }
        BitConverter.TryWriteBytes(_given, _exposure);
        BitConverter.TryWriteBytes(_given.AsSpan(4), _limit);
        BitConverter.TryWriteBytes(_given.AsSpan(8), Mathf.Lerp(3.2f, 1.3f, Dark));
        long list = card.ComputeListBegin();
        card.ComputeListBindComputePipeline(list, _pipeline);
        card.ComputeListBindUniformSet(list, _set, 0);
        card.ComputeListSetPushConstant(list, _given, 16);
        card.ComputeListDispatch(list, (uint)(size.X + 7) / 8, (uint)(size.Y + 7) / 8, 1);
        card.ComputeListEnd();
    }
}
