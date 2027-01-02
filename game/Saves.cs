using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

/// <summary>The saved matches of the player, in the folder saves of the game's user data folder. Files are packed and written beside the drawing, one after the other in the order in which they were asked for.</summary>
public static class Saves
{
    public const string Own = "user://saves", Test = "user://saves-test";
    /// <summary>A match is saved by itself after this many seconds of play. The self-test does not wait so long.</summary>
    public const double UsualEvery = 180;
    public static double Every { get; set; } = UsualEvery;

    private static SaveShelf? _shelf;
    // Tests and development pictures never touch the saves of the player.
    private static string _path = Test;
    private static readonly Lock _door = new();
    private static Task _last = Task.CompletedTask;

    public static bool IsOwn => _path == Own;
    public static SaveShelf Shelf => _shelf ??= NewShelf(_path);
    /// <summary>Matches only go on in the build that saved them.</summary>
    public static string Build { get; } = SaveFile.BuildOf(typeof(Battle));

    private static SaveShelf NewShelf(string path) => new(ProjectSettings.GlobalizePath(path), Main.Version, Build);

    /// <summary>Another folder from now on.</summary>
    public static void Use(string path) { if (path != _path) (_path, _shelf) = (path, null); }

    /// <summary>Packs and writes a save. The answer is a sentence about what went wrong, or null.</summary>
    /// <param name="over">Whether its match has a winner by now. Then a save by itself is of no use any more.</param>
    /// <param name="spare">A file that may not make room for it.</param>
    public static Task<string?> Write(SaveHead head, byte[] picture, Packed match, byte[] screen, Func<bool> over, string? spare = null)
    {
        SaveShelf shelf = Shelf;
        return Enqueue(() => head.Kind == SaveKind.Auto && over() ? null : shelf.Save(head, picture, match, screen, spare));
    }

    /// <summary>A match is over, so nobody is asked to go on with it. What is still being written comes before that, and so it cannot bring the match back.</summary>
    public static void End(string match)
    {
        SaveShelf shelf = Shelf;
        Enqueue(() => { shelf.End(match); return null; });
    }

    /// <summary>When everything that was asked for so far is written.</summary>
    public static Task Written { get { lock (_door) return _last; } }

    private static Task<string?> Enqueue(Func<string?> work)
    {
        lock (_door)
        {
            Task<string?> next = Beside.Knows(_last.ContinueWith(_ => work(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default));
            _last = next;
            return next;
        }
    }

    /// <summary>Opens a save and makes its match again. It takes a while, so call it beside the drawing.</summary>
    /// <param name="running">The number of the match that runs now, and how far it is.</param>
    public static (string? Wrong, MatchState? State, SavedBattle? Saved) Open(SaveShelf shelf, string file, string? running, int reached)
    {
        (string? wrong, SaveHead head, byte[] match, byte[] screen) = shelf.Open(file, running, reached);
        if (wrong != null) return (wrong == shelf.Say(SaveTrouble.OtherVersion, head) ? Say(SaveTrouble.OtherVersion, head) : wrong, null, null);
        // Its ground is made meanwhile. Not while a match runs: only one ground is kept, and that match may go on, on its own.
        if (running == null && MapFile.Knows(head.Map)) Beside.Run(() => Landscape.Of(head.Map).Prepare());
        try
        {
            var (state, memory) = (MatchState.Load(match), Things.Read<BattleMemory>(screen));
            // The screen has a person on the first place, and somebody against him.
            PlayerSetup[] players = state.Match.Setup.Players;
            if (head.Me >= players.Length || players[head.Me].Computer != null || players.All(p => p.Side == players[head.Me].Side)) throw new BrokenSaveException("Nobody can play this match"); // no text
            if (!memory.Fits(state.Match)) throw new BrokenSaveException("What the screen remembers does not fit the match"); // no text
            Battle.LeaveToComputers(state.Match, head.Me);
            return (null, state, new SavedBattle(head, memory));
        }
        catch (BrokenSaveException problem)
        {
            // The file is whole and from here, so the fault is not in the file.
            GD.PushWarning($"{file} could not be made into a match again: {problem.Message}");
            return (Fault, null, null);
        }
    }

    public static readonly string Fault = N("This save cannot be loaded because of a fault in the game. It was left as it is.");

    private static int _warm;

    /// <summary>The first save of a game takes much longer than all others, because the forms for it are made then. So one is made for nothing, on the smallest map, while the player looks at the menu.</summary>
    public static void WarmUp()
    {
        if (Interlocked.Exchange(ref _warm, 1) == 1) return;
        MatchState state = MatchState.Begin(new Match(MatchSetup.Bases(1, BotLevel.Medium, BotLevel.Medium) with { Map = Map.PracticeBases }));
        if (Beside.Ends) return;
        state.Save();
        Things.Prepare<BattleMemory>();
        Things.Read<BattleMemory>(Things.Write(new BattleMemory()));
    }

    /// <summary>The sentence of the shelf about a save that cannot be loaded, in the language of the player. The versions in it have places of their own in the table.</summary>
    public static string Say(SaveTrouble trouble, SaveHead? head) =>
        trouble == SaveTrouble.OtherVersion && head is { Game: var old } && old != "" && old != Main.Version ? T($"This save is from version {old}. It does not work in version {Main.Version}.") : Shown(Shelf.Say(trouble, head));

    /// <summary>What a save is called in the list.</summary>
    public static string NameOf(SaveEntry entry) => entry.Head switch
    {
        null => entry.Trouble == SaveTrouble.Unreadable ? T("Save that cannot be opened") : entry.Trouble == SaveTrouble.OtherVersion ? T("Save of another version") : T("Damaged save"),
        { Kind: SaveKind.Quick } => T("Quick save"),
        { Kind: SaveKind.Auto } => T("Saved by itself"),
        { Name: "" } => T("Without a name"),
        { Name: var name } => name,
    };

    /// <summary>The minutes and seconds that a saved match has been going on.</summary>
    public static string TimeOf(SaveHead head) => Records.Time(head.Tick / (double)Tide.TicksPerSecond);
}
