using System.Diagnostics;
using TidebreakWars.Record;
using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>What each medal asks for: matches that win it, and matches that only just do not.</summary>
public class MedalTests
{
    private const string Easy = "Easy", Medium = "Medium", Hard = "Hard", Admiral = "Admiral";
    private const double AtFlood = 300, AtEbb = 540, OneFlood = 391;

    private static PlayedMatch Match(string level, PlayedDeeds? deeds = null, bool bases = true, bool won = true, double seconds = 1300, int lost = 1, int theirs = 0, int points = 0, int against = 0, string country = "france", string map = "Wadden Sea") =>
        Played.One(1, won ? PlayedMatch.Win : PlayedMatch.Loss, seconds, country, level, map, bases ? "Bases" : "Vents") with
        { Teams = [new(points, LostInBattle: 3, LostToSea: lost), new(against, LostInBattle: 9, LostToSea: theirs)], Deeds = deeds };

    private static PlayedMatch[] Many(int count, Func<int, PlayedMatch> match) => [.. Enumerable.Range(0, count).Select(match)];
    private static readonly string[] Flags = [.. Country.All.Select(c => c.Id)];
    private static readonly string[] Shores = [.. MapFile.All.Where(m => !m.Practice).Select(m => m.Title)];

    /// <summary>The least that wins each medal, and what is one step short of it.</summary>
    private static readonly Dictionary<string, (PlayedMatch[] Wins, PlayedMatch[][] Fails)> Cases = new()
    {
        ["landfall"] = ([Match(Easy)], [[Match(Admiral, won: false)], [Match(Easy) with { Result = "left" }]]),
        ["both-tides"] = ([Match(Easy, seconds: AtFlood), Match(Easy, seconds: AtEbb)], [[Match(Easy, seconds: AtFlood), Match(Easy, seconds: AtFlood)], [Match(Easy, seconds: AtFlood), Match(Easy, seconds: 200)], [Match(Easy, seconds: AtFlood), Match(Easy, seconds: AtEbb, won: false)]]),
        ["two-flags"] = ([Match(Easy, country: "egypt"), Match(Easy, country: "usa")], [[Match(Easy, country: "france"), Match(Easy, country: "usa")], [Match(Easy, country: "egypt"), Match(Easy, country: "atlantis")]]),
        ["turn-of-the-tide"] = ([Match(Easy, new() { EbbVents = 1, FloodVents = 1 })], [[Match(Easy, new() { EbbVents = 9 }), Match(Easy, new() { FloodVents = 9 })], [Match(Easy, new() { EbbVents = 1, FloodVents = 1 }, won: false)]]),
        ["beachcomber"] = ([Match(Easy, new() { Wrecks = 10 }, won: false)], [[Match(Easy, new() { Wrecks = 9 }), Match(Easy, new() { Wrecks = 9 })]]),
        ["new-owner"] = ([Match(Easy, new() { Captured = 1 }, won: false)], [[Match(Admiral, new())]]),
        ["dry-boots"] = ([Match(Medium, seconds: OneFlood, lost: 0)], [[Match(Easy, lost: 0)], [Match(Medium, lost: 1)], [Match(Medium, seconds: 389, lost: 0)], [Match(Medium, lost: 0, won: false)]]),
        ["sea-as-ally"] = ([Match(Medium, lost: 0, theirs: 1)], [[Match(Medium, lost: 1, theirs: 9)], [Match(Medium, lost: 0)], [Match(Easy, lost: 0, theirs: 1)], [Match(Medium, lost: 0, theirs: 1, won: false)]]),
        ["sand-and-sea"] = ([Match(Medium, new() { EbbKills = 15, FloodKills = 15 })], [[Match(Medium, new() { EbbKills = 60, FloodKills = 14 }), Match(Medium, new() { EbbKills = 14, FloodKills = 60 })], [Match(Easy, new() { EbbKills = 15, FloodKills = 15 })], [Match(Medium, new() { EbbKills = 15, FloodKills = 15 }, won: false)]]),
        ["above-the-waves"] = ([Match(Medium, new() { AtSea = 5 })], [[Match(Medium, new() { AtSea = 4 })], [Match(Easy, new() { AtSea = 5 })], [Match(Medium, new() { AtSea = 5 }, won: false)]]),
        ["old-hands"] = ([Match(Medium, new() { TopRank = 3 }, won: false)], [[Match(Medium, new() { TopRank = 2 }), Match(Medium, new() { TopRank = 1 })], [Match(Easy, new() { TopRank = 3 })]]),
        ["five-shores"] = (Many(5, n => Match(Medium, map: Shores[n])), [Many(9, n => Match(Medium, map: Shores[n % 4])), Many(5, n => Match(n == 2 ? Easy : Medium, map: Shores[n]))]),
        ["hard-water"] = ([Match(Hard)], [[Match(Medium)], [Match(Hard, bases: false)], [Match(Hard, won: false)]]),
        ["rock-in-the-surf"] = ([Match(Hard, new() { HeldFlood = 5 })], [[Match(Hard, new() { HeldFlood = 4 })], [Match(Medium, new() { HeldFlood = 5 })], [Match(Hard, new() { HeldFlood = 5 }, won: false)]]),
        ["high-water-raid"] = ([Match(Hard, new() { FloodRaid = 5 })], [[Match(Hard, new() { FloodRaid = 4 })], [Match(Medium, new() { FloodRaid = 5 })], [Match(Hard, new() { FloodRaid = 5 }, won: false)]]),
        ["against-the-current"] = ([Match(Hard, new() { Behind = 100 }, bases: false)], [[Match(Hard, new() { Behind = 99 }, bases: false)], [Match(Medium, new() { Behind = 100 }, bases: false)], [Match(Hard, new() { Behind = 100 }, bases: false, won: false)]]),
        ["from-the-ruins"] = ([Match(Hard, new() { BuildingsLost = 4 })], [[Match(Hard, new() { BuildingsLost = 3 }), Match(Hard, new() { BuildingsLost = 3 })], [Match(Medium, new() { BuildingsLost = 4 })], [Match(Hard, new() { BuildingsLost = 4 }, bases: false)], [Match(Hard, new() { BuildingsLost = 4 }, won: false)]]),
        ["ten-flags"] = (Many(10, n => Match(Medium, country: Flags[n])), [Many(20, n => Match(Medium, country: Flags[n % 9])), Many(10, n => Match(n == 5 ? Easy : Medium, country: Flags[n]))]),
        ["admiral"] = ([Match(Admiral)], [[Match(Hard)], [Match(Admiral, bases: false)], [Match(Admiral, won: false)]]),
        ["swift-tide"] = ([Match(Hard, seconds: 719)], [[Match(Hard, seconds: 720)], [Match(Medium, seconds: 500)], [Match(Hard, seconds: 500, bases: false)], [Match(Hard, seconds: 500, won: false)]]),
        ["nothing-for-the-sea"] = ([Match(Admiral, seconds: OneFlood, lost: 0)], [[Match(Admiral, seconds: 389, lost: 0)], [Match(Admiral, lost: 0, bases: false)], [Match(Admiral, lost: 1)], [Match(Hard, lost: 0)], [Match(Admiral, lost: 0, won: false)]]),
        ["not-one-stone"] = ([Match(Admiral, new())], [[Match(Admiral, new() { BuildingsLost = 1 })], [Match(Hard, new())], [Match(Admiral, new(), bases: false)], [Match(Admiral, new(), won: false)]]),
        ["two-to-one"] = ([Match(Admiral, bases: false, points: 1000, against: 500)], [[Match(Admiral, bases: false, points: 1000, against: 501)], [Match(Hard, bases: false, points: 1000)], [Match(Admiral, points: 1000)]]),
        ["long-swell"] = ([.. Many(4, _ => Match(Hard)), Match(Easy, won: false), Match(Hard) with { Result = "left" }, Match(Admiral, bases: false)], [[.. Many(4, _ => Match(Hard)), Match(Hard, won: false), .. Many(4, _ => Match(Hard))], Many(9, n => Match(n % 5 == 4 ? Medium : Hard))[..5]]),
    };

