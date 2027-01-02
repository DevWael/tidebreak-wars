using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Missions: every file is whole, and what missions need touches no other match. Whole missions are played in MissionPlayTests.cs.</summary>
public class MissionTests
{
    public static TheoryData<string> All => [.. MissionPlan.All.Select(m => m.Id)];

    [Fact]
    public void Every_campaign_is_counted_from_one_without_a_gap()
    {
        // A new campaign needs a class of its own in MissionPlayTests.cs, or nobody plays it.
        Assert.Equal(["nine", "ten", "xi", "xii"], MissionPlan.All.Select(m => m.Campaign).Distinct().Order());
        Assert.NotEmpty(MissionPlan.All);
        foreach (var campaign in MissionPlan.All.GroupBy(m => m.Campaign)) Assert.Equal(Enumerable.Range(1, campaign.Count()), campaign.Select(m => m.Number));
        Assert.Equal(MissionPlan.All.Length, MissionPlan.All.Select(m => m.Id).Distinct().Count());
    }

    /// <summary>The ring of the goal followed a giant that nobody saw: it lay around an empty lake.</summary>
    [Fact]
    public void A_giant_that_the_goal_marks_is_seen_wherever_it_walks()
    {
        var match = new Match(MissionPlan.Find("xi2")!.Setup(BotLevel.Medium));
        int[] Stove() => match.UnitsOf("stove");
        for (int t = 0; t < 480 * Tide.TicksPerSecond && !(match.Mission!.Goal == 1 && Stove().Length > 0); t++) match.Step();
        Assert.Single(Stove());
        for (int second = 0; second < 30; second++)
        {
            for (int t = 0; t < Tide.TicksPerSecond; t++) match.Step();
            if (second > 1) Assert.True(match.World.Views[0].CanSee(Stove()[0]), $"not seen after {second} s");
        }
    }

    /// <summary>"Send a unit here first", said the vent beside his own main building, and his queue stood still.</summary>
    [Fact]
    public void The_vent_beside_his_base_is_a_persons_in_a_mission_too()
    {
        foreach (MissionPlan plan in MissionPlan.All.Concat(MissionPlan.Two))
        {
            var match = new Match(plan.Setup(BotLevel.Medium));
            int[] people = [.. Enumerable.Range(0, plan.Players.Length).Where(p => plan.IsPerson(p) && plan.Players[p].Base)];
            Assert.Equal(people.Length, match.Owner.Count(o => o >= 0));
            Map map = match.World.Map;
            foreach (int p in people)
            {
                int command = Enumerable.Range(0, match.World.Count).First(i => match.World.Player[i] == p && match.World.TypeOf(i).Role == Role.Command);
                Assert.Contains(Enumerable.Range(0, match.Owner.Length), v => match.Owner[v] == match.World.SideOf(p) && map.Between(map.Vents[v].Cell, match.World.CellOf(command)) < 80_000L * 80_000);
            }
        }
    }

