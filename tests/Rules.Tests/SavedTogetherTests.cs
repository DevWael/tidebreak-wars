using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Friends go on with a saved match: Session.Saved.cs.</summary>
public class SavedTogetherTests
{
    private const int SavedAt = 1500;

    // Two friends in one house, a match that one of them saved, and a third one who was not in it.
    private sealed class House
    {
        public long Now;
        public readonly Village Village = new();
        public readonly Passport[] Who = [.. Enumerable.Range(0, 3).Select(n => Passport.New($"P{n}"))];
        public readonly List<Participant> All = [];
        private readonly IPEndPoint _at;
        private readonly Settings _settings = new(AtOnce: true);
        public Session Host => All[0].Session;

        /// <param name="me">Who of the two has kept it.</param>
        public House(int me, bool survival, string mission = "")
        {
            MatchSetup setup = survival
                ? MatchSetup.SurviveTogether(5, "Storm Coast", BotLevel.Easy, null, null)
                : new MatchSetup(5, [new(0), new(0), new(1, BotLevel.Easy), new(1, BotLevel.Easy)], Map: "Storm Coast", Mode: MatchMode.Bases).ForFriends();
            if (mission != "") setup = new StorySide(mission).Plan.Setup(BotLevel.Easy);
            else setup = setup with { Players = [.. setup.Players.Select((p, n) => p with { Country = (string[])["egypt", "germany", "russia", "iran"] is var all ? all[n] : null, Colour = n })] };
            MatchState state = MatchState.Begin(new Match(setup));
            for (int n = 0; n < SavedAt; n++) { state.Match.Step(); state.Match.World.Events.Clear(); }
            ICarrier first = Village.House();
            _at = new IPEndPoint(IPAddress.Loopback, first.Port);
            Person[] persons = [new(0, "P0", Who[0].Print, Presence.Led, 0), new(1, "P1", Who[1].Print, Presence.Led, 0)];
            All.Add(new Participant($"P{me}", Session.GoOn(first, Who[me], setup, me, persons, SavedAt, _settings, () => Now), BotLevel.Hard));
            All[0].Opens(new Arrival(setup, me, state.Save(), SavedAt, new Chronicle(), false));
        }

        public Participant Comes(int who)
        {
            var one = new Participant($"P{who}", Session.Join(Village.House(), _at, Who[who], settings: _settings, clock: () => Now), BotLevel.Hard) { BuildsFor = 2000 };
            All.Add(one);
            return one;
        }

        public void Lives(int seconds, Func<bool>? until = null)
        {
            for (long end = Now + seconds * 1000; Now < end && until?.Invoke() != true; Now += 5) foreach (Participant one in All) one.Look(Now, 1 << 20);
        }

        public void SameMatch()
        {
            Host.SetPace(Host.Percent, true);
            Lives(5);
            foreach (Participant other in All.Skip(1)) { Assert.Equal(All[0].Match!.World.Tick, other.Match!.World.Tick); Assert.Equal(All[0].Match!.Fingerprint(), other.Match!.Fingerprint()); Assert.Equal(0, other.Repairs); }
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(0, true)]
    public void The_friend_comes_back_while_it_stands_still_and_has_his_army(int me, bool survival)
    {
        var house = new House(me, survival);
        house.Lives(3);
        Assert.Equal((Stage.Playing, me, SavedAt), (house.Host.Stage, house.Host.PausedBy, house.All[0].Match!.World.Tick)); // nobody misses a moment
        Assert.Equal(Presence.Led, house.Host.PersonOf(1 - me)!.Presence);
        Participant friend = house.Comes(1 - me);
        house.Lives(10, () => house.Host.PersonOf(1 - me)!.Presence == Presence.Here && friend.Match != null);
        Assert.Equal((Presence.Here, 1 - me, false), (house.Host.PersonOf(1 - me)!.Presence, friend.Session.Player, friend.Session.Watches));
        Assert.InRange(house.All[0].Match!.World.Tick, SavedAt, SavedAt + 3);
        Assert.False(house.All[0].Match!.IsLed(1 - me)); // no computer has touched his army
        Assert.False(Drain(house.Host).Any(n => n.Kind == NewsKind.NewHost));
        house.Host.SetPace(100, false);
        house.Lives(40);
        Assert.True(house.All[0].Match!.World.Tick > SavedAt + 600);
        Assert.True(friend.Given > 0 && friend.Heard > 0); // it is he who gives the orders, and no computer
        house.SameMatch();
    }