    private static MedalState State(string id, params PlayedMatch[] matches) => Medal.Count(matches).Single(s => s.Medal.Id == id);
    private static PlayedMatch[] At(string sea, PlayedMatch[] matches) => [.. matches.Select(m => m with { Sea = sea })];

    public static TheoryData<string> Ids => [.. Medal.All.Select(m => m.Id)];

    [Fact]
    public void There_are_24_medals_in_four_ranks_and_each_has_its_case()
    {
        Assert.Equal(24, Medal.All.Count);
        Assert.Equal(Medal.All.Select(m => m.Id).Order(), Cases.Keys.Order());
        Assert.Equal(24, Medal.All.Select(m => m.Name).Distinct().Count());
        Assert.Equal(24, Medal.All.Select(m => m.About).Distinct().Count());
        Assert.All(Medal.All.GroupBy(m => m.Rank), rank => Assert.Equal(6, rank.Count()));
        Assert.True(Medal.All.Count(m => m.Tide) >= 9);
        Assert.All(Medal.All, m => Assert.True(m.Goal > 0 && (m.Goal == 1) == (m.Counts == "") && m.About.EndsWith('.') && m.About.Length <= 90, m.Id));
        Assert.All(Medal.All, m => Assert.Same(m, Medal.Find(m.Id)));
    }

