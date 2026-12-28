using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The match against one commander, from the page RIVALS. It has rules of its own, and what the player chose for a usual match stays as it is.
public static partial class MatchChoice
{
    private static BotLevel? _rivalLevel;
    /// <summary>The level of the page RIVALS. Until somebody chooses one there it is the usual one.</summary>
    public static BotLevel RivalLevel => _rivalLevel ?? Level;
    public static void SetRivalLevel(BotLevel level) { _rivalLevel = level; Save(); }

    /// <param name="own">Another country and level than those that are chosen: for a match that is played again.</param>
    public static MatchSetup Rival(RivalMatch match, ulong seed, string? own = null, BotLevel? level = null)
    {
        MatchSetup setup = match.Setup(seed, own ?? Country, level ?? RivalLevel);
        setup.Players[0] = setup.Players[0] with { Colour = Colour };
        setup.Players[1] = setup.Players[1] with { Colour = Colour == 1 ? 0 : 1 };
        return Near(setup);
    }
}
