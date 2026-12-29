using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>For development pictures: a set-up in which eight players have chosen places and colours.</summary>
internal static class SampleSeats
{
    /// <param name="teams">Of each computer. Without: four against four.</param>
    public static void Take(params int[] teams)
    {
        MatchChoice.SetBases(true); // the pictures before may have left the walking island
        MatchChoice.SetMap("Salt Coast");
        MatchChoice.SetCountry("egypt");
        MatchChoice.Arrange(teams.Length > 0 ? teams : [0, 0, 0, 1, 1, 1, 1]);
        string[] countries = teams.Length > 0 ? ["germany", MatchChoice.Any, "usa", "north-korea", "pakistan", "ukraine", "iran"] : ["france", MatchChoice.Any, "usa", "russia", "china", MatchChoice.Any, "iran"];
        for (int n = 0; n < countries.Length; n++) MatchChoice.SetSeat(n, MatchChoice.Seats[n] with { Country = countries[n], Level = (BotLevel)(n % 3 + 1) });
        foreach ((int player, int start, int colour) in (ReadOnlySpan<(int, int, int)>)[(0, 1, 4), (1, 0, 0), (3, 7, 2), (4, 2, 1), (5, 3, 3), (7, 5, 7)])
        {
            MatchChoice.SetStart(player, start);
            MatchChoice.SetColour(player, colour);
        }
    }
}
