using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Missions: every file is whole, each can be won and lost at every level, and saves and replays go through the same.</summary>
public class MissionTests
{
    public static TheoryData<string> All => [.. MissionPlan.All.Select(m => m.Id)];

    private static Match Play(MissionPlan plan, BotLevel level, int skill, int minutes = 60, Action<Match>? each = null)
    {
        var match = new Match(plan.Setup(level, plan.Players[0].Base && skill > 0 ? level : null));
        Go(match, new MissionPilot(match, skill), minutes * 60 * Tide.TicksPerSecond, each);
        return match;
    }

    private static void Go(Match match, MissionPilot pilot, int until, Action<Match>? each = null)
    {
        while (match.Winner < 0 && match.World.Tick < until) { pilot.Think(); match.Step(); each?.Invoke(match); match.World.Events.Clear(); }
    }

    /// <summary>What is left of a mission that was played to its end: a save after nine minutes and who played it, and a fingerprint after ten and after eleven.</summary>
    private sealed record Played(MatchSetup Setup, int Winner, int Tick, bool[] Done, byte[] Save, MissionPilot Pilot, ulong Saved, (int Tick, Command Command)[] Orders, int Until, ulong Print, ulong Later);

    // The one on Medium is played once, for three tests.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<Played>> _medium = [];
    private static Played Medium(MissionPlan plan) => _medium.GetOrAdd(plan.Id, _ => new(() =>
    {
        const int minute = 60 * Tide.TicksPerSecond;
        MatchState state = MatchState.Begin(new Match(plan.Setup(BotLevel.Medium, plan.Players[0].Base ? BotLevel.Medium : null)));
        Match match = state.Match;
        var pilot = new MissionPilot(match, 100);
        // In the middle, with a goal that is reached, words that were said and units on their way.
        Go(match, pilot, 9 * minute);
        (byte[] save, MissionPilot then, ulong saved) = (state.Save(), pilot.For(match), match.Fingerprint());
        Go(match, pilot, 10 * minute);
        ((int, Command)[] orders, int until, ulong print) = ([.. match.Log], match.World.Tick, match.Fingerprint());
        Go(match, pilot, 11 * minute);
        ulong later = match.Fingerprint();
        Go(match, pilot, 60 * minute);
        return new Played(match.Setup, match.Winner, match.World.Tick, [.. match.Mission!.Done], save, then, saved, orders, until, print, later);
    })).Value;

    [Fact]
    public void Every_campaign_is_counted_from_one_without_a_gap()
    {
        Assert.NotEmpty(MissionPlan.All);
        foreach (var campaign in MissionPlan.All.GroupBy(m => m.Campaign)) Assert.Equal(Enumerable.Range(1, campaign.Count()), campaign.Select(m => m.Number));
        Assert.Equal(MissionPlan.All.Length, MissionPlan.All.Select(m => m.Id).Distinct().Count());
    }

    /// <summary>What is written for a click or a glance: docs/wording.md.</summary>
    [Theory, MemberData(nameof(All))]
    public void Its_texts_are_short(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        Assert.All(plan.Goals, g => Assert.InRange(g.Text.Split(' ').Length, 1, 6));
        Assert.All(plan.Lines, l => Assert.InRange(l.Line.Text.Split(' ').Length, 1, 15));
        Assert.All(plan.Lines, l => Assert.NotEqual("", l.Line.Mood));
        Assert.Equal(plan.Lines.Count(), plan.Lines.Select(l => l.Name).Distinct().Count());
        Assert.InRange(plan.Minutes, 15, 30);
    }

    /// <summary>Nobody stands in a wall, in deep water or off the map, and every building fits.</summary>
    [Theory, MemberData(nameof(All))]
    public void Everything_stands_where_the_file_wants_it(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        foreach (BotLevel level in Enum.GetValues<BotLevel>())
        {
            var match = new Match(plan.Setup(level));
            Assert.Equal((plan.Units ?? []).Sum(u => u.Count?.At(level) ?? 1), match.Mission!.Units.Count);
            int next = 0;
            foreach (MissionGroup group in plan.Units ?? [])
                for (int n = 0; n < (group.Count?.At(level) ?? 1); n++)
                {
                    int slot = match.World.SlotOf(match.Mission.Units[next++].Id), cell = match.World.CellOf(slot);
                    double far = Math.Sqrt(match.World.Map.Between(cell, match.PlaceOf(group.At))) / 1000;
                    Assert.True(far <= plan.Places[group.At][2] + 4, $"{group.Type} at {group.At} is {far:F0} m away");
                    if (match.World.Kind[slot] != Mover.Fixed) Assert.False(match.World.Map.IsClosed(match.World.Kind[slot], cell, 0), $"{group.Type} at {group.At}");
                    else Assert.True(HasRoom(match, slot), $"{group.Type} at {group.At}");
                }
        }
    }

