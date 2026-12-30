using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The speed of the sea is a choice before the match, and the sea can stand still.</summary>
public class SeaSpeedTests
{
    private static readonly SeaSpeed[] All = Enum.GetValues<SeaSpeed>();
    private static UnitType Type(string id) => Catalogue.Standard[Catalogue.Standard.Find(id)];
    private static World Quiet(Map map) => new(1, 20, WorldSettings.Match, map: map);

    [Fact]
    public void The_normal_sea_is_the_tide_as_it_was_and_the_first_choice_of_the_rules()
    {
        Assert.Equal(SeaSpeed.Normal, MatchSetup.Duel(1).Sea);
        for (int tick = 0; tick < 3 * Tide.Cycle; tick += 7)
        {
            Assert.Equal((Tide.Phase(tick), Tide.Level(tick), Tide.TicksToNextPhase(tick), Tide.SinceLeft(700, tick)), (SeaClock.Normal.Phase(tick), SeaClock.Normal.Level(tick), SeaClock.Normal.TicksToNextPhase(tick), SeaClock.Normal.SinceLeft(700, tick)));
            foreach (TidePhase phase in Enum.GetValues<TidePhase>()) Assert.Equal(Tide.TicksUntil(phase, tick), SeaClock.Normal.TicksUntil(phase, tick));
        }
    }

    [Theory]
    [InlineData(SeaSpeed.Slow, 16)]
    [InlineData(SeaSpeed.VerySlow, 32)]
    public void A_slow_sea_does_the_same_in_more_time(SeaSpeed speed, int minutes)
    {
        var sea = new SeaClock(speed);
        Assert.Equal(minutes * 60 * Tide.TicksPerSecond, sea.Cycle);
        for (int tick = 0; tick < 2 * sea.Cycle; tick += 13)
        {
            Assert.Equal((Tide.Phase(tick / sea.Slower), Tide.Level(tick / sea.Slower)), (sea.Phase(tick), sea.Level(tick)));
            int next = sea.TicksToNextPhase(tick);
            Assert.True(next > 0 && sea.Phase(tick + next - 1) == sea.Phase(tick) && sea.Phase(tick + next) != sea.Phase(tick));
        }
        Assert.Equal(int.MaxValue, sea.SinceLeft(700, 100)); // before the first Flood everything is dry
    }

    [Fact]
    public void The_waiting_times_of_the_ground_are_exact_at_every_speed()
    {
        foreach (SeaSpeed speed in new[] { SeaSpeed.Normal, SeaSpeed.Slow, SeaSpeed.VerySlow })
        {
            var map = new Map("White Sea", sea: speed); // it has ice, too
            int seen = 0;
            foreach (Mover mover in new[] { Mover.Land, Mover.Ship })
                for (int cell = 5; cell < map.Cells; cell += 1009)
                    for (int tick = 3; tick < map.Clock.Cycle; tick += 3331)
                    {
                        if (map.NeverCloses(mover, cell) || !map.EverOpen(mover, cell)) continue;
                        bool closed = map.IsClosed(mover, cell, tick);
                        int left = closed ? map.UntilOpen(mover, cell, tick) : map.UntilClosed(mover, cell, tick);
                        Assert.InRange(left, 1, map.Clock.Cycle);
                        Assert.Equal((closed, !closed), (map.IsClosed(mover, cell, tick + left - 1), map.IsClosed(mover, cell, tick + left)));
                        seen++;
                    }
            Assert.True(seen > 100);
        }
    }

    [Theory]
    [InlineData(SeaSpeed.LowWater, TidePhase.Ebb, 0)]
    [InlineData(SeaSpeed.HighWater, TidePhase.Flood, Tide.FloodLevel)]
    public void A_sea_that_stands_still_never_moves_and_nobody_waits_for_it(SeaSpeed speed, TidePhase phase, int level)
    {
        var sea = new SeaClock(speed);
        for (int tick = 0; tick < 3 * Tide.Cycle; tick += 101)
        {
            Assert.Equal((phase, level, SeaClock.Never, 0), (sea.Phase(tick), sea.Level(tick), sea.TicksToNextPhase(tick), sea.TicksUntil(phase, tick)));
            Assert.Equal(SeaClock.Never, sea.TicksUntil(phase == TidePhase.Ebb ? TidePhase.Flood : TidePhase.Ebb, tick));
        }
        var map = new Map(Map.Practice, sea: speed);
        for (int cell = 0; cell < map.Cells; cell += 7)
            foreach (Mover mover in new[] { Mover.Land, Mover.Hover, Mover.Ship, Mover.Foot })
                Assert.True(map.NeverCloses(mover, cell) == map.EverOpen(mover, cell) && map.IsClosed(mover, cell, 5000) != map.EverOpen(mover, cell) && map.UntilClosed(mover, cell, 5000) == int.MaxValue);

        // A step "wait for the sea" in a queue is over at once, in the match and in its forecast.
        World world = Quiet(map);
        int hover = world.Add(Mover.Hover, 0, Today.Home(0, Mover.Hover));
        foreach (TidePhase wanted in Enum.GetValues<TidePhase>())
        {
            world.Give(new Command(0, OrderKind.AwaitTide, (int)wanted, -1, [world.IdOf(hover)]));
            for (int t = 0; t < 5; t++) world.Step();
            Assert.Equal(OrderKind.None, world.Order[hover]);
            Assert.Equal(world.Tick, new RouteForecast(world).Plan(0, Today.Unit(Mover.Hover), world.CellOf(hover), world.Tick, [(OrderKind.AwaitTide, (int)wanted)])[0].Done);
        }
    }

