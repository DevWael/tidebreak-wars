using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>Nobody acts on what his side cannot see: not a unit, not an order, not the computer player.</summary>
public class HiddenTests(ITestOutputHelper output)
{
    private static int Cell(int x, int y) => y * Map.Width + x;
    private static readonly int OnCliff = Cell(80, 45), BelowCliff = Cell(98, 62); // 50 m apart

    private static World Two(Mover blue, int blueCell, Mover red, int redCell, Stance stance = Stance.HoldGround)
    {
        var world = new World(1, 10, WorldSettings.Match);
        world.Stances[world.Add(blue, 0, blueCell)] = stance;
        world.Stances[world.Add(red, 1, redCell)] = stance;
        world.OpenEyes();
        return world;
    }

    [Fact]
    public void A_tank_does_not_aim_at_an_enemy_above_it_until_he_shoots()
    {
        // The blue tank stands on the cliff and holds its fire, the red one below.
        World world = Two(Mover.Tank, OnCliff, Mover.Tank, BelowCliff);
        world.Stances[0] = Stance.HoldFire;
        for (int t = 0; t < 100; t++) { world.Step(); Assert.Equal(-1, world.Aim[1]); }
        Assert.True(world.Views[0].CanSee(1));
        world.Stances[0] = Stance.HoldGround;
        int answered = -1;
        for (int t = 0; t < 100 && answered < 0; t++) { world.Step(); if (world.Aim[1] == 0) answered = t; }
        Assert.InRange(answered, 1, 60);
    }

    [Fact]
    public void An_attack_goes_to_where_the_target_was_last_seen_and_then_gives_up()
    {
        World world = Two(Mover.Tank, Cell(100, 100), Mover.Hover, Cell(138, 94), Stance.HoldFire);
        world.Give(new Command(0, OrderKind.Attack, -1, 1, [0]));
        world.Give(new Command(1, OrderKind.Move, Cell(195, 98), -1, [1]));
        int lost = -1;
        bool looked = false;
        for (int t = 0; t < 1200 && (t == 0 || world.Order[0] == OrderKind.Attack); t++)
        {
            world.Step();
            if (lost < 0 && !world.Views[0].CanSee(1)) lost = world.Tick;
            looked |= lost > 0 && world.Views[0].Vision.Sees(world.Views[0].LastSeen(1).X, world.Views[0].LastSeen(1).Y);
        }
        Assert.True(lost > 0);
        Assert.Equal(OrderKind.None, world.Order[0]);
        Assert.False(world.Views[0].CanSee(1));
        (int x, int y, _, _) = world.Views[0].LastSeen(1);
        Assert.True(looked, "it looked at the place before it gave up");
        Assert.True(Math.Abs(world.X[1] - x) + Math.Abs(world.Y[1] - y) > 20_000);
    }

    [Fact]
    public void Nobody_can_attack_what_he_has_never_seen()
    {
        World world = Two(Mover.Tank, Cell(100, 100), Mover.Tank, Cell(195, 98));
        world.Give(new Command(0, OrderKind.Attack, -1, 1, [0]));
        world.Step();
        Assert.Equal(OrderKind.None, world.Order[0]);
    }

