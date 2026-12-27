using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>An escort stays with its friend, fights what attacks him, and always knows what to do when he is hard to follow.</summary>
public class EscortTests
{
    private static readonly int Home = Today.Home(0, Mover.Land), Vent = Today.Vent(1), Harbour = Today.Home(0, Mover.Ship);
    private static int Type(string id) => Catalogue.Standard.Find(id);
    private static World New(SeaSpeed sea = SeaSpeed.Normal) => new(1, 60, WorldSettings.Match, map: new Map(sea: sea));
    private static void Run(World world, int ticks, Action? each = null) { for (int t = 0; t < ticks; t++) { world.Step(); each?.Invoke(); } }
    private static void Escort(World world, int friend, bool queue, params int[] units) => world.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(friend), [.. units.Select(world.IdOf)], Queue: queue));
    private static void Move(World world, int cell, params int[] units) => world.Give(new Command(world.Player[units[0]], OrderKind.Move, cell, -1, [.. units.Select(world.IdOf)]));
    private static double Far(World world, int a, int b) => Math.Sqrt(world.DistanceBetween(a, b)) / 1000;

    [Theory]
    [InlineData("halberd", "skiff-lancer", 30)]
    [InlineData("skiff-lancer", "halberd", 30)]
    [InlineData("halberd", "gull", 30)]
    [InlineData("riflemen", "halberd", 30)]
    [InlineData("lightkeeper", "thunderhead", 30)]
    public void It_goes_along_at_his_speed_and_stands_beside_him_when_he_stops(string his, string own, int most)
    {
        World world = New();
        int friend = world.Add(Type(his), 0, Home), escort = world.Add(Type(own), 0, Home - 16);
        Escort(world, friend, false, escort);
        Run(world, 200);
        double furthest = 0;
        Move(world, Home + 50, friend);
        int late = 0;
        Run(world, 700, () => { if (++late > 100) furthest = Math.Max(furthest, Far(world, friend, escort)); });
        Assert.Equal(OrderKind.Escort, world.OrderOf(escort));
        Assert.Equal(friend, world.WardOf(escort));
        Assert.True(world.SpeedOf(escort) < world.SpeedOf(friend) || furthest < most, $"{furthest:F0} m");
        Run(world, 1200);
        Assert.InRange(Far(world, friend, escort), 5, most);
        (int x, int y) = (world.X[escort], world.Y[escort]);
        Run(world, 200);
        Assert.True(Math.Abs(world.X[escort] - x) + Math.Abs(world.Y[escort] - y) < 3000); // no dancing
    }

    [Fact]
    public void Many_escorts_stand_around_him_and_none_in_his_way()
    {
        World world = New();
        int friend = world.Add(Type("thunderhead"), 0, Home), alone = world.Add(Type("thunderhead"), 1, Today.Mirror(Home));
        int[] escorts = [.. Enumerable.Range(0, 10).Select(n => world.Add(Type("halberd"), 0, Home - 20 + 3 * n))];
        Escort(world, friend, false, escorts);
        Run(world, 400);
        Move(world, Home + 50, friend);
        Move(world, Today.Mirror(Home + 50), alone);
        int his = 0, theirs = 0;
        for (int t = 1; t < 900; t++) { world.Step(); if (his == 0 && t > 20 && !world.IsMoving(friend)) his = t; if (theirs == 0 && t > 20 && !world.IsMoving(alone)) theirs = t; }
        Assert.InRange(his, 1, theirs * 4 / 3);
        Run(world, 400);
        Assert.All(escorts, i => Assert.InRange(Far(world, friend, i), 6, 45));
        Assert.True(escorts.Min(i => world.X[i]) < world.X[friend] && escorts.Max(i => world.X[i]) > world.X[friend]);
        Assert.True(escorts.Min(i => world.Y[i]) < world.Y[friend] && escorts.Max(i => world.Y[i]) > world.Y[friend]);
    }

    [Fact]
    public void It_fights_what_attacks_him_and_comes_back()
    {
        World world = New();
        int friend = world.Add(Type("thunderhead"), 0, Home), escort = world.Add(Type("halberd"), 0, Home - 8), other = world.Add(Type("halberd"), 0, Home + 8);
        world.Stances[friend] = Stance.HoldFire;
        Escort(world, friend, false, escort, other);
        Run(world, 200);
        int enemy = world.Add(Type("skiff-lancer"), 1, world.CellOf(friend) + 34);
        world.Stances[enemy] = Stance.Aggressive;
        world.Wits[1] = Wit.None; // it is bold enough to come alone
        Run(world, 900);
        Assert.False(world.Alive[enemy]);
        Assert.True(world.Alive[friend]);
        Run(world, 300);
        Assert.InRange(Far(world, friend, escort), 3, 30);
        Assert.Equal(OrderKind.Escort, world.OrderOf(escort));
    }

    [Fact]
    public void Nobody_lures_it_away_and_it_follows_when_he_goes_on()
    {
        World world = New();
        int friend = world.Add(Type("thunderhead"), 0, Home), escort = world.Add(Type("halberd"), 0, Home - 8), bait = world.Add(Type("skiff-lancer"), 1, Home + 60);
        world.Stances[friend] = world.Stances[bait] = Stance.HoldFire;
        Escort(world, friend, false, escort);
        double furthest = 0;
        Run(world, 1500, () =>
        {
            world.Health[bait] = 42_000;
            furthest = Math.Max(furthest, Far(world, friend, escort));
            if (world.Tick % 20 == 0) Move(world, world.CellOf(escort) + (world.DistanceBetween(escort, bait) < 72_000L * 72_000 ? 40 : 34), bait);
        });
        Assert.True(furthest < 70, $"{furthest:F0} m");
        Move(world, Home - 40, friend);
        Run(world, 1100, () => world.Health[bait] = 42_000); // the way down the ramp is a long one
        Assert.True(Far(world, friend, escort) < 55, $"{Far(world, friend, escort):F0} m");
    }

    [Fact]
    public void Hold_fire_goes_along_and_does_not_shoot()
    {
        World world = New();
        int friend = world.Add(Type("skiff-lancer"), 0, Home), escort = world.Add(Type("halberd"), 0, Home - 8), enemy = world.Add(Type("skiff-lancer"), 1, Home + 30);
        world.Stances[friend] = world.Stances[escort] = world.Stances[enemy] = Stance.HoldFire;
        Escort(world, friend, false, escort);
        Move(world, Home + 26, friend);
        Run(world, 600);
        Assert.Equal(world.TypeOf(enemy).Health * 100, world.Health[enemy]);
        Assert.InRange(Far(world, friend, escort), 5, 30);
    }

    // ---- When he is hard to follow ----

    [Fact]
    public void When_he_falls_it_stays_there_or_does_what_was_planned()
    {
        World world = New();
        int friend = world.Add(Type("halberd"), 0, Home), stays = world.Add(Type("halberd"), 0, Home - 8), goes = world.Add(Type("halberd"), 0, Home + 8);
        Escort(world, friend, false, stays, goes);
        world.Give(new Command(0, OrderKind.Move, Home + 45, -1, [goes], Queue: true));
        Run(world, 300);
        Assert.Equal((OrderKind.Escort, 1), (world.OrderOf(goes), world.PlanOf(goes).Length));
        world.Remove(friend, EventKind.Destroyed);
        Run(world, 600);
        Assert.Equal((OrderKind.None, OrderKind.None), (world.OrderOf(stays), world.OrderOf(goes)));
        Assert.True(world.X[goes] > Grid.CentreX(Home + 38));
        Assert.True(Math.Abs(world.X[stays] - Grid.CentreX(Home)) < 40_000);
        // Whoever gets the slot of the lost one later has nothing to do with it.
        Run(world, World.SlotFree);
        Assert.Equal(-1, world.WardOf(stays));
    }

    [Fact]
    public void Over_water_a_tank_waits_ashore_and_comes_again()
    {
        World world = New();
        while (world.Tick < Tide.FloodAt) world.Step();
        int friend = world.Add(Type("skiff-lancer"), 0, Home), tank = world.Add(Type("halberd"), 0, Home - 8);
        world.Stances[friend] = Stance.HoldGround;
        Escort(world, friend, false, tank);
        Move(world, Vent, friend);
        long searches = 0;
        Run(world, Tide.FallingAt - Tide.FloodAt - 40, () => { searches += world.Searches; Assert.False(world.IsCaught(tank)); });
        Assert.True(Far(world, friend, tank) > 30);
        Assert.Equal(OrderKind.Escort, world.OrderOf(tank));
        Assert.True(searches < 200, $"{searches} searches");
        Run(world, Tide.Cycle - Tide.FallingAt + 1500);
        Assert.InRange(Far(world, friend, tank), 5, 35);
        // The sea comes again. The hovercraft stays, the tank does not drown for it.
        Run(world, Tide.FallingAt - 1500);
        Assert.True(world.Alive[tank]);
        Assert.Equal(0, world.LostToWater[0]);
        Assert.Equal((OrderKind.Escort, world.TypeOf(tank).Health * 100), (world.OrderOf(tank), world.Health[tank]));
    }

    [Fact]
    public void It_follows_along_the_shore_when_he_is_far_out()
    {
        World world = New(SeaSpeed.HighWater);
        int tank = world.Add(Type("halberd"), 0, Home), start = world.CellOf(tank), region = world.Map.Region(Mover.Land, start);
        // A place far from everything the tank can reach, but nearer to another shore of its ground than to where it stands.
        int drone = world.Add(Type("gull"), 0, Home), far = -1;
        long most = 0;
        for (int cell = 0; cell < Grid.Cells; cell += 7)
        {
            if (!world.Map.Has(cell)) continue;
            long near = long.MaxValue;
            for (int land = 0; land < Grid.Cells; land += 5) if (world.Map.Region(Mover.Land, land) == region && world.Map.EverOpen(Mover.Land, land)) near = Math.Min(near, Grid.Between(cell, land));
            if (near > 130_000L * 130_000 && Grid.Between(cell, start) - near > most) (most, far) = (Grid.Between(cell, start) - near, cell);
        }
        Assert.True(far >= 0);
        world.Stances[drone] = Stance.HoldFire;
        double before = Math.Sqrt(Grid.Between(start, far)) / 1000;
        Escort(world, drone, false, tank);
        Move(world, far, drone);
        long searches = 0;
        Run(world, 1500, () => searches += world.Searches);
        double after = Far(world, drone, tank);
        Assert.True(after < before - 15, $"{after:F0} m, at first {before:F0} m");
        Assert.True(searches < 150, $"{searches} searches");
        Assert.True(world.Alive[tank]);
    }

    [Fact]
    public void The_order_of_an_ally_is_his()
    {
        var match = new Match(new MatchSetup(3, [new(0), new(0), new(1)]) { Map = Map.Practice });
        World world = match.World;
        int mine = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 0 && world.Kind[i] == Mover.Land), his = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 1 && world.Kind[i] == Mover.Land);
        match.Give(new Command(1, OrderKind.Escort, -1, world.IdOf(mine), [world.IdOf(his)]));
        match.Step(); match.Step();
        Assert.Equal(mine, world.WardOf(his));
        match.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(his), [world.IdOf(mine)]));
        match.Step(); match.Step();
        Assert.Equal((mine, -1), (world.WardOf(his), world.WardOf(mine)));
    }

    public static TheoryData<SeaSpeed, string, string> Pairs()
    {
        var all = new TheoryData<SeaSpeed, string, string>();
        foreach (SeaSpeed sea in Enum.GetValues<SeaSpeed>())
            foreach ((string his, string own) in new[] { ("skiff-lancer", "halberd"), ("lamplighter", "halberd"), ("halberd", "lamplighter"), ("gull", "gun-truck"), ("riflemen", "lamplighter"), ("lamplighter", "pike") }) all.Add(sea, his, own);
        return all;
    }

    /// <summary>He goes here and there through a whole tide, and the escort never gets into trouble with the sea.</summary>
    [Theory]
    [MemberData(nameof(Pairs))]
    public void Nobody_drowns_or_runs_aground_as_an_escort(SeaSpeed sea, string his, string own)
    {
        World world = New(sea);
        UnitType him = Catalogue.Standard[Type(his)], it = Catalogue.Standard[Type(own)];
        int friend = world.Add(him.Index, 0, Today.Home(0, him.Mover)), escort = world.Add(it.Index, 0, Today.Home(0, it.Mover));
        Escort(world, friend, false, escort);
        int[] places = [Vent, Today.Home(0, him.Mover), Vent + 30, Harbour];
        for (int t = 0, step = 0; t < world.Map.Clock.Cycle * 5 / 4; t++)
        {
            if (t % 1300 == 0 && world.Alive[friend]) Move(world, places[step++ % 4], friend);
            world.Step();
            Assert.True(world.Alive[escort], $"lost at {t}");
        }
        Assert.Equal(world.TypeOf(escort).Health * 100, world.Health[escort]);
        Assert.Equal(OrderKind.Escort, world.OrderOf(escort));
    }

    [Fact]
    public void Whoever_escorts_his_escort_ends_the_older_order()
    {
        World world = New();
        int[] all = [.. Enumerable.Range(0, 3).Select(n => world.Add(Type("halberd"), 0, Home + 6 * n))];
        Escort(world, all[1], false, all[0]);
        Escort(world, all[2], false, all[1]);
        Run(world, 5);
        Assert.Equal((all[1], all[2], -1), (world.WardOf(all[0]), world.WardOf(all[1]), world.WardOf(all[2])));
        Escort(world, all[0], false, all[2]); // that would be a circle of three
        Run(world, 200);
        Assert.Equal((all[1], -1, all[0]), (world.WardOf(all[0]), world.WardOf(all[1]), world.WardOf(all[2])));
        Move(world, Home + 50, all[1]);
        Run(world, 1200);
        Assert.All(all, i => Assert.True(world.X[i] > Grid.CentreX(Home + 25)));
    }

    [Fact]
    public void In_a_group_the_others_go_with_him_and_he_goes_on_with_what_he_does()
    {
        World world = New();
        int[] all = [.. Enumerable.Range(0, 3).Select(n => world.Add(Type("halberd"), 0, Home + 6 * n))];
        Move(world, Home + 50, all[0]);
        Run(world, 10);
        Escort(world, all[0], false, all);
        Run(world, 900);
        Assert.Equal((-1, all[0], all[0]), (world.WardOf(all[0]), world.WardOf(all[1]), world.WardOf(all[2])));
        Assert.True(world.X[all[0]] > Grid.CentreX(Home + 45));
        Assert.All(all, i => Assert.True(Far(world, all[0], i) < 30));
    }

    [Fact]
    public void Orders_for_enemies_buildings_and_strangers_come_to_nothing()
    {
        World world = New();
        int own = world.Add(Type("halberd"), 0, Home), enemy = world.Add(Type("skiff-lancer"), 1, Home + 90), turret = world.Add(Type("sentinel-turret"), 0, Home - 20);
        world.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(enemy), [own]));
        world.Give(new Command(0, OrderKind.Escort, -1, 12345, [own]));
        world.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(own), [own, turret]));
        world.Give(new Command(1, OrderKind.Escort, -1, world.IdOf(enemy), [own]));
        Run(world, 20);
        Assert.Equal((OrderKind.None, OrderKind.None), (world.OrderOf(own), world.OrderOf(turret)));
    }

    [Fact]
    public void A_building_can_be_guarded()
    {
        World world = New();
        int turret = world.Add(Type("sentinel-turret"), 0, Home), tank = world.Add(Type("halberd"), 0, Home + 40);
        Escort(world, turret, false, tank);
        Run(world, 600);
        Assert.InRange(Far(world, turret, tank), 5, 35);
        world.Remove(turret);
        Run(world, 30);
        Assert.Equal(OrderKind.None, world.OrderOf(tank));
    }

    [Fact]
    public void Stop_and_every_other_order_end_it()
    {
        World world = New();
        int friend = world.Add(Type("halberd"), 0, Home), tank = world.Add(Type("halberd"), 0, Home + 8);
        foreach (OrderKind kind in new[] { OrderKind.None, OrderKind.Move, OrderKind.AttackMove, OrderKind.Retreat, OrderKind.Ability, OrderKind.Patrol })
        {
            Escort(world, friend, false, tank);
            Run(world, 100);
            Assert.Equal(friend, world.WardOf(tank));
            world.Give(new Command(0, kind, Home + 12, -1, [tank]));
            Run(world, 60);
            Assert.True(world.WardOf(tank) == -1, $"{kind}");
        }
    }

    [Fact]
    public void Ships_stay_away_from_a_friend_who_dives_and_a_submarine_hides_beside_a_ship()
    {
        World world = New();
        while (world.Tick < Tide.FloodAt) world.Step();
        int boat = world.Add(Type("pike"), 0, Harbour), ship = world.Add(Type("lamplighter"), 0, Harbour - 30);
        Escort(world, boat, false, ship);
        Run(world, 900);
        Assert.True(world.IsUnder(boat));
        Assert.InRange(Far(world, boat, ship), 25, 70);
        Escort(world, ship, false, boat);
        Move(world, Harbour + 30, ship);
        Run(world, 1500);
        Assert.True(world.IsUnder(boat));
        Assert.InRange(Far(world, boat, ship), 10, 60);
    }

    [Fact]
    public void Jets_fly_around_a_friend_and_land_and_rise_with_a_jet()
    {
        var match = new Match(Today.Bases(5) with { StartMoney = 20_000 });
        World world = match.World;
        int field = world.Add(Type("airfield"), 0, Home + 22 * Grid.Width), leader = world.Add(Type("nightjar"), 0, Home + 22 * Grid.Width), wing = world.Add(Type("kestrel"), 0, Home + 22 * Grid.Width);
        int walker = world.Add(Type("riflemen"), 0, Home), guard = world.Add(Type("halberd"), 0, Home + 30);
        world.OpenEyes(mapKnown: true);
        void Steps(int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }
        match.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(walker), [world.IdOf(wing)]));
        Steps(1500);
        Assert.Equal(AirState.Flying, world.Air[wing]); // it does not go home while he needs it
        Assert.True(Far(world, walker, wing) < 75, $"{Far(world, walker, wing):F0} m");
        match.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(leader), [world.IdOf(wing), world.IdOf(guard)]));
        Steps(1200);
        Assert.Equal((AirState.Landed, AirState.Landed), (world.Air[leader], world.Air[wing]));
        Assert.True(Far(world, field, guard) < 60, $"{Far(world, field, guard):F0} m");
        match.Give(new Command(0, OrderKind.Patrol, 60 * Grid.Width + 160, -1, [world.IdOf(leader)]));
        Steps(200);
        Assert.Equal((AirState.Flying, AirState.Flying), (world.Air[leader], world.Air[wing]));
        double sum = 0;
        for (int t = 0; t < 1000; t++) { match.Step(); sum += Far(world, leader, wing); }
        Assert.True(sum / 1000 < 110, $"{sum / 1000:F0} m on average");
        world.Remove(leader, EventKind.Destroyed);
        Steps(1200);
        Assert.Equal((OrderKind.None, AirState.Landed), (world.OrderOf(wing), world.Air[wing]));
    }
}
