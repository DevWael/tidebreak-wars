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
                for (int n = 0; n < 20; n++) match.World.Add(match.World.Types.Find("halberd"), 0, 30 * Map.Width + 25);
                match.World.Add(match.World.Types.Find("fusion-plant"), 0, 25 * Map.Width + 40);
            }
            for (int t = 0; t < 3 * Minute / 2; t++) match.Step();
            Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Team[i] == 0 && match.World.Type[i] == 0 && match.World.Views[1].HasMet(i) && match.World.CellOf(i) % Map.Width < 40);
            return [.. match.Log.Where(l => l.Command.Player == 1).Select(l => (l.Tick, l.Command.Kind, l.Command.Cell, l.Command.Type))];
        }
        List<(int, OrderKind, int, int)> open = Play(false);
        Assert.NotEmpty(open);
        Assert.Equal(open, Play(true));
    }
}
