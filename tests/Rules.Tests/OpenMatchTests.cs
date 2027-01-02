using Xunit;
using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

namespace TidebreakWars.Rules.Tests;

/// <summary>Open matches: whoever looks for one finds it without a code, and nobody who comes in can spoil it. docs/open-matches.md</summary>
public class OpenMatchTests
{
    private long _now;
    private readonly Town _town;
    private readonly string[] _roots;
    private readonly List<Participant> _all = [];
    public OpenMatchTests() { _town = new Town(() => _now, 9); _roots = BookNode.In(_town, seed: 9).Roots; }

    private Participant Host(RouterKind kind, int computers = 3, bool watch = false, string map = Map.PracticeEight, string name = "Nour")
    {
        ICarrier inner = _town.Build(kind).Computer(out FarSettings settings, _roots);
        TableCode code = TableCode.Draw();
        code.Make();
        Session session = Session.Host(new FarCarrier(inner, code, () => _now, settings with { LetsAllIn = false }), Passport.New(name), Villages.Table(1, computers, map), settings: new Settings(AtOnce: true), clock: () => _now, rules: 1);
        session.SetOpen(true, watch);
        var host = new Participant(name, session, BotLevel.Easy);
        _all.Add(host);
        return host;
    }

    private OpenSearch Search(Town.House house) { ICarrier inner = house.Computer(out FarSettings settings, _roots); return new OpenSearch(inner, 1, () => _now, settings); }
    private OpenSearch Search(RouterKind kind) => Search(_town.Build(kind));

    private void Play(int milliseconds, params OpenSearch[] looks)
    {
        for (long end = _now + milliseconds; _now < end; _now += 5) { _town.Look(); foreach (OpenSearch one in looks) one.Look(); foreach (Participant each in _all) each.Look(_now, 1_000_000); }
    }

    private Participant Join(OpenSearch search, OpenMatch match, string name, Passport? who = null)
    {
        var guest = new Participant(name, Session.Join(search, match, who ?? Passport.New(name), clock: () => _now, rules: 1), BotLevel.Easy);
        _all.Add(guest);
        return guest;
    }

    // The host packs the match beside the game, on the clock of the wall.
    private void Until(Func<bool> done, int seconds = 60)
    {
        var wall = System.Diagnostics.Stopwatch.StartNew();
        while (!done() && wall.Elapsed.TotalSeconds < seconds) { Play(20); Thread.Sleep(10); }
        Assert.True(done(), string.Join("\n", _all.SelectMany(p => p.Session.Log.TakeLast(12).Select(l => $"{p.Name} {p.Session.Stage} {p.Session.Refusal} {l}"))));
    }

    [Theory]
    [InlineData(RouterKind.Usual, RouterKind.Usual)]
    [InlineData(RouterKind.Usual, RouterKind.Provider)]
    [InlineData(RouterKind.Open, RouterKind.Each)]
    public void An_open_match_is_found_and_joined_by_one_press(RouterKind one, RouterKind other)
    {
        Participant host = Host(one);
        Play(3000);
        Assert.True(host.Session.Start(5));
        Play(8000);
        Assert.Equal(Stage.Playing, host.Session.Stage);
        OpenSearch search = Search(other);
        Play(10_000, search);
        OpenMatch match = Assert.Single(search.Found);
        Assert.Equal(("Nour", 1, 3, 3, WayKind.Good), (match.Card.Host, match.Card.People, match.Card.Computers, match.Card.Free, match.Way));
        Participant guest = Join(search, match, "Sami");
        Until(() => guest.Session.Stage == Stage.Playing);
        Assert.True(guest.Session is { Watches: true, Open: true, MayWatch: false });
        Assert.Equal([1, 2, 3], guest.Session.FreeArmies);
        guest.Session.Ask(3);
        Play(1500);
        Assert.Equal((false, 3), (guest.Session.Watches, guest.Session.Player));
        Assert.True(host.Session.IsStranger(3));
        Assert.Empty(host.Session.Knocks);
        Play(5000);
        Assert.Equal(host.Match!.World.Tick / 100, guest.Match!.World.Tick / 100);
    }

    // ---- Somebody in the match who wants to spoil it ----

    /// <summary>A match that runs, and a guest in it who leads the army 3.</summary>
    private (Participant Host, Participant Guest) Begun(bool watch = false, RouterKind house = RouterKind.Usual)
    {
        Participant host = Host(RouterKind.Usual, watch: watch);
        Play(3000);
        Assert.True(host.Session.Start(5));
        Play(6000);
        return (host, Comes("Sami", 3, house));
    }

