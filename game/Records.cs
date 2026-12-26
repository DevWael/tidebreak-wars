using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The record of the player: every finished match, in record.jsonl in the game's user data folder.</summary>
public static class Records
{
    private static RecordBook? _book;
    // Tests and development pictures never touch the record of the player.
    private static string _path = "user://record-test.jsonl";

    public static bool IsOwn => _path == Own;
    public static RecordBook Book => _book ??= new RecordBook(ProjectSettings.GlobalizePath(_path));

    /// <summary>Another file from now on. The same one again changes nothing: a match can still wait to be saved.</summary>
    public static void Use(string path) { if (path != _path) (_path, _book) = (path, null); }
    /// <summary>For tests and pictures: reads the file again.</summary>
    public static void Reload() => _book = null;
    public const string Own = "user://record.jsonl";

    /// <summary>Saves a match that is over, or that the player's team has lost while others play on, unless the player has switched that off. It gives back what the result has to say: what is a new best, and which medals this match has brought. A match that the computer played for both sides does not count.</summary>
    public static (Best[] News, Medal[] Medals) Save(Battle battle)
    {
        if (Settings.Recording == Recording.Off || battle.Match.Winner < 0 && !battle.Match.IsOut(battle.Side) && battle.Match.Survival is not { Won: true } || battle.Match.Setup.Players[Battle.Player].Computer != null) return ([], []);
        PlayedMatch match = PlayedMatch.Of(battle.Match, Battle.Player, [.. Enumerable.Range(0, battle.Match.World.Sides).Select(battle.Course.MostVents)], DateTime.UtcNow, Main.Version, battle.OrdersGiven, battle.Witness.Deeds, battle.Id, battle.WentBack);
        Best[] news = Book.Add(match);
        if (Book.Trouble != "") GD.PushWarning(Book.Trouble);
        return Settings.Recording == Recording.Quiet ? ([], []) : (news, Book.WonBy(match));
    }

    /// <summary>Minutes and seconds, or hours and minutes from one hour on.</summary>
    public static string Time(double seconds) => seconds < 3600 ? $"{(int)seconds / 60}:{(int)seconds % 60:00}" : $"{(int)seconds / 3600}:{(int)seconds / 60 % 60:00}:{(int)seconds % 60:00}";
}
