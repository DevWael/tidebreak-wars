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

    /// <summary>While the sea fell the computer sent its ships out and called them home again every four seconds: they stood still and ran aground.</summary>
    [Fact]
    public void The_fleet_of_a_computer_is_not_sent_back_and_forth_while_the_sea_falls()
    {
        var match = new Match(MatchSetup.Teams(2, "Storm Coast", "1v1", BotLevel.Hard).With("france", "china") with { Sea = SeaSpeed.Slow });
        var turns = new Dictionary<int, int>(); // of each ship: how often it was sent out right after it was called home
        var home = new Dictionary<int, int>();
        int seen = 0, sent = 0;
        while (match.World.Tick < 16 * 1200 && match.Winner < 0)
        {
            match.Step();
            for (; seen < match.Log.Count; seen++)
            {
                (int tick, Command order) = (match.Log[seen].Tick, match.Log[seen].Command);
                foreach (int id in order.Units)
                {
                    if (match.World.SlotOf(id) is not (>= 0 and var i) || match.World.Kind[i] != Mover.Ship) continue;
                    if (order.Kind is OrderKind.Move or OrderKind.Retreat) home[id] = tick;
                    else if (order.Kind == OrderKind.AttackMove) { sent++; if (tick - home.GetValueOrDefault(id, -1000) < 30 * Tide.TicksPerSecond) turns[id] = turns.GetValueOrDefault(id) + 1; }
                }
            }
        }
        Assert.True(sent > 5, $"only {sent} orders to sail");
        Assert.True(turns.Values.DefaultIfEmpty().Max() <= 3, $"one ship turned round {turns.Values.DefaultIfEmpty().Max()} times");
    }
}
