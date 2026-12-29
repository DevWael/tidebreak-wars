using Godot;
using TidebreakWars.Commanders;
using TidebreakWars.Film;
using Script = TidebreakWars.Film.Script;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>
/// Shows a film. Its clock is the music: every cut, and the last blow, stand on a bar. The match follows the clock: it runs a little
/// faster or slower until it is where the shot wants it. Any key ends it.
/// </summary>
public sealed partial class FilmShow(FilmWork work) : Node
{
    /// <summary>The next stage is needed: a match and who plays it.</summary>
    public event Func<MatchState, Projector, Battle>? Staged;
    public event Action? Over;

    public FilmPage Page { get; } = new(work);
    public double Now { get; private set; }
    public int Stage { get; private set; } = -1;
    public FilmShot? Shot { get; private set; }
    public double InShot { get; private set; }
    /// <summary>For measuring: how long the picture stood still when a scene was put up, in seconds.</summary>
    public double LongestBlack { get; private set; }
    public readonly List<(double Battle, double All)> Times = [];
    /// <summary>The clock of the pictures and not that of the music: for films that are written to a file, and for tests.</summary>
    public bool Steps { get; init; }

    private readonly AudioStreamPlayer _music = new() { Bus = "Music" }, _voice = new() { Bus = "Commanders" }; // no text
    private Battle? _battle;
    private Task<(MatchState, Projector)>? _next;
    private int _loads = -1, _cut = -1;
    private double _shown;       // seconds since the picture came back out of the black
    private bool _sting, _ending;
    private double _left = 0.35; // of a film that somebody ends

    public override void _Ready()
    {
        ProcessPriority = -10; // before the battle, which draws what the camera sees
        AddChild(_music);
        AddChild(_voice);
        var layer = new CanvasLayer { Layer = 3 };
        AddChild(layer);
        layer.AddChild(Page);
        Input.MouseMode = Input.MouseModeEnum.Hidden;
        Graphics.Holds = true; // the pauses between two scenes are no slow computer
        _music.Stream = Sounds.Load(work.Score!.Piece.File);
        Greet();
        Load(0);
    }

    public override void _ExitTree()
    {
        Input.MouseMode = Pad.InUse ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible;
        work.Show.Eye = null;
        Graphics.Holds = false;
    }

    /// <summary>What the enemy said at the beginning, when there is one enemy with a voice.</summary>
    private void Greet()
    {
        MatchSetup setup = work.Show.Tape.Setup;
        PlayerSetup[] foes = [.. setup.Players.Where(p => p.Side != setup.Players[Battle.Player].Side)];
        if (Settings.CommanderTalk == CommanderTalk.Off || setup.AgainstOne || setup.Mission != null || foes.Length != 1 || Commander.Of(foes[0].Country) is not { } who) return;
        Line[] lines = [.. Commander.Lines.Where(l => l.Country == foes[0].Country && l.On == Occasion.Greeting && l.Needs.Length == 0 && l.Text.Length < 90)];
        if (lines.Length == 0) return;
        Line line = lines[(int)(setup.Seed % (ulong)lines.Length)];
        double lasts = 3.4;
        if (Settings.CommanderTalk == CommanderTalk.Voice && Language.IsRecorded(line.File)) { _voice.Stream = Sounds.Load(line.File); lasts = _voice.Stream.GetLength() + 0.4; }
        if (lasts > FilmWork.Opens - 1.6) return;
        Page.Says = (who, line, FilmWork.Opens - lasts - 0.3, FilmWork.Opens - 0.25);
    }

    private void Load(int stage)
    {
        _loads = stage;
        _next = stage < work.Stages.Length && work.Ready > stage ? work.Load(work.Stages[stage]) : null;
    }

    /// <summary>For pictures: another moment.</summary>
    internal void SkipTo(double seconds) => Now = seconds;
    private (FilmShot Shot, float Aside)? _held;
    /// <summary>For the film behind the first screen: only this shot from now on, without bars and words.</summary>
    /// <param name="aside">How far what it looks at stands to the right of the middle, as a part of half the width.</param>
    internal void Hold(FilmShot shot, float aside) { (_held, InShot, Page.Visible) = ((shot, aside), 0, false); }

    private void Follow(FilmShot shot, float aside, double delta)
    {
        InShot += delta;
        Eye eye = shot.At(InShot);
        Vector3 ahead = eye.Target - eye.Place, left = Vector3.Up.Cross(ahead).Normalized() * (aside * ahead.Length() * Mathf.Tan(Mathf.DegToRad(eye.Fov / 2)) * 16 / 9);
        work.Show.Eye = eye with { Place = eye.Place + left, Target = eye.Target + left };
        double pace = shot.PaceAt(InShot);
        work.Show.Pace = Math.Clamp(pace + (delta > 0 ? (shot.TickAt(InShot) - _battle!.TickNow) / 20 / Math.Max(0.25, delta * 3) : 0), 0, pace * 2 + 1);
    }

    /// <summary>Ends it, wherever it is.</summary>
    public void Leave() => _ending = true;

