using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Takes the small picture of a save: a second camera draws the same world once, at the size of a stamp, so there are no
/// panels and no menu on it. The main thread never waits for the graphics card: the picture is fetched when it is ready.
/// </summary>
internal sealed partial class SavePicture : SubViewport
{
    public const int Wide = 384, High = 216;
    private const int MostBytes = 40_000, MostFrames = 40;
    private readonly Camera3D _camera = new();
    private readonly Compositor _bare = new(); // without what is done for a bright screen
    private Task<byte[]>? _work;

    public override void _Ready()
    {
        (Size, RenderTargetUpdateMode, GuiDisableInput) = (new Vector2I(Wide, High), UpdateMode.Disabled, true);
        AddChild(_camera);
    }

    /// <summary>A picture in the WebP format of what this camera sees now, or nothing when it cannot be had. Who asks while one is made gets the same.</summary>
    public Task<byte[]> Take(Camera3D from) => _work is { IsCompleted: false } ? _work : _work = Make(from);

    /// <summary>A picture is on its way, so the next frames have to be drawn: see SelfTest.</summary>
    public static bool AtWork { get; private set; }

    private async Task<byte[]> Make(Camera3D from)
    {
        if (DisplayServer.GetName() == "headless") return [];
        AtWork = true;
        try { return await Draw(from); }
        finally { AtWork = false; }
    }

    private async Task<byte[]> Draw(Camera3D from)
    {
        (_camera.GlobalTransform, _camera.Fov, _camera.Near, _camera.Far, _camera.Current) = (from.GlobalTransform, from.Fov, from.Near, from.Far, true);
        (_camera.Environment, _camera.Compositor) = (Hdr.PlainOf(from), _bare);
        // With the edges of the large picture, so that nothing has to be made ready for this one alone.
        (Msaa3D, ScreenSpaceAA) = (GetTree().Root.Msaa3D, GetTree().Root.ScreenSpaceAA);
        RenderTargetUpdateMode = UpdateMode.Once;
        for (int n = 0; n < 2; n++) if (!await Frame()) return [];
        Image? image = RenderingServer.GetRenderingDevice() is { } device ? await Fetch(device) : GetTexture().GetImage();
        return image == null || image.IsEmpty() ? [] : await Beside.Run(() => Pack(image));
    }

    private async Task<Image?> Fetch(RenderingDevice device)
    {
        var ready = new TaskCompletionSource<byte[]>();
        Rid picture = RenderingServer.TextureGetRdTexture(GetTexture().GetRid());
        if (!picture.IsValid || device.TextureGetDataAsync(picture, 0, Callable.From<byte[]>(bytes => ready.TrySetResult(bytes))) != Error.Ok) return null;
        for (int n = 0; n < MostFrames && !ready.Task.IsCompleted; n++) if (!await Frame()) return null;
        return ready.Task is { IsCompleted: true, Result: { Length: Wide * High * 4 } bytes } ? Image.CreateFromData(Wide, High, false, Image.Format.Rgba8, bytes) : null;
    }

    private async Task<bool> Frame()
    {
        if (!IsInsideTree()) return false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return IsInstanceValid(this) && IsInsideTree();
    }

    private static byte[] Pack(Image image)
    {
        using (image)
        {
            image.Convert(Image.Format.Rgb8);
            byte[] packed = image.SaveWebpToBuffer(true, 0.75f);
            return packed.Length <= MostBytes ? packed : image.SaveWebpToBuffer(true, 0.4f);
        }
    }

    /// <summary>The picture of a save, or nothing. The list shows it before anybody knows where a save comes from, and a small file can unpack to a picture of a gigabyte. So only those of the right size are opened.</summary>
    public static Texture2D? Read(byte[] packed)
    {
        if (packed.Length < 30 || !packed.AsSpan(8, 8).SequenceEqual("WEBPVP8 "u8) || (BitConverter.ToUInt16(packed, 26), BitConverter.ToUInt16(packed, 28)) != (Wide, High)) return null;
        using var image = new Image();
        return image.LoadWebpFromBuffer(packed) == Error.Ok ? Handed.Texture(image) : null;
    }
}
