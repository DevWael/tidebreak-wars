using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>At high water the guns of ships reach further. docs/sea-power.md</summary>
public class SeaPowerTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Harbour = Today.Home(0, Mover.Ship);

    /// <summary>Two that lie so many metres beside each other in the harbour, held there. What the second one has lost.</summary>
    private static int Lost(SeaSpeed sea, string shooter, string other, int metres)
    {
        var world = new World(1, 60, WorldSettings.WithBases, map: new Map(sea: sea));
        int one = world.Add(Types.Find(shooter), 0, Harbour), two = world.Add(Types.Find(other), 1, Harbour);
        (world.Stances[one], world.Stances[two]) = (Stance.HoldGround, Stance.HoldFire);
        world.OpenEyes(mapKnown: true, light: false);
        for (int t = 0; t < 20 * Tide.TicksPerSecond; t++)
        {
            foreach (int i in (int[])[one, two]) (world.X[i], world.Y[i]) = (world.Map.CentreX(Harbour) + (i == two ? metres * 1000 : 0), world.Map.CentreY(Harbour));
            world.Step();
        }
        return world.TypeOf(two).Health * 100 - world.Health[two];
    }

    [Theory]
    [InlineData(SeaSpeed.LowWater, 66, true)]
    [InlineData(SeaSpeed.LowWater, 80, false)]
    [InlineData(SeaSpeed.HighWater, 80, true)]
    [InlineData(SeaSpeed.HighWater, 92, false)]
    public void A_ship_reaches_a_quarter_further_at_high_water(SeaSpeed sea, int metres, bool hits) => Assert.Equal(hits, Lost(sea, "lamplighter", "drawbridge", metres) > 0);

    [Fact]
    public void Only_what_floats_does_and_only_as_long_as_the_sea_is_high()
    {
        var world = new World(1, 60, WorldSettings.WithBases);
        int ship = world.Add(Types.Find("lamplighter"), 0, Harbour), tank = world.Add(Types.Find("halberd"), 0, Today.Home(0, Mover.Land)), turret = world.Add(Types.Find("sentinel-turret"), 0, Today.Home(0, Mover.Land) + 20), harpoons = world.Add(Types.Find("harpoon-pier"), 0, Harbour + 30);
        int[] usual = [world.RangeOf(ship), world.RangeOf(tank), world.RangeOf(turret), world.RangeOf(harpoons)];
        bool was = false;
        for (int t = 0; t < Tide.Cycle; t += 1)
        {
            world.Step();
            bool high = Tide.Phase(world.Tick) == TidePhase.Flood;
            was |= high;
            Assert.Equal(high ? usual[0] * (100 + World.Lift) / 100 : usual[0], world.RangeOf(ship));
            Assert.Equal(high ? usual[3] * (100 + World.Lift) / 100 : usual[3], world.RangeOf(harpoons));
            Assert.Equal((usual[1], usual[2]), (world.RangeOf(tank), world.RangeOf(turret)));
        }
        Assert.True(was);
        Assert.Equal(usual[0] * (100 + World.Lift) / 100, world.RangeAtHighWater(0, world.Type[ship]));
    }
}