    [Fact]
    public void On_every_map_both_sides_reach_each_other_and_all_vents_when_the_sea_stands_still()
    {
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice))
            foreach (SeaSpeed speed in new[] { SeaSpeed.LowWater, SeaSpeed.HighWater })
            {
                var map = new Map(plan.Title, 1, MatchMode.Bases, speed);
                bool Goes(Mover mover, int side, int cell) => map.Region(mover, map.Home(side, mover)) == map.Region(mover, cell);
                Assert.True(Goes(Mover.Hover, 0, map.Home(1, Mover.Hover)) && Goes(Mover.Foot, 0, map.Home(1, Mover.Foot)), $"{plan.Title}, {speed}");
                Assert.True(Goes(speed == SeaSpeed.LowWater ? Mover.Land : Mover.Ship, 0, map.Home(1, speed == SeaSpeed.LowWater ? Mover.Land : Mover.Ship)), $"{plan.Title}, {speed}");
                UnitType extractor = Type("brine-extractor");
                foreach (Vent vent in map.Vents)
                {
                    Assert.True(Goes(Mover.Hover, 0, vent.Cell) && Goes(Mover.Hover, 1, vent.Cell), $"{plan.Title}, {speed}, {vent.Name}");
                    Assert.Equal(Site.Fine, map.SiteFor(extractor, vent.Cell, map.FootingOf(extractor, vent.Cell) is Footing.Deep or Footing.Floods, 0));
                }
            }
    }

    [Fact]
    public void At_low_water_a_tank_stays_on_the_flats_for_ever()
    {
        World world = Quiet(new Map(sea: SeaSpeed.LowWater));
        int tank = world.Add(Mover.Land, 0, Today.Vent(1)), cell = world.CellOf(tank);
        while (world.Tick < Tide.Cycle) world.Step();
        Assert.True(world.Alive[tank] && world.CellOf(tank) == cell && world.Health[tank] == world.TypeOf(tank).Health * 100);
    }

    [Fact]
    public void At_high_water_hovercraft_fish_out_salvage_and_buildings_on_the_flats_need_legs()
    {
        var match = new Match(Today.Bases(1) with { Sea = SeaSpeed.HighWater });
        World world = match.World;
        int field = match.World.Map.Salvage[0];
        Assert.True(world.Map.IsClosed(Mover.Land, field, 0));
        world.Add(Mover.Hover, 0, field);
        for (int t = 0; t < 10 * Tide.TicksPerSecond; t++) match.Step();
        Assert.InRange(match.Fields[0], 0, Match.FieldFull - 200);

        Map map = world.Map;
        UnitType plant = Type("heat-plant"), hangar = Type("war-hangar");
        int flat = Enumerable.Range(0, map.Cells).First(c => map.Ground[c] is > 200 and < 1200 && map.SiteFor(plant, c, true, 0) == Site.Fine);
        Assert.Equal(Site.NeedsLegs, map.SiteFor(plant, flat, false, 0));
        for (int cell = 0; cell < map.Cells; cell++) if (map.IsClosed(Mover.Land, cell, 0)) Assert.NotEqual(Site.Fine, map.SiteFor(hangar, cell, true, 0)); // its tanks would never get out
    }

    [Fact]
    public void The_sea_brings_the_same_salvage_at_every_speed()
    {
        foreach (SeaSpeed speed in All)
        {
            var match = new Match(Today.Bases(1) with { Sea = speed });
            Assert.Equal(Match.FieldFull * (speed switch { SeaSpeed.Slow => 2, SeaSpeed.VerySlow => 4, _ => 1 }), match.FieldHolds);
            match.Fields[0] = 100;
            while (match.World.Tick < Tide.FallingAt + 5) match.Step();
            Assert.Equal(1100, match.Fields[0]);
        }
    }

    [Fact]
    public void Matches_with_different_tides_run_side_by_side_and_can_be_played_again()
    {
        const int ticks = 7000;
        MatchSetup Setup(SeaSpeed speed) => Today.Duel(5, BotLevel.Medium, BotLevel.Medium) with { Sea = speed };
        Match[] mixed = [.. All.Select(speed => new Match(Setup(speed)))];
        for (int t = 0; t < ticks; t++) foreach (Match match in mixed) match.Step();
        Assert.Equal(All.Length, mixed.Select(m => m.Fingerprint()).Distinct().Count());
        Parallel.ForEach(mixed, first =>
        {
            var replay = new Match(first.Setup, replay: true);
            int next = 0;
            for (int t = 0; t < ticks; t++)
            {
                while (next < first.Log.Count && first.Log[next].Tick == t) replay.Give(first.Log[next++].Command);
                replay.Step();
            }
            Assert.Equal(first.Fingerprint(), replay.Fingerprint());
        });
    }

    [Fact]
    public void A_race_for_vents_ends_at_every_speed_and_nobody_drowns_in_a_sea_that_stands_still()
    {
        Parallel.ForEach(All.Skip(1), speed =>
        {
            var match = new Match(MatchSetup.Duel(11, BotLevel.Medium, BotLevel.Medium) with { Sea = speed });
            while (match.Winner < 0 && match.World.Tick < 25 * 60 * Tide.TicksPerSecond) match.Step();
            Assert.True(match.Winner >= 0 && match.World.LostInBattle.Sum() > 5, $"{speed}: {match.Winner}, {match.World.LostInBattle.Sum()} lost");
            Assert.Equal(speed.ToString(), TidebreakWars.Record.PlayedMatch.Of(match, 0, [], DateTime.UnixEpoch, "test", 0).Sea); // the record compares times only at the same sea
            if (speed >= SeaSpeed.LowWater) Assert.Equal((0, 0L), (match.World.LostToWater.Sum(), match.World.CaughtByWater));
        });
    }

    [Fact]
    public void The_computer_attacks_and_wins_when_the_sea_stands_still()
    {
        // Not one match: in about one of eleven Easy is the luckier one. All of them have to come to an end; one of a hundred is so even that it takes more than an hour.
        var won = new int[2];
        Parallel.For(0, 32, n =>
        {
            var match = new Match(MatchSetup.Bases((ulong)n / 2 + 1, BotLevel.Medium, BotLevel.Easy) with { Sea = n % 2 == 0 ? SeaSpeed.LowWater : SeaSpeed.HighWater });
            while (match.Winner < 0 && match.World.Tick < 90 * 60 * Tide.TicksPerSecond) match.Step();
            Assert.True(match.Winner >= 0, $"seed {n / 2 + 1}, {match.Setup.Sea}: no end");
            if (match.Winner == 0) Interlocked.Increment(ref won[n % 2]);
        });
        Assert.True(won[0] >= 13 && won[1] >= 13, $"low water {won[0]}, high water {won[1]} of 16");
    }
}

