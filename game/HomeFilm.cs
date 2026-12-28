using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The film behind the first screen: quiet pictures of the game, made by the director of the films of matches and kept as a video. See
/// tools/home_film.sh and docs/film.md. Its first picture is there at once, so nobody waits for it. It rests while another window is in front.
/// </summary>
public sealed partial class HomeFilm : Control
{
    private const string Film = "res://assets/film/home.ogv", First = "res://assets/film/home.webp";
    private static double _at; // it goes on where it was when the player comes back
    private readonly VideoStreamPlayer _player = new() { Expand = true, Loop = true, VolumeDb = -80, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Texture2D _first = GD.Load<Texture2D>(First);
    private double _shown;

    public static bool IsThere => ResourceLoader.Exists(First) && ResourceLoader.Exists(Film);

    public override void _Ready()
    {
        (MouseFilter, ClipContents) = (MouseFilterEnum.Ignore, true);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_player);
        _player.Modulate = new Color(1, 1, 1, 0);
        Resized += Fit;
        Fit();
        if (Graphics.Level == Quality.Low || DisplayServer.GetName() == "headless") return; // the first picture is enough
        _player.Stream = GD.Load<VideoStream>(Film);
        _player.Play();
        if (_at > 1) _player.StreamPosition = _at;
    }

    public override void _ExitTree() => _at = _player.IsPlaying() ? _player.StreamPosition : 0;

    // It fills the screen. The menu of Arabic stands at the right, so there the picture is the other way round.
    private void Fit()
    {
        float scale = Math.Max(Size.X / 16, Size.Y / 9);
        _player.Size = new Vector2(16, 9) * scale;
        _player.Position = (Size - _player.Size) / 2 + (Language.Rtl ? new Vector2(_player.Size.X, 0) : Vector2.Zero);
        _player.Scale = new Vector2(Language.Rtl ? -1 : 1, 1);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!_player.IsPlaying() || _shown >= 1 || _player.StreamPosition <= 0) return;
        _shown = Math.Min(1, _shown + delta * 2);
        _player.Modulate = new Color(1, 1, 1, (float)_shown);
    }

    public override void _Draw()
    {
        if (Language.Rtl) DrawSetTransformMatrix(new Transform2D(-1, 0, 0, 1, Size.X, 0));
        float scale = Math.Max(Size.X / 16, Size.Y / 9);
        Vector2 size = new Vector2(16, 9) * scale;
        DrawTextureRect(_first, new Rect2((Size - size) / 2, size), false);
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn) _player.Paused = what == NotificationApplicationFocusOut;
    }
}
