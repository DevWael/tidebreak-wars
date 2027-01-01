using System.Net;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>An evening with friends: docs/evening.md.</summary>
public class EveningTests
{
    /// <summary>Some persons at a table, with a clock of their own. Their matches are decided by hand.</summary>
    private sealed class Room : IDisposable
    {
        public long Now;
        public readonly List<Session> All = [];
        private readonly Village _village = new();
        private readonly List<BadCarrier> _ways = [];
        private readonly Weather _weather;
        private readonly Table _table;
        public readonly Passport[] Passports;
        public readonly Dictionary<Session, Match> Matches = [];

        public Room(int people, int open = 8, int computers = 0, bool bad = true, Table? table = null)
        {
            _weather = bad ? new Weather(30, 30, 40, 20) : new Weather(0, 0, 0, 0);
            _table = table ?? Villages.Table(open, computers, "Storm Coast");
            Passports = [.. Enumerable.Range(0, 9).Select(n => Passport.New($"P{n}", "egypt"))];
            All.Add(Session.Host(Way(), Passports[0], _table, clock: () => Now, rules: 1));
            All[0].Count(1000, null);
            for (int n = 1; n < people; n++) { Come(n); Wait(900); } // one after the other, so that everybody has the chair of his number
            Wait(1500);
        }

        private BadCarrier Way() { var way = new BadCarrier(_village.House(), _weather, 7 + _ways.Count, () => Now); _ways.Add(way); return way; }
        public Session Host => All.Single(s => s.IsHost);
        public Session Come(int n) { Session one = Session.Join(Way(), new IPEndPoint(IPAddress.Loopback, Host.Port), Passports[n], clock: () => Now, rules: 1); All.Add(one); return one; }
        public void Go(Session one) { one.Dispose(); All.Remove(one); Matches.Remove(one); }
        public void Crash(Session one) { _ways[All.IndexOf(one)].Cut = true; All.Remove(one); Matches.Remove(one); }

        public void Wait(int ms)
        {
            for (int n = 0; n < ms; n += 5)
            {
                Now += 5;
                foreach (Session one in All)
                {
                    one.Look();
                    if (one.TakeArrival() is not { } arrival) continue;
                    Matches[one] = new Match(arrival.Setup);
                    one.Loaded();
                }
            }
        }

        public void Ready() { foreach (Session one in All.Where(s => !s.IsHost)) one.Wish(one.Table!.Chairs[one.Chair] with { Ready = true }); Wait(600); }

        /// <summary>Everybody plays, and that side wins.</summary>
        public void Play(ulong seed, int winner)
        {
            Assert.True(Host.Start(seed), Host.Table!.Missing);
            Wait(1500);
            Assert.All(All, s => Assert.Equal(Stage.Playing, s.Stage));
            Finish(winner);
        }

        public void Finish(int winner)
        {
            foreach (Session one in All) { Match match = Matches[one]; Decide(match, winner); Assert.True(one.FinishMatch(match, 2000)); Assert.False(one.FinishMatch(match, 2000)); one.IsOver(); }
            // The first one who presses is at the table. Nobody else is pulled away from his result, and nothing begins without him.
            foreach (Session one in Enumerable.Reverse(All))
            {
                one.Again();
                Wait(one == All[^1] ? 1500 : 300);
                Session[] rest = [.. All.TakeWhile(s => s != one)];
                Assert.All(All, s => Assert.Equal((Stage.Table, rest.Contains(s)), (s.Stage, s.IsAway)));
                if (rest.Length > 0) { Assert.Equal("away", Host.Table!.Missing); Assert.False(Host.Start(1)); }
            }
            Assert.NotEqual("away", Host.Table!.Missing);
        }

        private static void Decide(Match match, int winner) => typeof(Match).GetProperty(nameof(Match.Winner))!.SetValue(match, winner);
        public int[] Cups(Session of) => [.. All.Select((_, n) => of.Evening!.CupsOf(Passports[n].Print))];
        public void Dispose() { foreach (Session one in All) one.Dispose(); }
    }