    private Participant Comes(string name, int army, RouterKind house = RouterKind.Usual) => Comes(name, army, _town.Build(house));
    private Participant Comes(string name, int army, Town.House house)
    {
        OpenSearch search = Search(house);
        for (int n = 0; n < 30 && search.Found.Count == 0; n++) Play(1000, search);
        Participant guest = Join(search, Assert.Single(search.Found), name);
        Until(() => guest.Session.Stage == Stage.Playing);
        if (army < 0) return guest;
        guest.Session.Ask(army);
        Play(1500);
        Assert.Equal(army, guest.Session.Player);
        return guest;
    }

    private static int Ticks(Participant one) => one.Match!.World.Tick;
    private static bool Led(Participant host, int player) => host.Session.PersonOf(player) is null or { Presence: Presence.Led };

    [Fact]
    public void Pause_and_speed_belong_to_the_host()
    {
        (Participant host, Participant guest) = Begun();
        guest.Session.Say(new Parcel(Word.SetPace).Num(400).Yes(true));
        Play(1000);
        Assert.Equal((100, -1), (host.Session.Percent, host.Session.PausedBy));
        host.Session.SetPace(200, false);
        Play(1000);
        Assert.Equal(200, guest.Session.Percent);
    }

    [Fact]
    public void Wrong_fingerprints_stop_nobody()
    {
        (Participant host, Participant guest) = Begun();
        int before = Ticks(host);
        long began = _now;
        for (int n = 0; n < 30; n++) { guest.Session.Say(new Parcel(Word.Print).Num(Ticks(host) / 100 * 100).Long((ulong)n)); Play(1000); }
        Assert.InRange(Ticks(host) - before, (_now - began) / 50 - 20, (_now - began) / 50 + 20);
        Assert.True(guest.Session.Stage == Stage.Refused && Led(host, 3), $"{guest.Session.Stage} {guest.Session.Refusal} {Ticks(host)} {Ticks(guest)}\n{string.Join("\n", host.Session.Log.Concat(guest.Session.Log.Select(l => "   " + l)))}");
    }

    [Fact]
    public void Who_says_good_bye_below_the_match_stays_a_stranger_and_stops_nobody()
    {
        (Participant host, Participant guest) = Begun();
        Play(1000);
        int before = Ticks(host), then = (Ticks(host) / 100 + 1) * 100;
        long began = _now;
        for (int n = 0; n < 4; n++) guest.Session.Say(new Parcel(Word.Print).Num(then + n * 100).Long(77));
        guest.Shout([FarCarrier.SaysFarewell]);
        Play(20_000);
        Assert.InRange(Ticks(host) - before, (_now - began) / 50 - 20, (_now - began) / 50 + 20);
        Assert.True(Led(host, 3));
    }

    [Fact]
    public void Nobody_gets_the_whole_match_again_and_again()
    {
        (Participant host, Participant guest) = Begun();
        for (int n = 0; n < 12 && guest.Session.Stage != Stage.Refused; n++) { guest.Session.KnocksAgain(); Play(4000); }
        Assert.True(Led(host, 3) && guest.Session.Refusal == Refusal.SentAway, $"{guest.Session.Refusal} {string.Join("\n", host.Session.Log.TakeLast(20))}");
    }

    [Fact]
    public void The_new_host_is_no_stranger_in_his_own_match()
    {
        (Participant host, Participant guest) = Begun();
        _all.Remove(host);
        host.Dispose();
        Play(10_000);
        Assert.True(guest.Session.IsHost && guest.Session.Open);
        Assert.False(guest.Session.IsStranger(3));
        Assert.Equal(int.MaxValue, guest.Session.MaySell);
    }

    [Fact]
    public void A_host_cannot_say_that_his_match_is_not_open()
    {
        (Participant host, Participant guest) = Begun();
        host.Session.TellAll(new Parcel(Word.Open).Yes(false).Yes(false).Byte(0).Num(-1));
        host.Session.TellAll(new Parcel(Word.War).Num(7).Num(7));   // and what belongs to friends is not even read
        Play(1000);
        Assert.Equal((true, Stage.Playing), (guest.Session.Open, guest.Session.Stage));
        host.Session.TellAll(new Parcel(Word.Turns).Num(Ticks(guest)).Num(1).Byte(2).Num(1).Byte(0).Num(7).Byte(0));
        Play(3000);
        Assert.NotEqual(Stage.Ended, guest.Session.Stage);
    }

