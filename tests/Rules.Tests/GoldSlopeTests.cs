using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class GoldSlopeTests
{
    /// <summary>Beside the gold there is often a slope. The gate of the refinery then opens onto it, and no truck can stand there: at these three places not one ever unloaded.</summary>
    [Theory]
    [InlineData(0, 161, 525)]
    [InlineData(0, 159, 526)]
    [InlineData(1, 372, 820)]
    public void A_truck_unloads_at_a_refinery_whose_gate_opens_onto_a_slope(int player, int x, int y)
    {
        var match = new Match(new MatchSetup(3, [.. Enumerable.Range(0, 2).Select(p => new PlayerSetup((byte)p, null))], Map: "Storm Coast", Mode: MatchMode.Bases, MapKnown: true));
        World world = match.World;
        Map map = world.Map;
        int type = match.Own(player, Role.GoldRefinery), place = y * map.Width + x, region = map.Region(Mover.Land, map.Home(world.StartOf(player), Mover.Land));
        Assert.True(world.CanPlace(type, place));
        Assert.False(map.CanPark(Mover.Land, place + map.South(world.StartOf(player)) * (world.Types[type].Deep / 2 + 4) * map.Width));
        world.Add(type, (byte)player, place);
        int beside = Enumerable.Range(0, map.Cells).Where(c => map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == region && map.Between(c, place) > 25_000L * 25_000).MinBy(c => map.Between(c, place));
        for (int n = 0; n < 2; n++) world.Add(match.Own(player, Role.GoldTruck), (byte)player, beside);
        for (int t = 0; t < 300 * Tide.TicksPerSecond; t++) match.Step();
        Assert.True(match.Players[player].EarnedFrom(Source.Gold) >= 3000, $"only {match.Players[player].EarnedFrom(Source.Gold)} gold in five minutes");
    }
}
