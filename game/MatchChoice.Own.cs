using TidebreakWars.NewCoast;

namespace TidebreakWars.Game;

// The coasts that the player has drawn himself. docs/own-coast.md.
public static partial class MatchChoice
{
    /// <summary>The next match is on a coast that somebody has drawn.</summary>
    public static bool OnOwn => !Isle && OwnCoast.IsTitle(Map);
    private static string _own = "";

    /// <summary>The title of the own coast that was chosen last, else that of the newest one, or nothing when there is none.</summary>
    public static string? OwnMap => OwnCoast.Of(_own) != null ? _own : OwnShelf.All.FirstOrDefault()?.Title;

    /// <summary>He has deleted it. A match and its saves go on without it.</summary>
    internal static void LeaveOwn(string title)
    {
        if (_own == title) _own = "";
        if (Map == title) SetMap(OwnMap ?? FirstMap); else Save();
    }
}
