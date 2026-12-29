using System.Diagnostics;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The film behind the first screen: quiet pictures of the game, made by the director of the films of matches and kept as a video. See
/// tools/home_film.sh and docs/film.md. Its first picture is there at once, so nobody waits for it. It rests while another window is in front, and
/// where a computer needs too long for its pictures it goes away again and the first one stays: the menu has to be quick.
/// </summary>
public sealed partial class HomeFilm : Control
{
    private const string Film = "res://assets/film/home.ogv", First = "res://assets/film/home.webp";
    private const double Key = 2;           // s between two pictures of the film that need no other one: only there can it begin at once
    private const double Slow = 26;         // ms for one picture, on the processor
    private const int Asked = 36;           // so many pictures are measured before anybody judges
    private static double _at; // it goes on where it was when the player comes back
    private static bool _slow; // this computer is too slow for it: see Judge
    private readonly VideoStreamPlayer _player = new() { Expand = true, Loop = true, VolumeDb = -80, MouseFilter = MouseFilterEnum.Ignore };
    private static Texture2D? _kept;        // 3840 x 2160: reading it takes a moment, and one comes back to the first screen all the time
    private readonly Texture2D _first = _kept ??= GD.Load<Texture2D>(First);
    private readonly List<double> _times = [];
    private long _began;
    private double _shown;

    public static bool IsThere => ResourceLoader.Exists(First);

    /// <summary>The game ends.</summary>
    public static void Forget() { _kept?.Dispose(); _kept = null; }

    /// <summary>Whether there is a film. Without one the picture drifts a little, like those behind the other menus.</summary>
    private static bool Moves => ResourceLoader.Exists(Film);
    private static double _drifts;

    public override void _Ready()
    {
        (MouseFilter, ClipContents) = (MouseFilterEnum.Ignore, true);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_player);
        AddChild(new After(Judge)); // it comes after the player, so both know how long the player took
        _player.Modulate = new Color(1, 1, 1, 0);
        Resized += Fit;
        Fit();
    }

    // Its first picture stands there meanwhile. While the menu makes shaders and shapes a film would stop again and again, and Judge would think that the computer is too slow.
    private bool Begins()
    {
        if (_player.Stream != null) return true;
        if (_slow || !Ahead.Ready || DisplayServer.GetName() == "headless") return false; // the first picture is enough
        _player.Stream = GD.Load<VideoStream>(Film);
        _player.Play();
        if (_at >= Key) _player.StreamPosition = _at;
        return true;
    }

    public override void _ExitTree() { if (_player.Stream != null) _at = _player.IsPlaying() ? Math.Floor(_player.StreamPosition / Key) * Key : 0; }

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
        _began = Stopwatch.GetTimestamp();
        if (!Moves) { if (Ahead.Ready) { _drifts += delta; QueueRedraw(); } return; }
        if (!Begins()) return;
        if (_slow)
        {
            if (!_player.IsPlaying()) return;
            _player.Modulate = new Color(1, 1, 1, (float)(_shown = Math.Max(0, _shown - delta)));
            if (_shown <= 0) _player.Stop();
            return;
        }
        if (!_player.IsPlaying() || _shown >= 1 || _player.StreamPosition <= 0) return;
        _shown = Math.Min(1, _shown + delta * 2);
        _player.Modulate = new Color(1, 1, 1, (float)_shown);
    }

    /// <summary>The player works beside nobody: while it makes a picture the menu waits. Only the turns that made one count.</summary>
    private void Judge()
    {
        double took = Stopwatch.GetElapsedTime(_began).TotalMilliseconds;
        if (_slow || _shown < 1 || took < 1 || _times.Count >= Asked) return;
        _times.Add(took);
        if (_times.Count < Asked) return;
        _times.Sort();
        _slow = _times[Asked / 2] > Slow;
        GD.Print($"The film of the first screen: {_times[Asked / 2]:F1} ms for a picture, at most {_times[^1]:F1}{(_slow ? ", too slow" : "")}"); // no text
    }

    private sealed partial class After(Action then) : Node
    {
        public override void _Process(double delta) => then();
    }

    public override void _Draw()
    {
        if (Language.Rtl) DrawSetTransformMatrix(new Transform2D(-1, 0, 0, 1, Size.X, 0));
        float scale = Math.Max(Size.X / 16, Size.Y / 9);
        Vector2 size = new Vector2(16, 9) * scale * (Moves ? 1 : 1.04f), spare = size - Size;
        float turn = (float)_drifts * 0.05f;
        DrawTextureRect(_first, new Rect2(-spare / 2 + (Moves ? Vector2.Zero : new Vector2(-Mathf.Cos(turn), Mathf.Sin(turn * 0.7f)) * 0.018f * size), size), false);
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationApplicationFocusIn) _player.Paused = what == NotificationApplicationFocusOut;
    }
}
