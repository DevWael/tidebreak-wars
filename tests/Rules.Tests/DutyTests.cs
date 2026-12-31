using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>Drills for what units do: orders and abilities. docs/drills.md</summary>
public class DutyTests(ITestOutputHelper output)
{
    /// <summary>Of a mixed army of forty, so many may fail: who finds no place in a crowd. One unit alone never fails.</summary>
    private const int OfAnArmy = 4;

    public static TheoryData<string> Orders => [.. OrderDrill.All.Select(o => o.Name)];
    public static TheoryData<string> Firsts => [.. OrderDrill.Firsts];

    [Theory]
    [MemberData(nameof(Orders))]
    public void Everybody_does_what_he_was_told(string order) => Look(OrderDrill.RunAll((o, _) => o == order, threads: 2));

    [Theory]
    [MemberData(nameof(Firsts))]
    public void A_new_order_counts_whatever_they_did_before(string first) => Look(OrderDrill.RunAll((o, _) => o.StartsWith(first + ">"), threads: 2));

    private void Look(List<DutyResult> all)
    {
        output.WriteLine(DutyResult.Head);
        foreach (DutyResult one in all) output.WriteLine(one.ToString());
        Assert.NotEmpty(all);
        Assert.All(all, r => Assert.True(r.Failed <= (r.Count > 1 ? OfAnArmy : 0), r.ToString()));
        Assert.All(all, r => Assert.True(r.Wasted == 0 && r.Blind < 5 && r.Suffers < 5 && r.Astray < 20, r.ToString()));
    }

    [Fact]
    public void Every_ability_does_what_its_card_says()
    {
        List<Promise> all = AbilityDrill.RunAll();
        Assert.True(all.Count > 350);
        Assert.Empty(all.Where(p => !p.Holds).Select(p => p.ToString()));
    }

    /// <summary>What was wrong before, so that nobody makes a drill easier by mistake.</summary>
    [Theory]
    [InlineData("retreat", "skiff-lancer")]
    [InlineData("retreat", "turtle")]
    [InlineData("mend", "skiff-lancer")]
    [InlineData("mend", "colossus")]
    [InlineData("attack-move", "riflemen")]
    [InlineData("behind-wall", "riflemen")]
    public void It_was_wrong_before(string order, string unit)
    {
        DutyResult now = OrderDrill.Run(order, unit, 1)!, before = OrderDrill.Run(order, unit, 1, without: Wit.Obeys)!;
        Assert.True(now.Failed == 0, now.ToString());
        Assert.True(before.Failed == 1, before.ToString());
    }

    [Fact]
    public void A_mixed_group_shares_one_line()
    {
        DutyResult now = OrderDrill.Run("line", "army", 1)!, before = OrderDrill.Run("line", "army", 1, without: Wit.Obeys)!;
        Assert.True(now.Failed == 0 && before.Failed >= 4, $"{now}\n{before}");
    }
}
