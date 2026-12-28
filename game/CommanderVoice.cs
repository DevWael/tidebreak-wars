using Godot;

namespace TidebreakWars.Game;

/// <summary>
/// The voice of the enemy commanders. Each line has a file of its own, found by its name: game/sounds/e_usa_greeting0.ogg.
/// A line without a file is only written, so voices can come one after the other.
/// </summary>
public sealed partial class CommanderVoice : Node
{
    private const float Loud = -3, Low = -13; // while the narrator speaks at the same time it steps back
    /// <summary>Where the files are. The self-test takes another place.</summary>
    public static string Folder { get; set; } = "res://sounds/";

    private readonly AudioStreamPlayer _player = new() { Bus = "Commanders", VolumeDb = Loud }; // no text
    private bool _ends;

    /// <summary>The line that is being spoken, or nothing. The result asks it also when its battle is gone, after the film.</summary>
    public string Speaks => (Rehearses ? _left > 0 : IsInstanceValid(_player) && _player.Playing) ? _speaks : "";
    /// <summary>Development only, as in <see cref="Voices.Rehearses"/>.</summary>
    public bool Rehearses { get; set; }
    private double _left;
    private string _speaks = "";

    public override void _Ready() => AddChild(_player);

    /// <summary>The voice of a line, or null when nobody has recorded it yet or the file is broken.</summary>
    public static AudioStream? Find(string file)
    {
        string path = Folder == "res://sounds/" ? Language.VoiceFile(file) : $"{Folder}{file}.ogg";
        if (ResourceLoader.Exists(path)) return GD.Load<AudioStream>(path);
        // Put into the folder a moment ago: Godot has not taken it in yet, but it can be played all the same.
        return Godot.FileAccess.FileExists(path) ? AudioStreamOggVorbis.LoadFromFile(path) : null;
    }

    /// <summary>Speaks a line, and says how many seconds that takes: 0 without a voice.</summary>
    public double Say(string file)
    {
        if (Find(file) is not { } line) return 0;
        (_speaks, _ends) = (file, false);
        _left = line.GetLength();
        if (Rehearses) return _left;
        _player.Stream = line;
        _player.VolumeDb = Loud;
        _player.StreamPaused = false;
        _player.Play();
        return line.GetLength();
    }

    /// <summary>He breaks off, softly.</summary>
    public void Stop() => _ends = true;

    /// <param name="waits">A menu lies over the match: he goes on afterwards.</param>
    /// <param name="narrator">The narrator speaks. He always goes first.</param>
    public void Follow(bool waits, bool narrator, float delta)
    {
        if (Rehearses) { _left = _ends ? Math.Min(_left - delta, 0.5) : _left - delta; return; }
        if (_player.StreamPaused != waits) _player.StreamPaused = waits;
        if (waits || !_player.Playing) return;
        _player.VolumeDb = Mathf.MoveToward(_player.VolumeDb, _ends ? -60 : narrator ? Low : Loud, delta * (_ends ? 120 : 40));
        if (_ends && _player.VolumeDb <= -59) _player.Stop();
    }
}
