using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// Replays: what is written down in every match, and the battle that shows a recorded one. How it is done: docs/replays.md.
public partial class Battle
{
    /// <summary>What a replay of this match needs beside its orders.</summary>
    public Chronicle Chronicle { get; }
    /// <summary>This is no match but a replay of one. Nobody gives orders, and nothing of it counts.</summary>
    public Showing? Replay { get; }
    private readonly Projector? _projector;
    /// <summary>The last moment of the replay is on the screen.</summary>
    public bool AtEnd => Replay is { } show && (Now.Tick >= show.Ticks || _broken && Now.Tick == Match.World.Tick);
    private volatile bool _broken;
    private double _settles; // s: after its last moment the match stands still, but what is falling just then still comes down
    private int _replayTaken = -1; // the tick at which it was kept last

    /// <summary>One tick of the rules, beside the drawing.</summary>
    private void Play()
    {
        using Spent.Tick _ = Spent.OfRules();
        if (_turn != null) { PlayTurn(_turn); return; }
        if (_projector == null) { if (Newcomer.Visit(Match) is { } visit) Match.Give(visit); Match.Step(); Chronicle.Print(Match); return; }
        if (Replay == null) { _projector.Step(Match); return; } // the end of a match for its pictures: see Curtain.cs
        if (_broken || Match.World.Tick >= Replay.Ticks) return;
        try
        {
            int tick = Match.World.Tick, minute = tick / Chronicle.Minute;
            if (tick % Chronicle.Minute == 0 && minute < Replay.Tape.Chronicle.Prints.Count)
                if (Match.Fingerprint() == Replay.Tape.Chronicle.Prints[minute]) Replay.Right.Add(minute); else throw new BrokenSaveException($"Minute {minute} is another match"); // no text
            _projector.Step(Match);
        }
        catch (Exception problem) { _broken = true; Godot.GD.PushWarning($"The replay cannot go on: {problem}"); } // the timeline finds it too, and ends the line before it
    }

    // What is news only for whoever played it: his money, his buildings, his orders. In a replay nobody has to act on it.
    private static bool IsPrivate(EventKind kind) => kind is EventKind.Arrived or EventKind.Ready or EventKind.Refused or EventKind.CommandLost or EventKind.NoMoney or EventKind.LowPower or EventKind.PowerBack or EventKind.Offline or EventKind.Online
        or EventKind.Salvaged or EventKind.Capturing or EventKind.Captured or EventKind.HackOver or EventKind.VentTaken or EventKind.PlaceTaken or EventKind.WaveCame or EventKind.WaveOver or EventKind.HarbourTaken or EventKind.HarbourMoves or EventKind.HarbourMoved or EventKind.PowerBuilt or EventKind.PowerReady or EventKind.CalledOff;

    private void KeepToTheReplay()
    {
        Now.Events.RemoveAll(e => IsPrivate(e.Kind));
        if (AtEnd && !Filmed && !Frozen) (Frozen, _settles) = (true, 8);
    }

    /// <summary>The mouse only moves the view.</summary>
    private bool ClickReplay(Godot.InputEventMouseButton button)
    {
        if (Replay == null) return false;
        if (button.ButtonIndex == Godot.MouseButton.Right) (_rightDown, _dragging) = (button.Pressed ? button.Position : null, false);
        return true;
    }

    /// <summary>The place of the last important moment.</summary>
    private void LookAtMoment()
    {
        if (Replay!.Tape.Chronicle.Highlights.FindLast(m => m.Tick <= Now.Tick) is { Tick: > 0 } last) LookAt(last);
    }

    public void LookAt(Highlight moment) => LookAt(new Godot.Vector2(moment.X, moment.Y) / 1000);

    /// <summary>The match up to now, or null when nobody will want to see it: another replay, or a match for pictures and tests.</summary>
    internal (ReplayHead Head, Tape Tape)? TakeReplay()
    {
        if (_demo || Match.Trial || Replay != null || _step.IsFaulted) return null;
        try { _step.Wait(); } // a part of a tick at most
        catch (AggregateException) { return null; }
        if (_replayTaken == Match.World.Tick) return null;
        _replayTaken = Match.World.Tick;
        return Taped();
    }

    private (ReplayHead Head, Tape Tape) Taped()
    {
        ReplayResult result = Match.Winner >= 0 ? Match.Winner == Side ? ReplayResult.Won : ReplayResult.Lost
            : Match.IsOut(Side) ? ReplayResult.Lost : Match.Survival is { Won: true } ? ReplayResult.Won : ReplayResult.Left;
        return (ReplayHead.Of(Match, Player, result) with { Match = Id, Persons = Persons.ToKeep(Player) }, Tape.Of(Match, Chronicle));
    }

    // A replay shows everything from its first moment on, and its players are all strangers.
    private void BeginReplay()
    {
        Watching = true;
        _greeted = true;
        foreach (Snapshot one in (ReadOnlySpan<Snapshot>)[Now, _before, _spare]) one.ShowReplay(Replay!.Eyes);
    }

    /// <summary>Shows what one team sees, or everything.</summary>
    /// <param name="side">The team, or -1.</param>
    public void SeeAs(int side)
    {
        if (Replay == null || Replay.Eyes == side || Replay.OnlyOwn) return;
        Replay.Eyes = side;
        _step.Wait();
        foreach (Snapshot one in (ReadOnlySpan<Snapshot>)[Now, _before, _spare]) one.ShowReplay(side);
        // The match can be one tick ahead of the screen. Both pictures show that one now, and nothing has moved between them.
        Event[] unseen = [.. Match.World.Events];
        Now.Read(Match);
        _before.Read(Match);
        Match.World.Events.Clear();
        Match.World.Events.AddRange(unseen);
        LayAgain();
        _gold?.LookAgain();
        Fog?.Forget();
        Fog?.ShowNow(Now);
    }

    /// <summary>Hands the ground on to the battle that comes after a jump, without tracks. Not when a house has fallen: it may stand there again.</summary>
    internal void LeaveGround(Showing? to = null)
    {
        if (_houseFell.Contains(true)) return;
        if (_finale != null) _terrain.Curtain(0); // the light of the day again
        _terrain.Dive(-1000, false); // a film may end a scene under water: the next one begins in the air
        RemoveChild(_terrain);
        _terrain.Trails.Clear();
        _terrain.Scenery?.StandUp();
        (to ?? Replay!).KeepGround(_terrain);
    }

    /// <summary>After a jump: the view, the speed and the rest are as they were.</summary>
    internal void GoOnAs(Battle old)
    {
        (_focus, _zoom, _wantedZoom, _yaw, SpeedStep, Frozen) = (old._focus, old._zoom, old._wantedZoom, old._yaw, old.SpeedStep, old.Frozen && !old.AtEnd); // the end had stopped it, not the player
        (_chosenZoom, _chosenTurn, _follows, HudHidden) = (old._chosenZoom, old._chosenTurn, old._follows, old.HudHidden);
        old._bookmarks.CopyTo(_bookmarks, 0);
        _started = true;
    }
}
