using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the third campaign brought into the missions: Match.Missions.Lights.cs.</summary>
public class StationElevenTests
{
    private static Match Begin(string id, BotLevel level = BotLevel.Medium) => new(MissionPlan.Find(id)!.Setup(level));

    private static void Steps(Match match, int seconds, Func<bool>? until = null)
    {
        for (int n = 0; n < seconds * Tide.TicksPerSecond && match.Winner < 0 && until?.Invoke() != true; n++) { match.Step(); match.World.Events.Clear(); }
    }

    private static int Slot(Match match, string tag) => match.UnitsOf(tag)[0];
    private static int Happened(Match match, string id) => match.Mission!.Happened[Array.FindIndex(match.MissionPlan!.Events, e => e.Id == id)];

    /// <summary>A lighthouse that nobody knows is a giant: it sits, shoots at nobody and stays where it is, until the mission wakes it.</summary>
    [Fact]
    public void The_light_sleeps_until_it_is_woken()
    {
        Match match = Begin("xi1");
        World world = match.World;
        int eleven = Slot(match, "eleven");
        (int x, int y) = (world.X[eleven], world.Y[eleven]);
        Steps(match, 60);
        Assert.True(Match.IsAsleep(world.GiantOf(eleven)));
        Assert.Equal((x, y), (world.X[eleven], world.Y[eleven]));
        var pilot = new MissionPilot(match);
        while (Happened(match, "wakes") < 0 && match.Winner < 0) { pilot.Think(); match.Step(); }
        Assert.False(Match.IsAsleep(world.GiantOf(eleven)));
        Assert.True(world.IsHelpless(eleven)); // it needs its time to stand up
        for (int n = 0; n < 60 * Tide.TicksPerSecond; n++) { pilot.Think(); match.Step(); }
        Assert.NotEqual((x, y), (world.X[eleven], world.Y[eleven]));
    }

    /// <summary>Somebody whom the story still needs loses no more than the file allows.</summary>
    [Fact]
    public void Whom_the_story_needs_stays_alive()
    {
        Match match = Begin("xi2");
        World world = match.World;
        int eleven = Slot(match, "eleven"), least = world.TypeOf(eleven).Health * match.MissionPlan!.Units!.First(u => u.Tag == "eleven").Least;
        world.Health[eleven] = 1;
        Steps(match, 1);
        Assert.InRange(world.Health[eleven], least, least + world.TypeOf(eleven).Health);
    }

    /// <summary>A lamp burns while somebody stands at it, and the giant goes to the last one that burns.</summary>
    [Fact]
    public void The_light_goes_from_lamp_to_lamp()
    {
        Match match = Begin("xi3");
        World world = match.World;
        int eleven = Slot(match, "eleven");
        long Far(int lamp) => world.Map.Between(world.CellOf(eleven), match.PlaceOf(match.MissionPlan!.Things![lamp].At!));
        Steps(match, 30);
        Assert.Equal([0, 0, 0, 0, 0, 0], Enumerable.Range(0, 6).Select(match.LampOf));
        long before = Far(0);
        int man = world.Add(world.Types.Find("riflemen"), 0, match.PlaceOf("lamp-a"));
        Steps(match, 40);
        Assert.Equal(1, match.LampOf(0));
        Assert.True(Far(0) < before);
        world.TakeAway(man);
        Steps(match, 2);
        Assert.Equal(0, match.LampOf(0));
        // The other side can only light the lamp that is its own.
        world.Add(world.Types.Find("riflemen"), 2, match.PlaceOf("lamp-b"));
        world.Add(world.Types.Find("riflemen"), 2, match.PlaceOf("lamp-x"));
        Steps(match, 2);
        Assert.Equal((0, 2), (match.LampOf(2), match.LampOf(3)));
    }

    /// <summary>The weather that a mission calls is told before, comes in time and blinds the guns, and after it they see again.</summary>
    [Fact]
    public void Guns_see_nothing_in_the_storm()
    {
        Match match = Begin("xi4");
        World world = match.World;
        WeatherKind Air() => world.Sky.At(world.Tick).Kind;
        Steps(match, 2);
        int[] guns = [.. match.BlindGuns()];
        Assert.NotEmpty(guns);
        Assert.All(guns, g => Assert.Equal(Stance.Guard, world.Stances[g]));
        Assert.All(guns, g => Assert.False(match.IsBlinded(g)));
        Assert.Equal(WeatherKind.Sand, world.Sky.Known(world.Tick).Kind);
        Steps(match, 60, () => Air() == WeatherKind.Sand);
        Steps(match, 1);
        Assert.Equal(WeatherKind.Sand, Air());
        Assert.All(guns, g => Assert.True(match.IsBlinded(g) && world.Stances[g] == Stance.HoldFire));
        Steps(match, 60, () => Air() == WeatherKind.Clear);
        Steps(match, 1);
        Assert.All(guns, g => Assert.False(match.IsBlinded(g)));
        Assert.All(guns, g => Assert.Equal(Stance.Guard, world.Stances[g]));
    }

    /// <summary>The last mission ends in the morning, and a save knows the lamp, the weather and the hour.</summary>
    [Fact]
    public void The_last_night_ends()
    {
        MatchState state = MatchState.Begin(new Match(MissionPlan.Find("xi5")!.Setup(BotLevel.Easy, BotLevel.Easy)));
        Match match = state.Match;
        var pilot = new MissionPilot(match);
        void Until(string id) { while (Happened(match, id) < 0 && match.Winner < 0) { pilot.Think(); match.Step(); match.World.Events.Clear(); } Assert.True(Happened(match, id) >= 0, id); }
        Until("out-goes");
        Assert.True(match.Mission!.Dark);
        Assert.True(Match.IsAsleep(match.World.GiantOf(Slot(match, "eleven"))));
        Assert.Equal(8, match.UnitsOf("boat").Length);
        Match copy = MatchState.Load(state.Save()).Match;
        Assert.True(copy.Mission!.Dark);
        Assert.Equal(match.Fingerprint(), copy.Fingerprint());
        Until("lit");
        Assert.False(match.Mission.Dark);
        Assert.Equal(0, match.World.Player[Slot(match, "eleven")]);
        Assert.Equal(Daylight.Night, match.World.Day.At(match.World.Tick));
        Until("home-now");
        for (int n = 0; n < 45 * Tide.TicksPerSecond; n++) match.Step();
        Assert.Equal(Daylight.Day, match.World.Day.At(match.World.Tick));
        copy = MatchState.Load(state.Save()).Match;
        Assert.Equal(Daylight.Day, copy.World.Day.At(copy.World.Tick));
    }
}
