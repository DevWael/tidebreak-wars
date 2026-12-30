using Godot;
using TidebreakWars.Film;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The first and the last minute: when they are shown, and what comes after them. See docs/first-last.md.
public partial class Main
{
    private const string SeenFile = "user://coasts.cfg";
    /// <summary>For pictures and tests, which else go straight into a match: true shows both, false neither.</summary>
    internal static bool? Curtains { get; set; }

    private static bool HasCurtains => Curtains ?? (Settings.Has(Habit.Scenes) && OS.GetCmdlineUserArgs().Length == 0);

    /// <summary>A match from the menu is loaded: the way over its coast is worked out, still behind the loading screen.</summary>
    /// <param name="fills">It only fills the time while others still load: always the short one, and the coast does not count as seen.</param>
    private static async Task<bool> PrepareStart(Battle battle, bool fills = false)
    {
        if (!HasCurtains) return false;
        string map = battle.Match.Setup.Map, today = Time.GetDateStringFromSystem();
        var seen = new ConfigFile();
        seen.LoadWhole(SeenFile);
        bool brief = fills || battle.Mission != null || seen.GetValue("seen", map.Replace(' ', '-'), "").AsString() == today;
        if (!await battle.PlanOverture(brief)) return false;
        if (fills) return true;
        seen.SetValue("seen", map.Replace(' ', '-'), today);
        seen.SaveWhole(SeenFile);
        return true;
    }

    /// <summary>The loading screen is gone.</summary>
    internal void OpenStart(Battle battle)
    {
        battle.BeginOverture();
        var layer = new CanvasLayer { Layer = 2 };
        battle.AddChild(layer);
        layer.AddChild(new OverturePage(battle));
        battle.Landed += seen =>
        {
            if (Hud == null || !IsInstanceValid(Hud)) return;
            // The panels come softly after a whole flight, and at once for who is in a hurry.
            Hud.Modulate = new Color(1, 1, 1, seen ? 0 : 1);
            if (seen) Hud.CreateTween().TweenProperty(Hud, "modulate:a", 1f, 0.35); // no text
        };
    }

    // ---- The end ----

    private Story? _story;         // of the match whose result is on the screen
    private Texture2D? _still;     // its field, when its battle is gone
    private Action? _afterMoment;  // back to the table

    private bool StoryTold() => _filmWork is not { } work || work.Show.Timeline.Done;

    /// <summary>The scene after the last tick, and the table when it is seen. Without the scenes the table comes at once.</summary>
    private void PlayEnd(Battle battle, Action table)
    {
        if (HasCurtains) battle.BeginFinale();
        if (battle.Ending == null) { ShowSoon(table, battle.Won); return; }
        if (Hud != null && IsInstanceValid(Hud)) Hud.Visible = false;
        var layer = new CanvasLayer { Layer = 2 };
        battle.AddChild(layer);
        layer.AddChild(new FinalePage(battle));
        battle.FieldSeen += () =>
        {
            battle.TakeTriumph(); // he was in a hurry
            layer.QueueFree();
            DoTheRest();
            if (_battle == battle) table();
        };
    }

    /// <summary>The field as it is seen now, without the table, for when it comes again without its battle.</summary>
    private void KeepStill()
    {
        if (_battle is not { Ending: not null } || _screen == null || DisplayServer.GetName() == "headless") return; // no text
        _screen.Visible = false;
        RenderingServer.ForceDraw(false);
        Image? picture = GetViewport().GetTexture()?.GetImage();
        _screen.Visible = true;
        if (picture != null) using (picture = Hdr.Plain(picture)) _still = ImageTexture.CreateFromImage(picture);
    }

    /// <summary>A turning point once more, from a little before it, as in a replay. Back from there is the table.</summary>
    private void WatchMoment(Turn turn, Action table) => WatchFrom(turn.Tick - 5 * Rules.Tide.TicksPerSecond, new Vector2(turn.X, turn.Y) / 1000, table);

    /// <param name="place">Where the camera looks, in m, or outside of the map for the own base.</param>
    /// <param name="back">What comes when one has seen enough.</param>
    private async void WatchFrom(int tick, Vector2 place, Action back)
    {
        if (_loading || _filmWork is not { } work) return;
        _loading = true;
        KeepStill();
        var screen = new LoadingScreen(work.Show.Tape.Setup);
        Show(screen);
        screen.Show(0.3f);
        var show = new Showing(work.Show);
        try
        {
            (MatchState state, Projector projector) = await show.Timeline.Reach(Math.Max(0, tick));
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            screen.Show(0.9f);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _jumping = true; // the film and its work stay
            try
            {
                _battle?.LeaveGround(show);
                EndBattle();
                Begin(new Battle(state, replay: show, projector: projector));
                Enter();
            }
            finally { _jumping = false; }
            show.Wanted += other => JumpTo(show, other);
            show.Closed += LeaveReplay;
            _afterMoment = back;
            _battle!.FollowSettings();
            if (place.X >= 0) _battle.LookAt(place);
            Close();
        }
        catch (Exception problem) when (problem is OperationCanceledException or BrokenSaveException)
        {
            GD.PushWarning($"A moment could not be shown: {problem.Message}");
            back();
        }
        finally { _loading = false; }
    }

    private void LeaveMoment(Action table)
    {
        _afterMoment = null;
        _jumping = true;
        try { EndBattle(); } finally { _jumping = false; }
        _music.Set(Music.Mood.Menu);
        table();
    }

    /// <summary>Development only: a match shortly before its end, played on from its tape. See Curtain.cs.</summary>
    internal Battle StageEnd(ReplayHead? head, Tape tape, MatchState state, Projector projector)
    {
        Close();
        EndBattle();
        Begin(new Battle(state, projector: projector) { Lent = head == null ? null : (head, tape) });
        Enter();
        return _battle!;
    }

    internal bool KnowsStory => StoryTold();
    internal void WatchForPictures(Turn turn) => WatchMoment(turn, () => { });
}