    [Fact]
    public void A_mission_for_two_goes_on_too()
    {
        var house = new House(0, false, "nine4two");
        Participant friend = house.Comes(house.Host.Persons.Single(p => p.Player != 0).Player);
        house.Lives(8);
        Assert.Equal(Presence.Here, house.Host.PersonOf(friend.Session.Player)!.Presence);
        house.Host.SetPace(100, false);
        house.Lives(20);
        Assert.True(house.All[0].Match!.World.Tick > SavedAt + 250);
        house.SameMatch();
    }

    [Fact]
    public void It_can_begin_without_him_and_he_comes_later()
    {
        var house = new House(0, false);
        house.Lives(2);
        Assert.False(house.All[0].Match!.IsLed(1));
        house.Host.SetPace(100, false);
        house.Lives(20);
        Assert.True(house.All[0].Match!.World.Tick > SavedAt + 250);
        Assert.True(house.All[0].Match!.IsLed(1));
        house.Comes(1);
        house.Lives(20);
        Assert.Equal(Presence.Here, house.Host.PersonOf(1)!.Presence);
        house.SameMatch();
    }

    [Fact]
    public void Somebody_else_only_watches_until_all_give_him_the_army()
    {
        var house = new House(0, false);
        house.Lives(2);
        Participant other = house.Comes(2);
        house.Lives(6);
        Assert.True(other.Session.Watches);
        house.Host.SetPace(100, false);
        house.Lives(5);
        other.Session.Ask(1);
        house.Lives(2);
        house.Host.Answer(true);
        house.Lives(6);
        Assert.Equal((false, 1), (other.Session.Watches, other.Session.Player));
        house.SameMatch();
    }

    [Fact]
    public void Two_without_a_name_are_told_apart_also_when_the_second_one_opens_it()
    {
        var village = new Village();
        Passport second = Passport.New("Player");
        Person[] persons = [new(0, "Player", 7, Presence.Led, 0), new(1, "Player 2", second.Print, Presence.Led, 0)];
        using Session host = Session.GoOn(village.House(), second, MatchSetup.SurviveTogether(5, "Storm Coast", BotLevel.Easy, null, null), 1, persons, 100, new Settings(AtOnce: true), () => 0);
        Assert.Equal(["Player", "Player 2"], host.Persons.OrderBy(p => p.Player).Select(p => p.Name));
    }

    [Fact]
    public void After_it_all_sit_at_a_table()
    {
        var house = new House(0, false);
        Participant friend = house.Comes(1);
        house.Lives(10);
        house.Host.IsOver();
        house.Host.Again();
        house.Lives(3);
        Assert.Equal((Stage.Table, Stage.Table), (house.Host.Stage, friend.Session.Stage));
        Assert.Equal(2, house.Host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person));
    }

    [Fact]
    public void The_head_of_a_save_keeps_the_friends()
    {
        SaveHead head = new() { Match = "a", Map = "Storm Coast", Saved = DateTime.UtcNow, Players = [new(0), new(0), new(1)], Friends = [new(0, "Karim", ulong.MaxValue), new(1, "Mona", 7)] };
        SaveHead read = SaveFile.Front(new MemoryStream(SaveFile.Pack(head, [], [1], [2], new byte[32]))).Head!;
        Assert.True(read.IsForFriends);
        Assert.Equal(head.Friends, read.Friends!);
        Assert.False((read with { War = 5 }).IsForFriends);
        Assert.False((read with { Friends = null }).IsForFriends);
    }

    private static List<News> Drain(Session session) { var all = new List<News>(); while (session.NextNews() is { } news) all.Add(news); return all; }
}
