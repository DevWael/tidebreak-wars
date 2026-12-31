namespace TidebreakWars.Rules;

/// <summary>How a match is played and won.</summary>
/// <remarks>Vents: free units, and the first side with enough points from held vents wins. Bases: build, earn and destroy the enemy's base.</remarks>
public enum MatchMode : byte { Vents, Bases }

/// <summary>Which weapons of mass destruction a match allows. The player decides before the match, for everybody.</summary>
/// <remarks>National: the ten weapons of the countries, but no nuclear missile.</remarks>
public enum MassWeapons : byte { All, National, None }

/// <param name="Side">0 to 7. Players on one side are allies: they see together and win together.</param>
/// <param name="Computer">The level of the computer that plays, or null for a person.</param>
/// <param name="Bonus">Instead of that of the country, for tests and experiments.</param>
/// <param name="Army">The union, when it does not follow from the country: for tests and experiments.</param>
/// <param name="Start">His start place on a map with more than two of them, from 0 on. Left out: the seed deals it out, with allies beside each other. On a map with two, each side has its own.</param>
/// <param name="Colour">Which of the eight colours he has on the screen, from 0 on, or null when nobody chose one. The rules never ask for it. It stands here so that a save and a new start of the same match have it.</param>
/// <param name="Aids">What he starts with besides the usual, one for each region of the coast that gives it: see Match.Aids.cs. Null in every match outside the conquest.</param>
/// <param name="Memory">What this computer brings along from earlier matches against the player, or null: see Recall. Never in matches together.</param>
/// <param name="Extra">So many percent more income: what friends of unequal skill give the weaker one at their table. 0 in every other match.</param>
/// <param name="Country">The id of a country, or null for none. Without bases it only changes the looks: everybody gets the same units for nothing.</param>
public sealed record PlayerSetup(byte Side, BotLevel? Computer = null, Bonus? Bonus = null, string? Country = null, Union? Army = null, int? Start = null, int? Colour = null, Aid[]? Aids = null, Recall? Memory = null, int Extra = 0)
{
    public const int MostExtra = 100;
    /// <summary>Whose army and buildings he has: those of the union of his country. Without a country he has those of NATO.</summary>
    public Union Union => Army ?? Rules.Country.Find(Country)?.Union ?? Union.Nato;
    /// <summary>What the player does better, in this kind of match.</summary>
    public Bonus BonusIn(MatchMode mode)
    {
        Bonus all = (Bonus ?? (mode == MatchMode.Bases ? Rules.Country.Find(Country)?.Bonus : null) ?? Rules.Bonus.None).With(Computer);
        return Extra == 0 ? all : all with { Income = all.Income * (100 + Extra) / 100 };
    }
}

/// <summary>Everything that is decided before a match. With the orders it is all that is needed to play the match again.</summary>
/// <param name="Players">1 to 8, but not more than the map has start places, unless it has two: then allies share one. The place in this list is the number of the player in orders and units.</param>
/// <param name="StartMoney">Brine-fire of each player at the start.</param>
/// <param name="Forbidden">Units and buildings that nobody can make in this match, by their id. The build menu does not show them.</param>
/// <param name="Weapons">Which weapons of mass destruction can be built.</param>
/// <param name="First">The player who is set up first and whose orders come first. Left out: the seed decides. Swapping it swaps the whole match, which is how the tests prove that both sides are equal.</param>
/// <param name="UnlimitedMoney">In a match with bases nobody ever runs out of brine-fire, the computer included. StartMoney does not count then.</param>
/// <param name="Sea">How fast the sea comes and goes, or that it stands still.</param>
/// <param name="MapKnown">The ground shows from the start, instead of only what units have seen.</param>
/// <param name="Landmarks">Neutral places to capture, in a match with bases on a map with more than two start places. Off, a match is exactly what it was before there were any.</param>
/// <param name="Survival">With bases: the last player has no base but sends waves, and everybody else is on one side against him. See Match.Survival.cs.</param>
/// <param name="Shared">Several persons on one side: who loses his base plays on, and friends give each other money and units. See Match.Friends.cs, and for survival Match.Survival.Shared.cs, where some waves are a trial for all.</param>
/// <param name="Weather">How often fog, rain, snow or sand come over the map, for everybody. See WeatherClock.</param>
/// <param name="Hour">By day, at dusk, at night, or with the time going on. See DayClock.</param>
/// <param name="Boons">With bases: everybody earns points in battle and chooses powers for them. See Match.Boons.cs. Off, a match is exactly what it was before there were any.</param>
/// <param name="Harbour">With bases: the first side that has held the harbour for ten minutes in all wins. See Match.Harbour.cs.</param>
/// <param name="Day">The day whose challenge this match is, as 20261227, or 0 for every other match. The rules never ask for it. It stands here so that a save, a replay and a new start of the same match have it.</param>
/// <param name="Giants">With bases: every player can raise one giant. See Match.Giants.cs. Off, a match is exactly what it was before there were any.</param>
/// <param name="Mission">The id of a mission: see MissionPlan, which makes the whole set-up.</param>
/// <param name="War">The fight of the conquest that this match decides, as War.Mark gives it, or 0 for every other match. The rules never ask for it: it is here for the same reason as Day.</param>
/// <param name="Wild">With bases: the land of a large map does something great once or twice. See Match.Wild.cs. Off, a match is exactly what it was before it could.</param>
/// <param name="SeaFrom">The second of the normal tide at which it begins, as in a mission: 0 low water, 150 the sea comes, 240 high water, 390 it leaves.</param>
/// <param name="Leader">With bases: the player who leads his side. When he has lost his base the others beside him give up, and the match is over. -1 for nobody: then the last base counts, as always.</param>
/// <param name="Isle">With bases: everybody is on one side against the walking island, which belongs to the last player. See Match.Isle.cs.</param>
public sealed record MatchSetup(ulong Seed, PlayerSetup[] Players, int PointsToWin = 1000, int StartMoney = 6000, bool MapKnown = false, string Map = Rules.Map.WaddenSea, MatchMode Mode = MatchMode.Vents, string[]? Forbidden = null, MassWeapons Weapons = MassWeapons.All, int? First = null, bool UnlimitedMoney = false, SeaSpeed Sea = SeaSpeed.Normal, bool Landmarks = false, bool Survival = false, WeatherChoice Weather = WeatherChoice.None, bool Boons = false, bool Harbour = false, int Day = 0, DayChoice Hour = DayChoice.Day, string? Mission = null, bool Giants = false, int War = 0, bool Wild = false, bool Shared = false, int SeaFrom = 0, bool Isle = false, int Leader = -1)
{
    /// <summary>One against one. Leave a level out for a person.</summary>
    public static MatchSetup Duel(ulong seed, BotLevel? blue = null, BotLevel? red = null) => new(seed, [new(0, blue), new(1, red)]);