    [Fact]
    public void A_building_stays_as_it_was_last_seen_until_somebody_looks_again()
    {
        int plant = Catalogue.Standard.Find("fusion-plant"), site = Map.Home(1, Mover.Land);
        var world = new World(1, 10, WorldSettings.Match);
        world.Stances[world.Add(Mover.Hover, 0, site + 20)] = Stance.HoldFire;
        int building = world.Add(plant, 1, site);
        world.OpenEyes();
        TeamView blue = world.Views[0];
        Assert.True(blue.CanSee(building));
        int health = world.Health[building];

        void Send(int cell) { world.Give(new Command(0, OrderKind.Move, cell, -1, [0])); for (int t = 0; t < 700; t++) world.Step(); }
        Send(Map.Home(0, Mover.Land));
        Assert.False(blue.CanSee(building));
        Assert.True(blue.Remembers(building));
        // It is hit and then lost, and blue does not know.
        world.Health[building] = 1;
        for (int t = 0; t < 40; t++) world.Step();
        Assert.Equal(health, blue.LastSeen(building).Health);
        typeof(World).GetMethod("Destroy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(world, [building, EventKind.Destroyed, -1]);
        for (int t = 0; t < 20 * Tide.TicksPerSecond; t++) world.Step();
        Assert.True(blue.Remembers(building) && blue.LastSeen(building).Health == health);
        Send(site + 20);
        Assert.False(blue.Remembers(building));
    }

    [Fact]
    public void Who_keeps_shooting_stays_in_sight()
    {
        World world = Two(Mover.Tank, OnCliff, Mover.Tank, BelowCliff);
        world.Health[1] = int.MaxValue / 2; // it has to last
        world.Health[0] = int.MaxValue / 2;
        while (!world.Views[1].CanSee(0)) world.Step();
        for (int t = 0; t < 400; t++) { world.Step(); Assert.True(world.Views[1].CanSee(0), $"gone at tick {world.Tick}"); }
    }

    // Two matches, and in one of them the target is lost where nobody sees it. Until somebody looks, both must be the same.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_attack_does_not_tell_that_its_target_was_lost_out_of_sight(bool orderedAfterwards)
    {
        World[] worlds = [Two(Mover.Tank, Cell(100, 100), Mover.Hover, Cell(138, 94), Stance.HoldFire), Two(Mover.Tank, Cell(100, 100), Mover.Hover, Cell(138, 94), Stance.HoldFire)];
        foreach (World world in worlds)
        {
            world.Give(new Command(1, OrderKind.Move, Cell(195, 98), -1, [1]));
            if (!orderedAfterwards) world.Give(new Command(0, OrderKind.Attack, -1, 1, [0]));
            while (world.Views[0].CanSee(1)) world.Step();
        }
        typeof(World).GetMethod("Destroy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(worlds[1], [1, EventKind.Drowned, -1]);
        for (int t = 0; t < 400; t++)
        {
            foreach (World world in worlds)
            {
                if (orderedAfterwards && t == 10) world.Give(new Command(0, OrderKind.Attack, -1, 1, [0]));
                if (t == 250) world.Add(Mover.Hover, 1, Map.Home(1, Mover.Hover)); // it must not get the slot that somebody still thinks about
                world.Step();
            }
            if (worlds[0].Views[0].CanSee(1)) break;
            string one = $"{State(worlds[0], 0)} {worlds[0].Order[0]}", two = $"{State(worlds[1], 0)} {worlds[1].Order[0]}";
            Assert.True(one == two, $"after {t} ticks {one} but {two}");
        }
    }

    // The strong one. A match between two computers is played twice. In the second one an enemy that blue cannot see
    // is put somewhere else where blue cannot see him. Until blue meets him, blue must know, order and do the same.
    [Theory]
    [InlineData(1, 300)]
    [InlineData(2, 900)]
    [InlineData(3, 1700)]
    [InlineData(4, 2500)]
    [InlineData(9, 3300)]
    [InlineData(6, 4100)]
    [InlineData(8, 5200)]
    public void Moving_an_enemy_nobody_sees_changes_nothing_for_the_other_side(int seed, int when)
    {
        // Sometimes nobody is hidden at that moment, or blue finds him at once. Then another match says more.
        for (int match = seed; match < seed + 60; match += 10) if (CompareWithOneMoved(match, when) > 25) return;
        Assert.Fail("no match in which a hidden enemy could be moved for a while");
    }

    /// <summary>For how many ticks both matches could be compared.</summary>
    private int CompareWithOneMoved(int seed, int when)
    {
        var both = new Match(MatchSetup.Duel((ulong)seed, BotLevel.Hard, BotLevel.Hard));
        for (int t = 0; t < when + 200; t++) both.Step();
        var red = both.Log.Where(l => l.Command.Player == 1).ToList();

        Match one = OnlyBlueThinks(seed), two = OnlyBlueThinks(seed);
        int next = 0, compared = 0, moved = -1;
        for (int t = 0; t < when + 200; t++)
        {
            if (t == when) moved = MoveSomebodyHidden(two.World, seed);
            for (; next < red.Count && red[next].Tick == t; next++) { one.Give(red[next].Command); two.Give(red[next].Command); }
            one.Step();
            two.Step();
            if (moved < 0) continue;
            if (one.World.Views[0].CanSee(moved) || two.World.Views[0].CanSee(moved)) break;
            // His friends may do something else without him. From when blue can see that, blue may do something else too.
            if (Enumerable.Range(0, one.World.Count).Any(i => one.World.Team[i] == 1 && (one.World.Views[0].CanSee(i) || two.World.Views[0].CanSee(i)) && State(one.World, i) != State(two.World, i))) break;
            compared++;
            Assert.Equal(one.World.Views[0].Fingerprint(), two.World.Views[0].Fingerprint());
            for (int i = 0; i < one.World.Count; i++)
                if (one.World.Team[i] == 0) Assert.True(State(one.World, i) == State(two.World, i), $"tick {t}: unit {i} {one.World.Kind[i]} order {one.World.Order[i]} is {State(one.World, i)} but {State(two.World, i)}; waiting {one.World.Waiting} and {two.World.Waiting}, searched {one.World.CellsSearched} and {two.World.CellsSearched}");
            Assert.Equal(Blue(one), Blue(two));
        }
        output.WriteLine($"unit {moved} was somewhere else for {compared} ticks");
        return compared;
    }

    private static (int, int, int, int, int) State(World world, int i) => (world.X[i], world.Y[i], world.Health[i], world.Aim[i], world.Destination(i));

    private static Match OnlyBlueThinks(int seed) => new(MatchSetup.Duel((ulong)seed, BotLevel.Hard));

    private static List<string> Blue(Match match) => [.. match.Log.Where(l => l.Command.Player == 0).Select(l => $"{l.Tick} {l.Command.Kind} {l.Command.Cell} {l.Command.Target} {string.Join(',', l.Command.Units)}")];

    private static int MoveSomebodyHidden(World world, int seed)
    {
        TeamView blue = world.Views[0];
        var dice = new Random64((ulong)seed);
        int[] hidden = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == 1 && !blue.Witnessed(i))];
        if (hidden.Length == 0) return -1;
        for (int tries = 0; tries < 5000; tries++)
        {
            int unit = hidden[dice.Next(hidden.Length)], cell = dice.Next(Map.Cells);
            long dx = Map.CentreX(cell) - world.X[unit], dy = Map.CentreY(cell) - world.Y[unit];
            // Far from its friends too, because blue may see those and they would step aside.
            if (blue.Sees(cell) || world.Map.IsClosed(world.Kind[unit], cell, world.Tick) || dx * dx + dy * dy < 30_000L * 30_000) continue;
            if (Enumerable.Range(0, world.Count).Any(i => i != unit && world.Alive[i] && (blue.CanSee(i) && Near(world, i, world.X[unit], world.Y[unit], 60_000) || Near(world, i, Map.CentreX(cell), Map.CentreY(cell), world.Team[i] == 0 ? 140_000 : 60_000)))) continue;
            (world.X[unit], world.Y[unit]) = (Map.CentreX(cell), Map.CentreY(cell));
            return unit;
        }
        return -1;
    }

