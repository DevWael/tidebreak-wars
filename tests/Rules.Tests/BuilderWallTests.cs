using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>How the computers build walls: with gates, where the ground helps, and never so that they shut themselves in.</summary>
public class BuilderWallTests
{
    private static Match Play(string map, BotLevel level, ulong seed, int players, int minutes, bool rich)
    {
        var match = new Match(new MatchSetup(seed, [.. Enumerable.Range(0, players).Select(n => new PlayerSetup((byte)n, level))], Map: map, Mode: MatchMode.Bases, UnlimitedMoney: rich));
        for (int t = 0; t < minutes * 60 * Tide.TicksPerSecond && match.Winner < 0; t++) match.Step();
        return match;
    }

    /// <summary>Whether a tank still gets from the front of a base to that of another player, through its own gates or none.</summary>
    private static bool GetsOut(Match match, int player, int other)
    {
        World world = match.World;
        var finder = new PathFinder(world.Map) { Margin = 100, Breaks = 1200, ReservedUntil = [.. Enumerable.Range(0, world.Sides).Select(_ => new int[world.Map.Cells])] };
        int from = Place(player), to = Place(other);
        return finder.Find(world.SideOf(player), Tread.Tracks, 150, from, to, world.Tick, []);

        // Open ground near the front: something may stand right there.
        int Place(int p) => Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.CanPark(Mover.Land, c) && world.Map.NeverCloses(Mover.Land, c) && world.Map.Region(Mover.Land, c) == world.Map.Region(Mover.Land, world.Map.Home(world.StartOf(p), Mover.Land))).MinBy(c => world.Map.Between(c, world.Map.Front(world.StartOf(p))));
    }

    [Theory]
    [InlineData("Strait of Malacca", BotLevel.Hard, 3)]
    [InlineData("Wadden Sea", BotLevel.Admiral, 5)]
    [InlineData("Wadden Sea", BotLevel.Easy, 8)]
    public void Walls_of_a_computer_have_gates_and_shut_nobody_in(string map, BotLevel level, ulong seed)
    {
        Match match = Play(map, level, seed, 2, 8, rich: true);
        World world = match.World;
        Assert.NotEmpty(world.Walls);
        foreach (IGrouping<int, Wall> line in world.Walls.GroupBy(w => w.Line)) Assert.Contains(line, w => w.Gate || w.Gone);
        if (match.Winner >= 0) return;
        for (int p = 0; p < 2; p++) Assert.True(GetsOut(match, p, 1 - p), $"player {p}");
    }

    [Fact]
    public void Four_on_a_large_map_build_walls_and_get_out()
    {
        Match match = Play("Storm Coast", BotLevel.Hard, 2, 4, 7, rich: true);
        Assert.NotEmpty(match.World.Walls);
        if (match.Winner >= 0) return;
        for (int p = 0; p < 4; p++) if (!match.Players[p].Out) Assert.True(GetsOut(match, p, (p + 1) % 4), $"player {p}");
    }

    [Fact]
    public void A_race_for_vents_has_no_walls()
    {
        var match = new Match(MatchSetup.Duel(3, BotLevel.Medium, BotLevel.Medium));
        for (int t = 0; t < 2000 && match.Winner < 0; t++) match.Step();
        Assert.Empty(match.World.Walls);
        Assert.False(match.World.Map.HasWalls);
    }
}
