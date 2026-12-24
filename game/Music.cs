using Godot;

namespace TidebreakWars.Game;

/// <summary>Plays one track at a time and crossfades to another when the mood changes or a track nears its end. It lives as long as the game, so menus keep their music.</summary>
public partial class Music : Node
{
    public enum Mood { Silent, Menu, Calm, Fight, Won, Lost }

    private const float FadeSeconds = 2.2f, FightAt = 0.45f, CalmAt = 0.12f, ShortestStay = 14;
    private static readonly Dictionary<Mood, string[]> Tracks = new()
    {
        [Mood.Silent] = [], [Mood.Menu] = ["music_menu"], [Mood.Calm] = ["music_calm0", "music_calm1", "music_calm2"],
        [Mood.Fight] = ["music_fight0", "music_fight1", "music_fight2"], [Mood.Won] = ["music_win"], [Mood.Lost] = ["music_loss"],
    };

    private readonly AudioStreamPlayer[] _players = [new() { Bus = "Music", VolumeDb = -60 }, new() { Bus = "Music", VolumeDb = -60 }];
    // How far each player is faded in, 0 to 1. The sine of it is the volume, so the two together stay equally loud.
    private readonly float[] _in = new float[2];
    private readonly Dictionary<Mood, int> _next = [];
    // Loaded once at the start, so that a change of music never makes the picture stutter.
    private readonly Dictionary<string, AudioStream> _loaded = [];
    private int _active;
    private double _stayed;

    public Mood Now { get; private set; } = Mood.Silent;
    public bool Playing => _players[_active].Playing;

    public override void _Ready()
    {
        Sounds.SetUpChannels();
        foreach (AudioStreamPlayer player in _players) AddChild(player);
        foreach (string name in Tracks.Values.SelectMany(names => names)) _loaded[name] = Sounds.Load(name);
        // A different first track each time the game starts.
        foreach ((Mood mood, string[] names) in Tracks) _next[mood] = names.Length == 0 ? 0 : GD.RandRange(0, names.Length - 1);
    }

    public void Set(Mood mood)
    {
        if (mood == Now) return;
        Now = mood;
        _stayed = 0;
        StartNext();
    }

    /// <summary>During a match the fighting decides. The music stays for a while before it turns, so it does not flicker.</summary>
    public void FollowBattle(float heat)
    {
        if (Now is not (Mood.Calm or Mood.Fight)) Set(Mood.Calm);
        else if (Now == Mood.Calm && heat > FightAt && _stayed > 4) Set(Mood.Fight);
        else if (Now == Mood.Fight && heat < CalmAt && _stayed > ShortestStay) Set(Mood.Calm);
    }

    private void StartNext()
    {
        _active = 1 - _active;
        AudioStreamPlayer player = _players[_active];
        player.Stop();
        string[] names = Tracks[Now];
        if (names.Length == 0) return;
        player.Stream = _loaded[names[_next[Now]++ % names.Length]];
        // Battle music and stings hit at once; everything else rises while the old track falls.
        _in[_active] = Now is Mood.Fight or Mood.Won or Mood.Lost ? 0.6f : 0;
        player.VolumeDb = Loudness(_in[_active]);
        player.Play();
    }

    private static float Loudness(float faded) => Mathf.LinearToDb(Math.Max(0.001f, Mathf.Sin(faded * Mathf.Pi / 2)));

    public override void _Process(double delta)
    {
        _stayed += delta;
        for (int i = 0; i < _players.Length; i++)
        {
            _in[i] = Mathf.MoveToward(_in[i], i == _active ? 1 : 0, (float)delta / FadeSeconds);
            _players[i].VolumeDb = Loudness(_in[i]);
            if (i != _active && _in[i] == 0 && _players[i].Playing) _players[i].Stop();
        }
        if (Now is not (Mood.Menu or Mood.Calm or Mood.Fight)) return;
        AudioStreamPlayer now = _players[_active];
        if (!now.Playing && _stayed > 1 || now.Playing && now.GetPlaybackPosition() > now.Stream.GetLength() - FadeSeconds) StartNext();
    }
}
