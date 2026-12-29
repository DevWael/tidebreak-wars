using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Who searches for a way on a large map begins again when the ground changes, but only when it changes for him: a house on land is nothing to a ship.</summary>
public class GroundVersionTests
{
    private static readonly Mover[] Movers = [Mover.Land, Mover.Hover, Mover.Ship, Mover.Foot];

    [Theory]
    [InlineData("Practice for eight")]
    [InlineData("Storm Coast")]
    [InlineData("New Coast 1.81025")]
    public void A_search_goes_on_only_when_nothing_has_changed_for_it(string title)
    {
        var map = new Map(title);
        Assert.NotNull(map.Blocks);
        UnitType[] houses = [.. Catalogue.Standard.All.Where(t => t.IsBuilding)];
        var dice = new Random(3);
        var stands = new List<(UnitType Type, int Cell)>();
        int kept = 0, changed = 0;
        for (int n = 0; n < 160; n++)
        {
            bool on = stands.Count < 4 || dice.Next(3) > 0;
            (UnitType type, int cell) = on ? (houses[dice.Next(houses.Length)], (6 + dice.Next(map.Height - 12)) * map.Width + 6 + dice.Next(map.Width - 12)) : stands[dice.Next(stands.Count)];
            if (on && map.Under(type, cell).Any(map.IsBlocked)) continue;
            int[] versions = [.. Movers.Select(map.Blocks!.VersionFor)];
            byte[][] steps = [.. Movers.Select(m => StepsOf(map, m))];
            Blocks.Block[][] blocks = [.. Movers.Select(m => map.Blocks!.For(m).ToArray())];
            map.Block(type, cell, on);
            if (on) stands.Add((type, cell)); else stands.Remove((type, cell));
            for (int m = 0; m < 4; m++)
            {
                bool same = StepsOf(map, Movers[m]).AsSpan().SequenceEqual(steps[m]) && Same(blocks[m], map.Blocks!.For(Movers[m]));
                Assert.Equal(same, map.Blocks!.VersionFor(Movers[m]) == versions[m]);
                if (Movers[m] == Mover.Ship) _ = same ? kept++ : changed++;
            }
        }
        Assert.True(kept > 5 && changed > 5, $"{kept} {changed}");
        var fresh = new Blocks(map);
        foreach (Mover mover in Movers) Assert.True(Same(fresh.For(mover), map.Blocks!.For(mover)), $"{mover}");
    }

    private static byte[] StepsOf(Map map, Mover mover) => [.. Enumerable.Range(0, map.Cells).Select(c => (byte)map.StepsFrom(mover, c))];

    private static bool Same(Blocks.Block[] a, Blocks.Block[] b) => a.Zip(b).All(p => ReferenceEquals(p.First, p.Second)
        || p.First.Of.SequenceEqual(p.Second.Of) && p.First.Parts.SequenceEqual(p.Second.Parts) && p.First.Links.SequenceEqual(p.Second.Links) && p.First.First.SequenceEqual(p.Second.First));
}
