using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Day, dusk and night: when they come, what they do, and that a match by day does not know them.</summary>
public class NightTests
{
    private const int Second = Tide.TicksPerSecond, Minute = 60 * Second;
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Home = Today.Home(0, Mover.Land);

    private static World At(DayChoice day, int room = 40) => new(3, room, WorldSettings.WithBases) { Day = new DayClock(day) };

    [Fact]
    public void The_time_goes_on_from_day_to_night_and_back()
    {
        var clock = new DayClock(DayChoice.Changing);
        Daylight last = clock.At(0);
        Assert.Equal(Daylight.Day, last);
        int next = clock.NextAt(0);
        var order = new List<Daylight>();
        for (int tick = 1; tick <= 2 * DayClock.Cycle; tick++)
        {
            if (clock.At(tick) is var now && now != last) { Assert.Equal(next, tick); order.Add(now); last = now; }
            next = clock.NextAt(tick);
            Assert.True(next > tick);
        }
        Assert.Equal([Daylight.Dusk, Daylight.Night, Daylight.Dusk, Daylight.Day, Daylight.Dusk, Daylight.Night, Daylight.Dusk, Daylight.Day], order);
        foreach ((DayChoice choice, Daylight light) in new[] { (DayChoice.Day, Daylight.Day), (DayChoice.Dusk, Daylight.Dusk), (DayChoice.Night, Daylight.Night) })
            Assert.Equal((light, int.MaxValue), (new DayClock(choice).At(123_456), new DayClock(choice).NextAt(5)));
    }

    [Fact]
    public void Units_see_less_far_and_buildings_with_lamps_do_not()
    {
        World day = At(DayChoice.Day), night = At(DayChoice.Night);
        foreach (World world in new[] { day, night })
        {
            world.Add(Types.Find("halberd"), 0, Home);
            world.Add(Types.Find("harbour-command"), 0, Home + 40);
            for (int t = 0; t < 5 * Second; t++) world.Step();
        }
        Assert.Equal(day.EyesOf(0) * Gloom.Of(Daylight.Night).Sight / 100, night.EyesOf(0));
        Assert.Equal(day.EyesOf(1), night.EyesOf(1));
        Assert.Equal(night.EyesOf(0), night.SightNow(0, night.Type[0]));
        night.SetPower(0, false);
        Assert.False(night.HasLamps(1));
        Assert.Equal(day.EyesOf(1) * Gloom.Of(Daylight.Night).Sight / 100, night.EyesOf(1));
        Assert.True(day.HasLamps(1));
        Assert.Equal(Gloom.None, day.Gloom);
    }

    [Fact]
    public void Fog_at_night_leaves_nobody_blind()
    {
        World world = At(DayChoice.Night);
        world.Sky = new WeatherClock(new Spell(WeatherKind.Fog, 1, 1_000_000));
        int tank = world.Add(Types.Find("halberd"), 0, Home);
        for (int t = 0; t < 5 * Second; t++) world.Step();
        Assert.InRange(world.EyesOf(tank), world.SightOf(tank) * 44 / 100, world.SightOf(tank) * 50 / 100);
    }

    /// <summary>What a target takes from a drone or an aircraft in a minute.</summary>
    private static long Harm(string id, DayChoice day, string prey, Action<World>? also = null)
    {
        World world = At(day);
        world.Add(Types.Find(id), 0, Home);
        int target = world.Add(Types.Find(prey), 1, Home + 20), full = world.Health[target];
        world.Stances[target] = Stance.HoldFire;
        also?.Invoke(world);
        long harm = 0;
        for (int t = 0; t < Minute; t++)
        {
            world.Step();
            (harm, world.Health[target]) = (harm + full - world.Health[target], full);
        }
        Assert.True(harm > 0, $"{id} did nothing to {prey}");
        return harm;
    }

