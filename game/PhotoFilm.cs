using System.Text;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Takes the picture: a second camera draws the same world once more, as large as wanted and with nothing of the screen on it. The file goes
/// into the pictures folder of the system and is written beside the drawing.
/// </summary>
internal sealed partial class PhotoFilm : SubViewport
{
    private const int Largest = 8192; // points along a side: more is too much for many graphics cards
    private readonly Camera3D _camera = new();
    private readonly ColorRect _frame = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private bool _busy;
    private static Task _kept = Task.CompletedTask;

    /// <summary>A picture is being drawn.</summary>
    public bool Busy => _busy;
    /// <summary>All photos are on the disk. The game waits for it before it closes.</summary>
    public static Task Kept => _kept;

    /// <summary>For tests and pictures: a folder instead of that of the system.</summary>
    internal static string? Elsewhere { get; set; }
    /// <summary>A picture is on its way, so the next frames have to be drawn: see SelfTest.</summary>
    public static bool AtWork { get; private set; }

    public override void _Ready()
    {
        (Name, Size, RenderTargetUpdateMode, GuiDisableInput) = ("PhotoFilm", new Vector2I(16, 16), UpdateMode.Disabled, true); // no text
        AddChild(_camera);
        AddChild(_frame);
    }

    /// <summary>The picture as this camera sees it, or null.</summary>
    /// <param name="paint">Edges and bars.</param>
    /// <param name="plain">Without the look that is chosen.</param>
    public async Task<Image?> Take(Camera3D from, ShaderMaterial paint, Vector2I size, bool plain = false)
    {
        if (_busy || DisplayServer.GetName() == "headless") return null;
        (_busy, AtWork) = (true, true);
        try
        {
            float most = Math.Min(1, Largest / (float)Math.Max(size.X, size.Y));
            Size = new Vector2I((int)(size.X * most), (int)(size.Y * most));
            Viewport screen = GetTree().Root;
            UseHdr2D = screen.UseHdr2D; // the same numbers as on the screen, so that the frame has the same edges
            // Twice as many points smooth the edges by themselves.
            (Msaa3D, ScreenSpaceAA, AnisotropicFilteringLevel, Scaling3DScale) = (screen.Msaa3D, screen.ScreenSpaceAA, screen.AnisotropicFilteringLevel, 1);
            (_camera.GlobalTransform, _camera.Fov, _camera.Near, _camera.Far, _camera.Attributes, _camera.Current) = (from.GlobalTransform, from.Fov, from.Near, from.Far, from.Attributes, true);
            _camera.Environment = null;
            if (plain && from.GetWorld3D().Environment is { AdjustmentColorCorrection: not null } air) (_camera.Environment = (Godot.Environment)air.Duplicate()).AdjustmentColorCorrection = null;
            _frame.Size = Size;
            _frame.Material = paint;
            RenderTargetUpdateMode = UpdateMode.Always;
            for (int n = 0; n < 3; n++) if (!await Frame()) return null;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            if (!IsInstanceValid(this) || !IsInsideTree()) return null;
            Image image = Hdr.Plain(GetTexture().GetImage());
            return image.IsEmpty() ? null : image;
        }
        finally
        {
            (_busy, AtWork) = (false, false);
            if (IsInstanceValid(this)) (RenderTargetUpdateMode, Size) = (UpdateMode.Disabled, new Vector2I(16, 16)); // gives the memory back
        }
    }

    private async Task<bool> Frame()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return IsInstanceValid(this) && IsInsideTree();
    }

    /// <summary>The folder of the photos. It is made with the first one.</summary>
    public static string Folder
    {
        get
        {
            if (Elsewhere != null) return Elsewhere;
            string pictures = OS.GetSystemDir(OS.SystemDir.Pictures);
            return Path.Combine(pictures == "" ? ProjectSettings.GlobalizePath("user://") : pictures, "Tidebreak Wars"); // no text
        }
    }

    /// <summary>Writes a picture beside the drawing, one after the other, and gives its memory back.</summary>
    public static Task<string?> Keep(Image image, string folder, string map)
    {
        DateTime now = DateTime.Now;
        Task before = _kept;
        Task<string?> mine = Beside.Run(() => { before.Wait(); try { return Write(image, folder, map, now); } finally { image.Dispose(); } });
        _kept = mine.ContinueWith(_ => { }, TaskScheduler.Default);
        return mine;
    }

    /// <summary>Writes a picture as PNG. Never over another one.</summary>
    /// <returns>The file, or null when it cannot be written.</returns>
    public static string? Write(Image image, string folder, string map, DateTime now)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var name = new StringBuilder($"{map} {now:yyyy-MM-dd HH-mm-ss}"); // no text
            foreach (char bad in Path.GetInvalidFileNameChars()) name.Replace(bad, '-');
            string file = Path.Combine(folder, name + ".png");
            for (int n = 2; File.Exists(file); n++) file = Path.Combine(folder, $"{name} ({n}).png"); // no text
            image.Convert(Image.Format.Rgb8);
            string half = file + ".part";
            if (image.SavePng(half) != Error.Ok) { File.Delete(half); return null; }
            File.Move(half, file); // whoever looks into the folder never sees a half one
            return file;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException) { GD.PushWarning($"A photo could not be saved: {problem.Message}"); return null; }
    }
}