    [Theory, MemberData(nameof(Ids))]
    public void The_least_that_is_asked_wins_it(string id)
    {
        PlayedMatch[] wins = Cases[id].Wins;
        MedalState state = State(id, wins);
        Assert.Same(wins[^1], state.Won);
        Assert.Equal(state.Medal.Goal, state.Progress);
        // One match less is not enough, and what comes later takes nothing away.
        Assert.Null(State(id, wins[..^1]).Won);
        Assert.Same(wins[^1], State(id, [.. wins, .. Many(9, _ => Match(Easy, won: false)), .. wins]).Won);
    }

    [Theory, MemberData(nameof(Ids))]
    public void One_step_short_does_not_win_it(string id)
    {
        foreach (PlayedMatch[] fails in Cases[id].Fails)
        {
            MedalState state = State(id, fails);
            Assert.Null(state.Won);
            Assert.InRange(state.Progress, 0, state.Medal.Goal - 1);
        }
    }

    [Theory, MemberData(nameof(Ids))]
    public void A_medal_about_the_tide_needs_a_sea_that_moves(string id)
    {
        PlayedMatch[] wins = Cases[id].Wins;
        bool tide = Medal.Find(id)!.Tide;
        foreach (string still in new[] { "LowWater", "HighWater", "Unknown", "0", "" }) Assert.Equal(!tide, State(id, At(still, wins)).Won != null);
        // A slower sea moves too. A match that long has seen as many tides as the one on a normal sea.
        foreach ((string sea, int slower) in new[] { ("Slow", 2), ("VerySlow", 4) })
            Assert.NotNull(State(id, [.. wins.Select(m => m with { Sea = sea, Seconds = id == "swift-tide" ? m.Seconds : m.Seconds * slower })]).Won);
    }

    [Theory, MemberData(nameof(Ids))]
    public void Matches_from_before_the_medals_win_only_what_they_can_prove(string id)
    {
        PlayedMatch[] old = [.. Cases[id].Wins.Select(m => m with { Deeds = null })];
        Assert.All(old, m => Assert.DoesNotContain("deeds", m.Line()));
        MedalState state = State(id, [.. old.Select(m => PlayedMatch.Read(m.Line())!)]);
        Assert.Equal(!state.Medal.NeedsWitness, state.Won != null);
        if (state.Medal.NeedsWitness) Assert.Equal((0, ""), (state.Progress, state.Closest));
    }

    [Fact]
    public void Nobody_wins_a_medal_of_a_level_when_his_side_is_the_larger_one()
    {
        PlayedMatch even = Match(Hard) with { Players = [new(0, "france"), new(0, "usa", Easy), new(1, "iran", Hard), new(1, "iran", Easy)] };
        Assert.NotNull(State("hard-water", even).Won);
        Assert.NotNull(State("hard-water", even with { Players = [new(0, "france"), new(1, "iran", Hard), new(2, "iran", Easy)], Teams = [new(), new(), new()] }).Won);
        Assert.Null(State("hard-water", even with { Players = even.Players[..3] }).Won);
        Assert.NotNull(State("landfall", even with { Players = even.Players[..3] }).Won);
    }

    [Fact]
    public void The_points_of_the_best_enemy_count_and_not_those_of_all()
    {
        PlayedMatch three = Match(Admiral, bases: false) with { Players = [new(0, "france"), new(1, "iran", Admiral), new(2, "usa", Easy)], Teams = [new(1000), new(400), new(450)] };
        Assert.NotNull(State("two-to-one", three).Won);
        Assert.Null(State("two-to-one", three with { Teams = [new(1000), new(400), new(501)] }).Won);
        Assert.Null(State("two-to-one", three with { Teams = [new(1000), new(400), new(int.MaxValue)] }).Won);
    }