    public override void _Input(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true }) Leave();
        if (input is not InputEventMouseMotion || _battle != null) GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        if (_held is { } held) { Follow(held.Shot, held.Aside, delta); return; }
        if (Stage < 0) { if (!Take(0)) return; delta = 0; }
        Turn(delta);
        double leave = _ending ? 1 - (_left -= delta) / 0.35 : 0;
        if (_left <= 0 || Now >= work.Over) { SetProcess(false); Over?.Invoke(); return; }

        int due = Stage;
        while (due + 1 < work.Stages.Length && Now >= work.Stages[due + 1].Begins) due++;
        if (due != Stage && !Take(due) && _shown >= 0) _shown = -1; // it is not ready yet: black, and the music goes on
        if (_next == null && Stage + 1 < work.Stages.Length) Load(Stage + 1);
        if (_shown >= 0) _shown += delta;
        Direct(delta);

        Page.Now = Now;
        bool title = Now >= work.MusicAt - 0.06 && Now < work.TitleUntil;
        float black = title || _shown < 0 ? 1 : Stage == 0 ? 1 - (float)Math.Clamp(Now / 1.8, 0, 1) : 1 - (float)Math.Clamp(_shown / 0.10, 0, 1);
        Page.Black = Math.Max(Math.Max(black, (float)Math.Clamp((Now - work.Over + 1.5) / 1.3, 0, 1)), (float)leave);
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Effects"), Mathf.LinearToDb(Math.Max(0.001f, Settings.Volume(2) * (1 - (float)leave) * (title ? 0 : Stage == 0 || IsSlow ? 1 : 0.7f)))); // no text
        Play(leave);
    }

    private bool IsSlow => Shot is { } shot && shot.PaceAt(InShot) < 0.5;

    /// <summary>The clock. With music it is that of the music, softly, so that no picture jumps.</summary>
    private void Turn(double delta)
    {
        Now += delta;
        if (Steps || !_music.Playing) return;
        double heard = _music.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() - AudioServer.GetOutputLatency() - work.Score!.Entrance * work.Score.Piece.Unit + work.MusicAt, late = heard - Now;
        if (Math.Abs(late) > 3) return; // it has only just begun, or there is no sound at all
        Now += Math.Abs(late) > 0.25 ? late : late * Math.Min(1, delta * 4);
    }

    /// <summary>Puts the next stage up. The picture is black meanwhile, and stands still for a moment that nobody sees.</summary>
    private bool Take(int stage)
    {
        if (_loads != stage) { if (work.Failed) return false; Load(stage); }
        if (_next is not { IsCompleted: true }) { if (Steps && _next != null) _next.Wait(); else return false; }
        if (_next!.IsFaulted) { GD.PushWarning($"A scene of a film cannot be shown: {_next.Exception!.InnerException}"); Leave(); return false; }
        (MatchState state, Projector projector) = _next.Result;
        _next = null;
        Stage = stage;
        FilmStage scene = work.Stages[stage];
        double at = Math.Max(0, Now - scene.Begins);
        (Shot, InShot, _cut) = scene.ShotAt(at);
        work.Show.Eye = Shot.At(InShot);
        work.Show.Pace = 1;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        _battle = Staged!(state, projector);
        TimeSpan begun = clock.Elapsed;
        double wanted = Shot.TickAt(InShot);
        const int steps = 14;
        work.Show.Pace = 1;
        double runs = Math.Max(0, (wanted - _battle.TickNow) / 20);
        if (runs > 0) _battle.RunIn(steps, Math.Min(runs, 4) / steps);
        _shown = 0;
        if (stage > 0) LongestBlack = Math.Max(LongestBlack, clock.Elapsed.TotalSeconds); // before the first one is only the loading screen
        Times.Add((begun.TotalSeconds, clock.Elapsed.TotalSeconds));
        return true;
    }

    /// <summary>The camera, and how fast the match has to run to be where the shot wants it.</summary>
    private void Direct(double delta)
    {
        if (_battle == null) return;
        FilmStage stage = work.Stages[Stage];
        (Shot, InShot, int cut) = stage.ShotAt(Math.Max(0, Now - stage.Begins));
        work.Show.Eye = Shot.At(InShot);
        double behind = (Shot.TickAt(InShot) - _battle.TickNow) / 20, pace = Shot.PaceAt(InShot);
        // Another shot begins a little later in the match, or the computer has stopped for a moment.
        if (behind > (cut != _cut ? 0.4 : 1.5)) { work.Show.Pace = 1; _battle.RunIn(8, Math.Min(behind, 8) / 8); }
        _cut = cut;
        behind = (Shot.TickAt(InShot) - _battle.TickNow) / 20;
        work.Show.Pace = Math.Clamp(pace + (delta > 0 ? behind / Math.Max(0.25, delta * 3) : 0), 0, pace * 2 + 1);
    }

    private void Play(double leave)
    {
        if (!_music.Playing && Now >= work.MusicAt && Now < work.MusicAt + 1 && !_sting) _music.Play((float)(work.Score!.Entrance * work.Score.Piece.Unit + Now - work.MusicAt));
        if (Page.Says is { } said && _voice.Stream != null && !_voice.Playing && Now >= said.From && Now < said.From + 0.3) _voice.Play();
        ReplayResult result = work.Show.Head.Result;
        if (!_sting && result != ReplayResult.Left && Now >= work.LastBlow + FilmWork.Rings)
        {
            _sting = true;
            _music.Stream = Sounds.Load(result == ReplayResult.Won ? "music_win" : "music_loss");
            _music.Play();
        }
        // While the time stands still one hears the blow, not the band.
        float slow = IsSlow ? 0.62f : 1;
        _music.VolumeDb = Mathf.LinearToDb(Math.Max(0.001f, Mathf.Lerp(Mathf.DbToLinear(_music.VolumeDb), slow, 0.12f) * (float)(1 - leave)));
        _voice.VolumeDb = Mathf.LinearToDb(Math.Max(0.001f, (float)(1 - leave)));
    }
}