    [Theory]
    [InlineData(DayChoice.Dusk, Daylight.Dusk)]
    [InlineData(DayChoice.Night, Daylight.Night)]
    public void Aircraft_need_light(DayChoice day, Daylight light)
    {
        int left = Gloom.Of(light).Aircraft;
        long dark = Harm("shrike", DayChoice.Day, "fusion-plant", w => w.SetPower(1, false));
        Assert.InRange(100.0 * Harm("shrike", day, "fusion-plant", w => w.SetPower(1, false)) / dark, left - 4, left + 4);   // without power it lies in the dark
        Assert.Equal(dark, Harm("shrike", day, "fusion-plant"));                                                           // with its lamps on it is hit as by day
        Assert.Equal(Harm("panther", DayChoice.Day, "fusion-plant"), Harm("panther", day, "fusion-plant"));                 // tanks do not care
    }

    [Fact]
    public void Lamps_drones_and_shots_show_a_target()
    {
        World world = At(DayChoice.Night);
        int tank = world.Add(Types.Find("bulwark"), 1, Home + 20);
        for (int t = 0; t < 2 * Second; t++) world.Step();
        Assert.False(world.IsLit(tank));
        int drone = world.Add(Types.Find("gull"), 0, Home + 10);
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(drone)]));
        for (int t = 0; t < 2 * Second; t++) world.Step();
        Assert.True(world.IsSweeping(drone) && world.IsLit(tank));

        world = At(DayChoice.Night);
        tank = world.Add(Types.Find("bulwark"), 1, Home + 20);
        world.Add(Types.Find("halberd"), 0, Home);
        bool lit = false;
        for (int t = 0; t < 20 * Second && !lit; t++) { world.Step(); lit = world.IsLit(tank); }
        Assert.True(lit);       // it has fired back

        world = At(DayChoice.Night);
        tank = world.Add(Types.Find("bulwark"), 1, Home + 20);
        world.Add(Types.Find("fusion-plant"), 0, Home + 32);
        world.Step();
        Assert.True(world.IsLit(tank));
    }

    [Fact]
    public void Who_hides_is_found_from_nearer_by()
    {
        int Within(DayChoice day, string id)
        {
            World world = At(day);
            int unit = world.Add(Types.Find(id), 1, id == "pike" ? Today.Home(0, Mover.Ship) : Home);
            world.OpenEyes(mapKnown: true, light: false);
            for (int t = 0; t < World.DiveTicks + 20; t++) world.Step();
            return world.Views[0].FoundWithin(unit);
        }
        foreach (string id in new[] { "pike", "ghost" }) Assert.Equal(Within(DayChoice.Day, id) * Gloom.Of(Daylight.Night).Finds / 100, Within(DayChoice.Night, id));
        Assert.Equal(int.MaxValue, Within(DayChoice.Night, "halberd"));
    }

    [Theory]
    [InlineData(MatchMode.Bases, DayChoice.Night)]
    [InlineData(MatchMode.Vents, DayChoice.Dusk)]
    [InlineData(MatchMode.Bases, DayChoice.Changing)]
    public void A_match_is_the_same_every_time_and_also_after_a_save(MatchMode mode, DayChoice day)
    {
        MatchSetup setup = MatchSetup.Duel(5, BotLevel.Hard, BotLevel.Hard) with { Mode = mode, Hour = day, Weather = WeatherChoice.Often, StartMoney = 20_000 };
        Match one = new(setup);
        MatchState two = MatchState.Begin(new Match(setup));
        int until = day == DayChoice.Changing ? DayClock.DuskAt + 30 : 3 * Minute + 7;
        while (one.World.Tick < until) { one.Step(); two.Match.Step(); }
        Match loaded = MatchState.Load(two.Save()).Match;
        for (int n = 0; n < 90 * Second && one.Winner < 0; n++) { one.Step(); loaded.Step(); }
        Assert.Equal(one.Fingerprint(), loaded.Fingerprint());
        Assert.Null(MatchState.Difference(loaded, one));
    }

    [Fact]
    public void Too_little_power_and_a_hacker_put_the_lamps_out()
    {
        World world = At(DayChoice.Night);
        int plant = world.Add(Types.Find("fusion-plant"), 1, Home + 20);
        world.Step();
        Assert.True(world.IsLit(plant));
        world.SetPower(1, false);
        for (int t = 0; t < 2 * Second; t++) world.Step();
        Assert.False(world.IsLit(plant));
        world.SetPower(1, true);
        // A power cut of a commander takes the lamps for as long as it lasts.
        world.Darken(0, 0, world.X[plant], world.Y[plant], 20_000);
        world.Step();
        Assert.False(world.HasLamps(plant));
        for (int t = 0; t < 14 * Second; t++) world.Step();
        Assert.True(world.HasLamps(plant));
        world.Add(Types.Find("hacker"), 0, Home + 12);
        world.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(plant), [1]));
        for (int t = 0; t < 40 * Second && !world.IsHacked(plant); t++) world.Step();
        Assert.True(world.IsHacked(plant));
        Assert.False(world.HasLamps(plant));
    }

    [Fact]
    public void A_lighthouse_and_a_flare_light_the_ground()
    {
        var match = new Match(MatchSetup.Teams(3, "Salt Coast", "1v1v1v1") with { Hour = DayChoice.Night, Landmarks = true });
        match.Step();
        Landmark[] towers = [.. match.Landmarks.Where(p => p.Kind == LandmarkKind.Lighthouse)];
        Assert.NotEmpty(towers);
        Assert.All(towers, p => Assert.True(match.World.IsLit(match.World.Map.CentreX(p.Cell) + (match.World.Map.CentreX(p.Cell) > 400_000 ? -100_000 : 100_000), match.World.Map.CentreY(p.Cell))));

        string[] ships = [.. Types.All.Where(t => t.Ability?.Effect == Effect.Flare).Select(t => t.Id)];
        Assert.NotEmpty(ships);
        World world = At(DayChoice.Night);
        int ship = world.Add(Types.Find(ships[0]), 0, Today.Home(0, Mover.Ship));
        world.Step();
        Assert.False(AnyLight(world));
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(ship)]));
        for (int t = 0; t < 3 * Second; t++) world.Step();
        Assert.True(AnyLight(world));
        for (int t = 0; t < 14 * Second; t++) { world.Auto[ship] = false; world.Step(); }
        Assert.False(AnyLight(world));

        static bool AnyLight(World world) => Enumerable.Range(0, world.Map.Cells).Any(c => world.IsLit(world.Map.CentreX(c), world.Map.CentreY(c)));
    }

    [Theory]
    [InlineData("2v2v2v2", false)]
    [InlineData("1v1v1v1v1v1v1v1", false)]
    [InlineData("", true)]
    public void Many_players_and_survival_know_the_night_too(string teams, bool survival)
    {
        MatchSetup setup = (survival ? MatchSetup.Survive(3, "Salt Coast", BotLevel.Hard, BotLevel.Hard, BotLevel.Medium) : MatchSetup.Teams(3, "Salt Coast", teams, BotLevel.Hard)) with { Hour = DayChoice.Night, StartMoney = 20_000, Landmarks = true };
        Match one = new(setup), two = new(setup);
        for (int t = 0; t < 4 * Minute && one.Winner < 0; t++) { one.Step(); two.Step(); }
        Assert.Equal(one.Fingerprint(), two.Fingerprint());
    }

    [Fact]
    public void By_day_the_night_leaves_no_trace()
    {
        // Until dusk a match in which the time goes on is the same as one by day, for units that do not think ahead.
        World[] worlds = [At(DayChoice.Day), new(3, 40, WorldSettings.WithBases)];
        foreach (World world in worlds)
        {
            world.Add(Types.Find("shrike"), 0, Home);
            world.Add(Types.Find("bulwark"), 1, Home + 20);
            for (int t = 0; t < 30 * Second; t++) world.Step();
            Assert.False(world.IsLit(1));
            Assert.Equal(Gloom.None, world.Gloom);
        }
        Assert.Equal(worlds[0].Fingerprint(), worlds[1].Fingerprint());
    }
}
