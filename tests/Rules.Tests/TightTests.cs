using Xunit;
using TidebreakWars.Rules;

namespace TidebreakWars.Rules.Tests;

/// <summary>What Tight packs comes back exactly, also when it is nothing like land.</summary>
public class TightTests
{
    private const int Wide = 90, High = 350;

    [Theory]
    [InlineData("flat")]
    [InlineData("hills")]
    [InlineData("noise")]
    [InlineData("cliffs")]
    public void EverythingComesBack(string like)
    {
        var dice = new Random(7);
        short[] heights = [.. Enumerable.Range(0, Wide * High).Select(n => like switch
        {
            "flat" => (short)-300,
            "hills" => (short)(2000 * Math.Sin(n % Wide / 9.0) * Math.Cos(n / Wide / 17.0) + dice.Next(3)),
            "cliffs" => (short)(n / 40 % 3 == 0 ? short.MinValue : n / 7 % 2 == 0 ? short.MaxValue : dice.Next(50)),
            _ => (short)dice.Next(short.MinValue, short.MaxValue + 1),
        })];
        byte[] kinds = [.. Enumerable.Range(0, Wide * High).Select(n => (byte)(like == "flat" ? 3 : like == "hills" ? heights[n] / 700 & 31 : dice.Next(32)))];
        byte[][] shares = [new byte[Wide * High * 4], new byte[Wide * High * 4]];
        for (int n = 0; n < Wide * High * 8; n++) shares[n & 1][n / 2] = (byte)(like == "flat" ? n % 5 * 8 : like == "hills" && n / 640 % 3 > 0 ? 24 : dice.Next(32) * 8);

        byte[] packed = Tight.WriteNumbers(heights, Wide, High);
        Assert.True(Tight.Is(packed));
        Assert.Equal(heights, Tight.ReadNumbers(packed, Wide, High));
        Assert.Equal(kinds, Tight.ReadKinds(Tight.WriteKinds(kinds, Wide, High), Wide, High));
        byte[][] back = Tight.ReadShares(Tight.WriteShares(shares, Wide, High), Wide, High);
        Assert.Equal(shares[0], back[0]);
        Assert.Equal(shares[1], back[1]);
    }

    [Fact]
    public void ADamagedBlockIsNoticed()
    {
        short[] heights = [.. Enumerable.Range(0, Wide * High).Select(n => (short)(n * 7919 % 100))];
        byte[] packed = Tight.WriteNumbers(heights, Wide, High);
        for (int n = 1; n < 40; n++)
        {
            byte[] bad = [.. packed];
            bad[^(n * 13)] ^= 0x10;
            Assert.Throws<FormatException>(() => Tight.ReadNumbers(bad, Wide, High));
        }
        Assert.Throws<FormatException>(() => Tight.ReadNumbers(packed[..^2], Wide, High));
        Assert.Throws<FormatException>(() => Tight.ReadNumbers(packed, Wide + 2, High));
    }
}
