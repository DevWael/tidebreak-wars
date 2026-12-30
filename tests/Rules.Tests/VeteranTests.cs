using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What annoyed somebody who has played such games for years: docs/veteran.md.</summary>
public class VeteranTests
{
    private const int Second = Tide.TicksPerSecond;

    private static MatchSetup People(string map, ulong seed) => new(seed, [.. Enumerable.Range(0, 2).Select(p => new PlayerSetup((byte)p, null))], Map: map, Mode: MatchMode.Bases);

    /// <summary>How broad a group is across its way, in metres, once it is well under way.</summary>
    private static int Breadth(OrderKind order, bool abreast, out bool arrived)
    {
        var world = new World(5, 60, WorldSettings.Match);
        if (!abreast) world.Wits[0] &= ~Wit.Abreast;
        int home = Today.Home(0, Mover.Tank), start = home - 16, goal = home + 24, most = 0;
        int[] squad = [.. Enumerable.Range(0, 12).Select(n => world.Add(Mover.Foot, 0, start + (n / 6 - 1) * 2 + (n % 6 - 3)))];
        for (int t = 0; t < 2 * Second; t++) world.Step();
        world.Give(new Command(0, order, goal, -1, squad));
        for (int t = 0; t < 120 * Second; t++)
        {
            world.Step();
            if (squad.Count(world.IsMoving) == squad.Length && t > 3 * Second) most = Math.Max(most, (squad.Max(i => world.Y[i]) - squad.Min(i => world.Y[i])) / 1000);
        }
        arrived = squad.All(i => world.Order[i] == OrderKind.None);
        return most;
    }

    [Theory]
    [InlineData(OrderKind.Move)]
    [InlineData(OrderKind.AttackMove)]
    public void A_group_goes_side_by_side(OrderKind order)
    {
        int now = Breadth(order, true, out bool there), before = Breadth(order, false, out bool then);
        Assert.True(there, $"not everybody arrived; in single file: {then}; {now} m and {before} m broad");
        Assert.True(now >= before + 3, $"{now} m broad, and {before} m in single file");
    }

    [Fact]
    public void Retreat_goes_home_from_dry_ground_and_a_computer_keeps_the_old_order()
    {
        var match = new Match(People("Sunken Harbour", 3));
        World world = match.World;
        Map map = world.Map;
        int home = world.CellOf(Enumerable.Range(0, world.Count).First(i => world.Player[i] == 0 && world.TypeOf(i).Role == Role.Command));
        int away = Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.NeverCloses(Mover.Land, c) && map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, map.Home(world.StartOf(0), Mover.Land)) && map.Between(c, home) > 150_000L * 150_000).OrderBy(c => map.Between(c, home)).First();
        int one = world.Add(match.Own(0, Role.Tank), 0, away), other = world.Add(match.Own(0, Role.Tank), 0, away);
        match.Give(new Command(0, OrderKind.Retreat, home, -1, [world.IdOf(one)]));
        match.Give(new Command(0, OrderKind.Retreat, -1, -1, [world.IdOf(other)]));
        for (int t = 0; t < 120 * Second; t++) match.Step();
        Assert.True(map.Between(world.CellOf(one), home) < 45_000L * 45_000, $"{Numbers.Sqrt(map.Between(world.CellOf(one), home)) / 1000} m from home");
        Assert.True(map.Between(world.CellOf(other), away) < 30_000L * 30_000);
    }

    [Fact]
    public void Retreat_leaves_the_flats_first()
    {
        var match = new Match(People("Sunken Harbour", 3));
        World world = match.World;
        Map map = world.Map;
        int start = map.Home(world.StartOf(0), Mover.Land);
        int low = Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && !map.NeverCloses(Mover.Land, c) && map.UntilClosed(Mover.Land, c, 0) > 60 * Second && map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, start)).OrderBy(c => map.Between(c, start)).First();
        int tank = world.Add(match.Own(0, Role.Tank), 0, low);
        match.Give(new Command(0, OrderKind.Retreat, start, -1, [world.IdOf(tank)]));
        for (int t = 0; t < 60 * Second; t++) match.Step();
        Assert.True(map.NeverCloses(Mover.Land, world.CellOf(tank)));
    }

    /// <summary>A finished extractor cannot be put down before a vent is held. Until then the next building is made, and afterwards the queue waits for its place as always.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_finished_extractor_without_a_vent_holds_up_nobody(bool holds)
    {
        var match = new Match(Today.Bases(1) with { StartMoney = 50_000 });
        World world = match.World;
        int hall = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 0 && world.TypeOf(i).IsCore), extractor = world.Types.Find("brine-extractor"), plant = world.Types.Find("fusion-plant");
        if (holds) match.Owner[0] = 0;
        foreach (int type in (int[])[extractor, plant]) match.Give(new Command(0, OrderKind.Build, -1, -1, [world.IdOf(hall)], Type: type));
        for (int t = 0; t < world.Types[extractor].BuildTicks + 100; t++) match.Step();
        Assert.True(match.Players[0].Queue[0] is { Ready: true });
        Assert.Equal(holds ? 0 : 1, Math.Sign(match.Players[0].Queue[1].Work));
    }
}
