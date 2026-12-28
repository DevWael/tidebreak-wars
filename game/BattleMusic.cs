using System.Diagnostics;
using Godot;
using TidebreakWars.Film.Music;
using Tune = TidebreakWars.Film.Music.Piece;

namespace TidebreakWars.Game;

/// <summary>
/// The music of a match. What it tells is decided by the Conductor, what plays by the Band, both in src/Film/Music and without a sound.
/// Here their voices are heard. The position of the piece that plays is the only clock, so a computer that stops for a moment does not
/// bring the bars out of step. docs/battle-music.md
/// </summary>
public partial class BattleMusic : Node
{
    private const float Leaves = 1.4f; // seconds that it fades when the match is over
    private static readonly string[] Decks = ["Deck A", "Deck B"]; // no text

    // In the order of the voices of the band: the two for the pieces go through a filter of their own.
    private readonly AudioStreamPlayer[] _players = [.. Enumerable.Range(0, 5).Select(n => new AudioStreamPlayer { Bus = n < 2 ? Decks[n] : "Music", VolumeDb = -60 })]; // no text
    private readonly int[] _begun = new int[5];
    private readonly AudioEffectLowPassFilter[] _filters = [.. Decks.Select(_ => new AudioEffectLowPassFilter { CutoffHz = 20_000, Resonance = 0.5f, Db = AudioEffectFilter.FilterDB.Filter12Db })];
    private readonly bool[] _filtered = [true, true];
    private readonly Dictionary<string, AudioStream> _loaded = [];
    private Conductor _conductor = new();
    private Band _band = null!;
    private Battle? _battle;
    private int _heard, _first;
    private double _since;      // seconds since the last reading
    private float _in;          // 0 when no match plays

    /// <summary>There is a match, and its music has the word: also while it is only the sea.</summary>
    public bool Playing => _battle != null && (_band.Rests || _players[Array.IndexOf(_band.Voices, _band.Main)].Playing);
    public bool Fights => Cue >= Cue.Fight;
    public Cue Cue => _conductor.Now;
    public Band Band => _band;
    /// <summary>For the tests: the time it all took in ticks of the Stopwatch, the pictures, and how far joined bars were from each other at most, in seconds.</summary>
    internal static long Spent, Most;
    internal static int Pictures;
    internal double Apart { get; private set; }
    internal int Unsure { get; private set; }
    internal IReadOnlyList<AudioStreamPlayer> Players => _players;

    public override void _Ready()
    {
        for (int n = 0; n < Decks.Length; n++)
        {
            AudioServer.AddBus();
            int bus = AudioServer.BusCount - 1; // behind the others: the engine goes from the last to the first
            AudioServer.SetBusName(bus, Decks[n]);
            AudioServer.SetBusSend(bus, "Music"); // no text
            AudioServer.AddBusEffect(bus, _filters[n]);
        }
        foreach (AudioStreamPlayer player in _players) AddChild(player);
        foreach (string name in Tune.All.Select(p => p.File).Append("music_blow")) _loaded[name] = Sounds.Load(name); // no text
        foreach (string name in Tune.All.Where(p => p.File.Contains("fight")).Select(p => p.File.Replace("fight", "drums")).Append("music_low")) // no text
        {
            var loop = (AudioStreamOggVorbis)Sounds.Load(name).Duplicate();
            loop.Loop = true;
            _loaded[name] = loop;
        }
        _first = GD.RandRange(0, 2); // another first piece each time the game starts
        _band = new Band(_first);
    }

    /// <summary>For the sound test: this band, and what it is told comes from Pretend.</summary>
    internal void Rehearse(Battle battle, Band band)
    {
        Silence();
        (_band, _battle, _pretends) = (band, battle, true);
    }

    internal void Pretend(Cue cue, Reading now, bool full, bool doom) { _conductor.Begin(cue); _band.Follow(cue, now, full, doom); }
    private bool _pretends;

    /// <summary>In every picture of a match that runs.</summary>
    public void Follow(Battle battle)
    {
        if (_pretends) return;
        long began = Stopwatch.GetTimestamp();
        if (battle != _battle)
        {
            // After a jump in a replay the piece goes on, and only what is known of the match is new.
            bool same = _battle != null && battle.Replay != null;
            if (!same) { Silence(); _band = new Band(++_first); }
            double stayed = _conductor.Stayed;
            _conductor = new Conductor();
            if (same) _conductor.Begin(_band.Cue, stayed);
            (_battle, _heard, _since) = (battle, 0, 0);
        }
        (Reading now, int count) = battle.Heard;
        if (count != _heard)
        {
            _heard = count;
            _conductor.Hear(now, _since);
            _band.Follow(Cue, now, _conductor.Full, _conductor.Doom);
            _since = 0;
        }
        Spent += Stopwatch.GetTimestamp() - began;
    }

    /// <summary>The match is over, or left.</summary>
    public void Leave()
    {
        _battle = null;
        if (_players.All(p => !p.Playing || p.StreamPaused)) Silence(); // it was left out of a pause
    }

    private void Silence()
    {
        for (int n = 0; n < _players.Length; n++) { _players[n].Stop(); _begun[n] = 0; }
        _in = 0;
    }

