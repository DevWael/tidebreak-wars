using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Getting in, getting out, and what becomes of those inside.</summary>
public class TransportTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private const int Second = Tide.TicksPerSecond;
    private readonly World _world;
    private Map Map => _world.Map;
    private int Home(byte player) => Map.Home(player, Mover.Land);

    public TransportTests() => _world = Make(SeaSpeed.HighWater);
    private static World Make(SeaSpeed sea) => new(1, 200, WorldSettings.WithBases, map: new Map("Wadden Sea", 1, MatchMode.Bases, sea)) { KeepEvents = true };

    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private int Put(string id, byte player, int cell) => _world.Add(Types.Find(id), player, cell);
    private void Order(OrderKind kind, int[] units, int cell = -1, int target = -1, bool queue = false) => _world.Give(new Command(_world.Player[units[0]], kind, cell, target < 0 ? -1 : _world.IdOf(target), [.. units.Select(_world.IdOf)], Queue: queue));
    private int[] Many(string id, int count, byte player = 0) => [.. Enumerable.Range(0, count).Select(n => Put(id, player, Home(player) + n * 3))];
    private bool Inside(IEnumerable<int> units) => units.All(_world.IsAboard);
    private double Far(int unit, int cell) => Math.Sqrt(Map.Between(Map.CellAt(_world.X[unit], _world.Y[unit]), cell)) / 1000;

    [Fact]
    public void Each_union_has_a_ship_and_a_helicopter_that_differ()
    {
        foreach (string army in (string[])["nato", "soviet"])
        {
            UnitType[] own = [.. Types.All.Where(t => t.Army == army && t.Role == Role.Transport)];
            Assert.Equal([Mover.Ship, Mover.Air], own.Select(t => t.Mover).Order());
            Assert.All(own, t => Assert.True(t.Seats >= 4 && t.Loyal && t.Guns.Length == 0));
        }
        Assert.All(Types.All.Where(t => t.Seats > 0), t => Assert.Equal(0, World.SeatsFor(t, t)));
    }

    [Fact]
    public void Who_fits_where()
    {
        UnitType ship = Types[Types.Find("drawbridge")], heli = Types[Types.Find("haversack")];
        int Seats(UnitType of, string id) => World.SeatsFor(of, Types[Types.Find(id)]);
        Assert.Equal((1, 2, 2), (Seats(ship, "riflemen"), Seats(ship, "halberd"), Seats(ship, "skiff-lancer")));
        Assert.Equal((1, 2, 2), (Seats(heli, "riflemen"), Seats(heli, "halberd"), Seats(heli, "skiff-lancer")));
        foreach (string never in (string[])["gold-runner", "base-carrier", "colossus", "kestrel", "lamplighter", "barracks"]) Assert.Equal(0, Seats(ship, never));
    }

    [Theory]
    [InlineData("drawbridge", "halberd", 4)]
    [InlineData("oxcart", "conscripts", 10)]
    [InlineData("haversack", "riflemen", 4)]
    [InlineData("humpback", "mule", 3)]
    public void It_fetches_them_carries_them_and_lets_them_out(string transport, string kind, int count)
    {
        bool sails = Types[Types.Find(transport)].Mover == Mover.Ship;
        int carrier = Put(transport, 0, sails ? Map.Harbour(0) : Home(0) + 20);
        int[] units = Many(kind, count + 1);
        Order(OrderKind.Enter, units, target: carrier);
        Until(() => units.Count(_world.IsAboard) == count, 90 * Second);
        Assert.Equal(count, units.Count(_world.IsAboard));
        Assert.Equal(Types[Types.Find(transport)].Seats, _world.SeatsTaken(carrier));
        int[] inside = [.. units.Where(_world.IsAboard)];
        // Across the high sea into the back of the other base.
        (int water, int shore) = _world.LandingAt(Home(1), Map.Harbour(0), _world.Kind[units[0]], 150_000);
        Assert.True(water >= 0);
        Order(OrderKind.Move, [carrier], sails ? water : shore);
        Order(OrderKind.Leave, [carrier], queue: true);
        Order(OrderKind.Move, [carrier], sails ? Map.Harbour(0) : Home(0), queue: true);
        Run(20);
        Assert.True(Inside(inside));
        Until(() => !inside.Any(_world.IsAboard), 150 * Second);
        Run(4 * Second);
        Assert.All(inside, i => { Assert.True(_world.Alive[i] && !_world.IsAboard(i) && !_world.IsCaught(i) && !_world.IsSwimming(i)); Assert.InRange(Far(i, shore), 0, 45); });
        // And it goes home without them.
        Assert.True(_world.IsMoving(carrier));
        // They obey again.
        Order(OrderKind.Move, inside, Home(1) + 5);
        Run(10 * Second);
        Assert.All(inside, i => Assert.True(_world.GoalOf(i) >= 0 || Far(i, Home(1)) < 40));
    }

    [Fact]
    public void Who_is_inside_is_not_seen_not_hit_and_sees_nothing()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0));
        int[] men = Many("riflemen", 3);
        _world.OpenEyes(mapKnown: true, light: false);
        Order(OrderKind.Enter, men, target: ship);
        Until(() => Inside(men), 60 * Second);
        int gun = Put("lamplighter", 1, _world.CellOf(ship) + 12);
        _world.Stances[gun] = Stance.HoldFire;
        Run(3 * Second);
        Assert.True(_world.Views[1].CanSee(ship));
        Assert.All(men, i => Assert.False(_world.Views[1].CanSee(i)));
        _world.Stances[gun] = Stance.Guard;
        Until(() => _world.Health[ship] < 100_000, 60 * Second);
        Assert.True(_world.Health[ship] < 150_000);
        Assert.All(men, i => Assert.Equal(_world.TypeOf(i).Health * 100, _world.Health[i]));
        Order(OrderKind.Move, men, Home(0)); // they hear nothing
        Run(5);
        Assert.True(Inside(men));
    }

    [Fact]
    public void Sunk_at_sea_all_are_gone_and_shot_down_over_land_every_second_one_gets_out_hurt()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0)), heli = Put("haversack", 0, Home(0) + 30);
        int[] tanks = Many("halberd", 4), men = [.. Enumerable.Range(0, 4).Select(n => Put("riflemen", 0, Home(0) + 30 + n * 2))];
        Order(OrderKind.Enter, tanks, target: ship);
        Order(OrderKind.Enter, men, target: heli);
        Until(() => Inside(tanks) && Inside(men), 90 * Second);
        Assert.True(Inside(tanks) && Inside(men));
        int deep = Enumerable.Range(0, Map.Cells).First(c => Map.Has(c) && Map.Region(Mover.Ship, c) == Map.Region(Mover.Ship, Map.Harbour(0)) && Enumerable.Range(-18, 37).All(d => c + d * Map.Width is >= 0 and var at && Map.InGrid(at) && Map.InGrid(at + d) && Map.Has(c + d) && Map.IsClosed(Mover.Land, c + d, 0) && Map.IsClosed(Mover.Land, at, 0) && Map.IsClosed(Mover.Land, at + d, 0) && Map.IsClosed(Mover.Land, at - d, 0)));
        Order(OrderKind.Move, [ship], deep);
        Until(() => Far(ship, deep) < 3, 120 * Second);
        int lost = _world.LostInBattle[0];
        _world.Hurt(ship);
        _world.Hurt(heli);
        Run(3 * Second);
        Assert.False(_world.Alive[ship] || _world.Alive[heli]);
        Assert.All(tanks, i => Assert.False(_world.Alive[i]));
        Assert.Equal(2, men.Count(i => _world.Alive[i]));
        Assert.All(men.Where(i => _world.Alive[i]), i => { Assert.False(_world.IsAboard(i)); Assert.True(_world.Health[i] <= _world.TypeOf(i).Health * 50); });
        Assert.Equal(lost + 2 + 4 + 2, _world.LostInBattle[0]);
    }

    [Fact]
    public void A_helicopter_drops_them_on_the_way()
    {
        int heli = Put("humpback", 0, Home(0));
        int[] men = Many("conscripts", 6);
        Order(OrderKind.Enter, men, target: heli);
        Until(() => Inside(men), 60 * Second);
        Order(OrderKind.Move, [heli], Home(1));
        Run(2 * Second);
        Order(OrderKind.Leave, [heli]);
        int stood = 0;
        for (int t = 0; t < 20 * Second && men.Any(_world.IsAboard); t++) { Run(1); if (!_world.IsMoving(heli)) stood++; }
        Assert.DoesNotContain(men, _world.IsAboard);
        Assert.Equal(0, stood);
    }

    [Fact]
    public void Out_at_sea_it_goes_to_the_nearest_shore_and_with_none_near_all_stay_inside()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0));
        int[] men = Many("riflemen", 2);
        Order(OrderKind.Enter, men, target: ship);
        Until(() => Inside(men), 60 * Second);
        (int water, _) = _world.LandingAt(Home(0), Map.Harbour(0), Mover.Foot, 150_000);
        int off = Enumerable.Range(0, Map.Cells).Where(c => Map.Has(c) && Map.CanPark(Mover.Ship, c) && Map.Region(Mover.Ship, c) == Map.Region(Mover.Ship, water) && !Map.IsClosed(Mover.Ship, c, 0)).Where(c => Map.Between(c, water) is > 40_000L * 40_000 and < 60_000L * 60_000).First();
        Order(OrderKind.Move, [ship], off);
        Until(() => !_world.IsMoving(ship) && _world.Tick > 0 && Far(ship, off) < 8, 120 * Second);
        Order(OrderKind.Leave, [ship]);
        Until(() => !men.Any(_world.IsAboard), 60 * Second);
        Assert.DoesNotContain(men, _world.IsAboard);
        Run(2 * Second);
        Assert.All(men, i => Assert.False(_world.IsSwimming(i)));
    }

    /// <summary>A ship with two squads inside that was sent from its harbour onto land that is dry at low water.</summary>
    private static (World World, int Ship, int[] Men) SentOntoLand(string map, int x, int y, bool lands)
    {
        var world = new World(1, 200, WorldSettings.WithBases, map: new Map(map, 1, MatchMode.Bases, SeaSpeed.Normal));
        if (!lands) world.Unlearn(nameof(Wit.Lands));
        int ship = world.Add(Types.Find("drawbridge"), 0, world.Map.Harbour(0));
        int[] men = [.. Enumerable.Range(0, 2).Select(n => world.Add(Types.Find("riflemen"), 0, world.Map.Home(0, Mover.Land) + n * 3))];
        world.Give(new Command(0, OrderKind.Enter, -1, world.IdOf(ship), [.. men.Select(world.IdOf)]));
        for (int t = 0; t < 60 * Second && !men.All(world.IsAboard); t++) world.Step();
        Assert.All(men, i => Assert.True(world.IsAboard(i)));
        world.Give(new Command(0, OrderKind.Move, y / 2 * world.Map.Width + x / 2, -1, [world.IdOf(ship)]));
        return (world, ship, men);
    }

    /// <summary>It said "Lets them out", and all stayed inside until the sea came.</summary>
    [Theory, InlineData(true), InlineData(false)]
    public void A_ship_that_waits_for_the_sea_lets_them_out_when_it_is_told(bool lands)
    {
        (World world, int ship, int[] men) = SentOntoLand("Salt Coast", 1070, 1218, lands);
        (int x, int y) = (-1, -1);
        for (int t = 0, stood = 0; t < 120 * Second && stood < 3 * Second; t++) { world.Step(); stood = (world.X[ship], world.Y[ship]) == (x, y) ? stood + 1 : 0; (x, y) = (world.X[ship], world.Y[ship]); }
        Assert.Equal(OrderKind.Move, world.Order[ship]);
        Assert.All(men, i => Assert.True(world.IsAboard(i)));
        world.Give(new Command(0, OrderKind.Leave, -1, -1, [world.IdOf(ship)]));
        for (int t = 0; t < 15 * Second; t++) world.Step();
        Assert.All(men, i => Assert.Equal(!lands, world.IsAboard(i)));
    }

    /// <summary>It waited before the bank with everybody inside and was sunk there. Only for people: computers plan their landings.</summary>
    [Theory, InlineData(true), InlineData(false)]
    public void Sent_onto_dry_land_a_ship_lands_them_as_near_as_it_gets(bool lands)
    {
        (World world, _, int[] men) = SentOntoLand("Nile Delta", 110, 246, lands);
        for (int t = 0; t < 30 * Second; t++) world.Step();
        Assert.All(men, i => Assert.Equal(!lands, world.IsAboard(i)));
        var match = new Match(MatchSetup.Teams(1, "Nile Delta", "1v1") is var setup ? setup with { Players = [setup.Players[0] with { Computer = null }, .. setup.Players.Skip(1).Select(p => p with { Computer = BotLevel.Medium })] } : null!);
        Assert.Equal((true, false), ((match.World.Wits[0] & Wit.Lands) != 0, (match.World.Wits[1] & Wit.Lands) != 0));
    }

    [Fact]
    public void A_ship_that_lies_dry_lets_them_in_and_out_and_sails_with_the_water()
    {
        World world = Make(SeaSpeed.Normal);
        int flat = Enumerable.Range(0, world.Map.Cells).Where(c => world.Map.Has(c) && world.Map.IsTidal(c) && world.Map.CanPark(Mover.Land, c) && world.Map.Region(Mover.Ship, c) == world.Map.Region(Mover.Ship, world.Map.Harbour(0))).OrderBy(c => world.Map.Between(c, world.Map.Home(0, Mover.Land))).First();
        int ship = world.Add(Types.Find("drawbridge"), 0, flat), tank = world.Add(Types.Find("halberd"), 0, world.Map.Home(0, Mover.Land));
        world.Give(new Command(0, OrderKind.Enter, -1, world.IdOf(ship), [world.IdOf(tank)]));
        for (int t = 0; t < 60 * Second && !world.IsAboard(tank); t++) world.Step();
        Assert.True(world.IsAboard(tank));
        // Through high water it is safe in there.
        while (world.Tick < Tide.FloodAt + 30 * Second) world.Step();
        Assert.True(world.Alive[tank] && world.Alive[ship] && world.Health[tank] == world.TypeOf(tank).Health * 100);
        world.Give(new Command(0, OrderKind.Move, world.Map.Harbour(0), -1, [world.IdOf(ship)]));
        for (int t = 0; t < 40 * Second; t++) world.Step();
        Assert.True(world.Map.Between(world.CellOf(ship), world.Map.Harbour(0)) < 30_000L * 30_000);
        Assert.True(world.IsAboard(tank));
    }

    [Fact]
    public void A_new_order_on_the_way_is_obeyed_and_a_lost_transport_leaves_nobody_waiting()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0));
        int[] men = Many("riflemen", 2);
        Order(OrderKind.Enter, men, target: ship);
        Run(2 * Second);
        Order(OrderKind.Move, [men[0]], Home(0) + 10);
        Run(1);
        Assert.Equal(-1, _world.BoardsOf(men[0]));
        Assert.Equal(ship, _world.BoardsOf(men[1]));
        _world.Hurt(ship);
        Run(2 * Second);
        Assert.Equal(OrderKind.None, _world.Order[men[1]]);
        Assert.True(_world.Alive[men[1]]);
    }

    [Fact]
    public void A_weapon_that_hits_all_around_hits_the_transport_and_not_those_inside()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0));
        int[] men = Many("riflemen", 3);
        Order(OrderKind.Enter, men, target: ship);
        Until(() => Inside(men), 60 * Second);
        foreach (int i in (int[])[ship, .. men]) _world.Harm(i, 50_000);
        Assert.Equal(_world.TypeOf(ship).Health * 100 - 50_000, _world.Health[ship]);
        Assert.All(men, i => Assert.True(_world.Alive[i] && _world.Health[i] == _world.TypeOf(i).Health * 100));
    }

    [Fact]
    public void What_is_planned_behind_the_loading_waits_until_all_are_in()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0));
        int[] men = Many("riflemen", 6);
        (int water, int shore) = _world.LandingAt(Home(1), Map.Harbour(0), Mover.Foot, 150_000);
        Order(OrderKind.Enter, men, target: ship);
        Order(OrderKind.Move, [ship], water, queue: true);
        Order(OrderKind.Leave, [ship], queue: true);
        Until(() => Inside(men), 60 * Second);
        Assert.True(Inside(men));
        Until(() => !men.Any(_world.IsAboard), 150 * Second);
        Run(4 * Second);
        Assert.All(men, i => Assert.InRange(Far(i, shore), 0, 45));
    }

    [Fact]
    public void Out_also_stops_those_who_are_still_on_their_way_in()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0));
        int[] men = [.. Many("riflemen", 2), Put("riflemen", 0, Home(0) - 40 * Map.Width)];
        Order(OrderKind.Enter, men, target: ship);
        Until(() => men.Count(_world.IsAboard) == 1, 60 * Second);
        Order(OrderKind.Leave, [ship]);
        Run(25 * Second);
        Assert.DoesNotContain(men, _world.IsAboard);
        Assert.All(men, i => Assert.Equal(OrderKind.None, _world.Order[i]));
    }

    /// <summary>
    /// Found by "ferries" of the match tool: a sixth of all who were called never came in. They lost patience after a minute, while the ship was still
    /// on its way to them or while they climbed down a bank, or stood a hand's breadth too far from its door.
    /// </summary>
    [Theory]
    [InlineData("Amber Estuary", SeaSpeed.Normal, 40, "mule", 5, 265, 407, "oxcart", 133, 383)]        // a long way for the ship
    [InlineData("Coral Isles", SeaSpeed.VerySlow, 14, "riflemen", 4, 341, 761, "drawbridge", 389, 820)] // the last one stood 6 cm too far away
    public void Whoever_is_called_waits_while_the_ship_comes_and_gets_in(string map, SeaSpeed sea, int seed, string kind, int count, int x, int y, string ship, int shipX, int shipY)
    {
        var world = new World((ulong)seed, 200, WorldSettings.WithBases, map: new Map(map, (ulong)seed, MatchMode.Bases, sea));
        int At(int cx, int cy) => cy * world.Map.Width + cx;
        int carrier = world.Add(Types.Find(ship), 0, At(shipX, shipY));
        int[] crew = [.. Enumerable.Range(0, count).Select(n => world.Add(Types.Find(kind), 0, At(x + 2 * n, y)))];
        for (int t = 0; t < Second; t++) world.Step();
        world.Give(new Command(0, OrderKind.Enter, -1, world.IdOf(carrier), [.. crew.Select(world.IdOf)]));
        for (int t = 0; t < 240 * Second && !crew.All(world.IsAboard); t++) world.Step();
        Assert.True(crew.All(world.IsAboard), string.Join("; ", crew.Where(i => !world.IsAboard(i)).Select(world.MindOf)));
    }

    /// <summary>A tank on the flats was called by a helicopter and ran from the sea. It forgot the call, and the helicopter came for nothing.</summary>
    [Theory]
    [InlineData("Salt Coast", SeaSpeed.Normal, 21, 15063, 1, 290, 190, "haversack", 230, 215)]
    [InlineData("Strait of Malacca", SeaSpeed.Normal, 19, 12741, 3, 125, 208, "humpback", 68, 165)]
    public void Who_has_to_run_from_the_sea_goes_on_to_the_transport_when_he_is_safe(string map, SeaSpeed sea, int seed, int tick, int count, int x, int y, string transport, int toX, int toY)
    {
        var world = new World((ulong)seed, 200, WorldSettings.WithBases, map: new Map(map, (ulong)seed, MatchMode.Bases, sea));
        while (world.Tick < tick) world.Step();
        int At(int cx, int cy) => cy * world.Map.Width + cx;
        int carrier = world.Add(Types.Find(transport), 0, At(toX, toY));
        int[] crew = [.. Enumerable.Range(0, count).Select(n => world.Add(Types.Find("halberd"), 0, At(x + 2 * n, y)))];
        for (int t = 0; t < Second; t++) world.Step();
        world.Give(new Command(0, OrderKind.Enter, -1, world.IdOf(carrier), [.. crew.Select(world.IdOf)]));
        bool ran = false;
        for (int t = 0; t < 240 * Second && !crew.All(world.IsAboard); t++) { world.Step(); ran |= crew.Any(i => world.Order[i] == OrderKind.Retreat); }
        Assert.True(ran, "nobody had to run, so this proves nothing");
        Assert.True(crew.All(world.IsAboard), string.Join("; ", crew.Where(i => !world.IsAboard(i)).Select(world.MindOf)));
    }

    /// <summary>A tank was called by a helicopter with a squad inside, and runs from the sea now.</summary>
    private static (World World, int Tank, int Carrier, int Squad) Fleeing()
    {
        var world = new World(21, 200, WorldSettings.WithBases, map: new Map("Salt Coast", 21, MatchMode.Bases, SeaSpeed.Normal));
        while (world.Tick < 14600) world.Step();
        int At(int x, int y) => y * world.Map.Width + x;
        int carrier = world.Add(Types.Find("haversack"), 0, At(230, 215)), squad = world.Add(Types.Find("riflemen"), 0, At(236, 215));
        void Call(int who) => world.Give(new Command(0, OrderKind.Enter, -1, world.IdOf(carrier), [world.IdOf(who)]));
        world.Step();
        Call(squad);
        while (world.Tick < 15063) world.Step();
        Assert.True(world.IsAboard(squad), world.MindOf(squad));
        int tank = world.Add(Types.Find("halberd"), 0, At(290, 190));
        for (int t = 0; t < 5; t++) world.Step();
        Call(tank);
        for (int t = 0; t < 60 * Second && world.Order[tank] != OrderKind.Retreat; t++) world.Step();
        Assert.True(world.WasCalled(tank), world.MindOf(tank));
        return (world, tank, carrier, squad);
    }

    [Fact]
    public void Who_ran_from_the_sea_does_not_stop_the_others_from_getting_out()
    {
        (World world, int tank, int carrier, int squad) = Fleeing();
        world.Give(new Command(0, OrderKind.Leave, -1, -1, [world.IdOf(carrier)]));
        for (int t = 0; t < 120 * Second; t++) world.Step();
        Assert.False(world.IsAboard(squad), world.MindOf(carrier));
        Assert.False(world.IsAboard(tank), world.MindOf(tank));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Who_ran_from_the_sea_and_has_a_newer_order_follows_that(bool locks)
    {
        (World world, int tank, _, _) = Fleeing();
        int home = world.Map.Home(0, Mover.Land);
        if (!locks) world.Give(new Command(0, OrderKind.Move, home, -1, [world.IdOf(tank)], Queue: true));
        for (int t = 0; t < 120 * Second && locks && !world.Map.IsSafe(world.Team[tank], Mover.Land, world.CellOf(tank)); t++) world.Step();
        if (locks) world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(tank)]));
        for (int t = 0; t < 120 * Second; t++) { world.Step(); Assert.False(world.IsAboard(tank) || world.BoardsOf(tank) >= 0, $"{t}: {world.MindOf(tank)}"); }
    }

    /// <summary>What is planned for a ship after a call waits for those who come, but not for ever: a tank on a very long way is left behind.</summary>
    [Fact]
    public void The_plan_of_a_ship_does_not_wait_for_ever_for_somebody_on_his_way()
    {
        int ship = Put("drawbridge", 0, Map.Harbour(0)), start = Map.CellAt(_world.X[ship], _world.Y[ship]);
        int[] squads = Many("riflemen", 1);
        Order(OrderKind.Enter, squads, target: ship);
        int away = Map.Harbour(1), left = -1;
        Order(OrderKind.Move, [ship], away, queue: true);
        for (int t = 0; t < 400 * Second && left < 0; t++)
        {
            Run(1);
            // Something holds him up again and again: he is always on his way.
            if (!_world.IsAboard(squads[0]) && _world.BoardsOf(squads[0]) >= 0) { _world.X[squads[0]] = Map.CentreX(Home(0)); _world.Y[squads[0]] = Map.CentreY(Home(0)); }
            if (_world.Destination(ship) is >= 0 and var goal && Map.Between(goal, away) < 60_000L * 60_000) left = t;
        }
        Assert.InRange(left, 1, 300 * Second);
    }
}
