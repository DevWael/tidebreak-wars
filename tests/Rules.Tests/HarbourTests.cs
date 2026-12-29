using TidebreakWars.Record;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>King of the harbour: Match.Harbour.cs, HarbourPlan.cs and what computers do about it.</summary>
public class HarbourTests
{
    private const int Second = Tide.TicksPerSecond;

    /// <summary>A match about the harbour in which nobody does anything by himself.</summary>
    private static Match Start(string teams = "1v1", SeaSpeed sea = SeaSpeed.Slow, string map = "Storm Coast", ulong seed = 1)
    {
        MatchSetup setup = MatchSetup.Teams(seed, map, teams) with { Sea = sea, Harbour = true };
        return new Match(setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] });
    }

    private static int Put(Match match, string type, byte player, int cell, int aside = 12_000)
    {
        World world = match.World;
        int unit = world.Add(world.Types.Find(type), player, cell);
        (world.X[unit], world.Y[unit]) = (world.Map.CentreX(cell) + aside, world.Map.CentreY(cell) + 6000);
        world.Stances[unit] = Stance.HoldFire;
        return unit;
    }

    private static void Run(Match match, int ticks) { for (int n = 0; n < ticks && match.Winner < 0; n++) match.Step(); }

    [Fact]
    public void Only_a_match_that_asks_for_it_has_a_harbour()
    {
        Assert.Null(new Match(MatchSetup.Teams(1, "Storm Coast", "1v1")).Harbour);
        Assert.NotNull(Start().Harbour);
        Assert.Throws<ArgumentException>(() => new Match(MatchSetup.Teams(1, "Storm Coast", "1v1", mode: MatchMode.Vents) with { Harbour = true }));
        Assert.Throws<ArgumentException>(() => new Match(MatchSetup.Survive(1, "Storm Coast", BotLevel.Easy) with { Harbour = true }));
    }

    public static TheoryData<string, SeaSpeed> Shores()
    {
        var data = new TheoryData<string, SeaSpeed>();
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice && m.Starts.Length > 2)) foreach (SeaSpeed sea in (SeaSpeed[])[SeaSpeed.Slow, SeaSpeed.LowWater, SeaSpeed.HighWater]) data.Add(plan.Title, sea);
        return data;
    }

    /// <summary>What somebody draws can have no flats, no sea or no land. Before, START led back to the first screen without a word.</summary>
    [Theory]
    [InlineData("All land", SeaSpeed.Slow), InlineData("All land", SeaSpeed.HighWater), InlineData("All hills", SeaSpeed.HighWater), InlineData("Nothing", SeaSpeed.Slow), InlineData("Only islands", SeaSpeed.LowWater)]
    [InlineData("Two shores", SeaSpeed.Slow), InlineData("Wall", SeaSpeed.Slow), InlineData("Six in a row", SeaSpeed.HighWater)]
    public void Every_coast_that_is_drawn_has_two_harbours_too(string name, SeaSpeed sea)
    {
        string title = NewCoast.OwnCoast.TitleOf(OwnCoastTests.Sample(name));
        int most = MapFile.Plan(title).Starts.Length;
        foreach (int players in new[] { 2, most }.Distinct())
        {
            Match match = Start(string.Join('v', Enumerable.Repeat(1, players)), sea, title, seed: 3);
            int[] places = match.Harbour!.Places;
            Assert.Equal(2, places.Length);
            Assert.True(match.World.Map.Between(places[0], places[1]) > 45_000L * 45_000);
            foreach (int place in places) for (int start = 0; start < most; start++) Assert.False(match.World.Map.IsAtStart(start, place, 10), "a harbour in a base");
        }
    }

    [Theory]
    [InlineData("All land"), InlineData("Nothing"), InlineData("Two shores")]
    public void Computers_go_to_a_harbour_on_a_drawn_coast(string name)
    {
        Match match = new(MatchSetup.Teams(5, NewCoast.OwnCoast.TitleOf(OwnCoastTests.Sample(name)), "1v1", BotLevel.Hard) with { Harbour = true });
        while (match.World.Tick < 24_000 && match.Winner < 0 && match.Harbour!.Holder < 0) { match.World.Events.Clear(); match.Step(); }
        Assert.True(match.Harbour!.Holder >= 0, "nobody took it in 20 minutes");
    }

    [Theory, MemberData(nameof(Shores))]
    public void Every_big_map_has_two_harbours_that_everybody_reaches(string title, SeaSpeed sea)
    {
        int most = MapFile.Plan(title).Starts.Length;
        foreach (int players in (int[])[2, most])
        {
            Match match = Start(string.Join('v', Enumerable.Repeat(1, players)), sea, title, seed: (ulong)players);
            Map map = match.World.Map;
            int[] places = match.Harbour!.Places;
            Assert.Equal(2, places.Length);
            Assert.True(map.Between(places[0], places[1]) > 150_000L * 150_000);
            foreach (int place in places)
            {
                // Beside the pier, which nobody drives through.
                int beside = place + 8;
                Assert.True(map.IsTidal(beside) || map.IsIce(beside), "a harbour lies where the sea comes and goes");
                for (int start = 0; start < most; start++) Assert.False(map.IsAtStart(start, place, 10), "a harbour in a base");
                for (int p = 0; p < players; p++)
                {
                    int start = match.World.StartOf(p);
                    if (sea != SeaSpeed.HighWater) Assert.Equal(map.Region(Mover.Land, map.Home(start, Mover.Land)), map.Region(Mover.Land, beside));
                    if (sea != SeaSpeed.LowWater) Assert.Equal(map.Region(Mover.Ship, map.Home(start, Mover.Ship)), map.Region(Mover.Ship, beside));
                }
            }
            Assert.Equal(places, Start(string.Join('v', Enumerable.Repeat(1, players)), sea, title, seed: (ulong)players).Harbour!.Places);
        }
    }

    [Fact]
    public void Who_stands_there_alone_takes_it_and_keeps_it_when_he_leaves()
    {
        Match match = Start();
        Harbour harbour = match.Harbour!;
        int tank = Put(match, "halberd", 0, harbour.Cell);
        Run(match, Match.CaptureTime / 2);
        Assert.Equal((-1, 0), (harbour.Holder, harbour.Taker));
        Run(match, Match.CaptureTime / 2 + 8);
        Assert.Equal((0, false), (harbour.Holder, harbour.Contested));
        int before = harbour.Held[0];
        match.World.Remove(tank, EventKind.Destroyed);
        Run(match, 100);
        Assert.Equal((0, before + 100), (harbour.Holder, harbour.Held[0]));
        Assert.Equal(0, harbour.Held[1]);
    }

    [Fact]
    public void Nobody_s_clock_runs_while_it_is_contested()
    {
        Match match = Start();
        Harbour harbour = match.Harbour!;
        Put(match, "halberd", 0, harbour.Cell);
        Run(match, Match.CaptureTime + 20);
        int enemy = Put(match, "halberd", 1, harbour.Cell, -12_000);
        Run(match, 8);
        int held = harbour.Held[0];
        Assert.True(harbour.Contested);
        Run(match, 200);
        Assert.Equal((0, held, 0), (harbour.Holder, harbour.Held[0], harbour.Held[1]));
        match.World.Remove(enemy, EventKind.Destroyed);
        Run(match, 100);
        Assert.False(harbour.Contested);
        Assert.True(harbour.Held[0] >= held + 90);
        // An enemy alone stops the clock at once and takes it after a while.
        for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Kind[i] == Mover.Land && match.World.Player[i] == 0) match.World.Remove(i, EventKind.Destroyed);
        Put(match, "halberd", 1, harbour.Cell);
        Run(match, 8);
        held = harbour.Held[0];
        Run(match, Match.CaptureTime + 8);
        Assert.Equal((1, held), (harbour.Holder, harbour.Held[0]));
        Assert.True(harbour.Held[1] > 0);
    }

    [Fact]
    public void Aircraft_and_the_unarmed_do_not_count()
    {
        Match match = Start();
        World world = match.World;
        int plane = Put(match, "gull", 0, match.Harbour!.Cell), crew = Put(match, "engineers", 0, match.Harbour.Cell), tank = Put(match, "halberd", 0, match.Harbour.Cell);
        Assert.False(match.CountsAtHarbour(plane));
        Assert.Equal(world.TypeOf(crew).Damage > 0, match.CountsAtHarbour(crew));
        Assert.True(match.CountsAtHarbour(tank));
    }

    [Fact]
    public void It_moves_once_and_everybody_hears_of_it_two_minutes_before()
    {
        Match match = Start();
        Harbour harbour = match.Harbour!;
        match.World.KeepEvents = true;
        int first = harbour.Places[0], second = harbour.Places[1];
        harbour.Holder = 1;
        harbour.Held[1] = Harbour.AnnouncedAt - 10;
        Run(match, 9);
        Assert.Equal(-1, harbour.NextCell);
        Run(match, 1);
        Assert.Equal((first, second, match.World.Tick + Harbour.Notice), (harbour.Cell, harbour.NextCell, harbour.MovesAt));
        Assert.Single(match.World.Events, e => e.Kind == EventKind.HarbourMoves);
        Run(match, Second + 2);
        foreach (TeamView view in match.World.Views) Assert.True(view.Knows(second + 5), "the ground of the next one is known");
        Run(match, Harbour.Notice);
        Assert.Equal((second, -1, -1), (harbour.Cell, harbour.NextCell, harbour.Holder));
        Assert.Single(match.World.Events, e => e.Kind == EventKind.HarbourMoved);
        // Nobody can have won before that, and it stays there.
        Assert.True(Harbour.AnnouncedAt + Harbour.Notice < Harbour.Goal);
        harbour.Holder = 0;
        harbour.Held[0] = Harbour.AnnouncedAt - 5;
        Run(match, Harbour.Notice + 100);
        Assert.Equal(second, harbour.Cell);
        Assert.Single(match.World.Events, e => e.Kind == EventKind.HarbourMoves);
    }

    [Fact]
    public void Ten_minutes_in_all_win_also_for_allies_together()
    {
        Match match = Start("2v2");
        Harbour harbour = match.Harbour!;
        harbour.Held[1] = Harbour.Goal - Match.CaptureTime;
        Put(match, "halberd", 3, harbour.Cell);
        Run(match, Match.CaptureTime + 20);
        Assert.Equal(1, harbour.Holder);
        Run(match, Match.CaptureTime);
        Assert.Equal(1, match.Winner);
        PlayedMatch played = PlayedMatch.Of(match, 2, [0, 0], DateTime.UtcNow, "test", 0);
        Assert.Equal((PlayedMatch.Harbour, PlayedMatch.Win), (played.Kind, played.Result));
        Assert.Equal(PlayedMatch.Harbour, PlayedMatch.Read(played.Line())!.Kind);
        Assert.Equal(PlayedMatch.Loss, PlayedMatch.Of(match, 0, [0, 0], DateTime.UtcNow, "test", 0).Result);
    }

    [Fact]
    public void Who_is_out_holds_nothing_and_the_last_one_wins()
    {
        Match match = Start("1v1v1");
        Harbour harbour = match.Harbour!;
        harbour.Holder = 2;
        void Raze(int player) { for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Player[i] == player) match.World.Remove(i, EventKind.Destroyed); }
        Raze(2);
        Run(match, 4);
        Assert.Equal(-1, harbour.Holder);
        Assert.Equal(-1, match.Winner);
        Raze(1);
        Run(match, 4);
        Assert.Equal(0, match.Winner);
    }

    [Fact]
    public void Nobody_builds_in_a_harbour()
    {
        Match match = Start();
        World world = match.World;
        int plant = world.Types.Find("fusion-plant"), cell = match.Harbour!.Cell;
        Put(match, "halberd", 0, cell);
        world.Add(world.Types.Find("nato", Role.Command), 0, cell + 40);
        Run(match, 40);
        Assert.Equal(Site.NearPlace, match.CheckPlace(0, plant, cell + 9, true));
        Assert.NotEqual(Site.NearPlace, match.CheckPlace(0, plant, cell + 34, true));
    }

    [Theory]
    [InlineData("1v1", "Storm Coast", SeaSpeed.Slow), InlineData("1v1v1v1", "Great Delta", SeaSpeed.Normal)]
    public async Task A_saved_match_and_a_replay_go_on_in_the_same_way(string teams, string map, SeaSpeed sea)
    {
        MatchState state = MatchState.Begin(new Match(MatchSetup.Teams(7, map, teams, BotLevel.Hard) with { Sea = sea, Harbour = true, Landmarks = true, StartMoney = 20_000 }));
        Match match = state.Match, copy = match;
        var chronicle = new Chronicle();
        const int saved = 5000, end = 7500;
        while (match.World.Tick < end && match.Winner < 0)
        {
            chronicle.Print(match);
            match.Step();
            chronicle.Note(match);
            if (match.World.Tick == saved)
            {
                // Something of every field.
                match.Harbour!.Holder = 0;
                Array.Fill(match.Harbour.Held, Harbour.AnnouncedAt - 100);
                copy = MatchState.Load(state.Save()).Match;
                Assert.Null(MatchState.Difference(match, copy));
            }
            else if (match.World.Tick > saved) copy.Step();
        }
        Assert.Equal(match.Fingerprint(), copy.Fingerprint());
        Assert.True(match.Harbour!.MovesAt >= 0);

        // The same without the hand of the test: from its orders alone.
        (match, chronicle) = (new Match(match.Setup), new Chronicle());
        while (match.World.Tick < 4000 && match.Winner < 0) { chronicle.Print(match); match.Step(); chronicle.Note(match); }
        using var timeline = new Timeline(Tape.Of(match, chronicle));
        (MatchState there, _) = await timeline.Reach(match.World.Tick);
        Assert.Equal(match.Fingerprint(), there.Match.Fingerprint());
        Assert.Null(timeline.Wrong);
    }

    [Theory]
    [InlineData(BotLevel.Easy, SeaSpeed.Slow), InlineData(BotLevel.Medium, SeaSpeed.Normal), InlineData(BotLevel.Hard, SeaSpeed.LowWater), InlineData(BotLevel.Admiral, SeaSpeed.HighWater)]
    public void Computers_of_every_level_go_for_it_with_every_sea(BotLevel level, SeaSpeed sea)
    {
        // Now and then a base falls before anybody has the harbour: once in twenty matches of Admirals. So one match alone proves nothing.
        var ends = new List<string>();
        for (ulong seed = 3; seed < 6; seed++)
        {
            var match = new Match(MatchSetup.Teams(seed, "Storm Coast", "1v1", level) with { Sea = sea, Harbour = true });
            while (match.Winner < 0 && match.Harbour!.Held.Max() < 30 * Second && match.World.Tick < 20 * 60 * Second) match.Step();
            if (match.Harbour!.Held.Max() < 30 * Second) ends.Add($"seed {seed}: nobody held the harbour in {match.World.Tick / Second / 60} minutes");
        }
        Assert.True(ends.Count <= 1, string.Join(", ", ends));
    }
}
