using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Fog, rain, snow and sand: when they come, what they do, and that nothing changes without them.</summary>
public class WeatherTests
{
    private const int Second = Tide.TicksPerSecond;

    private static World Alone(WeatherKind kind, int from = 2, int until = 100_000)
    {
        var world = new World(1, 10, WorldSettings.Match);
        if (kind != WeatherKind.Clear) world.Sky = new WeatherClock(new Spell(kind, from, until));
        return world;
    }

    [Theory]
    [InlineData(WeatherChoice.Sometimes)]
    [InlineData(WeatherChoice.Often)]
    public void Between_two_spells_it_is_clear_for_longer_than_the_warning(WeatherChoice choice)
    {
        foreach (MapPlan plan in MapFile.All)
            for (ulong seed = 0; seed < 40; seed++)
            {
                var sky = new WeatherClock(choice, seed, plan.Id);
                int before = 0;
                for (int n = 0; n < sky.Spells.Length; n++)
                {
                    Spell spell = sky.Spells[n];
                    Assert.True(spell.From - before > WeatherClock.Told, $"{plan.Id} {seed}: {n} comes {spell.From - before} ticks after the last");
                    Assert.InRange(spell.Until - spell.From, 120 * Second, 210 * Second);
                    Assert.Contains(spell.Kind, WeatherClock.ClimateOf(plan.Id));
                    if (n > 0) Assert.NotEqual(sky.Spells[n - 1].Kind, spell.Kind);
                    before = spell.Until;
                }
            }
    }

    [Fact]
    public void Everybody_is_told_a_minute_before_and_not_earlier()
    {
        var sky = new WeatherClock(WeatherChoice.Often, 7, "storm-coast");
        for (int tick = 0; tick < 60 * 60 * Second; tick++)
        {
            Spell now = sky.At(tick), known = sky.Known(tick);
            Spell? real = sky.Spells.Cast<Spell?>().FirstOrDefault(s => s!.Value.From <= tick && tick < s.Value.Until), told = sky.Spells.Cast<Spell?>().FirstOrDefault(s => s!.Value.From - 60 * Second <= tick && tick < s.Value.Until);
            Assert.Equal(real ?? default, now);
            Assert.Equal(told ?? default, known);
        }
    }

    [Fact]
    public void No_snow_in_the_delta_and_no_sand_in_the_fjords()
    {
        foreach (string warm in new[] { "great-delta", "nile-delta", "salt-coast", "coral" }) Assert.DoesNotContain(WeatherKind.Snow, WeatherClock.ClimateOf(warm));
        foreach (string north in new[] { "fjords", "white-sea", "wadden-sea", "storm-coast", "coral", "estuary", "ember" }) Assert.DoesNotContain(WeatherKind.Sand, WeatherClock.ClimateOf(north));
        Assert.All(MapFile.All, m => Assert.True(WeatherClock.ClimateOf(m.Id).Length > 1));
    }

    [Theory]
    [InlineData(WeatherKind.Fog)]
    [InlineData(WeatherKind.Rain)]
    [InlineData(WeatherKind.Snow)]
    [InlineData(WeatherKind.Sand)]
    public void It_takes_sight_and_speed_and_gives_them_back(WeatherKind kind)
    {
        World world = Alone(kind, 100, 400);
        int tank = world.Add(Mover.Tank, 0, world.Map.Home(0, Mover.Tank)), ship = world.Add(Mover.Ship, 0, world.Map.Home(0, Mover.Ship));
        (int sight, int speed, int sails) = (world.EyesOf(tank), world.SpeedOf(tank), world.SpeedOf(ship));
        while (world.Tick < 300) world.Step();
        Toll toll = Toll.Of(kind);
        Assert.Equal(sight * toll.Sight / 100, world.EyesOf(tank));
        Assert.Equal(speed * toll.Speed / 100, world.SpeedOf(tank));
        Assert.Equal(world.SpeedOf(tank), world.SpeedOf(0, world.Type[tank]));
        Assert.Equal(sails, world.SpeedOf(ship));
        while (world.Tick < 500) world.Step();
        Assert.Equal((sight, speed), (world.EyesOf(tank), world.SpeedOf(tank)));
    }

    [Fact]
    public void Nobody_is_ever_helpless()
    {
        foreach (WeatherKind kind in Enum.GetValues<WeatherKind>())
        {
            Toll toll = Toll.Of(kind);
            Assert.InRange(toll.Sight, 60, 100);
            Assert.InRange(toll.Speed, 88, 100);     // units leave the flats in time with a third to spare
            Assert.InRange(toll.Aircraft, 60, 100);
            Assert.InRange(toll.Lasers, 60, 100);
        }
        Assert.Equal(Toll.None, Toll.Of(WeatherKind.Clear));
    }

    [Theory]
    [InlineData(MatchMode.Bases)]
    [InlineData(MatchMode.Vents)]
    public void With_weather_a_match_is_the_same_every_time_and_also_after_a_save(MatchMode mode)
    {
        MatchSetup setup = MatchSetup.Duel(5, BotLevel.Hard, BotLevel.Hard) with { Mode = mode, Weather = WeatherChoice.Often };
        Match one = new(setup);
        MatchState two = MatchState.Begin(new Match(setup));
        int from = one.World.Sky.Spells[0].From;
        while (one.World.Tick < from) { one.Step(); two.Match.Step(); }
        for (int n = 0; n < 50; n++) { one.Step(); two.Match.Step(); }
        Match loaded = MatchState.Load(two.Save()).Match;
        for (int n = 0; n < 600; n++) { one.Step(); loaded.Step(); }
        Assert.Equal(one.Fingerprint(), loaded.Fingerprint());
        Assert.Null(MatchState.Difference(loaded, one));
    }

    [Fact]
    public void A_swarm_that_flies_once_loses_as_much_as_every_aircraft()
    {
        int clear = Hit(WeatherKind.Clear), storm = Hit(WeatherKind.Sand);
        Assert.True(clear > 0);
        Assert.InRange(storm, clear * (Toll.Of(WeatherKind.Sand).Aircraft - 2) / 100, clear * (Toll.Of(WeatherKind.Sand).Aircraft + 2) / 100);

        static int Hit(WeatherKind kind)
        {
            var world = new World(1, 20, WorldSettings.WithBases);
            if (kind != WeatherKind.Clear) world.Sky = new WeatherClock(new Spell(kind, 2, 100_000));
            var types = world.Types;
            int home = world.Map.Home(0, Mover.Tank), target = world.Add(types.Find("bastion"), 1, home + 24), full = world.Health[target];
            int swarm = world.Add(types.Find("hornets"), 0, home);
            for (int t = 0; t < 10; t++) world.Step(); // so that the storm is there
            world.Give(new Command(0, OrderKind.Attack, -1, target, [swarm]));
            for (int t = 0; t < 400; t++) world.Step();
            return full - world.Health[target];
        }
    }
}
