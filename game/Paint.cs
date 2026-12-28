using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Which paint each player's units and buildings wear. The colours themselves are in paint.gdshaderinc.</summary>
public static class Paint
{
    private const int Plain = 10;
    private static readonly Color Free = new Color("c3c9cb").SrgbToLinear() with { A = 2 * Plain }; // a place that nobody holds
    private static readonly int[] _country = [.. Enumerable.Repeat(Plain, World.MostPlayers)];

    /// <summary>Set before a match is drawn. A player without a country gets plain enamel.</summary>
    public static void Choose(MatchSetup setup)
    {
        Sides.Choose(setup);
        Array.Fill(_country, Plain);
        Fog.LayGrain();
        for (int n = 0; n < setup.Players.Length; n++) _country[n] = Country.Find(setup.Players[n].Country)?.Index ?? Plain;
    }

    /// <summary>For the pictures of the units: the first player wears the paint of this country.</summary>
    public static void Wear(string? country) => _country[0] = country == null ? Plain : Country.Find(country)?.Index ?? Plain;

    /// <summary>On the range of the armoury: the coats of both sides.</summary>
    public static void Wear(string own, string other) => (_country[0], _country[1]) = (Country.Find(own)?.Index ?? Plain, Country.Find(other)?.Index ?? Plain);

    /// <summary>On the map of the conquest: everybody wears his colour on parts only, as the player does in a match. There the ground tells whose it is.</summary>
    public static bool Calm { get; set; }

    /// <summary>The colour of an instance for the unit and building shaders: the colour of the side as light, and in A who painted it.</summary>
    /// <param name="team">0 for the side of the player at the screen.</param>
    public static Color Of(int team, int player) => player >= World.MostPlayers ? Shown(player - World.MostPlayers) : team < 0 ? Free : Sides.CoatOf(team, player).SrgbToLinear() with { A = 2 * _country[player] + (team == Sides.Own || Calm ? 0 : 1) };

    /// <summary>What stands in the armoury belongs to no player: the number of its country, and 16 more for the red of the Soviet Union.</summary>
    private static Color Shown(int coat) => Sides.CoatOf(coat / 16).SrgbToLinear() with { A = 2 * (coat % 16) };
}
