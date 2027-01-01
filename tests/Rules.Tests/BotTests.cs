using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the computer player does with its army, and how the levels differ.</summary>
public class BotTests
{
    private static Match Start(ulong seed, BotLevel blue, BotLevel red) => new(Today.Duel(seed, blue, red));

    private static IEnumerable<(int Tick, Command Command)> Orders(Match match, int player) =>
        match.Log.Where(l => l.Command.Player == player && l.Command.Kind != OrderKind.SetAuto);

    [Theory]
    [InlineData(BotLevel.Easy, BotLevel.Hard)]
    [InlineData(BotLevel.Medium, BotLevel.Admiral)]
    public void A_match_can_be_played_again_at_every_level(BotLevel blue, BotLevel red)
    {
        Match first = Start(7, blue, red);
        for (int t = 0; t < 3000; t++) first.Step();
        var replay = new Match(first.Setup, replay: true);
        int next = 0;
        for (int t = 0; t < 3000; t++)
        {
            while (next < first.Log.Count && first.Log[next].Tick == t) replay.Give(first.Log[next++].Command);
            replay.Step();
        }
        Assert.Equal(first.Fingerprint(), replay.Fingerprint());
    }

    [Theory]
    [InlineData(BotLevel.Easy)]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Hard)]
    [InlineData(BotLevel.Admiral)]
    public void No_level_gives_more_orders_than_it_may(BotLevel level)
    {
        Match match = Start(3, level, BotLevel.Easy);
        const int minutes = 3;
        for (int t = 0; t < minutes * 60 * Tide.TicksPerSecond; t++) match.Step();
        Assert.InRange(Orders(match, 0).Count(), 5, Skill.Of(level).OrdersPerMinute * minutes);
    }

    [Fact]
    public void Waves_are_equal_except_where_the_menu_says_so()
    {
        int Wave(BotLevel level)
        {
            var match = new Match(Today.Duel(1, level), replay: true);
            int before = match.ArmySize(0);
            for (int t = 0; t < Match.ReinforceEvery; t++) match.Step();
            return match.ArmySize(0) - before;
        }
        Assert.Equal([3, 4, 4, 5], Enum.GetValues<BotLevel>().Select(Wave));
    }

    [Theory]
    [InlineData(BotLevel.Medium, true)]
    [InlineData(BotLevel.Easy, false)]
    public void A_good_commander_sends_hurt_units_home(BotLevel level, bool sends)
    {
        var match = new Match(Today.Duel(5, level));
        World world = match.World;
        // It has to find a vent first, and an easy commander takes his time.
        int tank = -1;
        for (int t = 0; t < 6000 && (t < 900 || tank < 0); t++)
        {
            match.Step();
            tank = Enumerable.Range(0, world.Count).FirstOrDefault(i => world.Alive[i] && world.Team[i] == 0 && world.Kind[i] == Mover.Tank && !Today.InBase(0, world.CellOf(i)), -1);
        }
        world.Health[tank] = Today.Unit(Mover.Tank).Health * 15;
        int from = match.Log.Count;
        for (int t = 0; t < 200; t++) match.Step();
        bool sent = match.Log.Skip(from).Any(l => l.Command.Kind == OrderKind.Move && l.Command.Units.Contains(world.IdOf(tank)) && Today.InBase(0, l.Command.Cell));
        Assert.Equal(sends, sent);
    }

    [Fact]
    public void Only_a_commander_that_forgets_the_tide_loses_tanks_to_it()
    {
        // One match says little, so this adds up a few of them. The sum only grows, so when it is above what is asked the rest needs no playing.
        int Drowned(BotLevel level, int enough = int.MaxValue)
        {
            int lost = 0;
            Parallel.For(1, 49, seed =>
            {
                if (Volatile.Read(ref lost) > enough) return;
                var match = new Match(Today.Duel((ulong)seed, level));
                for (int t = 0; t < Tide.Cycle; t++) match.Step();
                Interlocked.Add(ref lost, match.World.LostToWater[0]);
            });
            return lost;
        }
        int medium = Drowned(BotLevel.Medium), hard = Drowned(BotLevel.Hard), easy = Drowned(BotLevel.Easy, 2 * Math.Max(medium, hard));
        Assert.True(easy > 2 * medium && easy > 2 * hard, $"lost to the sea: Easy {easy}, Medium {medium}, Hard {hard}");
    }

    [Theory]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Hard)]
    public void Hurt_units_are_not_turned_round_on_their_way_home(BotLevel level)
    {
        int turned = 0, matches = 8; // it differs much from match to match
        Parallel.For(1, matches + 1, seed =>
        {
            Match match = Start((ulong)seed, level, BotLevel.Medium);
            World world = match.World;
            var goingHome = new HashSet<int>();
            for (int t = 0, next = 0; t < 6 * 60 * Tide.TicksPerSecond && match.Winner < 0; t++)
            {
                match.Step();
                for (; next < match.Log.Count; next++)
                {
                    Command order = match.Log[next].Command;
                    if (order.Player != 0 || order.Kind == OrderKind.SetAuto) continue;
                    foreach (int id in order.Units)
                    {
                        if (world.SlotOf(id) is not (>= 0 and var i)) continue; // lost in this very tick
                        if (order.Kind == OrderKind.Move) { if (world.Health[i] < world.TypeOf(i).Health * 35) goingHome.Add(id); }
                        else if (order.Kind == OrderKind.AttackMove && goingHome.Remove(id) && !Today.InBase(0, world.CellOf(i))) Interlocked.Increment(ref turned);
                    }
                }
            }
        });
        Assert.True(turned <= 4 * matches, $"{turned} turned round in {matches} matches");
    }

    [Fact]
    public void Commanders_differ_from_match_to_match()
    {
        Temper[] tempers = [.. Enumerable.Range(1, 30).Select(seed => Start((ulong)seed, BotLevel.Hard, BotLevel.Hard).Bots[1].Temper)];
        Assert.Equal(3, tempers.Distinct().Count());
    }

    [Fact]
    public void Hard_changes_its_opinion_of_the_enemy_during_the_match_and_Medium_does_not()
    {
        Match match = Start(4, BotLevel.Hard, BotLevel.Medium);
        var opinions = new HashSet<int>();
        for (int t = 0; t < 4 * 60 * Tide.TicksPerSecond; t++)
        {
            match.Step();
            opinions.Add(match.Bots[0].Respect);
            Assert.Equal(100, match.Bots[1].Respect);
        }
        Assert.True(opinions.Count > 2, "it should learn from its fights");
        Assert.All(opinions, o => Assert.InRange(o, 60, 180));
    }

    [Fact]
    public void Hard_beats_Easy_from_both_sides()
    {
        int[] winners = new int[2];
        Parallel.For(0, 2, side =>
        {
            Match match = side == 0 ? Start(21, BotLevel.Hard, BotLevel.Easy) : Start(21, BotLevel.Easy, BotLevel.Hard);
            while (match.Winner < 0) match.Step();
            winners[side] = match.Winner;
        });
        Assert.Equal([0, 1], winners);
    }
}
