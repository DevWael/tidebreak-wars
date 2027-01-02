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
        Session session = Session.Host(new FarCarrier(inner, code, () => _now, settings with { LetsAllIn = false }), Passport.New(name), Villages.Table(1, computers, map), clock: () => _now, rules: 1);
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
}
