using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What units have done by themselves since point 30: they go together, help, answer, step out of danger, and drive home when they may.</summary>
public class WitTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Tank = Types.Find("halberd"), Skiff = Types.Find("skiff-lancer"), Boat = Types.Find("lamplighter"), Guns = Types.Find("thunderhead"), Truck = Types.Find("gun-truck"), Rifles = Types.Find("riflemen"), Hangar = Types.Find("war-hangar"), Silo = Types.Find("missile-silo"), Plant = Types.Find("fusion-plant");
    private static readonly int Home = Today.Home(0, Mover.Tank);

    private static void Run(World world, int seconds, Action? each = null)
    {
        for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { world.Step(); each?.Invoke(); }
    }

    private static int Metres(World world, int unit, int cell) => Numbers.Sqrt(world.Map.Between(world.CellOf(unit), cell)) / 1000;

    // ---- Help and answers ----

    /// <summary>Two tanks behind a building, and somebody who shells it from where they cannot reach him.</summary>
    private static (World World, int[] Tanks, int Building, int Gun) Shelled(Stance stance)
    {
        var world = new World(3, 40, WorldSettings.WithBases);
        int building = world.Add(Plant, 0, Home);
        int[] tanks = [world.Add(Tank, 0, Home - 18 - 4 * world.Map.Width), world.Add(Tank, 0, Home - 18 + 4 * world.Map.Width)];
        int gun = world.Add(Skiff, 1, Home + 23);
        foreach (int tank in tanks) world.Stances[tank] = stance;
        world.Stances[gun] = Stance.HoldGround;
        world.Step();
        Assert.True(Metres(world, tanks[0], world.CellOf(gun)) > world.RangeOf(tanks[0]) / 1000 + 20);
        return (world, tanks, building, gun);
    }

    [Fact]
    public void Who_stands_at_a_building_helps_when_it_is_shot_at_from_afar()
    {
        (World world, int[] tanks, int building, int gun) = Shelled(Stance.Guard);
        int[] posts = [.. tanks.Select(world.CellOf)];
        for (int t = 0; t < 40 * Tide.TicksPerSecond && world.Alive[gun]; t++) world.Step();
        Assert.True(world.Alive[building]);
        Assert.False(world.Alive[gun]);
        Run(world, 40);
        for (int n = 0; n < 2; n++) Assert.True(Metres(world, tanks[n], posts[n]) < 8, $"{Metres(world, tanks[n], posts[n])} m from its post");
    }

    [Fact]
    public void Who_holds_the_ground_does_not_leave_it_for_that()
    {
        (World world, int[] tanks, _, _) = Shelled(Stance.HoldGround);
        int[] posts = [.. tanks.Select(world.CellOf)];
        Run(world, 20);
        for (int n = 0; n < 2; n++) Assert.True(Metres(world, tanks[n], posts[n]) < 3);
    }

    [Fact]
    public void Nobody_runs_across_half_the_map_to_help()
    {
        (World world, int[] tanks, _, int gun) = Shelled(Stance.Guard);
        int post = world.CellOf(tanks[0]), farthest = 0;
        // It always slips away again.
        Run(world, 60, () =>
        {
            world.X[gun] = Math.Max(world.X[gun], Math.Max(world.X[tanks[0]], world.X[tanks[1]]) + 60_000);
            world.Health[gun] = Types[Skiff].Health * 100;
            farthest = Math.Max(farthest, Metres(world, tanks[0], post));
        });
        Assert.True(farthest < 95, $"{farthest} m");
    }

    [Fact]
    public void An_order_wins_from_an_answer_at_once()
    {
        (World world, int[] tanks, _, _) = Shelled(Stance.Guard);
        for (int t = 0; t < 200 && !world.IsMoving(tanks[0]); t++) world.Step();
        Assert.True(world.IsMoving(tanks[0]));
        int goal = Home - 18 + 14 * world.Map.Width;
        world.Give(new Command(0, OrderKind.Move, goal, -1, [world.IdOf(tanks[0])]));
        Run(world, 1);
        Assert.Equal(OrderKind.Move, world.Order[tanks[0]]);
        int nearest = 1000; // there it is free again, and may help once more
        Run(world, 14, () => nearest = Math.Min(nearest, Metres(world, tanks[0], goal)));
        Assert.True(nearest < 8, $"{nearest} m");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nobody_stands_still_under_fire_that_he_cannot_answer(bool wits)
    {
        // One squad of riflemen, and three guns that reach twice as far.
        int hits = 0;
        for (ulong seed = 1; seed <= 6; seed++)
        {
            var world = new World(seed, 40, WorldSettings.Match);
            if (!wits) world.Wits[0] = Wit.None;
            int squad = world.Add(Rifles, 0, Home - 20);
            for (int n = 0; n < 3; n++) world.Stances[world.Add(Skiff, 1, Home + 2 + (n * 5 - 5) * world.Map.Width)] = Stance.HoldGround;
            int post = world.CellOf(squad);
            Run(world, 12);
            if (world.Alive[squad] && Metres(world, squad, post) > 5) hits++;
        }
        if (wits) Assert.True(hits >= 5, $"{hits} of 6 got away");
    }

    [Fact]
    public void Guns_step_back_from_what_is_too_close_for_them()
    {
        var world = new World(1, 40, WorldSettings.Match);
        int gun = world.Add(Truck, 0, Home), near = world.Add(Types.Find("engineers"), 1, Home + 7), least = Types[Truck].Guns[0].Least / 1000;
        world.Stances[near] = Stance.HoldFire;
        Assert.True(Metres(world, gun, world.CellOf(near)) < least);
        Run(world, 14);
        Assert.True(!world.Alive[near] || Metres(world, gun, world.CellOf(near)) >= least, $"{Metres(world, gun, world.CellOf(near))} m");
    }

    // ---- The way ----

    [Fact]
    public void A_group_comes_together_with_the_tanks_in_front()
    {
        var world = new World(1, 60, WorldSettings.Match);
        int start = Home - 30, goal = Home + 30;
        int[] tanks = [.. Enumerable.Range(0, 3).Select(_ => world.Add(Tank, 0, start))], raiders = [.. Enumerable.Range(0, 3).Select(_ => world.Add(Skiff, 0, start))], guns = [.. Enumerable.Range(0, 2).Select(_ => world.Add(Truck, 0, start))], feet = [.. Enumerable.Range(0, 3).Select(_ => world.Add(Rifles, 0, start))];
        int[] all = [.. tanks, .. raiders, .. guns, .. feet];
        world.Give(new Command(0, OrderKind.AttackMove, goal, -1, all));
        int widest = 0;
        Run(world, 14, () => widest = Math.Max(widest, all.Max(i => world.X[i]) - all.Min(i => world.X[i])));
        Assert.True(widest < 60_000, $"{widest / 1000} m from the first to the last");
        Run(world, 40);
        Assert.True(tanks.Average(i => world.X[i]) > guns.Average(i => world.X[i]) + 8000, "the tanks stand in front of the guns");
        Assert.All(all, i => Assert.True(Metres(world, i, goal) < 40));
    }

    [Fact]
    public void A_plain_move_waits_for_nobody()
    {
        var world = new World(1, 60, WorldSettings.Match);
        int raider = world.Add(Skiff, 0, Home - 30), squad = world.Add(Rifles, 0, Home - 30);
        world.Give(new Command(0, OrderKind.Move, Home + 30, -1, [raider, squad]));
        Run(world, 13);
        Assert.True(Metres(world, raider, Home + 30) < 12);
    }

    // ---- Danger and care ----

    [Theory]
    [InlineData(Stance.Guard, true, "halberd")]
    [InlineData(Stance.Guard, true, "riflemen")]
    [InlineData(Stance.HoldGround, false, "halberd")]
    public void Idle_units_leave_the_red_area_and_come_back(Stance stance, bool leaves, string type)
    {
        var match = new Match(MatchSetup.Bases(1) with { Map = Map.PracticeBases, Weapons = MassWeapons.All });
        World world = match.World;
        int start = world.Map.Home(0, Mover.Land), theirs = world.Map.Home(1, Mover.Land);
        for (int n = 0; n < 2; n++) world.Add(Plant, 0, start - 20 + (n * 14 - 7) * world.Map.Width);
        world.Add(Silo, 0, start + 24 * world.Map.Width - 4);
        int tank = world.Add(Types.Find(type), 1, theirs), post = world.CellOf(tank);
        world.Stances[tank] = stance;
        for (int t = 0; t < Power.FirstCharge + 2; t++) match.Step();
        post = world.CellOf(tank);
        // Soldiers are too slow to come away from the middle.
        int aim = type == "riflemen" ? post - Power.All.First(p => p.Nuclear).Reach / Map.CellSize + 14 : post;
        match.Give(new Command(0, OrderKind.Strike, aim, -1, [], Type: Silo));
        match.Step();
        Strike strike = Assert.Single(match.Strikes);
        while (world.Tick < strike.Hits - 1) match.Step();
        Assert.Equal(leaves, Match.FromDanger(strike, world.X[tank], world.Y[tank]) > 0);
        if (!leaves) return;
        for (int t = 0; t < 60 * Tide.TicksPerSecond + strike.Power.Lasts + strike.Power.FalloutLasts; t++) match.Step();
        Assert.True(world.Alive[tank] && Metres(world, tank, post) < 10, $"{world.Alive[tank]} {Metres(world, tank, post)} m");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_hurt_unit_drives_home_for_repairs_when_it_may(bool allowed)
    {
        Match match = new(MatchSetup.Bases(1) with { Map = Map.PracticeBases });
        World world = match.World;
        int start = world.Map.Home(0, Mover.Land), hangar = world.Add(Hangar, 0, start - 20);
        int tank = world.Add(Tank, 0, start + 25), post = world.CellOf(tank);
        world.Give(new Command(0, OrderKind.SetCare, allowed ? 1 : 0, -1, [tank]));
        world.Health[tank] = Types[Tank].Health * 30;
        int nearest = 1000;
        for (int t = 0; t < 90 * Tide.TicksPerSecond; t++) { match.Step(); nearest = Math.Min(nearest, Metres(world, tank, world.CellOf(hangar))); }
        Assert.Equal(allowed, nearest < 45);
        Assert.Equal(allowed, world.Health[tank] == Types[Tank].Health * 100);
        Assert.True(Metres(world, tank, post) < 8, $"{Metres(world, tank, post)} m from its post");
    }

    [Fact]
    public void An_order_wins_from_the_way_to_the_workshop()
    {
        Match match = new(MatchSetup.Bases(1) with { Map = Map.PracticeBases });
        World world = match.World;
        int start = world.Map.Home(0, Mover.Land), goal = start + 32;
        world.Add(Hangar, 0, start - 20);
        int tank = world.Add(Tank, 0, start + 25);
        world.Give(new Command(0, OrderKind.SetCare, 1, -1, [tank]));
        world.Health[tank] = Types[Tank].Health * 30;
        for (int t = 0; t < 100; t++) match.Step();
        Assert.True(world.IsMoving(tank));
        world.Give(new Command(0, OrderKind.Move, goal, -1, [tank]));
        for (int t = 0; t < 40; t++) match.Step();
        Assert.Equal(goal, world.GoalOf(tank));
    }

    /// <summary>A hurt tank that has just come to the workshop.</summary>
    private static (Match Match, int Tank, int Hangar, int Post) AtTheWorkshop()
    {
        Match match = new(MatchSetup.Bases(1) with { Map = Map.PracticeBases });
        World world = match.World;
        int start = world.Map.Home(0, Mover.Land), hangar = world.Add(Hangar, 0, start - 20), tank = world.Add(Tank, 0, start + 25), post = world.CellOf(tank);
        world.Give(new Command(0, OrderKind.SetCare, 1, -1, [tank]));
        world.Health[tank] = Types[Tank].Health * 10;
        match.Step();
        for (int t = 0; t < 60 * Tide.TicksPerSecond && !match.IsAtFactory(tank); t++) match.Step();
        Assert.True(match.IsAtFactory(tank));
        for (int t = 0; t < 400 && world.IsMoving(tank); t++) match.Step();
        return (match, tank, hangar, post);
    }

    [Fact]
    public void It_goes_back_to_its_post_when_the_workshop_is_lost()
    {
        (Match match, int tank, int hangar, int post) = AtTheWorkshop();
        match.World.Remove(hangar);
        for (int t = 0; t < 60 * Tide.TicksPerSecond; t++) match.Step();
        Assert.True(match.World.Health[tank] < Types[Tank].Health * 100);
        Assert.True(Metres(match.World, tank, post) < 8, $"{Metres(match.World, tank, post)} m from its post");
    }

    [Fact]
    public void Who_is_told_to_hold_the_ground_at_the_workshop_stays_there()
    {
        (Match match, int tank, _, _) = AtTheWorkshop();
        match.World.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [tank]));
        match.Step();
        int here = match.World.CellOf(tank);
        for (int t = 0; t < 60 * Tide.TicksPerSecond; t++) match.Step();
        Assert.Equal(Types[Tank].Health * 100, match.World.Health[tank]);
        Assert.True(Metres(match.World, tank, here) < 3);
    }

    [Fact]
    public void Nobody_stays_out_for_good_because_an_enemy_is_in_sight()
    {
        (World world, int[] tanks, _, int gun) = Shelled(Stance.Guard);
        // Something that never shoots stands where the raider was.
        int post = world.CellOf(tanks[0]);
        world.Add(Types.Find("brine-extractor"), 1, Home + 23 + 14 * world.Map.Width);
        for (int t = 0; t < 40 * Tide.TicksPerSecond && world.Alive[gun]; t++) world.Step();
        Assert.False(world.Alive[gun]);
        Run(world, 60);
        Assert.True(Metres(world, tanks[0], post) < 36, $"{Metres(world, tanks[0], post)} m");
    }
}