    // Whether a building has the ground for itself. Beside a wall it may stand closer than a player could build.
    private static bool HasRoom(Match match, int slot)
    {
        (Map map, UnitType type, int cell) = (match.World.Map, match.World.TypeOf(slot), match.World.CellOf(slot));
        match.World.TakeAway(slot);
        return map.Under(type, cell).All(c => !map.IsBlocked(c) && map.WallAt(c) < 0) && map.FootingOf(type, cell, rough: true) != Footing.Uneven;
    }

    /// <summary>The way that is meant wins, on every level up to Hard at least, in the time that the page says.</summary>
    [Theory, MemberData(nameof(All))]
    public void It_can_be_won(string id)
    {
        MissionPlan plan = MissionPlan.Find(id)!;
        foreach (BotLevel level in (ReadOnlySpan<BotLevel>)[BotLevel.Easy, BotLevel.Hard]) Check(level, Play(plan, level, 100));
        Wins(BotLevel.Medium, Medium(plan).Winner, Medium(plan).Tick, Medium(plan).Done);
        // In Cold Post on Admiral one lost truck decides, so one pilot says little: of three, two have to win.
        int needed = id == "nine3" ? 2 : 1;
        int won = 0;
        List<string> all = [];
        foreach (int skill in (ReadOnlySpan<int>)(id == "nine3" ? [100, 90, 80] : [100]))
        {
            if (won == needed) break;
            Match match = Play(plan, BotLevel.Admiral, skill);
            all.Add($"skill {skill}: {match.Winner} after {match.World.Tick / (60 * Tide.TicksPerSecond)} minutes");
            if (match.Winner != 0) continue;
            won++;
            Check(BotLevel.Admiral, match);
        }
        Assert.True(won == needed, $"{plan.Title} on Admiral: {string.Join(", ", all)}");

        void Check(BotLevel level, Match match) => Wins(level, match.Winner, match.World.Tick, match.Mission!.Done);
        void Wins(BotLevel level, int winner, int tick, IReadOnlyList<bool> done)
        {
            int minutes = tick / (60 * Tide.TicksPerSecond);
            Assert.True(winner == 0, $"{plan.Title} on {level}: {winner} after {minutes} minutes");
            Assert.All(plan.Goals.Select((g, n) => (g, n)).Where(g => plan.Events.Any(e => e.Do.Any(d => d.Done == g.g.Id))), g => Assert.True(done[g.n], g.g.Text));
            Assert.InRange(minutes, 12, 32);
        }
    }

    /// <summary>Who does nothing loses, and never waits for ever.</summary>
    [Theory, MemberData(nameof(All))]
    public void It_can_be_lost(string id)
    {
        foreach (BotLevel level in (ReadOnlySpan<BotLevel>)[BotLevel.Easy, BotLevel.Admiral])
        {
            Match match = Play(MissionPlan.Find(id)!, level, 0, 75);
            Assert.True(match.Winner == 1, $"{id} on {level}: {match.Winner} after {match.World.Tick / 1200} minutes");
        }
    }

    [Theory, MemberData(nameof(All))]
    public void A_saved_mission_goes_on_in_the_same_way(string id)
    {
        Played played = Medium(MissionPlan.Find(id)!);
        Match copy = MatchState.Load(played.Save).Match;
        Assert.Equal(played.Saved, copy.Fingerprint());
        Go(copy, played.Pilot.For(copy), 11 * 60 * Tide.TicksPerSecond);
        Assert.Equal(played.Later, copy.Fingerprint());
    }

    /// <summary>The orders of the mission are not in the log, because the mission gives them again.</summary>
    [Theory, MemberData(nameof(All))]
    public void A_replay_shows_the_same(string id)
    {
        Played played = Medium(MissionPlan.Find(id)!);
        var replay = new Match(played.Setup, replay: true);
        int next = 0;
        while (replay.World.Tick < played.Until)
        {
            for (; next < played.Orders.Length && played.Orders[next].Tick == replay.World.Tick; next++) replay.Give(played.Orders[next].Command);
            replay.Step();
        }
        Assert.Equal(played.Print, replay.Fingerprint());
    }