    /// <summary>The flags go up there, also when the mast that had the mark has fallen.</summary>
    [Fact]
    public void The_last_goal_that_was_done_has_a_place()
    {
        var match = new Match(MissionPlan.Find("nine1")!.Setup(BotLevel.Easy));
        Assert.Equal(-1, match.SpotOfLastDone());
        MissionPlays.Go(match, new MissionPilot(match, 100), 40 * 60 * Tide.TicksPerSecond);
        Assert.Equal(0, match.Winner);
        Assert.Equal(-1, match.SpotOfGoal("mast-itself"));
        Assert.Equal(match.PlaceOf("mast"), match.SpotOfLastDone());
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
        Assert.InRange(plan.Minutes, 8, 30);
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
        MissionPlays.Go(match, pilot, 210 * Tide.TicksPerSecond);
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

    /// <summary>High and low water can be made shorter: the water stands where it stood, the next phase comes sooner, and never at once.</summary>
    [Fact]
    public void High_water_can_be_shorter()
    {
        var match = new Match(MissionPlan.Find("ten5")!.Setup(BotLevel.Easy));
        World world = match.World;
        world.HoldSea(0);
        while (world.Map.Clock.Phase(world.Tick) != TidePhase.Flood) { world.HoldSea(0); match.Step(); }
        int level = world.Map.Clock.Level(world.Tick), left = world.Map.Clock.TicksUntil(TidePhase.Falling, world.Tick);
        world.SkipSea(80 * Tide.TicksPerSecond);
        Assert.Equal(level, world.Map.Clock.Level(world.Tick));
        Assert.Equal(left - 80 * Tide.TicksPerSecond, world.Map.Clock.TicksUntil(TidePhase.Falling, world.Tick));
        world.SkipSea(1000 * Tide.TicksPerSecond);
        Assert.Equal(TidePhase.Flood, world.Map.Clock.Phase(world.Tick));
        Assert.Equal(Tide.TicksPerSecond, world.Map.Clock.TicksUntil(TidePhase.Falling, world.Tick));
        for (int n = 0; n < 3 * Tide.TicksPerSecond; n++) { world.HoldSea(0); match.Step(); } // the lever, at which nobody stands, stops it again and again
        Assert.Equal(TidePhase.Falling, world.Map.Clock.Phase(world.Tick));
    }

    /// <summary>When the mast falls long before its time the mission is won, and nobody attacks or speaks out of turn.</summary>
    [Fact]
    public void After_the_peace_nothing_begins()
    {
        var match = new Match(MissionPlan.Find("nine1")!.Setup(BotLevel.Medium));
        var pilot = new MissionPilot(match);
        int wakes = Array.FindIndex(match.MissionPlan!.Events, e => e.Id == "wakes");
        while (match.Mission!.Happened[wakes] < 0) { pilot.Think(); match.Step(); }
        MissionPlays.Go(match, pilot, match.World.Tick + 4 * Tide.TicksPerSecond);
        match.World.TakeAway(Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.TypeOf(i).Id == "storm-coil"));
        MissionPlays.Go(match, pilot, match.World.Tick + 30 * Tide.TicksPerSecond);
        Assert.Equal(0, match.Winner);
        Assert.Equal(-1, match.Mission.Happened[Array.FindIndex(match.MissionPlan.Events, e => e.Id == "closed")]);
    }

    /// <summary>The last words of a story: whoever still attacked then went on shooting, and razed what the player had saved.</summary>
    [Fact]
    public void After_the_peace_nobody_shoots()
    {
        var match = new Match(MissionPlan.Find("xi5")!.Setup(BotLevel.Easy, BotLevel.Easy));
        var pilot = new MissionPilot(match);
        World world = match.World;
        int see = Array.FindIndex(match.MissionPlan!.Events, e => e.Id == "see");
        while (match.Mission!.Happened[see] < 0 && match.Winner < 0) { pilot.Think(); match.Step(); }
        // Somebody is on his way to the base when it comes.
        int heart = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).IsCore), tank = world.Add(world.Types.Find("bulwark"), 4, world.CellOf(heart) - 34);
        world.Give(new Command(4, OrderKind.AttackMove, world.CellOf(heart), -1, [world.IdOf(tank)]));
        while (!match.Mission.Peace && match.Winner < 0) { pilot.Think(); match.Step(); }
        Assert.True(match.Mission.Peace && match.Winner < 0);
        Assert.Contains(Enumerable.Range(0, world.Count), i => world.Alive[i] && world.Team[i] == 1 && world.Kind[i] != Mover.Fixed);
        for (int n = 0; n < 5 * Tide.TicksPerSecond; n++) match.Step(); // what is in the air still lands
        int[] before = [.. Enumerable.Range(0, world.Count).Select(i => world.Alive[i] && world.Team[i] == 0 ? world.Health[i] : -1)];
        for (int n = 0; n < 40 * Tide.TicksPerSecond && match.Winner < 0; n++) { match.Step(); Assert.All(Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == 1 && world.Kind[i] != Mover.Fixed), i => Assert.True(world.Aim[i] < 0, $"{world.TypeOf(i).Id} still aims")); }
        Assert.DoesNotContain(Enumerable.Range(0, before.Length), i => before[i] > 0 && !world.Alive[i] && world.Kind[i] == Mover.Fixed);
    }

    [Fact]
    public void After_the_last_of_a_campaign_the_way_leads_to_the_next_campaign()
    {
        Assert.Equal(["ten1", "xi1", "xii1", null], new[] { "nine5", "ten5", "xi5", "xii5" }.Select(m => MissionPlan.Find(m)!.Onward?.Id));
        Assert.Equal("nine2", MissionPlan.Find("nine1")!.Onward!.Id);
        Assert.All(MissionPlan.Sharp.TakeLast(1).Concat(MissionPlan.Two.TakeLast(1)), m => Assert.Null(m.Onward));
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
