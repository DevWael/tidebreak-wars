using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The borders of what the player knows are round because four looks into the picture of <see cref="Fog"/> are mixed. Ground and sea did that for each point of the screen. Now the graphics
/// card does it once when something has changed, and ground and sea look once. Where that is not possible (the simple renderer, or the program does not work) they look four times as before.
/// </summary>
public sealed class FogSmooth(ImageTexture known, int wide, int high)
{
    private static RenderingDevice? _card;
    private static Rid _shader, _pipeline, _sampler;
    private static bool _tried;
    private static readonly bool _never = OS.GetCmdlineUserArgs().Contains("--fog-each-point"); // to compare

    private readonly Texture2Drd _shown = new();
    private Rid _picture, _set, _from;
    private bool _gone;

    private static bool Make()
    {
        if (_tried) return _card != null;
        _tried = true;
        if (_never || RenderingServer.GetRenderingDevice() is not { } card) return false;
        using var file = GD.Load<RDShaderFile>("res://fog_smooth.glsl");
        _shader = card.ShaderCreateFromSpirV(file.GetSpirV());
        if (!_shader.IsValid) return false;
        _pipeline = card.ComputePipelineCreate(_shader);
        if (!_pipeline.IsValid) { card.FreeRid(_shader); return false; }
        _sampler = card.SamplerCreate(new RDSamplerState { MagFilter = RenderingDevice.SamplerFilter.Linear, MinFilter = RenderingDevice.SamplerFilter.Linear });
        _card = card;
        return true;
    }

    /// <summary>Call it when the picture of the fog has changed. The engine does it after the change and before the next picture.</summary>
    public void Renew() => RenderingServer.CallOnRenderThread(Callable.From(Draw));

    private void Draw()
    {
        if (_gone || !Make() || _card is not { } card) return;
        Rid from = RenderingServer.TextureGetRdTexture(known.GetRid());
        if (!from.IsValid) return;
        if (!_picture.IsValid)
        {
            _picture = card.TextureCreate(new RDTextureFormat
            {
                Format = RenderingDevice.DataFormat.R8G8B8A8Unorm, Width = (uint)wide * 2, Height = (uint)high * 2,
                UsageBits = RenderingDevice.TextureUsageBits.SamplingBit | RenderingDevice.TextureUsageBits.StorageBit,
            }, new RDTextureView());
            if (!_picture.IsValid) { _gone = true; return; }
        }
        if (from != _from || !card.UniformSetIsValid(_set))
        {
            var read = new RDUniform { UniformType = RenderingDevice.UniformType.SamplerWithTexture, Binding = 0 };
            read.AddId(_sampler);
            read.AddId(from);
            var write = new RDUniform { UniformType = RenderingDevice.UniformType.Image, Binding = 1 };
            write.AddId(_picture);
            (_set, _from) = (card.UniformSetCreate([read, write], _shader, 0), from);
        }
        long work = card.ComputeListBegin();
        card.ComputeListBindComputePipeline(work, _pipeline);
        card.ComputeListBindUniformSet(work, _set, 0);
        card.ComputeListDispatch(work, (uint)(wide * 2 + 7) / 8, (uint)(high * 2 + 7) / 8, 1);
        card.ComputeListEnd();
        if (_shown.TextureRdRid == _picture) return;
        _shown.TextureRdRid = _picture;
        Tell(true);
    }

    private void Tell(bool there)
    {
        RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_smooth"), there ? _shown : Fog.Paper);
        RenderingServer.GlobalShaderParameterSet(Telling.Name("fog_smooth_there"), there ? 1f : 0f);
    }

    /// <summary>The battle is over.</summary>
    /// <param name="shown">No newer battle has put its own in this place.</param>
    public void Leave(bool shown)
    {
        if (shown) Tell(false);
        RenderingServer.CallOnRenderThread(Callable.From(() =>
        {
            _gone = true;
            if (!_picture.IsValid || _card is not { } card) return;
            _shown.TextureRdRid = default;
            card.FreeRid(_picture); // what was made of it goes with it
            _picture = default;
        }));
    }

    /// <summary>The program ends.</summary>
    public static void LeaveCard() => RenderingServer.CallOnRenderThread(Callable.From(() =>
    {
        if (_card is not { } card) return;
        _card = null;
        foreach (Rid thing in (Rid[])[_sampler, _pipeline, _shader]) card.FreeRid(thing);
    }));
}
