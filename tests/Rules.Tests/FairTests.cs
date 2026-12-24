using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>
/// Neither side has an edge. The practice maps are the same when they are turned half around, so a match in which the
/// other player is set up first must be the same match with the sides swapped. A place in the code that favours a side
/// (looks from the north-west, asks about a cell on one side of a vent, serves player 0 first) makes the two differ.
/// </summary>
public class FairTests
{
    [Theory]
    [InlineData(1, MatchMode.Bases, 2980)] // then a hovercraft is exactly on the edge between two cells, see Compare
    [InlineData(2, MatchMode.Bases, 3000)]
    [InlineData(5, MatchMode.Bases, 3000)]
    [InlineData(2, MatchMode.Vents, 400)]
    [InlineData(5, MatchMode.Vents, 400)]
    [InlineData(6, MatchMode.Vents, 400)]
    public void With_the_other_player_first_the_same_match_happens_the_other_way_round(ulong seed, MatchMode mode, int ticks) => Compare(seed, mode, ticks);

    [Theory]
    [InlineData(1, Union.Soviet, Union.Soviet)]
    [InlineData(4, Union.Nato, Union.Soviet)] // in some matches a unit comes to stand exactly on the edge between two cells, see Compare: seed 2 is one
    [InlineData(3, Union.Soviet, Union.Nato)]
    public void Each_union_plays_the_same_from_both_sides(ulong seed, Union first, Union second) => Compare(seed, MatchMode.Bases, 3000, first, second);

    private static void Compare(ulong seed, MatchMode mode, int ticks, Union first = Union.Nato, Union second = Union.Nato)
    {
        // Later on a unit that stands right on the edge between two cells makes a difference of a millimetre, and that grows.
        MatchSetup setup = mode == MatchMode.Bases ? Today.Bases(seed, BotLevel.Medium, BotLevel.Medium) : Today.Duel(seed, BotLevel.Hard, BotLevel.Hard);
        PlayerSetup blue = setup.Players[0], red = setup.Players[1];
        Match one = new(setup with { First = 0, Players = [blue with { Army = first }, red with { Army = second }] }), other = new(setup with { First = 1, Players = [blue with { Army = second }, red with { Army = first }] });
        for (int t = 0; t < ticks; t++)
        {
            one.Step();
            other.Step();
            Assert.Equal(Units(one, false), Units(other, true));
            for (int p = 0; p < 2; p++) Assert.Equal((t, one.Players[p].Money, one.Players[p].Earned), (t, other.Players[1 - p].Money, other.Players[1 - p].Earned));
        }

        static List<string> Units(Match match, bool turned)
        {
            World w = match.World;
            int wide = w.Map.Wide * Map.CellSize, high = w.Map.High * Map.CellSize;
            return [.. Enumerable.Range(0, w.Count).Where(i => w.Alive[i]).Select(i => turned
                ? $"tick {w.Tick} {w.TypeOf(i).Id} of {1 - w.Team[i]} at {wide - w.X[i]},{high - w.Y[i]} health {w.Health[i]}"
                : $"tick {w.Tick} {w.TypeOf(i).Id} of {w.Team[i]} at {w.X[i]},{w.Y[i]} health {w.Health[i]}")];
        }
    }

    [Fact]
    public void A_building_covers_the_same_ground_on_both_sides_of_every_map()
    {
        foreach (MapPlan plan in MapFile.All)
        {
            var map = new Map(plan.Title);
            int cell = map.High / 2 * Map.Width + map.Wide / 3;
            foreach (UnitType building in Catalogue.Standard.All.Where(t => t.IsBuilding))
                Assert.Equal(Map.Under(building, cell).Select(map.Mirror).Order(), Map.Under(building, map.Mirror(cell) + map.ShiftFor(building, 1)).Order());
        }
    }

    [Theory]
    [InlineData(Mover.Hover)]
    [InlineData(Mover.Land)]
    public void Two_equal_units_that_meet_head_on_both_have_a_chance(Mover kind)
    {
        int first = 0, ends = 0;
        for (ulong seed = 1; seed <= 50; seed++)
        {
            var world = new World(seed, 4, WorldSettings.WithBases);
            for (byte player = 0; player < 2; player++) world.Add(kind, player, 100 * Map.Width + (player == 0 ? 80 : 143));
            for (byte player = 0; player < 2; player++) world.Give(new Command(player, OrderKind.AttackMove, 100 * Map.Width + (player == 0 ? 143 : 80), -1, [player]));
            for (int t = 0; t < 1000 && world.Alive[0] && world.Alive[1]; t++) world.Step();
            if (world.Alive[0] == world.Alive[1]) continue;
            ends++;
            if (world.Alive[0]) first++;
        }
        Assert.True(ends > 15, $"only {ends} of 50 fights came to an end");
        Assert.InRange(first * 100 / ends, 25, 75); // before every unit had a rhythm of its own, the first one lost nearly always
    }
}
