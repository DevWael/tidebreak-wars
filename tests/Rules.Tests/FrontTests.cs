using System.Reflection;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Who stands in front, and what that is worth to a computer: docs/main-tanks.md.</summary>
public class FrontTests
{
    /// <summary>What a place in front adds for a type, in percent, for a Soviet army of these.</summary>
    private static int Adds(string type, int guns, int tanks, Thought thoughts = Thought.All)
    {
        var match = new Match(MatchSetup.Bases(5, BotLevel.Hard).With("russia", "germany") with { Map = Map.PracticeBases });
        World world = match.World;
        Builder builder = match.BuilderOf(0)!;
        typeof(Builder).GetField("_thoughts", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(builder, thoughts);
        Put("thunderhead", guns);
        Put("bulwark", tanks);
        for (int t = 0; t < 3 * Tide.TicksPerSecond; t++) match.Step();
        return builder.FrontNow(world.Types[world.Types.Find(type)]);

        void Put(string id, int count)
        {
            int kind = world.Types.Find(id), home = world.Map.Home(0, Mover.Land);
            for (int n = 0; count > 0 && n < 4000; n++)
                if (home + (n % 16 - 8) * 3 + (n / 16 - 8) * 3 * world.Map.Width is var at && world.Map.Has(at) && world.CanPlace(kind, at)) { world.Add(kind, 0, at); count--; }
            Assert.Equal(0, count);
        }
    }

    [Fact]
    public void Guns_without_a_front_want_their_main_tank_most()
    {
        int tank = Adds("bulwark", 8, 0), other = Adds("coil-crawler", 8, 0);
        Assert.True(tank >= 170, $"{tank}");
        Assert.InRange(other, 110, tank - 40);
        Assert.Equal(100, Adds("thunderhead", 8, 0));
        Assert.Equal(100, Adds("mule", 8, 0));
    }

    [Fact]
    public void Two_fifths_in_front_are_enough()
    {
        int none = Adds("bulwark", 8, 0), some = Adds("bulwark", 8, 3);
        Assert.InRange(some, 101, none - 20);
        Assert.Equal(100, Adds("bulwark", 8, 10));
    }

    [Fact]
    public void Nobody_needs_a_front_for_nothing_and_without_the_thought_nothing_is_added()
    {
        Assert.Equal(100, Adds("bulwark", 8, 0, Thought.All & ~Thought.Fronts));
        Assert.Equal(100, Adds("bulwark", 0, 4));
    }
}
