using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Patrol and Escort are orders of the player: measured, they do not help the computer (docs/rules.md).</summary>
public class BuilderPatrolTests
{
    [Theory]
    [InlineData(BotLevel.Easy)]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Hard)]
    public void The_computer_gives_neither(BotLevel level)
    {
        var match = new Match(Today.Bases(7, level, level) with { StartMoney = 20_000 });
        while (match.World.Tick < 8 * 60 * Tide.TicksPerSecond && match.Winner < 0) match.Step();
        Assert.NotEmpty(match.Log);
        Assert.DoesNotContain(match.Log, l => l.Command.Kind is OrderKind.Patrol or OrderKind.Escort);
    }
}
