using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>One may build around the bases of allies too.</summary>
public class AllyGroundTests
{
    /// <summary>Persons only. The sides of the four players, one digit each.</summary>
    private static Match People(string sides) => new(new MatchSetup(4, [.. sides.Select(s => new PlayerSetup((byte)(s - '0'), null))], Map: Map.PracticeEight, Mode: MatchMode.Bases, MapKnown: true));

    private static int Hall(Match match, int player) => Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.Player[i] == player && match.World.TypeOf(i).Role == Role.Command);

    /// <summary>The place nearest to a base where a player may put something, or -1.</summary>
    private static int Near(Match match, int player, Role role, int around)
    {
        Map map = match.World.Map;
        int type = match.Own(player, role);
        return Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Between(c, around) < 120_000L * 120_000).OrderBy(c => map.Between(c, around)).ThenBy(c => c).FirstOrDefault(c => match.CheckPlace(player, type, c, false) == Site.Fine, -1);
    }

    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }

    [Theory]
    [InlineData(Role.Power)]
    [InlineData(Role.Turret)]
    [InlineData(Role.Factory)]
    public void An_ally_gives_ground_and_an_enemy_none(Role role)
    {
        Match match = People("0011");
        Run(match, 2);
        int ally = match.World.CellOf(Hall(match, 1)), enemy = match.World.CellOf(Hall(match, 2));
        Assert.True(Near(match, 0, role, ally) >= 0);
        Assert.True(Near(match, 1, role, match.World.CellOf(Hall(match, 0))) >= 0);
        Assert.Equal(-1, Near(match, 0, role, enemy));
        // Even when he sees the ground there.
        match.World.Add(match.Own(0, Role.Scout), 0, enemy + 40);
        Run(match, 20);
        Assert.Equal(-1, Near(match, 0, role, enemy));
    }

    [Fact]
    public void A_yard_in_his_harbour_and_an_extractor_on_a_vent_beside_him()
    {
        Match match = People("0011");
        World world = match.World;
        Run(match, 2);
        int ally = world.CellOf(Hall(match, 1)), harbour = world.Map.Harbour(world.StartOf(1));
        world.Add(match.Own(1, Role.Warship), 1, harbour);
        Run(match, 20);
        Assert.True(Near(match, 0, Role.Yard, harbour) is >= 0 and var yard && world.Map.Between(yard, ally) <= 121_000L * 121_000);
        int vent = Enumerable.Range(0, world.Map.Vents.Length).OrderBy(v => world.Map.Between(world.Map.Vents[v].Cell, ally)).First(), cell = world.Map.Vents[vent].Cell;
        world.Add(match.Own(1, Role.Tank), 1, cell + 6);
        Run(match, 10 * Tide.TicksPerSecond);
        Assert.Equal(Site.Fine, match.CheckPlace(0, match.Own(0, Role.Extractor), cell, false));
    }

    [Fact]
    public void Without_allies_nothing_is_different()
    {
        Match match = People("0123");
        Run(match, 2);
        for (int other = 1; other < 4; other++) Assert.Equal(-1, Near(match, 0, Role.Power, match.World.CellOf(Hall(match, other))));
    }

    [Fact]
    public void What_stands_there_stays_when_the_base_of_the_ally_falls()
    {
        Match match = People("0011");
        World world = match.World;
        Run(match, 2);
        int hall = Hall(match, 1), ally = world.CellOf(hall), plant = match.Own(0, Role.Power), cell = Near(match, 0, Role.Power, ally);
        match.Players[0].Queue.Add(new Job(plant, world.IdOf(Hall(match, 0)), 0, world.Types[plant].BuildTicks, JobState.Ready));
        match.Give(new Command(0, OrderKind.Place, cell, -1, [], Type: plant));
        Run(match, 2);
        int mine = Enumerable.Range(0, world.Count).Single(i => world.Alive[i] && world.Player[i] == 0 && world.Type[i] == plant);
        Assert.Equal(cell, world.CellOf(mine));
        world.Harm(hall, 100_000_000);
        Run(match, 5);
        Assert.False(world.Alive[hall]);
        Assert.True(world.Alive[mine]);
        Assert.Equal(-1, Near(match, 0, Role.Power, ally));
    }

    [Fact]
    public void Who_has_lost_his_base_builds_a_new_one_beside_his_ally()
    {
        Match match = People("0011");
        World world = match.World;
        Run(match, 2);
        int ally = world.CellOf(Hall(match, 1)), factory = world.Add(match.Own(0, Role.Factory), 0, Near(match, 0, Role.Factory, world.CellOf(Hall(match, 0))));
        world.Harm(Hall(match, 0), 100_000_000);
        Run(match, 3);
        Assert.True(match.LacksCommand(0));
        Assert.Equal(world.IdOf(factory), match.MakerFor(0, match.Own(0, Role.Command)));
        Assert.True(Near(match, 0, Role.Command, ally) >= 0);
        // Without anything that could make one he gets none, there or elsewhere.
        world.Remove(factory);
        Assert.Equal(Lack.NoMaker, match.WhyNot(0, match.Own(0, Role.Command)));
    }

    [Fact]
    public void A_match_of_two_against_two_is_saved_with_it()
    {
        Match match = new(MatchSetup.Teams(3, Map.PracticeEight, "2v2", BotLevel.Hard));
        MatchState state = MatchState.Begin(match);
        Run(match, 3000);
        Match other = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, other));
        Run(match, 400);
        Run(other, 400);
        Assert.Equal(match.Fingerprint(), other.Fingerprint());
    }
}