    /// <summary>A later version, or somebody with an editor, can bring all of this. The counting must not stop at it.</summary>
    [Fact]
    public void Strange_matches_break_nothing_and_win_no_medal_of_a_level()
    {
        const int huge = int.MaxValue;
        var most = new PlayedDeeds { EbbVents = huge, FloodVents = huge, EbbKills = huge, FloodKills = huge, HeldFlood = huge, FloodRaid = huge, AtSea = huge, Wrecks = huge, TopRank = 3, Captured = huge, BuildingsLost = huge, Behind = huge };
        PlayedMatch great = Match("Grand Admiral", most, seconds: 9_999_999, lost: 0, theirs: huge, country: "atlantis", map: "Nowhere") with { Sea = "Boiling" };
        PlayedMatch[] strange =
        [
            great, great with { Sea = "Normal", Kind = "Survival" }, great with { Players = [new(0)], Teams = [new()] }, great with { Players = [new(0), new(1)] },
            great with { Players = [new(1, "france"), new(1, "usa", Admiral), new(1, "iran", Admiral)] }, great with { Me = 1, Players = [new(0, null, ""), new(1, "", "7")] },
            great with { Kind = "Vents", Map = "", Teams = [new(huge, huge, null, huge, 0), new(huge, huge, null, huge, huge)] },
        ];
        Assert.All(strange, m => Assert.NotNull(PlayedMatch.Read(m.Line())));
        MedalState[] states = Medal.Count(strange);
        Assert.All(states, s => Assert.InRange(s.Progress, 0, s.Medal.Goal));
        Assert.All(states, s => Assert.True(s.Won == null || s.Medal.Rank == MedalRank.Bronze, s.Medal.Id));
    }

    [Fact]
    public void Progress_is_the_best_and_says_how_near_it_was()
    {
        Assert.Equal(7, State("beachcomber", Match(Easy, new() { Wrecks = 7 }), Match(Easy, new() { Wrecks = 3 })).Progress);
        Assert.Equal(22, State("sand-and-sea", Match(Medium, new() { EbbKills = 40, FloodKills = 7 })).Progress);
        Assert.Equal(4, State("long-swell", [.. Many(4, _ => Match(Hard)), Match(Hard, won: false), Match(Hard)]).Progress);
        Assert.Equal("1 unit lost to the sea", State("dry-boots", Match(Medium, lost: 3), Match(Medium, lost: 1), Match(Easy, lost: 0), Match(Medium, lost: 2)).Closest);
        Assert.Equal("12:05 minutes", State("swift-tide", Match(Hard, seconds: 900), Match(Hard, seconds: 725.9), Match(Hard, seconds: 100, won: false)).Closest);
        Assert.Equal("2 buildings lost", State("not-one-stone", Match(Admiral, new() { BuildingsLost = 2 }), Match(Admiral)).Closest);
        Assert.Equal("1,000 to 640", State("two-to-one", Match(Admiral, bases: false, points: 1000, against: 640)).Closest);
        Assert.All(Medal.Count([]), s => Assert.Equal((null, 0, ""), (s.Won, s.Progress, s.Closest)));
    }

    [Theory]
    [InlineData("Normal", 1), InlineData("Slow", 2), InlineData("VerySlow", 4)]
    public void A_match_knows_what_the_sea_did_from_its_time(string sea, int slower)
    {
        foreach ((double seconds, TidePhase phase, int floods) in new[] { (0, TidePhase.Ebb, 0), (149.95, TidePhase.Ebb, 0), (150, TidePhase.Rising, 0), (240, TidePhase.Flood, 0), (389.95, TidePhase.Flood, 0), (390, TidePhase.Falling, 1), (480, TidePhase.Ebb, 1), (869.95, TidePhase.Flood, 1), (870, TidePhase.Falling, 2) })
        {
            PlayedMatch match = Match(Easy, seconds: seconds * slower) with { Sea = sea };
            Assert.Equal((phase, floods), (match.LastPhase, match.Floods));
        }
        Assert.Equal((null, 0), (Match(Easy) with { Sea = "HighWater" } is var still ? (still.LastPhase, still.Floods) : default));
    }
}

/// <summary>Medals come out of the book of matches.</summary>
public class MedalBookTests(ITestOutputHelper output) : RecordFolder
{
    private static PlayedMatch Win(int n) => Played.One(n) with { Deeds = new() { Wrecks = 5 } };

