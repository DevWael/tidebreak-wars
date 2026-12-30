using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>The most waves that this person has survived together with others, for each coast, level, number of defenders and kind of money. It is kept apart from the record, which only knows matches alone.</summary>
internal static class SharedBest
{
    internal static string Path { get; set; } = "user://together-waves.cfg"; // no text

    private static string Key(string map, BotLevel level, int defenders, bool unlimited) => $"{PlayedMatch.MapKey(map)}-{level}-{defenders}{(unlimited ? "-unlimited" : "")}".Replace(' ', '_'); // no text

    public static int Of(string map, BotLevel level, int defenders, bool unlimited)
    {
        var file = new ConfigFile();
        return file.LoadWhole(Path) ? file.GetValue("waves", Key(map, level, defenders, unlimited), 0).AsInt32() : 0;
    }

    public static int Of(Match match) => Of(match.Setup.Map, match.Setup.Players[^1].Computer ?? BotLevel.Medium, match.Players.Length - 1, match.UnlimitedMoney);

    /// <summary>Keeps the waves of a match when there are more than ever.</summary>
    public static void Keep(Match match)
    {
        if (match.Survival is { } waves) Keep(match.Setup.Map, match.Setup.Players[^1].Computer ?? BotLevel.Medium, match.Players.Length - 1, match.UnlimitedMoney, waves.Survived);
    }

    internal static void Keep(string map, BotLevel level, int defenders, bool unlimited, int waves)
    {
        if (waves <= Of(map, level, defenders, unlimited)) return;
        var file = new ConfigFile();
        file.LoadWhole(Path); // a new one when there is none
        file.SetValue("waves", Key(map, level, defenders, unlimited), waves);
        if (!file.SaveWhole(Path, true)) GD.PushWarning("The best wave together could not be saved.");
    }
}
