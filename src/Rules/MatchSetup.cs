namespace TidebreakWars.Rules;

/// <summary>How a match is played and won.</summary>
/// <remarks>Vents: free units, and the first side with enough points from held vents wins. Bases: build, earn and destroy the enemy's base.</remarks>
public enum MatchMode : byte { Vents, Bases }

/// <summary>Which weapons of mass destruction a match allows. The player decides before the match, for everybody.</summary>
/// <remarks>National: the ten weapons of the countries, but no nuclear missile.</remarks>
public enum MassWeapons : byte { All, National, None }

/// <param name="Side">0 or 1. Players on one side are allies: they win together.</param>
/// <param name="Computer">The level of the computer that plays, or null for a person.</param>
/// <param name="Bonus">Instead of that of the country, for tests and experiments.</param>
/// <param name="Army">The union, when it does not follow from the country: for tests and experiments.</param>
/// <param name="Country">The id of a country, or null for none. Without bases it only changes the looks: everybody gets the same units for nothing.</param>
public sealed record PlayerSetup(byte Side, BotLevel? Computer = null, Bonus? Bonus = null, string? Country = null, Union? Army = null)
{
    /// <summary>Whose army and buildings he has: those of the union of his country. Without a country he has those of NATO.</summary>
    public Union Union => Army ?? Rules.Country.Find(Country)?.Union ?? Union.Nato;
    /// <summary>What the player does better, in this kind of match.</summary>
    public Bonus BonusIn(MatchMode mode) => Bonus ?? (mode == MatchMode.Bases ? Rules.Country.Find(Country)?.Bonus : null) ?? Rules.Bonus.None;
}

/// <summary>Everything that is decided before a match. With the orders it is all that is needed to play the match again.</summary>
/// <param name="Players">1 to 6. The place in this list is the number of the player in orders and units.</param>
/// <param name="StartMoney">Brine-fire of each player at the start.</param>
/// <param name="Forbidden">Units and buildings that nobody can make in this match, by their id. The build menu does not show them.</param>
/// <param name="Weapons">Which weapons of mass destruction can be built.</param>
/// <param name="First">The player who is set up first and whose orders come first. Left out: the seed decides. Swapping it swaps the whole match, which is how the tests prove that both sides are equal.</param>
/// <param name="UnlimitedMoney">In a match with bases nobody ever runs out of brine-fire, the computer included. StartMoney does not count then.</param>
/// <param name="Sea">How fast the sea comes and goes, or that it stands still.</param>
/// <param name="Turned">The two sides change their halves of the map: everything lies turned round, vents included. Only for measuring: what follows the land then changes sides, what follows the code does not.</param>
/// <param name="MapKnown">The ground shows from the start, instead of only what units have seen.</param>
public sealed record MatchSetup(ulong Seed, PlayerSetup[] Players, int PointsToWin = 1000, int StartMoney = 6000, bool MapKnown = false, string Map = Rules.Map.WaddenSea, MatchMode Mode = MatchMode.Vents, string[]? Forbidden = null, MassWeapons Weapons = MassWeapons.All, int? First = null, bool UnlimitedMoney = false, SeaSpeed Sea = SeaSpeed.Normal, bool Turned = false)
{
    /// <summary>One against one. Leave a level out for a person.</summary>
    public static MatchSetup Duel(ulong seed, BotLevel? blue = null, BotLevel? red = null) => new(seed, [new(0, blue), new(1, red)]);

    /// <summary>The same match with a country for each player.</summary>
    public MatchSetup With(params string?[] countries) => this with { Players = [.. Players.Select((p, n) => p with { Country = countries[n] })] };

    /// <summary>One against one, each with a base.</summary>
    public static MatchSetup Bases(ulong seed, BotLevel? blue = null, BotLevel? red = null) => Duel(seed, blue, red) with { Mode = MatchMode.Bases };
}