    [Fact]
    public void A_match_says_which_medals_it_has_brought()
    {
        var book = new RecordBook(File);
        PlayedMatch first = Win(1), second = Win(2) with { Players = [new(0, "egypt"), new(1, "usa", "Medium")], Deeds = new() { Wrecks = 12 } };
        book.Add(first);
        Assert.Equal(["landfall"], book.WonBy(first).Select(m => m.Id));
        book.Add(second);
        Assert.Equal(["two-flags", "beachcomber"], book.WonBy(second).Select(m => m.Id));
        Assert.Equal(["landfall"], book.WonBy(first).Select(m => m.Id));
        // After a new start they are the same, and the file holds no medal.
        Assert.Equal(["landfall", "two-flags", "beachcomber"], new RecordBook(File).Medals.Where(m => m.Won != null).Select(m => m.Medal.Id));
        Assert.DoesNotContain("medal", Text);
        // The same match once more brings nothing.
        PlayedMatch again = PlayedMatch.Read(second.Line())!;
        Assert.Empty(book.Add(again));
        Assert.Empty(book.WonBy(again));
        Assert.Equal(2, book.Matches.Count);
        Assert.True(book.Delete());
        Assert.All(book.Medals, m => Assert.Null(m.Won));
    }

    [Fact]
    public void Nothing_is_new_while_the_matches_before_are_not_known()
    {
        System.IO.File.WriteAllText(File, Head + Line(1));
        RecordBook book;
        PlayedMatch match = Win(2);
        using (new FileStream(File, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            book = new RecordBook(File);
            book.Add(match);
            Assert.Empty(book.WonBy(match));
        }
        book.Retry();
        Assert.Empty(book.WonBy(match));
        Assert.Equal(1UL, book.Medals[0].Won!.Seed);
    }

    [Theory]
    [InlineData("\"wrecks\":-1", false), InlineData("\"top_rank\":4", false), InlineData("\"wrecks\":\"many\"", false), InlineData("\"wrecks\":3,\"whales\":7", true), InlineData("", true)]
    public void Deeds_that_make_no_sense_are_a_broken_line(string deeds, bool good)
    {
        string line = Played.One(1).Line()[..^1] + ",\"deeds\":{" + deeds + "}}";
        Assert.Equal(good, PlayedMatch.Read(line) != null);
    }

    [Fact]
    public void Deeds_come_back_as_they_were()
    {
        var deeds = new PlayedDeeds { EbbVents = 1, FloodVents = 2, EbbKills = 3, FloodKills = 4, HeldFlood = 5, FloodRaid = 6, AtSea = 7, Wrecks = 8, TopRank = 3, Captured = 9, BuildingsLost = 10, Behind = 11 };
        PlayedMatch match = Played.One(1) with { Deeds = deeds };
        Assert.Equal(deeds, PlayedMatch.Read(match.Line())!.Deeds);
        Assert.Equal(match.Line(), PlayedMatch.Read(match.Line())!.Line());
    }

    /// <summary>The first screen and the result count all medals again, so that has to be quick also after many years. No medal is won here, which takes longest.</summary>
    [Theory]
    [InlineData(1_000, 1_000), InlineData(100_000, 10_000)]
    public void Many_matches_are_counted_quickly(int many, int most)
    {
        var deeds = new PlayedDeeds { EbbVents = 3, FloodVents = 2, EbbKills = 22, FloodKills = 19, HeldFlood = 3, FloodRaid = 2, AtSea = 4, Wrecks = 6, TopRank = 2, BuildingsLost = 11, Behind = 0 };
        using (StreamWriter file = System.IO.File.CreateText(File)) // line by line: all of it as one text needs more memory than is free beside the matches of the other tests
        {
            file.Write(Head);
            for (int n = 1; n <= many; n++) file.Write((Played.One(n, PlayedMatch.Loss, level: "Admiral") with { Deeds = deeds }).Line() + "\n");
        }
        long read = Stopwatch.GetTimestamp();
        var book = new RecordBook(File);
        Assert.Equal((many, ""), (book.Matches.Count, book.Trouble));
        long start = Stopwatch.GetTimestamp();
        Assert.All(book.Medals, m => Assert.Null(m.Won));
        double took = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        output.WriteLine($"{many:N0} matches, {new FileInfo(File).Length / 1024:N0} KB: read in {Stopwatch.GetElapsedTime(read, start).TotalMilliseconds:F0} ms, medals counted in {took:F0} ms");
        Assert.True(took < most, $"{took:F0} ms");
    }
}
