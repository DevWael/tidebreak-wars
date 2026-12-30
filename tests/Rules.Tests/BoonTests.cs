using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Powers of a commander: points, the two choices, what each power does, and what stops it.</summary>
public class BoonTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Tank = Types.Find("halberd"), Turret = Types.Find("sentinel-turret");
    private static readonly int Home = new Map(Map.PracticeBases).Home(0, Mover.Land), Theirs = new Map(Map.PracticeBases).Home(1, Mover.Land);
    private const int Second = Tide.TicksPerSecond;

    private static Match New(ulong seed = 1, SeaSpeed sea = SeaSpeed.Normal, bool boons = true) => new(Today.Bases(seed) with { Boons = boons, Sea = sea });
    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }
    private static void Use(Match match, BoonKind kind, int cell, byte player = 0) { match.Give(new Command(player, OrderKind.UseBoon, cell, -1, [], Type: (int)kind)); Run(match, 1); }

    /// <summary>A match in which player 0 has some powers and points for them.</summary>
    private static Match With(BoonKind kind, SeaSpeed sea = SeaSpeed.Normal, ulong seed = 1)
    {
        Match match = New(seed, sea);
        Run(match, 1);
        BoonState own = match.BoonsOf(0)!;
        (own.Worth, own.Opened) = (100_000, 2);
        own.Chosen.Add(kind);
        return match;
    }

    [Fact]
    public void Points_come_from_battle_and_open_two_choices()
    {
        Match match = New();
        World world = match.World;
        Assert.Empty(match.OffersFor(0));
        match.Give(new Command(0, OrderKind.ChooseBoon, -1, -1, [], Type: (int)BoonKind.Smoke));
        Run(match, 1);
        Assert.Empty(match.BoonsOf(0)!.Chosen); // too early
        int price = Types[Tank].Cost;
        for (int step = 0; step < 2; step++)
        {
            while (match.BoonsOf(0)!.Earned < Boon.Opens[step]) { world.Harm(world.Add(Tank, 1, Theirs), 10_000_000, by: 0); Run(match, 1); }
            Assert.Equal(3, match.OffersFor(0).Count);
            BoonKind wrong = match.OffersIn(1 - step)[0], right = match.OffersFor(0)[1];
            match.Give(new Command(0, OrderKind.ChooseBoon, -1, -1, [], Type: (int)wrong));
            match.Give(new Command(0, OrderKind.ChooseBoon, -1, -1, [], Type: (int)right));
            match.Give(new Command(0, OrderKind.ChooseBoon, -1, -1, [], Type: (int)match.OffersFor(0)[0]));
            Run(match, 1);
            Assert.Equal(step + 1, match.BoonsOf(0)!.Chosen.Count);
            Assert.Equal(right, match.BoonsOf(0)!.Chosen[step]);
        }
        Assert.Empty(match.OffersFor(0));
        // Whoever loses something gets a third of it.
        Assert.InRange(match.BoonsOf(1)!.Worth, match.BoonsOf(0)!.Worth * 32 / 100, match.BoonsOf(0)!.Worth * 33 / 100);
        Assert.Equal(0, match.BoonsOf(0)!.Worth % price);
    }

    [Fact]
    public void Own_and_allied_losses_bring_the_one_who_did_it_nothing()
    {
        Match match = New();
        Run(match, 1);
        match.World.Harm(match.World.Add(Tank, 0, Home), 10_000_000, by: 0);
        Run(match, 1);
        Assert.Equal(0, match.BoonsOf(0)!.Worth);
    }

    [Fact]
    public void A_match_without_powers_has_none()
    {
        Match match = New(boons: false);
        match.World.Harm(match.World.Add(Tank, 1, Theirs), 10_000_000, by: 0);
        match.Give(new Command(0, OrderKind.ChooseBoon, -1, -1, [], Type: 0));
        match.Give(new Command(0, OrderKind.UseBoon, Home, -1, [], Type: 0));
        Run(match, 5);
        Assert.False(match.HasBoons);
        Assert.Null(match.BoonsOf(0));
        Assert.Empty(match.OffersFor(0));
        Assert.Equal(BoonLack.NotChosen, match.WhyNotBoon(0, BoonKind.Smoke, Home));
    }

    [Fact]
    public void The_sea_can_be_held_only_where_it_moves()
    {
        for (ulong seed = 1; seed < 30; seed++)
        {
            Assert.Contains(BoonKind.Hold, New(seed).OffersIn(1));
            Assert.Equal(3, New(seed).OffersIn(1).Distinct().Count());
        }
        foreach (SeaSpeed still in new[] { SeaSpeed.LowWater, SeaSpeed.HighWater })
        {
            Assert.DoesNotContain(BoonKind.Hold, New(1, still).OffersIn(1));
            Assert.Equal(3, New(1, still).OffersIn(1).Count);
        }
        Assert.True(Enumerable.Range(1, 30).Select(s => string.Join(",", New((ulong)s).OffersIn(1))).Distinct().Count() > 2); // not the same in every match
    }

    [Theory]
    [InlineData(SeaSpeed.Normal)]
    [InlineData(SeaSpeed.Slow)]
    [InlineData(SeaSpeed.VerySlow)]
    public void A_held_clock_is_exact(SeaSpeed speed)
    {
        SeaClock free = new(speed), held = new(speed);
        int[] holds = [free.Cycle / 8, free.Cycle * 2 / 5, free.Cycle * 6 / 5];
        int sum = 0, from = 0;
        foreach (int hold in holds)
        {
            Assert.Equal(0, held.HoldLeft(hold));
            held.Hold(hold, 600);
            held.Hold(hold + 100, 600); // nothing
            Assert.Equal(600, held.HoldLeft(hold));
            for (int tick = Math.Max(from, hold - 50); tick < hold + 5000; tick += 7)
            {
                int was = tick - sum - Math.Clamp(tick - hold, 0, 600);
                Assert.Equal((free.At(was), free.Level(was), free.Phase(was)), (held.At(tick), held.Level(tick), held.Phase(tick)));
                foreach (int moment in new[] { 0, Tide.RisingAt, Tide.FloodAt + 77, Tide.FallingAt })
                {
                    int left = held.Until(moment, tick);
                    if (left == 0) { Assert.Equal(moment * free.Slower, was % free.Cycle); continue; }
                    Assert.Equal(moment, held.At(tick + left));
                    Assert.NotEqual(moment, held.At(tick + left - 1));
                }
            }
            (sum, from) = (sum + 600, hold + 600);
        }
        Assert.Equal(1800, held.HeldUntil(holds[^1] + 9999));
        Assert.Equal((0, 300, 600), (held.HeldUntil(holds[0]), held.HeldUntil(holds[0] + 300), held.HeldUntil(holds[1]))); // what was is still known
        Assert.Equal((holds[0], holds[0] + 601), (held.TickOf(holds[0]), held.TickOf(holds[0] + 1)));
    }

    [Fact]
    public void Everybody_waits_while_the_sea_is_held_and_nobody_holds_it_twice()
    {
        Match match = With(BoonKind.Hold);
        World world = match.World;
        while (world.Map.Clock.Phase(world.Tick) != TidePhase.Rising || world.Map.Clock.Level(world.Tick) < 900) match.Step();
        int left = world.Map.Clock.TicksToNextPhase(world.Tick);
        Use(match, BoonKind.Hold, 0);
        int level = world.Map.Clock.Level(world.Tick);
        Assert.InRange(world.Map.Clock.TicksToNextPhase(world.Tick), left + 600 - 3, left + 600);
        Run(match, 598);
        Assert.Equal(level, world.Map.Clock.Level(world.Tick));
        Run(match, 20);
        Assert.True(world.Map.Clock.Level(world.Tick) > level);
        Assert.Equal(BoonLack.SeaHeld, match.WhyNotBoon(0, BoonKind.Hold));
        match.BoonsOf(1)!.Chosen.Add(BoonKind.Hold);
        match.BoonsOf(1)!.Worth = 100_000;
        Assert.Equal(BoonLack.SeaHeld, match.WhyNotBoon(1, BoonKind.Hold));
        Run(match, Match.SeaRests);
        Assert.Equal(BoonLack.None, match.WhyNotBoon(1, BoonKind.Hold));
    }

    [Fact]
    public void Tanks_on_the_flats_live_longer_when_the_sea_is_held()
    {
        int Drowned(bool holds)
        {
            Match match = With(BoonKind.Hold);
            World world = match.World;
            Map map = world.Map;
            // The lowest tidal ground with a long way home.
            int[] flats = [.. Enumerable.Range(0, map.Cells).Where(c => map.IsTidal(c) && map.CanPark(Mover.Land, c) && map.Region(Mover.Land, c) == map.Region(Mover.Land, Home)).OrderBy(c => map.Ground[c]).ThenBy(c => c).Take(1)];
            while (map.Clock.TicksUntil(TidePhase.Rising, world.Tick) > 0) match.Step();
            int[] tanks = [.. Enumerable.Range(0, 6).Select(_ => world.Add(Tank, 0, flats[0]))];
            match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [.. tanks.Select(world.IdOf)]));
            if (holds) Use(match, BoonKind.Hold, 0);
            while (map.IsClosed(Mover.Land, flats[0], world.Tick) == false) match.Step();
            return world.Tick;
        }
        Assert.Equal(600, Drowned(true) - Drowned(false));
    }

    [Fact]
    public void Smoke_hides_from_the_ground_but_not_from_above()
    {
        Match match = With(BoonKind.Smoke);
        World world = match.World;
        int prey = world.Add(Tank, 0, Home + 10), eye = world.Add(Tank, 1, Home - 14);
        foreach (byte player in new byte[] { 0, 1 }) match.Give(new Command(player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(player == 0 ? prey : eye)]));
        Run(match, 3);
        Assert.True(world.Views[1].CanSee(prey));
        int around = world.CellOf(prey);
        Use(match, BoonKind.Smoke, around);
        Run(match, 6 * Second);
        Assert.False(world.Views[1].CanSee(prey));
        world.Views[1].Light(-1, world.X[prey], world.Y[prey], TeamView.FromAbove, 20_000, world.Tick + 5);
        Run(match, 1);
        Assert.True(world.Views[1].CanSee(prey));
        Run(match, 25 * Second);
        Assert.Empty(world.Smokes);
        Assert.True(!world.Alive[eye] || !world.Alive[prey] || world.Views[1].CanSee(prey));
    }

    [Fact]
    public void A_repair_helps_only_the_own_side_and_only_inside()
    {
        Match match = With(BoonKind.Repair);
        World world = match.World;
        int near = world.Add(Tank, 0, Home), far = world.Add(Tank, 0, Home + 40 * world.Map.Width);
        world.Harm(near, world.Health[near] * 80L / 100);
        world.Harm(far, world.Health[far] * 80L / 100);
        (int before, int beside, int full) = (world.Health[near], world.Health[far], Types[Tank].Health * 100);
        Use(match, BoonKind.Repair, world.CellOf(near));
        Run(match, Boon.Of(BoonKind.Repair).Delay + Boon.Of(BoonKind.Repair).Lasts);
        Assert.InRange(world.Health[near] - before, full * 55 / 100, full * 65 / 100);
        Assert.True(world.Health[far] - beside < full / 10);
    }

    [Fact]
    public void A_photo_shows_what_hides_and_marks_it()
    {
        Match match = With(BoonKind.Photo);
        World world = match.World;
        int there = world.Add(Tank, 1, Theirs);
        Run(match, 2);
        Assert.False(world.Views[0].CanSee(there));
        Use(match, BoonKind.Photo, world.CellOf(there)); // also where nobody has ever been
        Run(match, 2 * Second);
        Assert.True(world.Views[0].CanSee(there));
        Assert.Contains(world.Sufferings, s => s.Unit == world.IdOf(there) && Types.Conditions[s.What].Id == "marked");
        Run(match, 22 * Second);
        Assert.False(world.Views[0].CanSee(there));
        Assert.DoesNotContain(world.Sufferings, s => s.Unit == world.IdOf(there));
    }

    [Fact]
    public void Soldiers_jump_only_onto_dry_ground_that_is_known()
    {
        Match match = With(BoonKind.Drop);
        World world = match.World;
        Map map = world.Map;
        Assert.Equal(BoonLack.Unknown, match.WhyNotBoon(0, BoonKind.Drop, Theirs));
        Assert.Equal(BoonLack.OffMap, match.WhyNotBoon(0, BoonKind.Drop, -1));
        Assert.Equal(BoonLack.OffMap, match.WhyNotBoon(0, BoonKind.Drop, map.Cells + 5));
        int wet = map.Home(0, Mover.Ship);
        world.Views[0].Light(-1, map.CentreX(wet), map.CentreY(wet), TeamView.FromAbove, 40_000, world.Tick + 3);
        Run(match, 1);
        Assert.Equal(BoonLack.Wet, match.WhyNotBoon(0, BoonKind.Drop, wet));
        int place = Enumerable.Range(0, 60).Select(n => Home + 14 - n * map.Width).First(c => match.WhyNotBoon(0, BoonKind.Drop, c) == BoonLack.None), before = match.ArmySize(0), points = match.BoonsOf(0)!.Points;
        Use(match, BoonKind.Drop, place);
        Run(match, Boon.Of(BoonKind.Drop).Delay - 2);
        Assert.Equal(before, match.ArmySize(0));
        Run(match, 2);
        Assert.Equal(before + 4, match.ArmySize(0));
        Assert.Equal(points - Boon.Of(BoonKind.Drop).Price, match.BoonsOf(0)!.Points);
        Assert.Equal(BoonLack.Rests, match.WhyNotBoon(0, BoonKind.Drop, place));
    }

    [Fact]
    public void Full_speed_goes_along_with_the_units()
    {
        Match match = With(BoonKind.Rush);
        World world = match.World;
        int mine = world.Add(Tank, 0, Home), theirs = world.Add(Tank, 1, Home);
        Use(match, BoonKind.Rush, world.CellOf(mine));
        Run(match, Second);
        Assert.Equal((40, 0), (world.HasteOf(mine), world.HasteOf(theirs)));
        Run(match, 15 * Second);
        Assert.Equal(0, world.HasteOf(mine));
    }

    [Fact]
    public void A_power_cut_stops_enemy_buildings_for_a_while_and_not_twice_in_a_row()
    {
        Match match = With(BoonKind.Dark);
        World world = match.World;
        int turret = world.Add(Turret, 1, Home - 30 * world.Map.Width), own = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 0 && world.Kind[i] == Mover.Fixed);
        Use(match, BoonKind.Dark, world.CellOf(turret));
        Run(match, Boon.Of(BoonKind.Dark).Delay + 2);
        Assert.True(world.IsStopped(turret));
        Assert.False(world.IsStopped(own));
        Run(match, 13 * Second);
        Assert.False(world.IsStopped(turret));
        world.Darken(0, 0, world.X[turret], world.Y[turret], 20_000);
        Run(match, 2);
        Assert.False(world.IsStopped(turret));
    }

    [Fact]
    public void Wrong_orders_do_nothing()
    {
        Match match = With(BoonKind.Smoke);
        foreach (int type in new[] { -1, 7, 99, (int)BoonKind.Rush })
            foreach (OrderKind kind in new[] { OrderKind.UseBoon, OrderKind.ChooseBoon })
                match.Give(new Command(0, kind, Home, -1, [], Type: type));
        match.Give(new Command(200, OrderKind.UseBoon, Home, -1, [], Type: 0));
        Run(match, 3);
        Assert.Empty(match.UsedBoons);
        match.BoonsOf(0)!.Worth = 0;
        Use(match, BoonKind.Smoke, Home);
        Assert.Empty(match.UsedBoons);
        Assert.Equal(BoonLack.Points, match.WhyNotBoon(0, BoonKind.Smoke, Home));
    }

    [Fact]
    public void Survival_has_them_for_the_players_and_the_waves_have_none()
    {
        var match = new Match(MatchSetup.Survive(3, "Storm Coast", BotLevel.Medium) with { Boons = true });
        Assert.NotNull(match.BoonsOf(0));
        Assert.Null(match.BoonsOf(1));
        Assert.False(new Match(Today.Duel(1) with { Boons = true }).HasBoons); // and a race for vents has none
    }

    [Theory]
    [InlineData(BotLevel.Easy, 10)] // about one match in six on Easy sees fewer than two uses, and since help comes from 100 m the one of seed 9 is among them
    [InlineData(BotLevel.Medium, 9)]
    [InlineData(BotLevel.Hard, 6)] // 12 of 30 matches on Hard end before the second use
    [InlineData(BotLevel.Admiral, 6)] // most matches of two Admirals are over soon after the first use: this one is not
    public void Computers_choose_and_use_them_and_the_match_can_be_played_again_and_saved(BotLevel level, ulong seed)
    {
        Match match = new(Today.Bases(seed, level, level) with { Boons = true });
        MatchState state = MatchState.Begin(match);
        int uses = 0;
        match.World.KeepEvents = true;
        byte[]? saved = null;
        while (match.Winner < 0 && match.World.Tick < 26 * 1200 && (saved == null || uses < 5))
        {
            match.World.Events.Clear();
            match.Step();
            uses += match.World.Events.Count(e => e.Kind == EventKind.BoonUsed);
            if (saved == null && match.UsedBoons.Count > 0) saved = state.Save();
        }
        Assert.True(uses >= 2, $"{uses} uses in {match.World.Tick / 1200} minutes");
        Assert.NotNull(saved);
        Match loaded = MatchState.Load(saved!).Match;
        while (loaded.World.Tick < match.World.Tick) loaded.Step();
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
        var again = new Match(match.Setup, replay: true);
        int next = 0;
        while (again.World.Tick < match.World.Tick)
        {
            while (next < match.Log.Count && match.Log[next].Tick == again.World.Tick) again.Give(match.Log[next++].Command);
            again.Step();
        }
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }

    [Theory]
    [InlineData(100)]   // while it is held
    [InlineData(900)]   // and long after that
    public void A_match_in_which_the_sea_was_held_can_be_saved(int later)
    {
        Match match = new(Today.Bases(1) with { Boons = true });
        MatchState state = MatchState.Begin(match);
        Run(match, 200);
        match.GiveBoons(0, 100, BoonKind.Hold);
        Use(match, BoonKind.Hold, 0);
        Run(match, later);
        Assert.True(match.World.Map.Clock.HeldUntil(match.World.Tick) > 0);
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
        Assert.Equal((match.World.Map.Clock.HoldLeft(match.World.Tick), match.World.Map.Clock.HeldUntil(match.World.Tick)), (loaded.World.Map.Clock.HoldLeft(match.World.Tick), loaded.World.Map.Clock.HeldUntil(match.World.Tick)));
        Run(match, 1500);
        Run(loaded, 1500);
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
        Assert.Null(MatchState.Difference(match, loaded));
    }

    [Theory]
    [InlineData(TeamView.FromAbove, true)]  // an aircraft, a photo, a flare
    [InlineData(TeamView.Tower, false)]     // the lasting view of a base
    public void Only_from_the_air_one_sees_into_smoke(int height, bool sees)
    {
        Match match = With(BoonKind.Smoke);
        World world = match.World;
        Map map = world.Map;
        int x = map.CentreX(Theirs), y = map.CentreY(Theirs);
        world.LaySmoke(0, x, y, 28_000, world.Tick + 500);
        world.Views[0].Light(-1, x - 22_000, y, height, 40_000, world.Tick + 50);
        Run(match, 2);
        Assert.Equal(sees, world.Views[0].Vision.Sees(x, y));
        Assert.True(world.Views[0].Vision.Sees(x - 22_000, y));
    }

    [Fact]
    public void Who_is_aboard_a_transport_is_out_of_reach()
    {
        Match match = With(BoonKind.Photo);
        World world = match.World;
        int heli = world.Add(Types.Find("haversack"), 0, Home), outside = world.Add(Tank, 0, Home + 12), man = world.Add(Types.Find("riflemen"), 0, Home + 3);
        match.Give(new Command(0, OrderKind.Enter, -1, world.IdOf(heli), [world.IdOf(man)]));
        for (int t = 0; t < 60 * Second && !world.IsAboard(man); t++) match.Step();
        Assert.True(world.IsAboard(man));
        world.Hasten(0, 0, world.X[heli], world.Y[heli], 40_000);
        world.Harm(man, world.Health[man] / 2);
        world.Harm(outside, world.Health[outside] / 2);
        (int inside, int out_) = (world.Health[man], world.Health[outside]);
        world.RepairAround(0, world.X[heli], world.Y[heli], 40_000, 200, 0);
        Assert.True(world.Health[outside] > out_);
        Assert.Equal(inside, world.Health[man]);
        world.Photograph(1, 1, 5, world.X[heli], world.Y[heli], 40_000, world.Tick + Boon.Of(BoonKind.Photo).Lasts);
        Run(match, 2);
        Assert.True(world.IsAboard(man));
        Assert.Equal((40, 0), (world.HasteOf(outside), world.HasteOf(man)));
        Assert.Contains(world.Sufferings, s => s.Unit == world.IdOf(outside) && Types.Conditions[s.What].Id == "marked");
        Assert.DoesNotContain(world.Sufferings, s => s.Unit == world.IdOf(man));
    }
}