    [Fact]
    public void Two_matches_and_the_score_between_them()
    {
        using var room = new Room(3);
        room.Ready();
        // Three on the sides 0, 1 and 0.
        room.Play(11, 0);
        Assert.All(room.All, s => Assert.Equal([1, 0, 1], room.Cups(s)));
        Assert.All(room.Host.Table!.Chairs.Where(c => c.Kind == ChairKind.Person), c => Assert.True(c.Ready)); // nobody has to say it again
        room.Host.SetFrame(room.Host.Table!.Frame with { Map = "Salt Coast" });
        room.Wait(500);
        Assert.Null(room.Host.Table!.Missing);
        room.Play(12, 1);
        room.Play(13, 1);
        Assert.All(room.All, s => Assert.Equal([1, 2, 1], room.Cups(s)));
        Assert.Equal([room.Passports[1].Print], room.All[2].Evening!.Winners);
        Assert.Equal(room.All[0].Evening!.Write(), room.All[2].Evening!.Write());
        Assert.Equal(room.All[0].Evening!.Write(), Evening.Read(room.All[1].Evening!.Write())!.Write());
    }

    [Fact]
    public void Nobody_sits_against_the_commander_of_his_own_country()
    {
        using var room = new Room(2);
        Table table = room.Host.Table!;
        const int free = 5;
        room.Host.SetChair(free, new Chair(ChairKind.Computer, table.Chairs[free].Team, "france"));
        room.Wait(500);
        Assert.Equal("france", room.Host.Table!.Chairs[free].Country);
        room.All[1].Wish(room.All[1].Table!.Chairs[1] with { Country = "france" });
        room.Wait(500);
        Assert.Equal(("france", Table.Any), (room.Host.Table!.Chairs[1].Country, room.Host.Table.Chairs[free].Country)); // the computer gives way
        room.Host.SetChair(free, room.Host.Table.Chairs[free] with { Country = "france" });
        room.Wait(500);
        Assert.Equal(Table.Any, room.Host.Table!.Chairs[free].Country);
        for (ulong seed = 1; seed < 40; seed++) Assert.NotEqual("france", room.Host.Table.Deal(seed, out int[] players).Players[players[free]].Country);
    }