/// <summary>A class of its own, so that it runs beside the others.</summary>
public class SeaSpeedRaceTests
{
    [Theory, MemberData(nameof(MapTests.Maps), MemberType = typeof(MapTests))]
    public void In_a_race_for_vents_what_comes_can_reach_the_vents(string title)
    {
        int[] usual = [.. new Match(MatchSetup.Duel(4) with { Map = title }).World.Map.Vents.Select(v => v.Cell)];
        foreach (SeaSpeed speed in Enum.GetValues<SeaSpeed>().Skip(1))
        {
            var match = new Match(MatchSetup.Duel(4, BotLevel.Medium, BotLevel.Medium) with { Map = title, Sea = speed });
            Map map = match.World.Map;
            Assert.Equal(usual, map.Vents.Select(v => v.Cell)); // the same places, which are fair at Ebb and at Flood
            for (int i = 0; i < match.World.Count; i++)
                foreach (Vent vent in map.Vents)
                    Assert.Equal(map.Region(match.World.Kind[i], match.World.CellOf(i)), map.Region(match.World.Kind[i], vent.Cell));
            Assert.Equal(speed switch { SeaSpeed.LowWater => 15, SeaSpeed.HighWater => 0, _ => 10 }, match.Supplied(0, Catalogue.Standard.Find("halberd")));
            Assert.Equal(speed switch { SeaSpeed.LowWater => 0, SeaSpeed.HighWater => 15, _ => 5 }, match.Supplied(1, Catalogue.Standard.Find("lamplighter")));
        }
    }
}
