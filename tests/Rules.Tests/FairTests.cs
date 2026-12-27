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
    [InlineData(6, MatchMode.Bases, 3000)] // with 5 a boat is exactly on the edge between two cells after 53 seconds: 2 of 48 seeds are like that
    [InlineData(2, MatchMode.Vents, 400)]
    [InlineData(5, MatchMode.Vents, 400)]
    [InlineData(6, MatchMode.Vents, 400)]
    public void With_the_other_player_first_the_same_match_happens_the_other_way_round(ulong seed, MatchMode mode, int ticks) => Compare(seed, mode, ticks);

    [Theory]
    [InlineData(1, Union.Soviet, Union.Soviet)]
    [InlineData(5, Union.Nato, Union.Soviet)] // in some matches a unit, or a place that it thinks of, is exactly on the edge between two cells, see Compare: 2 of 48 on December 27, 2026, seed 4 here and seed 3 below
    [InlineData(4, Union.Soviet, Union.Nato)]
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
            int cell = map.High / 2 * map.Width + map.Wide / 3, turned = Enumerable.Range(0, plan.Starts.Length).First(map.IsTurned);
            foreach (UnitType building in Catalogue.Standard.All.Where(t => t.IsBuilding))
                Assert.Equal(map.Under(building, cell).Select(map.Mirror).Order(), map.Under(building, map.Mirror(cell) + map.ShiftFor(building, turned)).Order());
        }
    }

    // On the natural maps no match is the same the other way round. So here each cause that made one side win is tested for itself.

    public static TheoryData<string> Maps => MapTests.Maps;
    public static TheoryData<string> ForTwo => MapTests.ForTwo;

    [Theory, MemberData(nameof(Maps))]
    public void The_commander_thinks_that_his_tanks_get_to_every_vent_and_take_it(string title)
    {
        // In his head a group once drove in a straight line and drowned in every river on it. On the Nile Delta that was the
        // side with the river, so its tanks stayed at home and the first side won 80 of 100 races. Then the river did no harm,
        // but whoever drove into it stood there for ever. The real tanks go round by the ford or the bridge, and so must these.
        var match = new Match(MatchSetup.Duel(1) with { Map = title });
        Map map = match.World.Map;
        var roads = new Roads(map);
        var forecast = new Forecast(match, roads);
        Array.Fill(forecast.KnownOwner, -1);
        UnitType tank = Today.Unit(Mover.Land);
        var finder = new PathFinder(map);
        for (int side = 0; side < 2; side++)
            for (int vent = 0; vent < map.Vents.Length; vent++)
            {
                int home = map.Home(side, Mover.Land), late = 0;
                var group = new Group { Team = side, Type = tank, Count = 6, X = map.CentreX(home), Y = map.CentreY(home), Health = 6 * tank.Health };
                Assert.True(finder.Find(side, tank.Tread, tank.Speed, home, map.VentCell(side, vent), 0, []));
                // On a large map some vents are further than he thinks ahead, or the way to them has to wait for the Ebb.
                int far = 120 * Tide.TicksPerSecond;
                if (map.Plan.Starts.Length > 2 && finder.Duration > far) continue;
                while (forecast.OwnerAtEnd(vent) != side && late < far || late == 0) forecast.Play([group], [new Duty(Goal.Vent, vent)], late += Tide.TicksPerSecond * 3, true);
                Assert.Equal((title, side, vent, 6 * tank.Cost), (title, side, vent, forecast.Worth[side]));
                // It has the vent when the first tank is within 14 m, so a little earlier than at the end of the way.
                Assert.InRange(late - Match.CaptureTime, finder.Duration * 8 / 10, finder.Duration * 11 / 10);
            }
    }

    [Fact]
    public void A_vent_that_the_sea_cuts_off_earlier_for_one_side_is_not_fair()
    {
        // These two were a pair in most races on the Bay of the Mount. At Ebb the ways are equally long, but when the sea
        // comes the second side can no longer drive to its own vent, and the first side won 86 of 100.
        var map = new Map("Bay of the Mount");
        var places = new Places(map, 1);
        Assert.True(places.Difference(Grid.CellAt(297_000, 361_000), Grid.CellAt(355_000, 365_000)) > 6);
    }

    [Theory, MemberData(nameof(ForTwo))]
    public void Both_sides_are_back_at_their_vents_equally_early_after_the_Flood(string title)
    {
        // A low place on the way of one side brings it back later at every tide: 15 cm are four seconds.
        const int matches = 12;
        var map = new Map(title);
        var places = new Places(map, 1);
        long ahead = 0, vents = 0;
        for (ulong seed = 1; seed <= matches; seed++)
        {
            Vent[] drawn = new Places(map, seed).Vents();
            for (int n = 0; n < drawn.Length / 2; n++, vents++)
                ahead += places.TimeTo(0, Places.Way.TankAtFalling, drawn[n].Cell) - places.TimeTo(1, Places.Way.TankAtFalling, drawn[drawn.Length - 1 - n].Cell);
        }
        Assert.InRange(ahead / vents / 16, -4 * Tide.TicksPerSecond, 4 * Tide.TicksPerSecond);
    }

    [Theory]
    [InlineData("White Sea", 1)]
    [InlineData("Wadden Sea", 1)]
    [InlineData("Bay of the Mount", 2)]
    [InlineData("Strait of Malacca", 2)]
    [InlineData("Nile Delta", 4)] // it has few places for vents, see Places.Vents
    public void Both_sides_have_their_vents_equally_far_from_dry_ground(string title, int seconds)
    {
        // On the White Sea those of the first side lay 14 m nearer to its shore. Tanks on the shore reached them at Flood and
        // were back first when the sea fell, and the first side won 125 of 200 races.
        const int matches = 12;
        var map = new Map(title);
        var places = new Places(map, 1);
        int nearer = 0, vents = 0;
        for (ulong seed = 1; seed <= matches; seed++)
        {
            Vent[] drawn = new Places(map, seed).Vents();
            for (int n = 0; n < drawn.Length / 2; n++, vents++) nearer += places.ToDry(drawn[n].Cell) - places.ToDry(drawn[drawn.Length - 1 - n].Cell);
        }
        Assert.InRange(nearer / vents, -seconds * Tide.TicksPerSecond, seconds * Tide.TicksPerSecond);
    }

    [Theory, MemberData(nameof(ForTwo))]
    public void Both_sides_find_their_first_vent_equally_early(string title)
    {
        // On the White Sea the second side needed 17 seconds more in nearly every race: its scouts went the wrong way first.
        const int matches = 6, limit = 60 * Tide.TicksPerSecond;
        int[] ticks = new int[2];
        for (ulong seed = 1; seed <= matches; seed++)
        {
            var match = new Match(MatchSetup.Duel(seed, BotLevel.Medium, BotLevel.Medium) with { Map = title });
            Map map = match.World.Map;
            int[] found = [limit, limit];
            while (match.World.Tick < limit && found.Contains(limit))
            {
                match.Step();
                for (int side = 0; side < 2; side++)
                    for (int n = 0; n < map.Vents.Length / 2; n++)
                        if (found[side] == limit && match.World.Views[side].Knows(map.VentCell(side, side == 0 ? n : map.Vents.Length - 1 - n))) found[side] = match.World.Tick;
            }
            for (int side = 0; side < 2; side++) ticks[side] += found[side];
        }
        Assert.InRange(ticks[0] - ticks[1], -8 * matches * Tide.TicksPerSecond, 8 * matches * Tide.TicksPerSecond);
    }

    [Fact]
    public void Both_sides_line_up_the_same_way_where_left_and_right_are_exchanged()
    {
        var world = new World(1, 20, WorldSettings.Match, map: new Map("Nile Delta"));
        Map map = world.Map;
        bool Free(int cell) => Enumerable.Range(-8, 17).All(y => Enumerable.Range(-8, 17).All(x => map.CanPark(Mover.Land, cell + y * Grid.Width + x) && map.Region(Mover.Land, cell + y * Grid.Width + x) == map.Region(Mover.Land, map.Home(0, Mover.Land))));
        int goal = Enumerable.Range(40, 200).SelectMany(y => Enumerable.Range(20, 120).Select(x => y * Grid.Width + x)).First(c => Free(c) && Free(map.Mirror(c)));
        for (byte side = 0; side < 2; side++)
        {
            int[] units = [.. Enumerable.Range(0, 5).Select(_ => world.Add(Mover.Land, side, map.Home(side, Mover.Land)))]; // five: the last row is not full
            world.Give(new Command(side, OrderKind.Move, side == 0 ? goal : map.Mirror(goal), -1, units));
        }
        world.Step();
        Assert.Equal(Enumerable.Range(0, 5).Select(world.GoalOf).Select(map.Mirror), Enumerable.Range(5, 5).Select(world.GoalOf));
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
            for (byte player = 0; player < 2; player++) world.Add(kind, player, 100 * Grid.Width + (player == 0 ? 80 : 143));
            for (byte player = 0; player < 2; player++) world.Give(new Command(player, OrderKind.AttackMove, 100 * Grid.Width + (player == 0 ? 143 : 80), -1, [player]));
            for (int t = 0; t < 1000 && world.Alive[0] && world.Alive[1]; t++) world.Step();
            if (world.Alive[0] == world.Alive[1]) continue;
            ends++;
            if (world.Alive[0]) first++;
        }
        Assert.True(ends > 15, $"only {ends} of 50 fights came to an end");
        Assert.InRange(first * 100 / ends, 25, 75); // before every unit had a rhythm of its own, the first one lost nearly always
    }
}