    [Fact]
    public void Who_wants_a_break_is_waited_for()
    {
        using var room = new Room(2);
        room.Ready();
        room.Play(11, 0);
        Session guest = room.All[1];
        guest.Wish(guest.Table!.Chairs[1] with { Ready = false });
        room.Wait(500);
        Assert.Equal("ready", room.Host.Table!.Missing);
        room.Host.SetFrame(room.Host.Table!.Frame with { Map = "Salt Coast" });
        room.Wait(500);
        Assert.Equal("ready", room.Host.Table!.Missing);
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void The_host_goes_from_the_table_and_the_evening_goes_on(bool crashes)
    {
        using var room = new Room(4);
        room.Ready();
        room.Play(11, 1);
        room.All[2].Wish(room.All[2].Table!.Chairs[2] with { Country = "france", Colour = 5, Start = 2, Ready = true });
        room.Wait(500);
        Chair mine = room.All[2].Table!.Chairs[2];
        if (crashes) { room.Crash(room.Host); room.Wait(20_000); } else { room.Go(room.Host); room.Wait(4000); }
        Assert.All(room.All, s => Assert.Equal(Stage.Table, s.Stage));
        Assert.True(room.All[0].IsHost);
        Table table = room.All[1].Table!;
        Assert.Equal(["P1", "P2", "P3"], table.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name));
        Assert.Equal(mine, table.Chairs.Single(c => c.Name == "P2"));
        Assert.All(room.All, s => Assert.Equal(1, s.Evening!.Games.Length));
        // And once more, with the next match between.
        room.Play(12, 1);
        room.Go(room.Host);
        room.Wait(4000);
        Assert.Equal(["P2", "P3"], room.All[1].Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name));
        Assert.All(room.All, s => Assert.Equal(2, s.Evening!.Games.Length));
        // The last one sits at his table alone, and an old friend finds it.
        room.Go(room.Host);
        room.Wait(4000);
        room.Come(0);
        room.Wait(1500);
        Assert.Equal(["P3", "P0"], room.All[1].Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name));
        Assert.Equal(2, room.All[1].Evening!.Games.Length);
    }

    [Fact]
    public void A_supper_does_not_end_the_evening_and_strangers_do_not_go_on_with_it()
    {
        Evening old;
        using (var room = new Room(2)) { room.Ready(); room.Play(11, 1); old = room.Host.Evening!; }
        foreach ((long later, int who, bool goesOn) in (ReadOnlySpan<(long, int, bool)>)[(3600, 1, true), (3600, 2, false), (Evening.Ends + 1, 1, false)])
        {
            long now = 0;
            var village = new Village();
            ICarrier house = village.House();
            using Session host = Session.Host(house, Passport.New("P0"), Villages.Table(2, 0, "Storm Coast"), clock: () => now, rules: 1);
            host.Count(old.Last + later, old);
            Passport friend = new("P1", 0);
            Evening tonight = old with { Friends = [new Companion(friend.Print, "P1")] };
            using Session again = Session.Host(village.House(), Passport.New("P0"), Villages.Table(2, 0, "Storm Coast"), clock: () => now, rules: 1);
            again.Count(old.Last + later, tonight);
            using Session guest = Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, again.Port), who == 1 ? friend : Passport.New("P2"), clock: () => now, rules: 1);
            for (int n = 0; n < 200; n++) { now += 5; again.Look(); guest.Look(); }
            Assert.Equal(goesOn ? 1 : 0, guest.Evening!.Games.Length);
            Assert.Equal(goesOn ? 1 : 0, again.Evening!.Games.Length);
        }
    }

    [Fact]
    public void Who_comes_late_watches_and_sits_down_afterwards()
    {
        using var room = new Room(2, open: 2, computers: 1);
        room.Ready();
        Assert.True(room.Host.Start(5));
        room.Wait(1500);
        Session late = room.Come(2);
        room.Wait(2000);
        Assert.True(late.Watches);
        Assert.Equal(-1, late.Player);
        Assert.Equal([2], late.FreeArmies);
        Assert.Null(room.Host.PersonOf(2));
        // One of two says yes, and nothing happens. Then the other one does.
        late.Ask(2);
        room.Wait(500);
        Assert.Equal((2, "P2"), (room.Host.Asking!.Player, room.Host.Asking.Name));
        room.Host.Answer(true);
        room.Wait(1000);
        Assert.True(late.Watches);
        Assert.Equal([0], room.All[1].Asking!.Yes);
        room.All[1].Answer(true);
        room.Wait(1000);
        Assert.False(late.Watches);
        Assert.Equal((2, 2), (late.Player, late.TakeArmy()));
        Assert.All(room.All, s => Assert.Null(s.Asking));
        Assert.All(room.All, s => Assert.Equal("P2", s.PersonOf(2)!.Name));
        foreach (Session one in room.All) one.IsOver();
        foreach (Session one in room.All) one.Again(); // all in the same moment
        room.Wait(1500);
        Assert.All(room.All, s => Assert.False(s.IsAway));
        // He has the chair of the computer now.
        Assert.All(room.All, s => Assert.Equal(Stage.Table, s.Stage));
        Assert.Equal(["P0", "P1", "P2"], room.Host.Table!.Chairs.Where(c => c.Kind != ChairKind.Closed).Select(c => c.Name));
    }

    [Fact]
    public void One_no_is_enough_and_nobody_is_asked_twice_in_a_minute()
    {
        using var room = new Room(2, open: 2, computers: 1);
        room.Ready();
        room.Host.Start(5);
        room.Wait(1500);
        Session late = room.Come(2);
        room.Wait(2000);
        late.Ask(0); // the army of a person is not free
        room.Wait(500);
        Assert.Null(room.Host.Asking);
        late.Ask(2);
        room.Wait(500);
        room.All[1].Answer(false);
        room.Wait(500);
        Assert.Null(room.Host.Asking);
        late.Ask(2);
        room.Wait(500);
        Assert.Null(room.Host.Asking);
        // He goes on watching with another host.
        room.Go(room.Host);
        room.Wait(6000);
        Assert.Equal((Stage.Playing, true, 1), (late.Stage, late.Watches, late.HostNumber));
        foreach (Session one in room.All) one.IsOver();
        late.Again();
        room.Wait(1500);
        Assert.Equal(["P1", "P2"], room.Host.Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name).Order());
    }

    [Fact]
    public void Who_has_watched_through_a_change_of_the_host_leads_an_army_with_his_orders()
    {
        using var room = new Room(2, open: 2, computers: 1);
        room.Ready();
        room.Host.Start(5);
        room.Wait(1500);
        Session late = room.Come(2);
        room.Wait(2000);
        room.Go(room.Host);
        room.Wait(6000);
        late.Ask(2);
        room.Wait(500);
        room.Host.Answer(true);
        room.Wait(1000);
        Assert.Equal((false, 2), (late.Watches, late.Player));
        late.Give(new Command(2, OrderKind.Scatter, 0, -1, [1]));
        // Everybody plays his turns, or the referee would give out no more of them.
        bool came = false;
        var at = room.All.ToDictionary(one => one, one => Enumerable.Range(0, 5000).First(t => one.TurnFor(t) != null));
        for (int n = 0; n < 600; n++)
        {
            room.Wait(5);
            foreach (Session one in room.All)
                while (one.TurnFor(at[one]) is { } turn)
                {
                    came |= one.IsHost && turn.Orders.Any(o => o.Player == 2);
                    one.Took(at[one]);
                    one.Did(++at[one], () => 1);
                }
        }
        Assert.True(came);
    }

    [Fact]
    public void Two_who_come_late_with_the_same_name_can_be_told_apart()
    {
        using var room = new Room(2, open: 2);
        room.Passports[3] = Passport.New("P2", "france");
        room.Ready();
        room.Host.Start(5);
        room.Wait(1500);
        room.Come(2);
        room.Wait(1500);
        room.Come(3);
        room.Wait(2000);
        room.Finish(0);
        Assert.Equal(["P0", "P1", "P2", "P2 2"], room.Host.Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => c.Name).Order());
    }

    [Fact]
    public void A_coast_with_fewer_places_keeps_who_is_ready_and_the_way_to_the_next_host()
    {
        using var room = new Room(4);
        room.Ready();
        room.Play(5, 0);
        room.Go(room.All[1]);
        room.Wait(500);
        Session last = room.All[2];
        last.Wish(last.Table!.Chairs[last.Chair] with { Ready = false });
        room.Wait(500);
        room.Host.SetFrame(room.Host.Table!.Frame with { Map = Map.WaddenSea });
        room.Wait(1500);
        Assert.Equal([("P0", true), ("P2", true), ("P3", false)], room.Host.Table!.Chairs.Where(c => c.Kind == ChairKind.Person).Select(c => (c.Name, c.Ready)).Order());
        room.Go(room.Host);
        room.Wait(6000);
        Assert.Single(room.All, s => s.IsHost);
        Assert.All(room.All, s => Assert.Equal(2, s.Table!.Chairs.Count(c => c.Kind == ChairKind.Person)));
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void Whoever_goes_home_loses_the_tournament_and_the_other_gets_the_cup(bool inTheMatch)
    {
        using var room = new Room(4);
        room.Ready();
        room.Host.SetTourney(true);
        room.Wait(600);
        for (int n = 0; n < 2; n++)
        {
            Assert.True(room.Host.Start((ulong)(50 + n * 10)), room.Host.Table!.Missing);
            room.Wait(1500);
            // The host is out at once, or he would be the one who goes.
            int side = room.Host.Watches || room.Host.Player != 0 ? 0 : 1;
            room.Finish(side);
        }
        Tourney tourney = room.Host.Table!.Tourney!;
        Session[] two = [.. room.All.Where(s => tourney.SideOf(room.Passports[int.Parse(s.Table!.Chairs[s.Chair].Name[1..])].Print) >= 0)];
        Assert.Equal(2, two.Length);
        Session goes = two.First(s => !s.IsHost), stays = two.Single(s => s != goes);
        ulong best = room.Passports[int.Parse(stays.Table!.Chairs[stays.Chair].Name[1..])].Print;
        if (inTheMatch)
        {
            Assert.True(room.Host.Start(99));
            room.Wait(1500);
            int side = goes.Player;
            room.Go(goes);
            room.Wait(1500);
            room.Finish(side); // the computer in his place wins
        }
        else { room.Go(goes); room.Wait(1500); }
        Assert.All(room.All, s => Assert.True(s.Table!.Tourney!.Champion >= 0));
        Assert.All(room.All, s => Assert.Equal([Way.Tournament], s.Evening!.Games.Select(g => g.Way)));
        Assert.All(room.All, s => Assert.Equal([best], s.Evening!.Winners));
    }

    // A whole match by the rules: all agree, also those who came late, took an army over or watched to the end.
    [Theory]
    [InlineData("300:watch=5;900:ask=5;1000:watch=6", 4)]
    [InlineData("300:watch=5;900:ask=5;1100:leave=0;1300:watch=6", 4)]
    [InlineData("300:watch=5;900:ask=5;1100:leave=5;1150:watch=6;2150:ask=6", 1)] // nobody is asked twice in a minute, so this one runs at the usual pace
    public void All_agree_with_somebody_who_came_late(string story, int speed)
    {
        string told = Villages.Play(2, 2, 2600, 21, Map.PracticeEight, new Weather(25, 20, 30, 20), speed, story);
        Assert.StartsWith("ok", told);
    }

    [Fact]
    public void A_tournament_has_one_match_less_than_people_and_nobody_plays_twice_at_the_start()
    {
        for (int count = Tourney.Least; count <= Tourney.Most; count++)
        {
            ulong[] people = [.. Enumerable.Range(1, count).Select(n => (ulong)n * 100)];
            for (int seed = 0; seed < 40; seed++)
            {
                var dice = new Random(seed);
                Tourney tourney = Tourney.Of(people);
                Assert.Equal(count == 3 ? 3 : count - 1, tourney.Duels.Length);
                var played = new int[count];
                while (tourney.Next is >= 0 and var next)
                {
                    Duel duel = tourney.Duels[next];
                    Assert.NotEqual(duel.A, duel.B);
                    played[duel.A]++;
                    played[duel.B]++;
                    tourney = tourney.With(next, dice.Next(2) == 0 ? duel.A : duel.B, dice.Next(100, 900));
                    var letter = new Unpacking(new Parcel().Put(tourney).Written);
                    Tourney back = Post.ReadTourney(ref letter);
                    Assert.Equal(tourney.Duels, back.Duels);
                    Assert.Equal(tourney.Champion, back.Champion);
                }
                Assert.InRange(tourney.Champion, 0, count - 1);
                Assert.All(played, n => Assert.True(n > 0));
                // Nobody waits longer for his first match than two others play one more.
                Assert.True(played.Max() - played.Min() <= 2);
            }
            // Those who go home lose, and it always comes to an end.
            Tourney left = Tourney.Of(people).Without(k => k == people[^1]);
            Assert.Equal(count - 1, left.Champion);
        }
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void Four_play_a_tournament_and_the_winner_gets_one_cup(bool hostLeaves)
    {
        using var room = new Room(4);
        room.Ready();
        room.Host.SetTourney(true);
        room.Wait(600);
        Assert.All(room.All, s => Assert.Equal(3, s.Table!.Tourney!.Duels.Length));
        Assert.Null(room.Host.Table!.Missing);
        ulong champion = 0;
        for (int n = 0; n < 3 && room.All[0].Table!.Tourney is { Champion: < 0 } tourney; n++)
        {
            if (n == 1 && hostLeaves)
            {
                room.Go(room.Host);
                room.Wait(5000);
                tourney = room.Host.Table!.Tourney!;
                if (tourney.Next < 0) break;
            }
            Assert.True(room.Host.Start((ulong)(50 + n * 10)), room.Host.Table!.Missing);
            room.Wait(1500);
            Assert.Equal(2, room.All.Count(s => !s.Watches));
            Assert.All(room.All, s => Assert.Equal(2, s.Setup!.Players.Length));
            champion = room.All[0].PersonOf(1)!.Key;
            Assert.InRange(tourney.SideOf(champion), 0, 1);
            room.Finish(1);
        }
        Assert.All(room.All, s => Assert.Equal(champion, s.Table!.Tourney!.People[s.Table.Tourney.Champion]));
        Assert.All(room.All, s => Assert.Equal([Way.Tournament], s.Evening!.Games.Select(g => g.Way)));
        Assert.All(room.All, s => Assert.Equal([champion], s.Evening!.Winners));
        Assert.All(room.All[0].Table!.Chairs.Where(c => c.Kind == ChairKind.Person), c => Assert.True(c.Ready));
        // The next one is a match of all again, and nobody has to put the plan away.
        Assert.Null(room.Host.Table!.Missing);
        Assert.True(room.Host.Start(99));
        room.Wait(1500);
        Assert.All(room.All, s => Assert.False(s.Watches));
        room.Finish(0);
        Assert.All(room.All, s => Assert.Null(s.Table!.Tourney));
        Assert.All(room.All, s => Assert.Equal(2, s.Evening!.Games.Length));
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void Who_has_watched_sits_down_in_a_team_that_the_coast_has(bool tournament)
    {
        // Wadden Sea has two sides, and the third chair is closed: its number is no team here.
        using var room = new Room(tournament ? 3 : 2, open: tournament ? 3 : 2, table: Villages.Table(tournament ? 3 : 2, 0, "Wadden Sea"));
        room.Ready();
        if (tournament)
        {
            room.Host.SetTourney(true);
            room.Wait(600);
            room.Host.SetTourney(false);
            room.Go(room.All[2]);
            room.Wait(600);
        }
        Assert.True(room.Host.Start(5), room.Host.Table!.Missing);
        room.Wait(1500);
        room.Come(4);
        room.Wait(2000);
        room.Come(5);
        room.Wait(2000);
        if (!tournament) { room.Go(room.Host); room.Wait(6000); }
        room.Finish(0);
        Assert.All(room.Host.Table!.Chairs.Where(c => c.Kind == ChairKind.Person), c => Assert.InRange(c.Team, 0, 1));
        room.Ready();
        if (room.Host.Table!.Missing == "enemy") { room.Host.Arrange([(0, -1), (1, -1), (0, -1), (1, -1)]); room.Ready(); }
        Assert.True(room.Host.Start(6), room.Host.Table!.Missing);
        room.Wait(1500);
        Assert.All(room.All, s => Assert.Equal(Stage.Playing, s.Stage));
    }

    [Fact]
    public void Who_sits_long_at_the_result_still_finds_the_next_host()
    {
        using var room = new Room(3);
        room.Ready();
        Assert.True(room.Host.Start(5));
        room.Wait(1500);
        foreach (Session one in room.All) one.IsOver();
        room.Wait(40_000); // nobody plays any turn now
        Assert.All(room.All, s => Assert.All(s.Persons, p => Assert.NotEqual(Presence.Led, p.Presence)));
        room.Go(room.Host);
        room.Wait(6000);
        Assert.Single(room.All, s => s.IsHost);
        room.All[^1].Again();
        room.Wait(1500);
        Assert.All(room.All, s => Assert.Equal(2, s.Table!.Chairs.Count(c => c.Kind == ChairKind.Person)));
    }

    [Fact]
    public void Whoever_comes_back_with_a_new_program_knows_the_evening_and_the_tournament()
    {
        using var room = new Room(3);
        room.Ready();
        room.Play(5, 0);
        room.Host.SetTourney(true);
        room.Wait(600);
        Assert.True(room.Host.Start(50), room.Host.Table!.Missing);
        room.Wait(1500);
        Session goes = room.All.First(s => !s.IsHost && !s.Watches);
        int number = room.All.IndexOf(goes);
        room.Crash(goes);
        room.Wait(500);
        Session back = room.Come(number);
        room.Wait(3000);
        Assert.False(back.Watches);
        Assert.Single(back.Evening!.Games);
        // The host goes, and whoever is the host now has everything.
        room.Go(room.Host);
        room.Wait(8000);
        room.Finish(room.Host.Setup is null ? 0 : back.Player);
        Assert.All(room.All, s => Assert.NotNull(s.Table!.Tourney));
        Assert.All(room.All, s => Assert.DoesNotContain(s.Evening!.Games, g => g.Way == Way.Versus && g.Seed != 5));
    }

    // The goodbye finds the replay of the greatest moment by its coast and its length. A tournament had the length of all its matches together, which no replay has.
    [Fact]
    public void A_tournament_stands_in_the_evening_with_the_length_of_its_last_match()
    {
        using var room = new Room(3);
        room.Ready();
        room.Host.SetTourney(true);
        room.Wait(600);
        for (int n = 0; n < 3; n++)
        {
            Assert.True(room.Host.Start((ulong)(50 + n * 10)), room.Host.Table!.Missing);
            room.Wait(1500);
            foreach (Match match in room.Matches.Values.Distinct()) while (match.World.Tick < (n + 1) * 2 * Tide.TicksPerSecond) match.Step();
            room.Finish(0);
        }
        Assert.All(room.All, s => Assert.Equal([(70ul + 2, 6)], s.Evening!.Games.Select(g => (g.Seed, g.Seconds))));
    }

    // Three play everybody against everybody, so the cup can go to the one who watches the last match. Who sees its end after a new start of his program
    // may be the only one who can tell it: then the evening had a cup of nobody.
    [Fact]
    public void Whoever_comes_into_the_last_match_with_a_new_program_knows_the_name_on_the_cup()
    {
        using var room = new Room(3);
        room.Ready();
        room.Host.SetTourney(true);
        room.Wait(600);
        ulong best = room.Host.Table!.Tourney!.People[1]; // he plays the first two, and watches the third
        for (int n = 0; n < 2; n++)
        {
            Assert.True(room.Host.Start((ulong)(50 + n * 10)), room.Host.Table!.Missing);
            room.Wait(1500);
            room.Finish(room.Host.Persons.Single(p => p.Key == best).Player);
        }
        Assert.True(room.Host.Start(70), room.Host.Table!.Missing);
        room.Wait(1500);
        Session goes = room.All.First(s => !s.IsHost && !s.Watches || !s.IsHost && room.Host.Watches);
        int number = Array.FindIndex(room.Passports, p => p.Name == goes.Persons.Single(o => o.Player == goes.Player).Name);
        room.Crash(goes);
        room.Wait(500);
        Session back = room.Come(number);
        room.Wait(3000);
        Assert.Null(back.Table);
        Match match = room.Matches[back];
        typeof(Match).GetProperty(nameof(Match.Winner))!.SetValue(match, 0);
        Assert.True(back.FinishMatch(match, 2000));
        Assert.Equal([best], back.Evening!.Winners);
        Assert.Equal($"P{Array.FindIndex(room.Passports, p => p.Print == best)}", back.Evening.Find(best)!.Name);
    }

    [Fact]
    public void Whoever_is_back_at_the_table_at_once_is_found_when_the_host_goes()
    {
        using var room = new Room(3);
        room.Ready();
        room.Play(5, 0);
        // His program ends and he starts it again before anybody has missed him: he has another address now.
        room.Crash(room.All[1]);
        room.Wait(500);
        room.Come(1);
        room.Wait(3000);
        room.Go(room.Host);
        room.Wait(20_000);
        Assert.Single(room.All, s => s.IsHost);
        Assert.All(room.All, s => Assert.Equal(2, s.Table!.Chairs.Count(c => c.Kind == ChairKind.Person)));
    }

    [Fact]
    public void Who_has_watched_is_not_measured_by_the_match_before()
    {
        using var room = new Room(2, open: 3);
        room.Ready();
        Assert.True(room.Host.Start(5));
        room.Wait(1500);
        Session late = room.Come(2);
        room.Wait(2000);
        late.Did(100, () => 1);
        room.Wait(500);
        room.Finish(0);
        room.Ready();
        Assert.True(room.Host.Start(6), room.Host.Table!.Missing);
        room.Wait(1500);
        foreach (Session one in room.All) one.Did(100, () => 2);
        room.Wait(1000);
        Assert.All(room.All, s => Assert.DoesNotContain(s.Log, l => l.Contains("not agree")));
    }

    [Fact]
    public void Wild_bytes_are_no_evening()
    {
        using var room = new Room(2);
        room.Ready();
        room.Play(11, 1);
        room.All[1].NotePeak(11, new Peak(500, 3, 10, -20, 9999, 7));
        byte[] honest = Post.Put(room.All[1].Evening!).ToArray();
        var letter = new Unpacking(honest.AsSpan(1));
        Assert.Equal(room.All[1].Evening!.Write(), Post.ReadEvening(ref letter).Write());
        letter.End();
        var dice = new Random(3);
        for (int n = 0; n < 20_000; n++)
        {
            byte[] bytes = [.. honest];
            for (int m = dice.Next(1, 4); m > 0; m--) bytes[dice.Next(1, bytes.Length)] = (byte)dice.Next(256);
            try { var from = new Unpacking(bytes.AsSpan(1)); Post.ReadEvening(ref from); from.End(); } catch (BadParcelException) { }
        }
        foreach (string text in (string[])["", "null", "[]", "{}", "{\"Games\":[null]}", room.All[1].Evening!.Write()[..40]]) Assert.Null(Evening.Read(text));
    }
}