    private static bool Near(World world, int unit, long x, long y, long reach) => (world.X[unit] - x) * (world.X[unit] - x) + (world.Y[unit] - y) * (world.Y[unit] - y) < reach * reach;

    [Theory]
    [InlineData(BotLevel.Easy)]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Hard)]
    [InlineData(BotLevel.Admiral)]
    public void The_computer_finds_the_vents_before_it_sends_an_army_there(BotLevel level)
    {
        var match = new Match(MatchSetup.Duel(11, null, level));
        TeamView view = match.World.Views[1];
        int read = 0, found = -1;
        for (int t = 0; t < 4800; t++)
        {
            bool[] knew = [.. match.World.Map.Vents.Select(vent => view.Knows(vent.Cell))];
            match.Step();
            for (; read < match.Log.Count; read++)
            {
                Command order = match.Log[read].Command;
                if (order.Kind != OrderKind.AttackMove) continue;
                for (int v = 0; v < 3; v++) if (!knew[v]) Assert.True(World.DistanceTo(order.Cell, match.World.Map.Vents[v].Cell) > 20_000L * 20_000, $"it sent units to {match.World.Map.Vents[v].Name} before it had found it");
            }
            if (found < 0 && match.World.Map.Vents.All(vent => view.Knows(vent.Cell))) found = t;
        }
        output.WriteLine($"{level}: all vents found after {found / 20} s, {view.Vision.KnownPercent}% of the map known after 4 minutes");
        Assert.InRange(found, 1, level == BotLevel.Easy ? 4799 : 2400);
        Assert.True(view.Vision.KnownPercent > 60);
    }

    [Fact]
    public void The_way_on_the_screen_says_nothing_about_ground_nobody_has_explored()
    {
        var match = new Match(MatchSetup.Duel(1));
        TeamView view = match.World.Views[0];
        var forecast = new RouteForecast(match.World);
        UnitType tank = Today.Unit(Mover.Tank), ship = Today.Unit(Mover.Ship);
        int start = Map.Home(0, Mover.Tank), blind = 0;
        for (int goal = 5; goal < Map.Cells; goal += 997)
            foreach ((UnitType type, int from) in new[] { (tank, start), (ship, Map.Home(0, Mover.Ship)) })
            {
                RouteLeg leg = RouteForecast.Veil(forecast.Plan(0, type, from, 1500, [(OrderKind.Move, goal)])[0], view.Knows);
                if (!leg.Blind) { Assert.All(leg.Points, p => Assert.True(view.Knows(p.Cell))); if (!leg.Found) Assert.True(view.Knows(goal)); continue; }
                blind++;
                Assert.True(leg.Found);
                Assert.All(leg.Points.SkipLast(1), p => Assert.True(view.Knows(p.Cell)));
                Assert.Equal((goal, Risk.None), (leg.Points[^1].Cell, leg.Points[^1].Risk));
            }
        Assert.True(blind > 30);
    }

    [Fact]
    public void A_match_with_a_known_map_can_be_played_too()
    {
        var match = new Match(MatchSetup.Duel(3, BotLevel.Hard, BotLevel.Easy) with { MapKnown = true });
        Assert.All(match.World.Map.Vents, vent => Assert.True(match.World.Views[0].Knows(vent.Cell)));
        for (int t = 0; t < 1200; t++) match.Step();
        Assert.True(match.Points[0] > 0);
    }
}
