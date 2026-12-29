using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the fourth campaign brought into the missions: docs/station-twelve.md.</summary>
public class VillageTests
{
    private static Match Begin(string id, BotLevel level = BotLevel.Medium) => new(MissionPlan.Find(id)!.Setup(level));

    private static int Put(Match match, string type, byte player, string place)
    {
        World world = match.World;
        int i = world.Add(world.Types.Find(type), player, match.PlaceOf(place));
        world.Stances[i] = Stance.HoldGround;
        return i;
    }

    private static void Clear(Match match) { for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && match.World.Kind[i] != Mover.Fixed) match.World.TakeAway(i); }

    private static void Run(Match match, double seconds, Action? each = null)
    {
        for (int n = 0; n < seconds * Tide.TicksPerSecond && match.Winner < 0; n++) { match.Step(); each?.Invoke(); match.World.Events.Clear(); }
    }

    [Fact]
    public void A_chair_belongs_to_whoever_stood_there_alone_and_stays_when_he_goes()
    {
        Match match = Begin("xii1");
        match.World.HoldSea(0);
        while (match.World.Map.Clock.Phase(match.World.Tick) != TidePhase.Ebb) { match.Step(); match.World.Events.Clear(); }
        int place = Array.FindIndex(match.MissionPlan!.Things!, t => t.At == "c-wreck");
        Assert.Equal(0, match.ChairOf(place));
        int own = Put(match, "sun-chariot", 0, "c-wreck");
        Run(match, 1);
        Assert.Equal(1, match.ChairOf(place));
        match.World.TakeAway(own);
        Run(match, 1);
        Assert.Equal(1, match.ChairOf(place));
        Put(match, "mule", 2, "c-wreck");
        Run(match, 1);
        Assert.Equal(2, match.ChairOf(place));
    }

    [Fact]
    public void Shots_in_the_village_light_windows_and_shots_far_away_do_not()
    {
        int Windows(string place)
        {
            Match match = Begin("xii2", BotLevel.Admiral);
            Clear(match);
            Put(match, "grenadiers", 0, "west"); // or nobody of the player's would be left
            match.World.Stances[Put(match, "bulwark", 0, place)] = Stance.Guard;
            match.World.Stances[Put(match, "bulwark", 2, place)] = Stance.Guard;
            Run(match, 50);
            return match.Mission!.Windows * 100 + match.Mission.Noise;
        }
        Assert.True(Windows("square") > 0);
        Assert.Equal(0, Windows("tent-c"));
    }

    [Fact]
    public void Nobody_shoots_where_tea_is_poured_and_it_goes_on_beside_it()
    {
        Match match = Begin("xii3");
        World world = match.World;
        int host = match.UnitsOf("simsim")[0], own = Put(match, "bulwark", 0, "stand"), enemy = Put(match, "bulwark", 2, "stand");
        foreach (int i in (int[])[own, enemy]) world.Stances[i] = Stance.Guard;
        // He is held beside them.
        void Stay() { (world.X[host], world.Y[host]) = (world.X[own], world.Y[own]); }
        Stay();
        match.Step();
        (int before, int then) = (world.Health[own], world.Health[enemy]);
        Run(match, 12, Stay);
        Assert.Equal((before, then), (world.Health[own], world.Health[enemy]));
        world.TakeAway(host);
        Run(match, 12);
        Assert.True(!world.Alive[own] || !world.Alive[enemy] || world.Health[own] < before || world.Health[enemy] < then);
    }

    [Fact]
    public void The_tea_comes_to_those_who_stand_still()
    {
        Match match = Begin("xii3");
        World world = match.World;
        for (int n = 0; n < 12; n++) Put(match, "conscripts", 0, "away");
        long Far() => world.Map.Between(world.CellOf(match.UnitsOf("simsim")[0]), match.PlaceOf("away"));
        bool came = false;
        Run(match, 150, () => came |= Far() < 30_000L * 30_000);
        Assert.True(came);
    }

    [Fact]
    public void Every_blow_breaks_a_glass_and_one_is_left()
    {
        Match match = Begin("xii5");
        World world = match.World;
        MissionGroup tray = match.MissionPlan!.Events.SelectMany(e => e.Do).Select(d => d.Send).First(g => g?.Tag == "tray")!;
        int glasses(int percent) { long most = world.Types[world.Types.Find(tray.Type)].Health * 100L, health = most * percent / 100; return (int)((health * 12 + most - 1) / most); }
        Assert.Equal((12, 6, 3), (glasses(100), glasses(50), glasses(tray.Least + 1)));
        Assert.Equal(0, match.CountOf(MissionCount.Glasses, "tray")); // nobody carries them yet
    }

    [Fact]
    public void The_island_of_the_story_kneels_at_every_low_water_and_rests_when_it_is_told_to()
    {
        // With nobody who stands in its way: it still never goes ashore.
        Match match = Begin("xii4", BotLevel.Admiral);
        bool sat = false;
        int kneels = 0;
        IsleState last = IsleState.Sleeps;
        while (match.World.Tick < 20 * 60 * Tide.TicksPerSecond && match.Winner < 0)
        {
            match.Step();
            match.World.Events.Clear();
            IsleState now = match.Isle!.State;
            if (now != last && now == IsleState.Kneels) kneels++;
            last = now;
            sat |= now == IsleState.Sits;
            Assert.NotEqual(IsleState.Tramples, now);
        }
        Assert.True(sat && kneels > 0);
    }

    [Fact]
    public void Nothing_of_it_is_in_other_matches()
    {
        foreach (MissionPlan plan in MissionPlan.All.Where(m => m.Campaign != "xii"))
            Assert.True(plan.Quiet == null && plan.Truce == null && plan.Isle == null && plan.Groups.All(g => g.Model == null), plan.Id);
        Assert.Equal(0, new Match(MissionPlan.Find("nine1")!.Setup(BotLevel.Easy)).World.TruceReach);
    }
}