    /// <summary>The same match with a country for each player.</summary>
    public MatchSetup With(params string?[] countries) => this with { Players = [.. Players.Select((p, n) => p with { Country = countries[n] })] };

    /// <summary>
    /// A match for several teams, written like "4v4", "1v7", "2v2v2" or "1v1v1v1": how many players each side has. The first
    /// player is the first one of side 0.
    /// </summary>
    /// <param name="level">Of all computers.</param>
    /// <param name="person">Whether the first player is a person.</param>
    public static MatchSetup Teams(ulong seed, string map, string teams, BotLevel level = BotLevel.Medium, bool person = false, MatchMode mode = MatchMode.Bases)
    {
        int[] sizes = [.. teams.Split('v').Select(n => int.TryParse(n, out int size) && size > 0 ? size : throw new ArgumentException($"'{teams}' is not like 1v7 or 2v2v2", nameof(teams)))];
        PlayerSetup[] players = [.. sizes.SelectMany((size, side) => Enumerable.Repeat(new PlayerSetup((byte)side, level), size))];
        if (person) players[0] = players[0] with { Computer = null };
        return new(seed, players, Map: map, Mode: mode);
    }

    /// <summary>Survival: a player, alone or with a computer as a friend, against waves of a level.</summary>
    /// <param name="player">The level of the computer in the place of the player, for tests and measurements. Null: a person.</param>
    public static MatchSetup Survive(ulong seed, string map, BotLevel waves, BotLevel? player = null, BotLevel? friend = null)
    {
        // The player gets any start place, and his friend one beside him.
        int places = MapFile.PlacesOf(map);
        int? start = places == 2 ? null : (int)((seed * 0x9E3779B97F4A7C15UL >> 33) % (ulong)places);
        PlayerSetup own = new(0, player, Start: start), all = new(1, waves);
        return new(seed, friend is { } ally ? [own, new(0, ally), all] : [own, all], Map: map, Mode: MatchMode.Bases, Survival: true);
    }

    /// <summary>The same match, and when several persons play on one side they can help each other up: Match.Friends.cs.</summary>
    public MatchSetup ForFriends() => Mode != MatchMode.Bases || Survival || Isle || Mission != null || Players.Where(p => p.Computer == null).GroupBy(p => p.Side).All(side => side.Count() < 2) ? this : this with { Shared = true };

    /// <summary>Survival of several persons.</summary>
    /// <param name="players">The levels of the computers in their places, or null for each person.</param>
    public static MatchSetup SurviveTogether(ulong seed, string map, BotLevel waves, params BotLevel?[] players) =>
        new(seed, [.. players.Select(p => new PlayerSetup(0, p)), new(1, waves)], Map: map, Mode: MatchMode.Bases, Survival: true, Shared: true);

    /// <summary>Everybody against the walking island.</summary>
    /// <param name="map">Its own coast: SkerryBay.Title. Any other with wide flats and a deep sea will do.</param>
    /// <param name="players">The levels of the computers in their places, or null for each person.</param>
    public static MatchSetup AgainstIsle(ulong seed, string map, BotLevel level, params BotLevel?[] players) =>
        new(seed, [.. players.Select((p, n) => new PlayerSetup(0, p, Start: IsleSeats(players.Length)[n])), new(1, level, Start: IsleSeats(players.Length)[^1])], Map: map, Mode: MatchMode.Bases, Isle: true);

    /// <summary>Who starts where on its own coast, first in the middle of the bay, then on its sides. The last one is the rock far out: the rules want a place for the island too.</summary>
    /// <summary>Everybody is on one side, and what comes for them is the last player: waves, or the walking island.</summary>
    public bool AgainstOne => Survival || Isle;
    public static int[] IsleSeats(int players) => players switch { 1 => [2, 0], 2 => [3, 2, 0], 3 => [3, 2, 4, 0], _ => [3, 2, 4, 1, 0] };

    /// <summary>One against one, each with a base.</summary>
    public static MatchSetup Bases(ulong seed, BotLevel? blue = null, BotLevel? red = null) => Duel(seed, blue, red) with { Mode = MatchMode.Bases };
}
