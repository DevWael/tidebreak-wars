using System.Diagnostics;
using Xunit;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

namespace TidebreakWars.Rules.Tests;

/// <summary>Whoever goes to an open match takes the whole match from a stranger. What he sends may be anything. docs/open-matches.md</summary>
public class OpenHostTests
{
    [Fact]
    public void A_damaged_match_of_a_stranger_is_refused_quickly_and_takes_no_memory()
    {
        var match = new Match(new MatchSetup(3, [.. Enumerable.Range(0, 4).Select(n => new PlayerSetup((byte)(n % 2), BotLevel.Easy))], Map: Map.PracticeEight, Mode: MatchMode.Bases));
        MatchState state = MatchState.Begin(match);
        for (int n = 0; n < 300; n++) match.Step();
        byte[] good = state.Save();
        long began = GC.GetAllocatedBytesForCurrentThread();
        MatchState.Load(good);
        long usual = GC.GetAllocatedBytesForCurrentThread() - began, most = 0;
        var dice = new Random(5);
        double longest = 0;
        int refused = 0, broke = 0;
        for (int n = 0; n < 60; n++)
        {
            byte[] bad = [.. good];
            int where = n % 3 == 0 ? Math.Min(400, bad.Length) : bad.Length; // the set-up stands at the beginning
            for (int k = dice.Next(1, 12); k > 0; k--) bad[dice.Next(where)] = (byte)(dice.Next(2) == 0 ? 0xFF : dice.Next(256));
            if (n % 10 == 0) bad = bad[..dice.Next(bad.Length)];
            began = GC.GetAllocatedBytesForCurrentThread();
            var wall = Stopwatch.StartNew();
            // A fingerprint does not count everything, so some are taken. They may break, and the game goes back to the page then: but they never hold it up.
            try
            {
                MatchState taken = MatchState.Load(bad);
                try { for (int k = 0; k < 100; k++) taken.Match.Step(); } catch (Exception problem) when (problem is not OutOfMemoryException) { broke++; }
            }
            catch (BrokenSaveException) { refused++; }
            (longest, most) = (Math.Max(longest, wall.Elapsed.TotalSeconds), Math.Max(most, GC.GetAllocatedBytesForCurrentThread() - began));
        }
        Assert.True(longest < 15 && most < usual * 4, $"{good.Length} bytes, {usual} usual, {most} most, {longest:F1} s, {broke} broke");
        Assert.InRange(refused, 30, 60);
    }

    [Fact]
    public void A_small_parcel_does_not_unfold_without_an_end()
    {
        byte[] small = Pack.Small(new byte[Post.MostState + 1000]);
        Assert.Throws<BadParcelException>(() => Pack.Large(small));
        small = Pack.Small(new byte[1000]);
        small[0] = 0xFF; small[1] = 0xFF;                           // it says that it is longer than it is
        Assert.Throws<BadParcelException>(() => Pack.Large(small));
    }
}
