using System.Net;
using System.Net.Sockets;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Finding a match in the same house, with real sockets on this computer.</summary>
public class HouseCallTests
{
    private static int _port = 48_100;
    private readonly int _at = Interlocked.Increment(ref _port);

    private static Table Table() => new(new MatchSetup(0, [], Map: "Storm Coast", Mode: MatchMode.Bases), [new Chair(ChairKind.Open, 0), new Chair(ChairKind.Open, 1), new Chair(ChairKind.Computer, 1), new Chair(ChairKind.Open, 0)]);

    private static Session Host(string name, string version = "1.0") => Session.Host(new UdpCarrier(onlyHere: true), Passport.New(name), Table(), version: version, rules: 7);

    private static bool Until(Func<bool> done, params Action[] all)
    {
        for (int n = 0; n < 1000; n++) { foreach (Action one in all) one(); if (done()) return true; Thread.Sleep(5); }
        return false;
    }

    [Fact]
    public void An_open_match_is_found_with_all_that_one_wants_to_know()
    {
        using Session host = Host("Nour");
        using var door = new HouseDoor(host, _at);
        using var search = new HouseSearch(Passport.New("Guest"), _at);
        Assert.False(door.IsOpen);
        Assert.True(Until(() => search.Found.Count == 1, host.Look, () => door.Look(), () => search.Look()));
        Invitation found = search.Found[0];
        Assert.Equal(("Nour", "Storm Coast", 1, 3, 7UL, "1.0", false, false), (found.Host, found.Map, found.People, found.Places, found.Rules, found.Version, found.Runs, found.Mine));
        Assert.Equal(host.Port, found.At.Port);
    }

    [Fact]
    public void Two_matches_on_one_computer_are_both_found_and_each_stands_there_once()
    {
        using Session one = Host("One"), two = Host("Two");
        using HouseDoor first = new(one, _at), second = new(two, _at);
        using var search = new HouseSearch(Passport.New("Guest"), _at);
        Assert.True(Until(() => search.Found.Count >= 2, () => first.Look(), () => second.Look(), () => search.Look()));
        Until(() => false || search.Found.Count > 2, () => first.Look(), () => second.Look(), () => search.Look());
        Assert.Equal(["One", "Two"], search.Found.Select(f => f.Host));
    }

    [Fact]
    public void A_match_that_is_gone_leaves_the_list_and_nobody_listens_any_more()
    {
        long now = 0;
        Session host = Host("Nour");
        using var door = new HouseDoor(host, _at);
        using var search = new HouseSearch(Passport.New("Guest"), _at);
        Assert.True(Until(() => search.Found.Count == 1, () => now += 5, () => door.Look(now), () => search.Look(now)));
        host.Dispose();
        door.Look(now);
        Assert.False(door.IsOpen);
        now += 3000;
        search.Look(now);
        Assert.Single(search.Found);
        now += 1000;
        Assert.True(search.Look(now));
        Assert.Empty(search.Found);
        using Socket free = HouseCall.Open(_at, false); // the port is free again
    }

    [Fact]
    public void Who_was_in_a_match_sees_that_he_can_come_back_and_others_do_not()
    {
        Passport friend = Passport.New("Friend");
        using Session host = Host("Nour"), guest = Session.Join(new UdpCarrier(onlyHere: true), new IPEndPoint(IPAddress.Loopback, host.Port), friend, version: "1.0", rules: 7);
        Assert.True(Until(() => guest.Stage == Stage.Table, host.Look, guest.Look));
        guest.Wish(guest.Table!.Chairs[guest.Chair] with { Ready = true });
        Assert.True(Until(() => host.Table!.Missing == null, host.Look, guest.Look));
        Assert.True(host.Start(3));
        Assert.True(Until(() => host.Setup != null, host.Look, guest.Look));
        using var door = new HouseDoor(host, _at);
        using HouseSearch his = new(friend, _at), other = new(Passport.New("Friend"), _at);
        Assert.True(Until(() => his.Found.Count == 1 && other.Found.Count == 1, host.Look, () => door.Look(), () => his.Look(), () => other.Look()));
        Assert.True(his.Found[0] is { Runs: true, Mine: true, Places: 2 });
        Assert.True(other.Found[0] is { Runs: true, Mine: false });
    }

    [Fact]
    public void Nonsense_gets_no_answer_and_does_no_harm()
    {
        using Session host = Host("Nour");
        using var door = new HouseDoor(host, _at);
        door.Look();
        using var stranger = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var dice = new Random(5);
        var question = new Parcel().Raw("TBWH"u8).Byte(0).Long(1).Long(2).ToArray();
        for (int n = 0; n < 300; n++)
        {
            byte[] letter = n % 3 == 0 ? new byte[dice.Next(700)] : n % 3 == 1 ? question[..dice.Next(question.Length)] : [.. question, 9];
            if (n % 3 == 0) dice.NextBytes(letter);
            stranger.Send(letter, new IPEndPoint(IPAddress.Loopback, _at));
            door.Look();
        }
        Thread.Sleep(50);
        door.Look();
        Assert.Equal(0, stranger.Available);
        stranger.Send(question, new IPEndPoint(IPAddress.Loopback, _at));
        Assert.True(Until(() => stranger.Available > 0, () => door.Look()));
    }

    [Fact]
    public void Answers_that_nobody_asked_for_are_not_believed()
    {
        using var search = new HouseSearch(Passport.New("Guest"), _at);
        using Socket liar = HouseCall.Open(_at, true);
        search.Look();
        var letter = new byte[512];
        IPEndPoint from = null!;
        int length = -1;
        Assert.True(Until(() => (length = HouseCall.Receive(liar, letter, out from)) > 0, () => { }));
        void Answer(ulong question, int port, string map) => HouseCall.Send(liar, from, new Parcel().Raw("TBWH"u8).Byte(1).Long(question).Long(9).Num(port).Text("Liar").Text(map).Num(1).Num(2).Long(7).Text("1").Yes(false).Yes(false).Yes(false));
        ulong asked = BitConverter.ToUInt64(letter, 5);
        Answer(asked + 1, 100, "Storm Coast");
        Answer(asked, 0, "Storm Coast");
        Thread.Sleep(30);
        search.Look();
        Assert.Empty(search.Found);
        Answer(asked, 100, "Storm Coast");
        Assert.True(Until(() => search.Found.Count == 1, () => search.Look()));
    }

    [Theory]
    [InlineData("192.168.1.20", "192.168.1.20:47816")]
    [InlineData(" 192.168.1.20:5000 ", "192.168.1.20:5000")]
    [InlineData("[2001:db8::1]:5000", "[2001:db8::1]:5000")]
    [InlineData("2001:db8::1", "[2001:db8::1]:47816")]
    [InlineData("192.168.1.20:70000", null)]
    [InlineData("192.168.1.20:", null)]
    [InlineData(":5000", null)]
    [InlineData("", null)]
    [InlineData("0.0.0.0", null)]
    [InlineData("a b c", null)]
    public async Task An_address_can_be_typed_in_every_usual_way(string text, string? expected) => Assert.Equal(expected, (await HouseCall.Find(text))?.ToString());

    [Theory]
    [InlineData("192.168.0.4", true)]
    [InlineData("10.1.2.3", true)]
    [InlineData("172.20.1.1", true)]
    [InlineData("127.0.0.1", true)]
    [InlineData("172.32.1.1", false)]
    [InlineData("8.8.8.8", false)]
    public void Only_the_house_gets_an_answer(string address, bool house) => Assert.Equal(house, HouseCall.IsOfHouse(IPAddress.Parse(address)));
}