    /// <summary>Gives the voices to the engine.</summary>
    /// <param name="loud">0 while the match is paused: then all of it stands still.</param>
    public void Play(double delta, float loud)
    {
        if (_battle == null && _in <= 0) return;
        long began = Stopwatch.GetTimestamp();
        foreach (AudioStreamPlayer player in _players) if (player.StreamPaused != loud <= 0) player.StreamPaused = loud <= 0;
        if (loud > 0)
        {
            _since += delta;
            _in = Mathf.MoveToward(_in, _battle != null ? 1 : 0, (float)delta / (_battle != null ? 0.05f : Leaves));
            Move(delta);
            if (_battle == null && _in <= 0) Silence();
        }
        for (int n = 0; n < _players.Length; n++)
        {
            Voice voice = _band.Voices[n];
            if (voice.File != null) _players[n].Follow(Mathf.LinearToDb(Math.Max(0.001f, (float)voice.Volume * loud * _in)));
            if (n >= 2) continue;
            // The engine works out the filter anew whenever it is told something, so it is told only what one could hear.
            bool closed = voice.Cut < Band.Open * 0.95;
            if (closed && Math.Abs(voice.Cut / _filters[n].CutoffHz - 1) > 0.01) _filters[n].CutoffHz = (float)voice.Cut;
            if (closed != _filtered[n]) AudioServer.SetBusEffectEnabled(AudioServer.GetBusIndex(Decks[n]), 0, _filtered[n] = closed);
        }
        long took = Stopwatch.GetTimestamp() - began;
        (Spent, Most, Pictures) = (Spent + took, Math.Max(Most, took), Pictures + 1);
    }

    private void Move(double delta)
    {
        int main = Array.IndexOf(_band.Voices, _band.Main);
        bool sure = _band.Main.File != null && _begun[main] == _band.Main.Begun && _players[main].Playing;
        if (sure) _band.Main.At = _players[main].GetPlaybackPosition();
        // The other piece too: it leads as soon as it has taken over, and added up from pictures its place would be wrong when the computer is busy.
        Voice other = _band.Voices[1 - main];
        if (other.File != null && _begun[1 - main] == other.Begun && _players[1 - main].Playing) other.At = _players[1 - main].GetPlaybackPosition() - delta; // the band adds it
        if (_battle != null || _band.Main.File != null) _band.Advance(delta, sure);
        for (int n = 0; n < _players.Length; n++)
        {
            Voice voice = _band.Voices[n];
            AudioStreamPlayer player = _players[n];
            if (voice.File == null) { if (_begun[n] != 0) { player.Stop(); _begun[n] = 0; } continue; }
            if (_begun[n] == voice.Begun) { if (n == 3 && Math.Abs(player.PitchScale - voice.Pitch) > 0.001) player.PitchScale = (float)voice.Pitch; continue; }
            _begun[n] = voice.Begun;
            if (n == 2 && _players[Array.IndexOf(_band.Voices, _band.Main)] is { Playing: true } leads) { _band.Main.At = leads.GetPlaybackPosition(); voice.At = _band.DrumsAt; }
            player.Stream = _loaded[voice.File];
            player.VolumeDb = -60;
            if (n == 3) player.PitchScale = (float)voice.Pitch;
            player.Play((float)voice.At);
        }
        Approach(main, sure);
        // The drums in the same way as long as nobody hears them. While they are heard, what a few joins add up to is taken back so slowly that nobody notices: 0.3% is a twentieth of a half tone.
        Voice drums = _band.Voices[2];
        float beat = 1;
        if (sure && drums is { File: not null, } && _band.Main.File != null)
        {
            _band.Main.At = _players[Array.IndexOf(_band.Voices, _band.Main)].GetPlaybackPosition();
            double off = _band.DrumsOff(_players[2].GetPlaybackPosition());
            if (Math.Abs(off) is >= 0.0015 and < 0.2) beat = drums.Gain <= 0 ? 1 - (float)Math.Clamp(off / 0.06, -0.4, 0.4) : Math.Abs(off) < 0.004 ? 1 : 1 - 0.003f * Math.Sign(off);
        }
        if (_players[2].PitchScale != beat) _players[2].PitchScale = beat;
    }

    /// <summary>
    /// Finding the place in a file takes some milliseconds, and the engine goes on meanwhile: so the coming bars can be off by one step of the
    /// mixer. Nobody hears them yet. They run a little faster or slower until they fit, and then as they are.
    /// </summary>
    private void Approach(int main, bool sure)
    {
        for (int n = 0; n < 2; n++) if (_players[n].PitchScale != 1 && (_band.Coming == null || _band.Voices[n] != _band.Coming)) _players[n].PitchScale = 1;
        if (_band.Coming is not { } coming || !sure) { if (_off is { } last) { if (_answers >= 3) Apart = Math.Max(Apart, Math.Abs(last)); else Unsure++; } (_off, _answers) = (null, 0); return; }
        AudioStreamPlayer player = _players[Array.IndexOf(_band.Voices, coming)];
        double before = _players[main].GetPlaybackPosition(), there = player.GetPlaybackPosition();
        if (before != _players[main].GetPlaybackPosition()) return; // the engine mixed between the questions
        _band.Main.At = before;
        // It may be in the middle of its work, with one piece already further and the other not: the middle one of three answers is right.
        double told = there - _band.ComingAt;
        if (_off == null) (_told[0], _told[1]) = (told, told);
        _answers++;
        double off = Math.Max(Math.Min(_told[0], _told[1]), Math.Min(Math.Max(_told[0], _told[1]), told));
        (_told[0], _told[1], _off) = (_told[1], told, off);
        float pitch = Math.Abs(off) < 0.0015 ? 1 : 1 - (float)Math.Clamp(off / 0.06, -0.4, 0.4);
        if (player.PitchScale != pitch) player.PitchScale = pitch;
    }

    private readonly double[] _told = new double[2];
    private int _answers;
    private double? _off; // how far the coming bars were from their place when they were asked last
}
