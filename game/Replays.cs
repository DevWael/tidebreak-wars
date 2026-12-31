using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The replays of the player, in the folder replays of the game's user data folder. They are packed and written beside the drawing.</summary>
public static class Replays
{
    public const string Own = "user://replays", Test = "user://replays-test";
    private static ReplayShelf? _shelf;
    // Tests and development pictures never touch the replays of the player.
    private static string _path = Test;
    private static readonly Lock _door = new();
    private static Task _last = Task.CompletedTask;

    public static ReplayShelf Shelf => _shelf ??= NewShelf(ReplayFile.Build);
    public static ReplayShelf NewShelf(string build, string? version = null) => new(ProjectSettings.GlobalizePath(_path), version ?? Main.Version, build);
    /// <summary>Another folder from now on.</summary>
    public static void Use(string path) { if (path != _path) (_path, _shelf) = (path, null); }

    /// <summary>Keeps the match as far as it has come. Whoever goes on with it later from a save has it once and longer.</summary>
    public static void Keep(Battle? battle)
    {
        if (battle?.TakeReplay() is not { } taken) return;
        ReplayShelf shelf = Shelf;
        lock (_door)
            _last = Beside.Knows(_last.ContinueWith(_ => { if (shelf.Keep(taken.Head, taken.Tape) is { } wrong) GD.PushWarning(wrong); }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default));
    }

    /// <summary>When everything that was asked for so far is written.</summary>
    public static Task Written { get { lock (_door) return _last; } }

    /// <summary>Why a replay cannot be watched, or nothing.</summary>
    public static string Say(SaveTrouble trouble, ReplayHead? head = null) => trouble switch
    {
        SaveTrouble.None => "",
        SaveTrouble.OtherVersion when head is { Game: var old } && old != "" && old != Main.Version => T($"This replay is from version {old}. It does not work in version {Main.Version}."),
        SaveTrouble.OtherVersion => T("This replay is from another version of the game."),
        SaveTrouble.Gone => T("This replay is not there any more."),
        SaveTrouble.Unreadable => T("This replay cannot be opened now."),
        _ => T("This replay is damaged."),
    };

    public static string ResultOf(ReplayResult result) => result switch { ReplayResult.Won => T("Won", "match"), ReplayResult.Lost => T("Lost", "match"), _ => T("Not finished") };
    public static Color ColourOf(ReplayResult result) => result switch { ReplayResult.Won => Look.Good, ReplayResult.Lost => new Color("ffb3a3"), _ => Menu.Quiet };
    public static string TimeOf(int ticks) => Records.Time(ticks / (double)Tide.TicksPerSecond);
}

/// <summary>A replay that is being watched. It outlives the battles that show it: each jump makes a new one.</summary>
public sealed class Showing : IDisposable
{
    public readonly ReplayHead Head;
    public readonly Tape Tape;
    public readonly Timeline Timeline;
    /// <summary>The ships that went down so far in the match that runs ahead.</summary>
    public readonly SunkList Sunken;
    /// <summary>And where the ground was burnt so far.</summary>
    public readonly BurntList Burnt;
    /// <summary>The team whose sight is shown, or -1 for everything.</summary>
    public int Eyes = -1;
    /// <summary>The place on the line where the player wants to go, while the way there is being made, or -1.</summary>
    public int Target = -1;
    /// <summary>The minutes that were shown and had the fingerprint of the match.</summary>
    public readonly HashSet<int> Right = [];
    public event Action<int>? Wanted;
    public int Ticks => Timeline.End;

    /// <summary>The match can still be played on from a save, so only what the own team saw is shown. The first look at the enemy's base would be a cheat.</summary>
    public readonly bool OnlyOwn;
    /// <summary>Where the player holds the handle of the line, from 0 to 1. Here and not in the bar, because a jump can end while he pulls it again.</summary>
    public float? Pulled;

    /// <summary>It is a film: the camera and the time belong to its director. See Film.</summary>
    public bool Filmed { get; init; }
    /// <summary>Where his camera is, and how fast the time goes.</summary>
    public Eye? Eye;
    public double Pace = 1;

    /// <param name="watch">See <see cref="Timeline"/>.</param>
    /// <param name="from">See <see cref="Timeline"/>.</param>
    public Showing(ReplayHead head, Tape tape, bool onlyOwn = false, Action<Match>? watch = null, byte[]? from = null, IEnumerable<Sunk>? before = null)
    {
        BurntList burnt = Burnt = new();
        SunkList sunken = Sunken = new(before); // what had sunk before it begins
        (Head, Tape, OnlyOwn, Timeline) = (head, tape, onlyOwn, new Timeline(tape, watch: match => { sunken.Note(match); burnt.Note(match); watch?.Invoke(match); }, from: from));
        if (onlyOwn) Eyes = tape.Setup.Players[head.Me].Side;
    }

    /// <summary>The same match once more, with what another showing of it has already played.</summary>
    public Showing(Showing other) => (Head, Tape, OnlyOwn, Timeline, Eyes, _lent, Sunken, Burnt) = (other.Head, other.Tape, other.OnlyOwn, other.Timeline, other.Eyes, true, other.Sunken, other.Burnt);
    private readonly bool _lent;

    /// <summary>The player wants to see another moment.</summary>
    public void JumpTo(int tick) => Wanted?.Invoke(Math.Clamp(tick, 0, Ticks));
    // The ground is the same before and after a jump, and making it is more than half of the work.
    private Terrain? _ground;
    internal void KeepGround(Terrain? ground) => _ground = ground;
    internal Terrain? TakeGround() { Terrain? ground = _ground; _ground = null; return ground; }

    public event Action? Closed;
    /// <summary>He has seen enough.</summary>
    public void Leave() => Closed?.Invoke();
    public void Dispose() { if (!_lent) Timeline.Dispose(); }
}
