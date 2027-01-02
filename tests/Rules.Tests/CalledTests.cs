using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What a person is called, with his crest: docs/own-name.md.</summary>
public class CalledTests
{
    private static string Crest(int n) => ((char)(Called.First + n)).ToString();

    [Theory]
    [InlineData("Nour")]
    [InlineData("نور الدين")]
    [InlineData("小龙")]
    [InlineData("Олена")]
    [InlineData("12345678901234567890")]
    public void A_name_comes_through_with_its_crest(string name)
    {
        string called = Called.Of(name, 7);
        var letter = new Unpacking(new Parcel().Text(called).ToArray());
        string read = letter.Text(Post.MostName);
        Assert.Equal((name, 7), (Called.NameOf(read), Called.CrestOf(read)));
    }

    [Fact]
    public void A_name_that_gets_shorter_never_keeps_half_a_letter()
    {
        string name = "No 👩🏽‍🚀e\u0301👨‍👩‍👧";
        var seen = new List<string>();
        while ((name = Called.WithoutLast(name)) != "") { Assert.DoesNotContain('\uFFFD', string.Concat(name.EnumerateRunes())); seen.Add(name); }
        Assert.Equal(["No 👩🏽‍🚀e\u0301", "No 👩🏽‍🚀", "No", "N"], seen);
    }

    [Fact]
    public void A_name_from_before_has_no_crest()
    {
        Assert.Equal(("Nour", -1), (Called.NameOf("Nour"), Called.CrestOf("Nour")));
        Assert.Equal(("", -1), (Called.NameOf(""), Called.CrestOf("")));
        Assert.Equal("Nour", Called.Of(Crest(3) + "Nour", -1));
        Assert.Equal(Crest(4) + "Nour", Called.Of(Crest(3) + "Nour", 4));
    }

    [Fact]
    public void Nothing_wild_stays_in_a_name()
    {
        Assert.Equal("Nour", Called.Clean("\u202E No\nu\u200Fr\u2066\0 ", 20));
        Assert.Equal(Crest(2) + "Nour", Called.Clean(Crest(2) + " No" + Crest(5) + "ur\uE900", 20));
        Assert.Equal("a\u0301\u0301\u0301b", Called.Clean("a" + new string('\u0301', 40) + "b", 20));
        Assert.Equal(20, Called.Clean(new string('x', 500), 20).Length);
        Assert.Equal("", Called.Clean("\u2028\u202E", 20));
        Assert.Equal("../../etc", Called.Clean("../../etc", 20)); // a plain text: no file is ever called by it
    }

    [Fact]
    public void A_long_name_is_cut_between_letters()
    {
        Assert.Equal("aaa", Called.Cut("aaa👩🏽bbb", 4)); // the last letter is two signs, and has no room
        Assert.Equal("aaa👩🏽", Called.Cut("aaa👩🏽bbb", 5));
        Assert.Equal("aaa", Called.Cut("aaa bbb", 4));
    }

    [Fact]
    public void Of_two_equal_names_the_second_gets_a_number_whatever_the_crests_are()
    {
        Assert.Equal(Crest(1) + "Nour 2", Called.Apart(Crest(1) + "Nour", [Crest(5) + "nour"]));
        Assert.Equal("Nour 3", Called.Apart("Nour", ["Nour", "Nour 2"]));
        string longest = new('م', Called.MostLetters), second = Called.Apart(Crest(1) + longest, [longest]);
        Assert.EndsWith(" 2", second);
        Assert.True(second.EnumerateRunes().Count() <= Post.MostName);
        Assert.Equal(1, Called.CrestOf(second));
    }

    [Fact]
    public void Everybody_at_the_table_sees_name_and_crest()
    {
        var host = Session.Host(new UdpCarrier(onlyHere: true), Passport.New(Called.Of("نور", 4), "egypt"), new Table(MatchSetup.Duel(1) with { Players = [] }, [new Chair(ChairKind.Open, 0), new Chair(ChairKind.Open, 1)]), version: "1.0", rules: 7);
        var guest = Session.Join(new UdpCarrier(onlyHere: true), new IPEndPoint(IPAddress.Loopback, host.Port), Passport.New(Called.Of("نور", 9), "egypt"), version: "1.0", rules: 7);
        using (host)
        using (guest)
        {
            for (int n = 0; n < 400 && guest.Table?.Chairs[1].Kind != ChairKind.Person; n++) { host.Look(); guest.Look(); Thread.Sleep(5); }
            Assert.Equal([Called.Of("نور", 4), Called.Of("نور 2", 9)], guest.Table!.Chairs.Select(c => c.Name));
        }
    }

    [Fact]
    public void A_replay_keeps_who_played_and_an_old_one_has_nobody()
    {
        var match = new Match(MatchSetup.Duel(1));
        ReplayHead head = ReplayHead.Of(match, 0, ReplayResult.Left) with { Match = "m", Played = DateTime.UtcNow, Persons = new() { [0] = Called.Of("小龙", 3) } };
        Assert.True(head.MakesSense);
        Assert.False((head with { Persons = new() { [9] = "x" } }).MakesSense);
        string json = System.Text.Json.JsonSerializer.Serialize(head);
        Assert.Equal(Called.Of("小龙", 3), System.Text.Json.JsonSerializer.Deserialize<ReplayHead>(json)!.Persons![0]);
        string old = System.Text.Json.JsonSerializer.Serialize(head with { Persons = null }).Replace("\"Persons\":null,", "").Replace(",\"Persons\":null", "");
        Assert.DoesNotContain("Persons", old);
        Assert.Null(System.Text.Json.JsonSerializer.Deserialize<ReplayHead>(old)!.Persons);
    }
}