    [Fact]
    public void Nobody_waits_for_a_stranger_who_is_gone_or_slow()
    {
        (Participant host, Participant guest) = Begun();
        int before = Ticks(host);
        guest.MostTicks = 0;                                        // his program answers, and his match stands still
        Play(12_000);
        Assert.InRange(Ticks(host) - before, 230, 250);
        Assert.True(Led(host, 3));
        Assert.Equal(OpenNews.Slow, guest.Session.Held);
        guest.MostTicks = 400;
        Play(9000);
        Assert.False(Led(host, 3));                                 // it was only for a while
        Assert.Equal(OpenNews.None, guest.Session.Held);
        before = Ticks(host);
        _all.Remove(guest);                                         // no word any more
        Play(12_000);
        Assert.InRange(Ticks(host) - before, 230, 250);
        Assert.True(Led(host, 3));
        Assert.Contains(3, host.Session.FreeArmies);
    }

    [Fact]
    public void An_army_that_stands_still_goes_to_a_computer_until_its_person_is_here()
    {
        (Participant host, Participant guest) = Begun();
        guest.Silent = host.Silent = true;                          // they give no orders
        host.Session.Give(new Command(0, OrderKind.SetAtOnce, 1, -1, []));
        guest.Session.Give(new Command(0, OrderKind.SetAtOnce, 1, -1, []));
        Play(100_000);
        host.Session.Give(new Command(0, OrderKind.SetAtOnce, 2, -1, []));
        Assert.False(Led(host, 3));
        Assert.InRange(guest.Session.UntilIStand, 15_000, 25_000);
        Play(25_000);
        Assert.Equal((true, false, OpenNews.Stood), (Led(host, 3), Led(host, 0), guest.Session.Held));
        Assert.Equal(1, host.Session.FreePlaces - 2);               // somebody else could have it
        guest.Session.IsHere();
        Play(3000);
        Assert.Equal((false, OpenNews.None), (Led(host, 3), guest.Session.Held));
    }

    [Fact]
    public void Nobody_sells_the_base_or_gives_up_for_the_others()
    {
        (Participant host, Participant guest) = Begun();
        guest.Silent = true;
        int Buildings() => Enumerable.Range(0, host.Match!.World.Count).Count(i => host.Match.World.Alive[i] && host.Match.World.Player[i] == 3 && host.Match.World.TypeOf(i).IsBuilding);
        int[] all = [.. Enumerable.Range(0, guest.Match!.World.Count).Where(i => guest.Match.World.Player[i] == 3 && guest.Match.World.TypeOf(i).IsBuilding).Select(guest.Match.World.IdOf)];
        int before = Buildings();
        Assert.Equal(3, guest.Session.MaySell);
        for (int n = 0; n < 5; n++) { guest.Session.Give(new Command(3, OrderKind.Sell, -1, -1, all)); Play(500); }
        Play(3000);
        Assert.InRange(before - Buildings(), 1, 3);
        Assert.Equal(0, guest.Session.MaySell);
        guest.Session.Give(new Command(3, OrderKind.GiveUp, -1, -1, []));
        Play(2000);
        Assert.Equal((false, -1), (host.Match!.Players[3].GaveUp, host.Match.Winner));
        Assert.Equal(0, guest.Session.Unheard);                     // his computer does not wait for an order that came to nothing
    }

    [Fact]
    public void Orders_by_the_thousand_end_the_visit_and_he_does_not_come_back()
    {
        (Participant host, Participant guest) = Begun();
        int before = Ticks(host);
        for (int n = 0; n < 2000 && guest.Session.Stage == Stage.Playing; n++) { guest.Session.Give(new Command(3, OrderKind.SetAtOnce, n % 5, -1, [])); if (n % 10 == 0) Play(20); }
        Play(2000);
        Assert.Equal((Stage.Refused, Refusal.SentAway), (guest.Session.Stage, guest.Session.Refusal));
        Assert.True(Led(host, 3) && Ticks(host) > before + 50);
    }

