using TidebreakWars.Commanders;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Which line a crew says: short ones mostly, and never one twice in a row.</summary>
public class AnswersTests
{
    private static List<int> Say(double[] seconds, int times)
    {
        var random = new Random(7);
        var answers = new Answers(random.Next);
        return [.. Enumerable.Range(0, times).Select(_ => answers.Next("v_tank_select", seconds))];
    }

    [Fact]
    public void ALongLineComesAtMostEveryFourthTime()
    {
        double[] seconds = [1.0, 3.1, 0.9, 1.2, 2.4];
        List<int> said = Say(seconds, 2000);
        int[] longs = [.. said.Select((line, at) => (line, at)).Where(s => seconds[s.line] > Answers.Long).Select(s => s.at)];
        Assert.True(longs.Length > 100, $"only {longs.Length} long lines: they shall still be heard");
        Assert.All(longs.Zip(longs.Skip(1)), pair => Assert.True(pair.Second - pair.First >= 4));
        Assert.True(longs[0] >= Answers.Between);
        Assert.Equal(seconds.Length, said.Distinct().Count());
    }

    [Theory]
    [InlineData(1.0, 1.1, 1.2)]
    [InlineData(2.0, 3.0, 2.5)] // a language with long lines only
    [InlineData(1.0, 3.0, 2.5)] // one short line: it must not repeat itself, so a long one comes earlier
    public void NobodySaysTheSameTwiceInARow(params double[] seconds)
    {
        List<int> said = Say(seconds, 500);
        Assert.All(said.Zip(said.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.Equal(seconds.Length, said.Distinct().Count());
    }

    [Fact]
    public void AnOnlyLineIsSaidAgain() => Assert.Equal([0, 0, 0], Say([2.0], 3));
}
