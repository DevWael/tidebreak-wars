using Xunit;
using TidebreakWars.Saves;

namespace TidebreakWars.Rules.Tests;

/// <summary>The land of a map is worked out once and copied for every match: see Map.Land.cs.</summary>
public class LandTests
{
    /// <summary>If this fails, its message names a field of the map that Map(Map land) does not copy.</summary>
    [Theory]
    [InlineData(Map.PracticeBases, SeaSpeed.Normal)]
    [InlineData("White Sea", SeaSpeed.LowWater)]
    [InlineData("Great Delta", SeaSpeed.Slow)]
    [InlineData("White Sea", SeaSpeed.VerySlow)]
    public void A_match_gets_an_exact_copy(string name, SeaSpeed sea)
    {
        Map worked = Map.WorkedOut(name, sea);
        Map copy = new(name, 7, MatchMode.Bases, sea);
        // The places that the seed chooses are the only difference.
        (Fields.At<Map, Vent[]>("Vents")(ref worked), Fields.At<Map, int[]>("Salvage")(ref worked)) = (copy.Vents, copy.Salvage);
        Assert.Null(Form<Map>.The.Differs(new Twins(), ref worked, ref copy));
    }

    /// <summary>What a match does to its map must not reach another one, not even through a list that is empty now.</summary>
    [Fact]
    public void Two_matches_on_the_same_land_share_nothing_that_can_change()
    {
        Match[] matches = [.. new ulong[] { 1, 2 }.Select(seed => new Match(MatchSetup.Teams(seed, "Great Delta", "4v4", BotLevel.Hard, false, MatchMode.Bases)))];
        Dictionary<object, int>[] things = [.. matches.Select(m => new Origin(m).Numbers)];
        Assert.Equal([], things[0].Keys.Where(things[1].ContainsKey).Where(t => t is not Array { Length: 0 }).Select(t => t.GetType().Name));
        for (int t = 0; t < 1200; t++) matches[0].Step();
        Match later = new(matches[1].Setup);
        Assert.Null(MatchState.Difference(matches[1], later));
    }
}
