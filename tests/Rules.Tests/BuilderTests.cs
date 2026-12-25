using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The first opponent for matches with bases.</summary>
public class BuilderTests
{
    private const int Minute = 60 * Tide.TicksPerSecond;

    [Theory]
    [InlineData(BotLevel.Easy, 3)]
    [InlineData(BotLevel.Easy, 4)] // the seed decides how large its first army shall be, and Easy likes small ones
    [InlineData(BotLevel.Easy, 6)]
    [InlineData(BotLevel.Hard, 3)]
    public void It_builds_a_base_and_beats_somebody_who_does_nothing(BotLevel level, ulong seed)
    {
        var match = new Match(Today.Bases(seed, null, level));
        bool army = false;
        while (match.Winner < 0 && match.World.Tick < 30 * Minute)
        {
            match.Step();
            if (match.World.Tick % 100 == 0) army |= Enumerable.Range(0, match.World.Count).Any(i => match.World.Alive[i] && match.World.Team[i] == 1 && match.World.TypeOf(i) is { IsBuilding: false, Damage: > 0 } && match.World.Born[i] > 0);
        }
        Assert.Equal((1, true), (match.Winner, army));
    }

    [Fact]
    public void It_pays_for_everything()
    {
        var match = new Match(Today.Bases(5, BotLevel.Medium, BotLevel.Admiral));
        for (int t = 0; t < 6 * Minute; t++)
        {
            match.Step();
            foreach (PlayerState player in match.Players) Assert.True(player.Money >= 0);
        }
        foreach (PlayerState player in match.Players) Assert.Equal(6000 + player.Earned - player.Spent, player.Money);
    }

    [Fact]
    public void It_does_not_react_to_what_it_cannot_see()
    {
        List<(int, OrderKind, int, int)> Play(bool secret)
        {
            var match = new Match(Today.Bases(8, null, BotLevel.Hard));
            if (secret)
            {
                // A large army and two more buildings in the far corner of the other base, where nobody comes in this time.
                for (int n = 0; n < 20; n++) match.World.Add(match.World.Types.Find("halberd"), 0, 30 * Grid.Width + 25);
                match.World.Add(match.World.Types.Find("fusion-plant"), 0, 25 * Grid.Width + 40);
            }
            for (int t = 0; t < 3 * Minute / 2; t++) match.Step();
            Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Team[i] == 0 && match.World.Type[i] == 0 && match.World.Views[1].HasMet(i) && match.World.CellOf(i) % Grid.Width < 40);
            return [.. match.Log.Where(l => l.Command.Player == 1).Select(l => (l.Tick, l.Command.Kind, l.Command.Cell, l.Command.Type))];
        }
        List<(int, OrderKind, int, int)> open = Play(false);
        Assert.NotEmpty(open);
        Assert.Equal(open, Play(true));
    }

    [Fact]
    public void It_does_not_explore_the_same_way_in_every_match()
    {
        // It did, and on Wadden Sea one way led past salvage earlier: that side was ahead in nearly every match. These matches
        // have their vents and salvage in the same places.
        static string Places(Map map) => string.Join(" ", map.Vents.Select(v => v.Cell).Concat(map.Salvage));
        string same = Places(new Map(Map.WaddenSea, 1));
        ulong[] seeds = [1, 26, 30, 46, 118];
        Assert.All(seeds, s => Assert.Equal(same, Places(new Map(Map.WaddenSea, s))));
        var ways = new HashSet<string>();
        foreach (ulong seed in seeds)
        {
            var match = new Match(MatchSetup.Bases(seed, BotLevel.Hard, BotLevel.Hard));
            World world = match.World;
            string way = "";
            while (world.Tick < 45 * Tide.TicksPerSecond)
            {
                match.Step();
                if (world.Tick % 200 == 0) way += string.Join(" ", Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == 0 && world.Kind[i] == Mover.Hover).Select(i => $"{world.X[i] / 20_000},{world.Y[i] / 20_000}")) + "|";
            }
            ways.Add(way);
        }
        Assert.True(ways.Count >= 4, $"only {ways.Count} ways in 5 matches");
    }
}
