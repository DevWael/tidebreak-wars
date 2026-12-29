using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Friends keep a little air between them, so that one can count them.</summary>
public class RoomTests
{
    private static readonly int Home = Today.Home(1, Mover.Land);

    private static (World World, int[] Units) Sent(string id, int count, bool room, int across, int seconds)
    {
        var world = new World(1, 60, WorldSettings.WithBases);
        if (!room) Array.Fill(world.Wits, Wit.All & ~Wit.Room);
        int[] units = [.. Enumerable.Range(0, count).Select(n => world.Add(world.Types.Find(id), 1, Home + n % 4 * 4 + n / 4 * 4 * world.Map.Width))];
        world.Give(new Command(1, OrderKind.Move, Home - across, -1, [.. units.Select(world.IdOf)]));
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) world.Step();
        return (world, units);
    }

    /// <summary>From the middle of one to the middle of the next, in parts of what both need up to the bow.</summary>
    private static double Closest(World world, int[] units) => units.Min(a => units.Where(b => b != a).Min(b => Math.Sqrt(world.DistanceBetween(a, b)) / (world.TypeOf(a).Reach + world.TypeOf(b).Reach)));

    [Theory]
    [InlineData("hornets")]
    [InlineData("shrike")]
    [InlineData("boar")]
    public void Aircraft_that_were_sent_to_one_place_do_not_hang_over_each_other(string id)
    {
        (World world, int[] units) = Sent(id, 12, true, 30, 40);
        Assert.True(Closest(world, units) > 0.9, $"{Closest(world, units):F2}");
        (world, units) = Sent(id, 12, false, 30, 40);
        Assert.True(Closest(world, units) < 0.9, $"{Closest(world, units):F2}: without it this test proves nothing");
    }

    [Fact]
    public void Two_at_the_same_spot_come_apart()
    {
        var world = new World(1, 60, WorldSettings.WithBases);
        int type = world.Types.Find("hornets"), one = world.Add(type, 1, Home), other = world.Add(type, 1, Home);
        for (int t = 0; t < 200; t++) world.Step();
        Assert.True(Closest(world, [one, other]) > 0.9);
    }
}
