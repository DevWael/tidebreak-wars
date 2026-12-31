using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Missions for two persons: every file is whole, each person has work of his own, and it goes through saves, replays and the network.</summary>
public class MissionTwoTests
{
    public static TheoryData<string> All => [.. MissionPlan.Two.Select(m => m.Id)];

    private static Match Play(MissionPlan plan, BotLevel level, int skill, int friend, int minutes = 75, int dice = 0)
    {
        MatchSetup setup = plan.Setup(level, plan.Players[0].Base && skill > 0 ? level : null);
        var match = new Match(setup with { Seed = setup.Seed + (ulong)dice });
        Go(match, skill, friend, minutes);
        return match;
    }

    private static void Go(Match match, int skill, int friend, int minutes)
    {
        MissionPilot[] pilots = [new(match, skill), new(match, friend, (byte)match.MissionPlan!.Friend)];
        while (match.Winner < 0 && match.World.Tick < minutes * 60 * Tide.TicksPerSecond) { foreach (MissionPilot pilot in pilots) pilot.Think(); match.Step(); match.World.Events.Clear(); }
    }

    [Fact]
    public void Each_is_made_from_one_for_one()
    {
        Assert.NotEmpty(MissionPlan.Two);
        Assert.Equal(MissionPlan.Two.Length, MissionPlan.Two.Select(m => m.Of).Distinct().Count());
        Assert.All(MissionPlan.Two, two =>
        {
            MissionPlan one = MissionPlan.Find(two.Of)!;
            Assert.Equal((one.Campaign, one.Number, one.Title, one.Map, $"{one.Id}two"), (two.Campaign, two.Number, two.Title, two.Map, two.Id));
            Assert.Same(two, MissionPlan.TwoOf(one));
            Assert.False(one.IsTwo);
            Assert.Contains(two.Id, $"{new StorySide(two.Id)}"); // it can be written down, though each knows the next one and the one before
        });
        Assert.DoesNotContain(MissionPlan.All, m => m.IsTwo);
    }

    [Theory, MemberData(nameof(All))]
    public void Its_texts_are_short(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        Assert.All(plan.Goals, g => Assert.InRange(g.Text.Split(' ').Length, 1, 6));
        Assert.All(plan.Lines, l => Assert.InRange(l.Line.Text.Split(' ').Length, 1, 15));
        Assert.All(plan.Lines, l => Assert.NotEqual("", l.Line.Mood));
        Assert.NotNull(plan.Lasts);
        Assert.All(plan.Parts!, p => Assert.InRange(p.Split(' ').Length, 1, 7));
        Assert.Equal(plan.Lines.Count(), plan.Lines.Select(l => l.Name).Distinct().Count());
    }