    [Fact]
    public void Who_is_sent_away_does_not_come_back_with_another_name_and_key()
    {
        Town.House home = _town.Build(RouterKind.Usual);
        Participant host = Host(RouterKind.Usual);
        Play(3000);
        host.Session.Start(5);
        Play(6000);
        Participant guest = Comes("Sami", 3, home);
        host.Session.SendAway(3);
        Play(3000);
        Assert.Equal((Stage.Refused, Refusal.SentAway), (guest.Session.Stage, guest.Session.Refusal));
        Assert.Contains(3, host.Session.FreeArmies);
        OpenSearch again = Search(home), other = Search(RouterKind.Usual);
        Play(15_000, again, other);
        Assert.Empty(again.Found);                                  // his address hears nothing of this match any more
        Assert.Single(other.Found);
        Participant back = Join(again, other.Found[0], "Somebody else");
        Play(12_000);
        Assert.Equal(Stage.Refused, back.Session.Stage);
    }

    [Fact]
    public void Who_has_seen_one_side_finds_only_that_side_again()
    {
        Town.House home = _town.Build(RouterKind.Usual);
        Participant host = Host(RouterKind.Usual);                  // the armies 0 and 2 stand on one side, 1 and 3 on the other
        Play(3000);
        host.Session.Start(5);
        Play(6000);
        Participant guest = Comes("Sami", 3, home);
        _all.Remove(guest);
        guest.Dispose();
        Play(3000);
        Participant again = Comes("Mei", -1, home);                 // another name and another key
        Assert.Equal([1, 3], again.Session.FreeArmies);             // and he is not even shown another one
        again.Session.Ask(2);
        Play(1500);
        Assert.True(again.Session.Watches);
        again.Session.Ask(1);
        Play(1500);
        Assert.Equal(1, again.Session.Player);
    }

    [Fact]
    public void Who_has_looked_on_gets_no_army_also_when_he_comes_again()
    {
        Town.House home = _town.Build(RouterKind.Usual);
        (_, _) = Begun(watch: true);
        Participant looks = Comes("Mei", -1, home);
        Assert.NotEmpty(looks.Session.FreeArmies);
        Play(65_000);
        Assert.Equal(Stage.Playing, looks.Session.Stage);
        Assert.Empty(looks.Session.FreeArmies);
        looks.Session.Ask(1);
        Play(1500);
        Assert.True(looks.Session.Watches);
        _all.Remove(looks);
        looks.Dispose();
        Play(3000);
        Participant again = Comes("Nobody", -1, home);
        Assert.Empty(again.Session.FreeArmies);
        again.Session.Ask(1);
        Play(1500);
        Assert.True(again.Session.Watches);
    }

    [Fact]
    public void Who_does_not_choose_makes_room()
    {
        (Participant host, _) = Begun();
        Participant late = Comes("Mei", -1);
        Play(50_000);
        Assert.Equal(Stage.Playing, late.Session.Stage);
        Play(15_000);
        Assert.Equal((Stage.Refused, Refusal.TooLate), (late.Session.Stage, late.Session.Refusal));
    }

    [Fact]
    public void The_match_goes_on_when_the_host_leaves_and_a_false_host_is_not_believed()
    {
        (Participant host, Participant guest) = Begun();
        Participant other = Comes("Mei", 1);
        // He says to the others that he leads the match, and that they have to forget the host.
        guest.Shout(FarCarrier.SaysHeLeads());
        Play(3000);
        Assert.Equal(0, other.Session.HostNumber);
        Assert.False(Led(host, 1) || Led(host, 3));
        _all.Remove(host);
        host.Dispose();
        Play(10_000);
        Participant first = guest.Session.IsHost ? guest : other, second = first == guest ? other : guest;
        Assert.True(first.Session.IsHost && !second.Session.IsHost);
        Assert.Equal(first.Session.Player, second.Session.HostNumber);
        Assert.True(first.Session.Open);
        int before = Ticks(first);
        Play(5000);
        Assert.InRange(Ticks(first) - before, 90, 110);
        // And it still stands in the list.
        OpenSearch search = Search(RouterKind.Usual);
        Play(15_000, search);
        Assert.Equal(first.Name, Assert.Single(search.Found).Card.Host);
    }

    [Fact]
    public void Who_destroys_the_base_of_his_own_side_has_to_go()
    {
        (Participant host, _) = Begun();
        Participant other = Comes("Mei", 2);                        // the side of the host
        other.Silent = true;
        // His guns are turned on the houses of the host: each time one falls that is a deed of his.
        World world = host.Match!.World;
        int[] houses = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 0)];
        Assert.NotEmpty(houses);
        for (int n = 0; n < 4; n++) { host.Blame(houses[0], 2); Play(11_000); }
        Assert.Equal((Stage.Refused, Refusal.SentAway), (other.Session.Stage, other.Session.Refusal));
        Assert.True(Led(host, 2));
    }
}