    /// <summary>What missions need must not touch any other match: who stands there in the first tick.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void Other_matches_begin_as_before(bool survival)
    {
        MatchSetup setup = MatchSetup.Bases(3, BotLevel.Medium, BotLevel.Medium);
        World world = new Match(survival ? setup with { Survival = true, Map = "Storm Coast" } : setup).World;
        Assert.Equal(3, Enumerable.Range(0, world.Count).Count(i => world.Player[i] == 0 && world.Kind[i] != Mover.Fixed && world.TypeOf(i).Damage > 0));
    }

    /// <summary>The mark stands where soldiers have to stand to take the fort.</summary>
    [Fact]
    public void The_mark_of_a_fort_lies_on_it()
    {
        foreach (MissionPlan plan in MissionPlan.All.Where(p => p.Lock != null))
        {
            var match = new Match(plan.Setup(BotLevel.Easy));
            Landmark fort = match.Landmarks[match.Locked];
            Assert.All(plan.Goals.Where(g => g.At != null), g => Assert.True(match.World.Map.Between(match.PlaceOf(g.At!), fort.Cell) < 6_000L * 6_000, g.Text));
        }
    }

    /// <summary>The post: mines that nobody has seen yet, trucks that look for no gold, names of their own, and a sea that waits until the letter is there.</summary>
    [Fact]
    public void The_sea_waits_for_the_post()
    {
        var match = new Match(MissionPlan.Find("nine3")!.Setup(BotLevel.Medium));
        var pilot = new MissionPilot(match);
        Go(match, pilot, 210 * Tide.TicksPerSecond);
        World world = match.World;
        Assert.Empty(match.Trucks);
        Assert.NotEmpty(world.Mines);
        Assert.Contains(match.NamedUnits(), u => u.Name == "Post Truck" && world.TypeOf(u.Slot).Id == "gold-runner");
        Assert.True(world.Map.Clock.HoldLeft(world.Tick) > 0);
        int refused = Array.FindIndex(match.MissionPlan!.Events, e => e.Id == "refused");
        while (match.Mission!.Happened[refused] < 0 && world.Tick < 12 * 1200) { pilot.Think(); match.Step(); }
        Assert.Equal(0, world.Map.Clock.HoldLeft(world.Tick));
        Assert.Equal(TidePhase.Ebb, world.Map.Clock.Phase(world.Tick)); // it goes on from where it stood, and does not jump
    }

    /// <summary>When the mast falls long before its time the mission is won, and nobody attacks or speaks out of turn.</summary>
    [Fact]
    public void After_the_peace_nothing_begins()
    {
        var match = new Match(MissionPlan.Find("nine1")!.Setup(BotLevel.Medium));
        var pilot = new MissionPilot(match);
        int wakes = Array.FindIndex(match.MissionPlan!.Events, e => e.Id == "wakes");
        while (match.Mission!.Happened[wakes] < 0) { pilot.Think(); match.Step(); }
        Go(match, pilot, match.World.Tick + 4 * Tide.TicksPerSecond);
        match.World.TakeAway(Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.TypeOf(i).Id == "storm-coil"));
        Go(match, pilot, match.World.Tick + 30 * Tide.TicksPerSecond);
        Assert.Equal(0, match.Winner);
        Assert.Equal(-1, match.Mission.Happened[Array.FindIndex(match.MissionPlan.Events, e => e.Id == "closed")]);
    }

    [Theory]
    [InlineData("\"at\": \"square\"", "\"at\": \"sqare\"")]
    [InlineData("\"after\": \"taken\"", "\"after\": \"takn\"")]
    [InlineData("\"goal\": \"hold\"", "\"goal\": \"holds\"")]
    [InlineData("\"type\": \"mule\"", "\"type\": \"donkey\"")]
    [InlineData("\"end\": \"won\"", "\"end\": \"done\"")]
    [InlineData("\"who\": \"own\"", "\"who\": \"mine\"")]
    [InlineData("\"wait\": 5", "\"wiat\": 5")]
    public void A_mistake_in_a_file_is_found_when_it_is_read(string right, string wrong)
    {
        string file = Catalogue.BuiltIn("missions/station-nine-1.json");
        Assert.Contains(right, file);
        MissionPlan.Read(file);
        Assert.ThrowsAny<Exception>(() => MissionPlan.Read(file.Replace(right, wrong)));
    }
}
