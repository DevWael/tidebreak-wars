using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// The photo mode: the way in and out, and another moment of the last seconds. The match itself waits and is never touched: an earlier moment is
// a battle of its own out of the tape of the match, as in a replay, and it goes when the photo mode ends.
public partial class Main
{
    private const int Seconds = 20, Lead = 3 * Tide.TicksPerSecond; // how far back one can go in a match, and how much is played before a moment for its smoke and foam

    private PhotoMode? _photo;
    private CanvasLayer? _photoLayer;
    private Battle? _moment;         // an earlier moment, in the place of the match
    private Showing? _moments;       // where the moments come from
    private bool _wasPaused, _ownMoments;
    private double _photoTick;       // the moment of the match itself
    private Action? _afterPhoto;
    private CancellationTokenSource? _photoJump;

    internal PhotoMode? Photo => _photo;

    /// <param name="back">What comes when it is over, in place of the match.</param>
    internal void BeginPhoto(Action? back = null)
    {
        if (_photo != null || _loading || _battle is not { CanPhoto: true } battle || battle.Replay is { Target: >= 0 }) return;
        _wasPaused = back == null && battle.Paused;
        _afterPhoto = back;
        Close();
        battle.Paused = true;
        if (Hud is { } hud)
        {
            // All panels go in one breath.
            hud.ProcessMode = ProcessModeEnum.Disabled;
            Fade(hud, 0, 0.22f);
        }
        Graphics.Holds = true; // nothing is made coarser while somebody looks closely
        foreach (int bus in (ReadOnlySpan<int>)[2, 3]) AudioServer.SetBusMute(AudioServer.GetBusIndex(Settings.Volumes[bus].Bus), true);
        RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.High, false);
        RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Circle);
        AddChild(_photoLayer = new CanvasLayer { Layer = 3 });
        _photoTick = battle.TickNow;
        _photo = new PhotoMode(battle);
        _photo.Closed += EndPhoto;
        _photo.MomentWanted += ShowMoment;
        _photoLayer.AddChild(_photo);
        _photo.Use(battle);
        FindMoments(battle);
    }

    /// <summary>Everything is as it was before: the view, the hour, the weather, and the match to its last bit.</summary>
    /// <param name="stays">The match comes back, or the menu from which the photo mode was opened. Not when the match ends now.</param>
    internal void EndPhoto() => EndPhoto(true);

    private void EndPhoto(bool stays)
    {
        if (_photo is not { } photo || _battle is not { } battle) return;
        _photo = null; // first: what follows must not come here again
        _photoJump?.Cancel();
        if (_ownMoments) _moments?.Dispose();
        _moments = null;
        TakeAway();
        battle.EndPhoto();
        _photoLayer!.QueueFree();
        _photoLayer.RemoveChild(photo);
        photo.QueueFree();
        _photoLayer = null;
        foreach (int bus in (ReadOnlySpan<int>)[2, 3]) AudioServer.SetBusMute(AudioServer.GetBusIndex(Settings.Volumes[bus].Bus), Settings.Volume(bus) < 0.01f);
        Graphics.Holds = false;
        if (Hud is { } hud)
        {
            hud.ProcessMode = ProcessModeEnum.Inherit;
            if (stays) Fade(hud, 1, 0.15f); else { _fade?.Kill(); hud.Modulate = Colors.White; }
        }
        battle.Paused = _wasPaused;
        Action? after = _afterPhoto;
        _afterPhoto = null;
        if (stays) after?.Invoke();
    }

    private Tween? _fade;
    private void Fade(Hud hud, float to, float seconds)
    {
        _fade?.Kill();
        _fade = CreateTween(); // of this node: the battle can be away for a while
        _fade.TweenProperty(hud, "modulate:a", to, seconds); // no text
    }

    /// <summary>The match itself is on the screen again.</summary>
    private void TakeAway()
    {
        if (_moment is { } old)
        {
            _moment = null;
            RemoveChild(old);
            old.QueueFree();
        }
        if (_battle is { } battle && battle.GetParent() == null) { AddChild(battle); battle.Camera.MakeCurrent(); }
    }

    /// <summary>For PhotoStrip: a moment of a replay without the menus.</summary>
    internal Battle WatchForPhotos(MatchState state, Showing show, Projector projector)
    {
        Begin(new Battle(state, replay: show, projector: projector));
        Enter();
        return _battle!;
    }

    internal void EndForPhotos() { _jumping = true; EndBattle(); _jumping = false; }

    // ---- Moments ----

    /// <summary>
    /// A replay has all its moments already. For a match a second one runs from the newest save to now, beside the drawing: so there is nothing to
    /// wait for, and a match that nobody photographs pays nothing.
    /// </summary>
    private async void FindMoments(Battle battle)
    {
        PhotoMode photo = _photo!;
        if (battle.Replay is { } show)
        {
            (_moments, _ownMoments) = (show, false);
            photo.Moments = new(Math.Max(0, _photoTick - Seconds * Tide.TicksPerSecond), Math.Min(show.Ticks, _photoTick + Seconds * Tide.TicksPerSecond), show.Timeline.Reached);
            return;
        }
        double first = Math.Min(_photoTick, Math.Max(1, _photoTick - Seconds * Tide.TicksPerSecond)); // before the first tick there is no other moment
        photo.Moments = new(first, _photoTick, 0);
        if (_photoTick < Tide.TicksPerSecond) return;
        (ReplayHead head, Tape tape) = battle.PhotoTape();
        SaveShelf shelf = Saves.Shelf;
        string match = battle.Id;
        byte[]? from = await Beside.Run(() => shelf.Before(match, (int)first - Lead, state => Timeline.Fits(tape, state)));
        if (_photo != photo || _battle != battle) return;
        (_moments, _ownMoments) = (new Showing(head, tape, true, from: from, before: battle.SunkShips), true);
    }

    private void FollowMoments()
    {
        if (_photo is { } photo && _moments is { } moments) photo.Moments = photo.Moments with { Reached = moments.Timeline.Reached, Last = Math.Min(photo.Moments.Last, _ownMoments ? _photoTick : moments.Ticks) };
    }

    /// <summary>Shows another moment. The picture of now stays until the new one is there; a later wish takes the place of an earlier one.</summary>
    private async void ShowMoment(double tick)
    {
        if (_photo is not { } photo || _moments is not { } moments) return;
        if (Math.Abs(tick - _photoTick) < 0.5) { _photoJump?.Cancel(); _photoJump = null; TakeAway(); photo.Use(_battle!); photo.Arrived(); return; }
        _photoJump?.Cancel();
        var jump = _photoJump = new CancellationTokenSource();
        photo.Busy = true;
        try
        {
            (MatchState state, Projector projector) = await moments.Timeline.Reach(Math.Max(0, (int)tick - Lead), jump.Token);
            if (jump != _photoJump || _photo != photo || !IsInstanceValid(this) || !IsInsideTree()) return;
            Node old = _moment ?? _battle!;
            if (_moment != null) { _moment.EndPhoto(); _moment.LeaveGround(moments); } // making the ground is more than half of the work
            var next = new Battle(state, replay: moments, projector: projector);
            RemoveChild(old);
            if (_moment != null) old.QueueFree();
            _moment = next;
            AddChild(next);
            next.Camera.MakeCurrent();
            photo.Use(next);
            next.RunTo(tick);
        }
        catch (OperationCanceledException) { return; }
        catch (BrokenSaveException problem) { GD.PushWarning($"An earlier moment could not be shown: {problem.Message}"); photo.Moments = photo.Moments with { First = photo.Moments.Last }; }
        photo.Arrived();
    }
}
