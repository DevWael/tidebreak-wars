namespace TidebreakWars.Rules;

/// <param name="Side">0 or 1. Players on one side are allies: they win together.</param>
/// <param name="Computer">The level of the computer that plays, or null for a person.</param>
public sealed record PlayerSetup(byte Side, BotLevel? Computer = null);

/// <summary>Everything that is decided before a match. With the orders it is all that is needed to play the match again.</summary>
/// <param name="Players">1 to 6. The place in this list is the number of the player in orders and units.</param>
/// <param name="StartMoney">Brine-fire of each player at the start.</param>
/// <param name="MapKnown">The ground shows from the start, instead of only what units have seen.</param>
public sealed record MatchSetup(ulong Seed, PlayerSetup[] Players, int PointsToWin = 1000, int StartMoney = 6000, bool MapKnown = false, string Map = Rules.Map.Name)
{
    /// <summary>One against one. Leave a level out for a person.</summary>
    public static MatchSetup Duel(ulong seed, BotLevel? blue = null, BotLevel? red = null) => new(seed, [new(0, blue), new(1, red)]);
}