    /// <summary>It is not one army cut in halves: each has units, and goals that the other does not have.</summary>
    [Theory, MemberData(nameof(All))]
    public void Each_has_work_of_his_own(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        Assert.NotEqual(plan.Players[0].Country, plan.Players[plan.Friend].Country); // their faces stand beside each other at the table
        MissionDeed[] goals = [.. plan.Events.SelectMany(e => e.Do).Where(d => d.Goal != null)];
        Assert.All((int[])[0, 1], n => Assert.True(goals.Count(d => d.For == n) >= 2, $"person {n + 1} has fewer than two goals of his own"));
        Assert.True(plan.Goals.All(g => goals.Any(d => d.Goal == g.Id)), $"nobody ever gets: {string.Join(", ", plan.Goals.Where(g => goals.All(d => d.Goal != g.Id)).Select(g => g.Id))}");
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            var match = new Match(plan.Setup(level));
            foreach (int who in (int[])[0, plan.Friend]) Assert.Contains(Enumerable.Range(0, match.World.Count), i => match.World.Player[i] == who);
            Assert.Equal(match.World.SideOf(0), match.World.SideOf(plan.Friend));
        }
    }

    [Theory, MemberData(nameof(All))]
    public void Everything_stands_where_the_file_wants_it(string id) => new MissionTests().Everything_stands_where_the_file_wants_it(id);

    [Theory, MemberData(nameof(All))]
    public void Two_can_win_it(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            // On Hard and Admiral two such pilots win about every second time, whoever has the better dice: so one of six has to be won.
            Match match = Play(plan, level, 100, 100);
            int used = 1;
            for (; used < 6 && level >= BotLevel.Hard && match.Winner != 0; used++) match = Play(plan, level, 100, 100, dice: used);
            double minutes = Minutes(match);
            Assert.True(match.Winner == 0, $"{plan.Title} on {level}: {match.Winner} after {minutes:F1} minutes");
            Assert.InRange(minutes, 7.5, 46);
            if (minutes >= 12) continue;
            // One play says little about how long it lasts: a short one is looked at with four more dice, and those that were won count together.
            // The first pilots miss nothing. The others are as in "missions count" of the match tool: some a little slower, as people are.
            List<double> won = [minutes];
            // Nine Arms on Easy takes 8 to 15 minutes, 9.8 on average of twenty: when five plays say too short, ten more are asked.
            for (int dice = used; dice < used + 4 || dice < used + 14 && won.Average() < 9; dice++) if (Play(plan, level, 100 - dice % 3 * 10, 100 - dice % 3 * 10, dice: dice) is { Winner: 0 } other) won.Add(Minutes(other));
            string all = $"{plan.Title} on {level}: won after {string.Join(", ", won.Select(m => m.ToString("F1")))} minutes";
            Assert.True(won.Min() >= 7.5, all);
            Assert.True(won.Average() >= 9, all);
        }
    }

    private static double Minutes(Match match) => match.World.Tick / (60.0 * Tide.TicksPerSecond);

    [Theory, MemberData(nameof(All))]
    public void Two_who_do_nothing_lose_it(string id)
    {
        foreach (BotLevel level in (ReadOnlySpan<BotLevel>)[BotLevel.Easy, BotLevel.Admiral])
            Assert.True(Play(MissionPlan.Find(id)!, level, 0, 0) is { Winner: 1 }, $"{id} on {level}");
    }

    /// <summary>The friend is needed: without his work it is lost.</summary>
    [Theory, MemberData(nameof(All))]
    public void One_alone_does_not_win_it(string id)
    {
        Match match = Play(MissionPlan.Find(id)!, BotLevel.Hard, 100, 0);
        Assert.True(match.Winner != 0, $"{id} on Hard, with a friend who does nothing: won after {match.World.Tick / 1200} minutes");
    }

    [Theory, MemberData(nameof(All))]
    public void A_saved_one_goes_on_in_the_same_way(string id)
    {
        MatchState state = MatchState.Begin(new Match(MissionPlan.Find(id)!.Setup(BotLevel.Medium)));
        Go(state.Match, 100, 100, 6);
        Match copy = MatchState.Load(state.Save()).Match;
        Assert.Equal(state.Match.Fingerprint(), copy.Fingerprint());
        foreach (Match match in (ReadOnlySpan<Match>)[state.Match, copy]) Go(match, 100, 100, 8);
        Assert.Equal(state.Match.Fingerprint(), copy.Fingerprint());
        Assert.Equal((state.Match.GoalOf(0), state.Match.GoalOf(state.Match.MissionPlan!.Friend)), (copy.GoalOf(0), copy.GoalOf(copy.MissionPlan!.Friend)));
    }

    [Theory, MemberData(nameof(All))]
    public void A_replay_shows_the_same(string id)
    {
        Match match = Play(MissionPlan.Find(id)!, BotLevel.Medium, 100, 100, 8), replay = new(match.Setup, replay: true);
        int next = 0;
        while (replay.World.Tick < match.World.Tick)
        {
            for (; next < match.Log.Count && match.Log[next].Tick == replay.World.Tick; next++) replay.Give(match.Log[next].Command);
            replay.Step();
        }
        Assert.Equal(match.Fingerprint(), replay.Fingerprint());
    }

    /// <summary>Trial Day: whoever holds the lever too long is told to hold it once more, or the ship would lie dry for ever.</summary>
    [Fact]
    public void A_wrong_tide_can_be_made_good()
    {
        MissionPlan plan = MissionPlan.Find("ten3two")!;
        var match = new Match(plan.Setup(BotLevel.Easy));
        int sail = Array.FindIndex(plan.Events, e => e.Id == "sail");
        MissionPilot[] pilots = [new(match), new(match, 100, 1)];
        while (match.Mission!.Happened[sail] < 0) { foreach (MissionPilot pilot in pilots) pilot.Think(); match.Step(); }
        int Until(string goal) { while (match.Winner < 0 && plan.Goals[match.GoalOf(0)].Id != goal) match.Step(); return match.Winner; }
        // From here on nobody gives an order: whoever stands at the lever stays there.
        Assert.Equal("off", plan.Goals[match.GoalOf(0)].Id);
        Assert.Equal(-1, Until("hold-come"));
        Assert.Contains(match.World.Map.Clock.Phase(match.World.Tick), (TidePhase[])[TidePhase.Falling, TidePhase.Ebb]);
        Assert.Equal(-1, Until("off"));
        Assert.Equal(TidePhase.Flood, match.World.Map.Clock.Phase(match.World.Tick));
    }

    /// <summary>The host takes the other part, and the two agree to the end: with cuts, with one who leaves and comes back, and with a new host.</summary>
    [Theory]
    [InlineData("", false)]
    [InlineData("300:crash=1;700:back=1", true)]
    [InlineData("400:leave=0", false)]
    public void Two_agree_over_a_bad_network(string story, bool turned) =>
        Assert.StartsWith("ok", Villages.Play(2, 0, 1800, 21, "", new Weather(25, 20, 30, 20), 4, story, mission: new StorySide("nine4two", BotLevel.Medium, turned)));

    /// <summary>Whoever sits down while a mission lies on the table has his own country again when the host chooses another match.</summary>
    [Fact]
    public void A_guest_gets_his_country_back()
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        MatchSetup frame = Villages.Table(2, 0, "Storm Coast").Frame;
        Session host = Session.Host(house, Passport.New("P0"), Villages.Table(2, 0, "Storm Coast"), clock: () => now, rules: 1);
        List<Session> all = [host];
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; foreach (Session one in all) one.Look(); } }
        Wait(200);
        host.SetStory(new StorySide("nine4two"));
        Wait(200);
        all.Add(Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1", "germany"), clock: () => now, rules: 1));
        Wait(1000);
        Assert.Equal("usa", all[1].Table!.Chairs[1].Country);
        host.SetFrame(frame);
        Wait(500);
        Assert.Equal("germany", all[1].Table!.Chairs[1].Country);
        foreach (Session one in all) one.Dispose();
    }

    [Theory]
    [InlineData(false), InlineData(true)]
    public void After_a_mission_both_sit_at_the_table_again(bool hostLeaves)
    {
        long now = 0;
        var village = new Village();
        ICarrier house = village.House();
        Session host = Session.Host(house, Passport.New("P0"), new StorySide("nine4two", BotLevel.Hard).Table(), clock: () => now, rules: 1);
        Session guest = Session.Join(village.House(), new IPEndPoint(IPAddress.Loopback, house.Port), Passport.New("P1"), clock: () => now, rules: 1);
        List<Session> all = [host, guest];
        void Wait(int ms) { for (int n = 0; n < ms; n += 5) { now += 5; foreach (Session one in all) { one.Look(); if (one.TakeArrival() != null) one.Loaded(); } } }
        Wait(1000);
        Assert.Equal(["france", "usa"], guest.Table!.Chairs.Select(c => c.Country));
        // Nobody chooses a country or a side here: they belong to the story.
        guest.Wish(guest.Table.Chairs[1] with { Country = "russia", Team = 1, Colour = 6 });
        Wait(500);
        Assert.Equal(("usa", 0, 4), (host.Table!.Chairs[1].Country, host.Table.Chairs[1].Team, host.Table.Chairs[1].Colour));
        host.SetStory(new StorySide("nine4two", BotLevel.Hard, Turned: true));
        Wait(500);
        Assert.Equal(["usa", "france"], guest.Table!.Chairs.Select(c => c.Country));
        guest.Wish(guest.Table.Chairs[1] with { Ready = true });
        Wait(500);
        Assert.True(host.Start(1));
        Wait(1500);
        Assert.Equal(("nine4two", 1, 0), (guest.Setup!.Mission, host.Player, guest.Player));
        if (hostLeaves) { host.Dispose(); all.Remove(host); Wait(6000); }
        foreach (Session one in all) one.IsOver();
        all[0].Again();
        Wait(1500);
        Assert.All(all, s => Assert.True(s.Table is { Story: { Mission: "nine4two", Level: BotLevel.Hard }, Chairs.Length: 2 }));
        foreach (Session one in all) one.Dispose();
    }

    [Theory]
    [InlineData("\"friend\": 1", "\"friend\": 3")]
    [InlineData("\"of\": \"nine4\"", "\"of\": \"nine44\"")]
    [InlineData("\"id\": \"nine4two\"", "\"without\": [\"bth\"], \"id\": \"nine4two\"")]
    [InlineData("\"goal\": \"guns\"", "\"goal\": \"gns\"")]
    [InlineData("\"for\": 1", "\"for\": 2")]
    [InlineData("\"holds\": \"flak\"", "\"holds\": \"flk\"")]
    public void A_mistake_in_a_file_is_found_when_it_is_read(string right, string wrong)
    {
        string file = Catalogue.BuiltIn("together/nine4.json");
        Assert.Contains(right, file);
        MissionPlan.ReadTwo(file);
        Assert.ThrowsAny<Exception>(() => MissionPlan.ReadTwo(file.Replace(right, wrong)));
    }
}
