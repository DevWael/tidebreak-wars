using Godot;

namespace TidebreakWars.Game;

/// <summary>Plays one track at a time and crossfades to another when the mood changes or a track nears its end. It lives as long as the game, so menus keep their music. During a match BattleMusic plays, and here is silence.</summary>
public partial class Music : Node
{
    public enum Mood { Silent, Menu, Calm, Fight, Won, Lost }

    private const float FadeSeconds = 2.2f;
    private static readonly Dictionary<Mood, string[]> Tracks = new()
    {
        [Mood.Silent] = [], [Mood.Menu] = ["music_menu"], [Mood.Calm] = [], [Mood.Fight] = [], // see BattleMusic
        [Mood.Won] = ["music_win"], [Mood.Lost] = ["music_loss"],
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
    public bool Playing => Now is Mood.Calm or Mood.Fight ? Battle.Playing : _players[_active].Playing;
    /// <summary>What plays during a match.</summary>
    public BattleMusic Battle { get; } = new();

    private const float RestFades = 0.4f;
    private float _loud = 1;        // 0 while it rests
    private double _heard, _since;  // seconds: until when it plays all the same, and since it goes on

    /// <summary>Whether it rests: while the match is paused nobody wants to hear it. It goes on where it stopped.</summary>
    public bool Rests { get; set; }
    public bool Silent => _loud <= 0;

    /// <summary>Lets it play for a moment although it rests, so that the player hears what a slider does.</summary>
    public void Sample() => _heard = 3;

    public override void _Ready()
    {
        Sounds.SetUpChannels();
        foreach (AudioStreamPlayer player in _players) AddChild(player);
        AddChild(Battle);
        foreach (string name in Tracks.Values.SelectMany(names => names)) _loaded[name] = Sounds.Load(name);
        // A different first track each time the game starts.
        foreach ((Mood mood, string[] names) in Tracks) _next[mood] = names.Length == 0 ? 0 : GD.RandRange(0, names.Length - 1);
    }

    public void Set(Mood mood)
    {
        if (mood == Now) return;
        bool battle = Now is Mood.Calm or Mood.Fight;
        Now = mood;
        _stayed = 0;
        if (mood is not (Mood.Calm or Mood.Fight)) Battle.Leave();
        else if (battle) return; // only the name has changed
        StartNext();
    }

    /// <summary>During a match its events decide: see BattleMusic.</summary>
    public void FollowBattle(Battle battle)
    {
        Battle.Follow(battle);
        Set(Battle.Fights ? Mood.Fight : Mood.Calm);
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
        _in[_active] = Now is Mood.Won or Mood.Lost ? 0.6f : 0;
        player.VolumeDb = Loudness(_in[_active]);
        if (!Sounds.IsGone) player.Play();
    }

    private static float Loudness(float faded) => Mathf.LinearToDb(Math.Max(0.001f, Mathf.Sin(faded * Mathf.Pi / 2)));

    public override void _Process(double delta)
    {
        _heard = Math.Max(0, _heard - delta);
        bool rests = Rests && _heard <= 0;
        _loud = Mathf.MoveToward(_loud, rests ? 0 : 1, (float)delta / RestFades);
        foreach (AudioStreamPlayer player in _players) if (player.StreamPaused != Silent) player.StreamPaused = Silent;
        Battle.Play(delta, _loud);
        if (rests) { _since = 0; foreach (int i in (ReadOnlySpan<int>)[0, 1]) _players[i].Follow(Loudness(_in[i]) + Mathf.LinearToDb(Math.Max(0.001f, _loud))); return; }
        _stayed += delta;
        _since += delta;
        for (int i = 0; i < _players.Length; i++)
        {
            _in[i] = Mathf.MoveToward(_in[i], i == _active ? 1 : 0, (float)delta / FadeSeconds);
            _players[i].Follow(Loudness(_in[i]) + Mathf.LinearToDb(Math.Max(0.001f, _loud)));
            if (i != _active && _in[i] == 0 && _players[i].Playing) _players[i].Stop();
        }
        if (Now != Mood.Menu) return;
        AudioStreamPlayer now = _players[_active];
        if (!now.Playing && _stayed > 1 && _since > 1 || now.Playing && now.GetPlaybackPosition() > now.Stream.GetLength() - FadeSeconds) StartNext();
    }
}
