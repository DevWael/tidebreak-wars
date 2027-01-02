using System.Diagnostics;
using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// Pictures that nobody waits for. A large one takes longer to read than a picture of the game lasts, so a page that needs ten of them stood still. Here it comes from the disk on another
/// thread: the page stands at once with its frame and its words, and the picture comes softly in its place. Whoever draws asks again with each picture. docs/smooth.md
/// </summary>
public static class Soft
{
    private const double Comes = 0.16; // s, from nothing to all of it
    private static readonly Dictionary<string, (Texture2D Picture, long Since)> _there = []; // Since: 0 for one that was there before anybody looked
    private static readonly HashSet<string> _asked = [], _missed = [];

    /// <summary>Tools and tests photograph a page a few pictures after it has opened, so for them everything is read at once. The part pages-quick of the self-test switches it off.</summary>
    public static bool AtOnce { get; internal set; } = OS.GetCmdlineUserArgs() is { Length: > 0 } words && !words.Any(w => w.StartsWith("--pages") || w.StartsWith("--loads=") || w.StartsWith("--firsts=")); // no text

    /// <summary>It will be needed soon.</summary>
    public static void Ask(string file)
    {
        if (!AtOnce && !_there.ContainsKey(file) && _asked.Add(file) && ResourceLoader.LoadThreadedRequest(file) != Error.Ok) _asked.Remove(file);
    }

    /// <summary>The picture, or nothing as long as it is on its way.</summary>
    /// <param name="seen">How much of it is seen now: 1 when it was there before the page.</param>
    public static Texture2D? Of(string file, out float seen)
    {
        seen = 1;
        if (!_there.TryGetValue(file, out var known))
        {
            Ask(file);
            bool comes = _asked.Contains(file);
            if (comes && ResourceLoader.LoadThreadedGetStatus(file) == ResourceLoader.ThreadLoadStatus.InProgress) { _missed.Add(file); return null; }
            known = ((Texture2D)(comes ? ResourceLoader.LoadThreadedGet(file) : GD.Load<Texture2D>(file)), _missed.Remove(file) ? Stopwatch.GetTimestamp() : 0);
            _asked.Remove(file);
            _there[file] = known;
        }
        if (known.Since != 0 && (seen = (float)(Stopwatch.GetElapsedTime(known.Since).TotalSeconds / Comes)) >= 1) (seen, _there[file]) = (1, (known.Picture, 0));
        return known.Picture;
    }

    /// <summary>The same, and waits for it.</summary>
    public static Texture2D Now(string file)
    {
        if (_there.TryGetValue(file, out var known)) return known.Picture;
        Texture2D picture = _asked.Remove(file) ? (Texture2D)ResourceLoader.LoadThreadedGet(file) : GD.Load<Texture2D>(file);
        _missed.Remove(file);
        _there[file] = (picture, 0);
        return picture;
    }

    /// <summary>Whether it is there, for those who keep it themselves.</summary>
    public static bool Has(string file) => _there.ContainsKey(file) || _asked.Contains(file) && ResourceLoader.LoadThreadedGetStatus(file) != ResourceLoader.ThreadLoadStatus.InProgress;

    /// <summary>Gives it away: whoever asks for it again reads it again.</summary>
    public static Texture2D Take(string file)
    {
        Texture2D picture = Now(file);
        _there.Remove(file);
        return picture;
    }
}

/// <summary>A picture in a page that comes softly when it is there. Its place is kept from the beginning.</summary>
public sealed partial class SoftPicture(Func<Texture2D?> get) : TextureRect
{
    private bool _waited;
    public override void _Ready() => Look_();
    public override void _Process(double delta)
    {
        if (Texture == null) Look_();
        else if (_waited && SelfModulate.A < 1) SelfModulate = new Color(1, 1, 1, Math.Min(1, SelfModulate.A + (float)delta / 0.16f));
        else SetProcess(false);
    }

    private void Look_()
    {
        if (get() is { } picture) Texture = picture;
        else if (!_waited) (_waited, SelfModulate) = (true, new Color(1, 1, 1, 0));
    }
}
