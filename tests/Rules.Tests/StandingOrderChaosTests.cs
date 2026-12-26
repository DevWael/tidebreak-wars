using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Patrol and Escort where nobody thought of: odd orders, and random ones in the middle of real matches.</summary>
public class StandingOrderChaosTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private static int Type(string id) => Catalogue.Standard.Find(id);
    private static World New() => new(1, 60, WorldSettings.Match, map: new Map());
    private static void Run(World world, int ticks) { for (int t = 0; t < ticks; t++) world.Step(); }
    private static void Patrol(World world, int cell, bool queue, params int[] units) => world.Give(new Command(0, OrderKind.Patrol, cell, -1, [.. units.Select(world.IdOf)], Queue: queue));
    private static void Escort(World world, int friend, bool queue, params int[] units) => world.Give(new Command(0, OrderKind.Escort, -1, world.IdOf(friend), [.. units.Select(world.IdOf)], Queue: queue));

    /// <summary>Whether somebody escorts himself over others. Nobody who follows such a circle ever comes to an end.</summary>
    private static bool HasCircle(World world)
    {
        for (int i = 0; i < world.Count; i++)
        {
            int at = i;
            for (int n = 0; n <= world.Count && at >= 0; n++) at = world.WardOf(at);
            if (at >= 0) return true;
        }
        return false;
    }

    [Fact]
    public void Queued_escorts_make_no_circle()
    {
        World world = New();
        int[] all = [.. Enumerable.Range(0, 3).Select(n => world.Add(Type("halberd"), 0, Home + 6 * n))];
        Escort(world, all[0], false, all[1]);
        Escort(world, all[0], true, all[1]); // the same once more behind it
        Run(world, 2);
        Escort(world, all[1], false, all[0]);
        Run(world, 2);
        Assert.False(HasCircle(world));
        Assert.Equal((all[1], -1), (world.WardOf(all[0]), world.WardOf(all[1]))); // the newest order counts
        Escort(world, all[0], false, all[2]); // here the match stood still for ever
        Run(world, 20);
        Assert.Equal(all[0], world.WardOf(all[2]));
    }

    /// <summary>The last point of the round lies beside the first one, so it is left out. The orders behind the patrol must still have their turn.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void With_a_point_beside_the_start_it_still_goes_round_only_once(bool closed)
    {
        World world = New();
        int unit = world.Add(Type("skiff-lancer"), 0, Home), start = world.CellOf(unit), last = start + 10 - 15 * Grid.Width;
        int[] points = closed ? [start + 24, start + 20 - 20 * Grid.Width, start + 4] : [start + 4, start + 30];
        foreach (int cell in points) Patrol(world, cell, cell != points[0], unit);
        if (closed) world.Give(new Command(0, OrderKind.Patrol, start, -1, [world.IdOf(unit)], CellEnd: start, Queue: true));
        world.Give(new Command(0, OrderKind.Move, last, -1, [world.IdOf(unit)], Queue: true));
        Run(world, 5);
        Assert.True(world.IsOnPatrol(unit));
        Run(world, 1000);
        Assert.Equal(OrderKind.None, world.OrderOf(unit));
        Assert.True(Grid.Between(world.CellOf(unit), last) < 6000L * 6000);
    }

    [Theory]
    [InlineData("halberd", false)]
    [InlineData("halberd", true)]
    [InlineData("riflemen", false)]
    public void Who_is_locked_down_lets_go_and_sets_off(string type, bool queue)
    {
        World world = New();
        int unit = world.Add(Type(type), 0, Home), start = world.X[unit];
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(unit)]));
        Run(world, 100);
        Assert.True(world.Locked[unit]);
        Patrol(world, Home + 40, queue, unit);
        Run(world, 200);
        Assert.False(world.Locked[unit]);
        Assert.True(world.X[unit] > start + 15_000);
    }

    [Fact]
    public void A_patrol_planned_behind_a_lock_waits_until_the_player_lets_go()
    {
        World world = New();
        int unit = world.Add(Type("halberd"), 0, Home), start = world.X[unit] + 12_000;
        world.Give(new Command(0, OrderKind.Move, Home + 12, -1, [world.IdOf(unit)], Queue: true));
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(unit)], Queue: true));
        Patrol(world, Home + 40, true, unit);
        Run(world, 400);
        Assert.True(world.Locked[unit]);
        world.Give(new Command(0, OrderKind.Ability, -1, -1, [world.IdOf(unit)]));
        Run(world, 200);
        Assert.True(world.IsOnPatrol(unit) && world.X[unit] > start + 15_000);
    }

    /// <summary>
    /// Units on patrols of their own meet each other head-on again and again. Two hovercraft could block each other until the
    /// end of the match. Here the sea stands still, so nobody has a reason to wait on the way.
    /// </summary>
    [Theory]
    [InlineData("Wadden Sea", "skiff-lancer")]
    [InlineData("White Sea", "skiff-lancer")]
    [InlineData("Nile Delta", "halberd")]
    public void Nobody_is_jammed_for_long_among_friends_on_patrol(string title, string type)
    {
        var map = new Map(title, 1, MatchMode.Bases, SeaSpeed.LowWater);
        var world = new World(1, 60, WorldSettings.WithBases, map: map);
        var random = new Random(1);
        Mover mover = Catalogue.Standard[Type(type)].Mover;
        int home = map.Home(0, mover);
        int[] units = [.. Enumerable.Range(0, 24).Select(_ => world.Add(Type(type), 0, home))], since = new int[24];
        var place = new (int X, int Y)[24];
        foreach (int unit in units)
            for (int n = 0, points = 1 + random.Next(3); n < points; n++) Patrol(world, Reachable(map, mover, home, random), n > 0, unit);
        for (int t = 0; t < 8000; t++)
        {
            world.Step();
            for (int n = 0; n < units.Length; n++)
            {
                int i = units[n];
                if (!world.IsMoving(i) || Math.Abs(world.X[i] - place[n].X) + Math.Abs(world.Y[i] - place[n].Y) > 2500) (place[n], since[n]) = ((world.X[i], world.Y[i]), t);
                Assert.True(t - since[n] < 60 * Tide.TicksPerSecond, $"unit {i} stands at {world.CellOf(i)} since tick {since[n]}");
            }
        }
    }

    private static int Reachable(Map map, Mover mover, int home, Random random)
    {
        while (true)
        {
            int x = Math.Clamp(home % map.Width + random.Next(-90, 91), 0, map.Wide - 1), y = Math.Clamp(home / map.Width + random.Next(-90, 91), 0, map.High - 1), cell = y * map.Width + x;
            if (map.CanPark(mover, cell) && map.EverOpen(mover, cell) && map.Region(mover, cell) == map.Region(mover, home)) return cell;
        }
    }

    /// <summary>He turns round, and those who escort him come towards him. They must not hold him up: he could stand there until they had another order.</summary>
    [Fact]
    public void Escorts_do_not_block_their_friend()
    {
        var map = new Map("Bay of the Mount", 1, MatchMode.Bases, SeaSpeed.LowWater);
        for (ulong seed = 1; seed < 4; seed++)
        {
            var world = new World(seed, 60, WorldSettings.WithBases, map: map);
            var random = new Random((int)seed);
            int home = map.Home(0, Mover.Land), friend = world.Add(Type("halberd"), 0, home), x = 0, y = 0, since = 0;
            Escort(world, friend, false, [.. Enumerable.Range(0, 10).Select(_ => world.Add(Type("halberd"), 0, home))]);
            for (int t = 0; t < 7000; t++)
            {
                if (t % 700 == 0) world.Give(new Command(0, OrderKind.Move, Reachable(map, Mover.Land, home, random), -1, [world.IdOf(friend)]));
                world.Step();
                if (!world.IsMoving(friend) || Math.Abs(world.X[friend] - x) + Math.Abs(world.Y[friend] - y) > 2500) (x, y, since) = (world.X[friend], world.Y[friend], t);
                Assert.True(t - since < 20 * Tide.TicksPerSecond, $"seed {seed}: he stands at {world.CellOf(friend)} since tick {since}");
            }
        }
    }

    /// <summary>Points off the map, in walls and all on one spot, targets that are gone, and whoever cannot go there.</summary>
    [Fact]
    public void Odd_orders_do_no_harm()
    {
        World world = New();
        int tank = world.Add(Type("halberd"), 0, Home), other = world.Add(Type("halberd"), 0, Home + 8), wall = world.Add(Type("war-hangar"), 0, Home + 30), enemy = world.Add(Type("halberd"), 1, Today.Home(1, Mover.Land));
        foreach (int cell in new[] { -1, int.MinValue, int.MaxValue, Grid.Cells, Grid.Cells + 5 }) { Patrol(world, cell, false, tank); Patrol(world, cell, true, tank); }
        Run(world, 5);
        Assert.Equal(OrderKind.None, world.OrderOf(tank));
        world.Give(new Command(0, OrderKind.Patrol, -5, -1, [world.IdOf(tank)], CellEnd: 7)); // closes a way that does not exist
        world.Give(new Command(0, OrderKind.Patrol, Home, -1, []));
        world.Give(new Command(0, OrderKind.Patrol, Home + 20, -1, [world.IdOf(enemy), 9999, -1, world.IdOf(wall)]));
        world.Give(new Command(0, OrderKind.Escort, -1, -1, [world.IdOf(tank)]));
        world.Give(new Command(0, OrderKind.Escort, -1, int.MaxValue, [world.IdOf(tank)]));
        Run(world, 5);
        for (int i = 0; i < world.Count; i++) Assert.Equal(OrderKind.None, world.OrderOf(i));
        for (int n = 0; n < 50; n++) Patrol(world, world.CellOf(tank), n > 0, tank); // it stands at all of them
        for (int n = 0; n < 50; n++) Patrol(world, world.CellOf(wall), n > 0, other); // inside a building: then beside it
        Run(world, 400);
        Assert.Equal((51, 51), (world.PatrolOf(tank).Points.Length, world.PatrolOf(other).Points.Length));
        Assert.True(Grid.Between(world.CellOf(other), world.CellOf(wall)) < 30_000L * 30_000);
        Patrol(world, Home + 60, false, tank);
        world.Give(new Command(0, OrderKind.Patrol, Home, -1, [world.IdOf(tank)], CellEnd: Home, Queue: true)); // two points are no circle
        Run(world, 5);
        Assert.False(world.PatrolOf(tank).Circle);
        Escort(world, tank, false, other);
        world.Remove(tank); // gone before the order comes: then the old one goes on
        Run(world, 20);
        Assert.Equal(OrderKind.Patrol, world.OrderOf(other));
    }

    [Fact]
    public void Five_in_a_row_follow_each_other_and_forty_find_room_around_one()
    {
        World world = New();
        int[] row = [.. Enumerable.Range(0, 5).Select(n => world.Add(Type("skiff-lancer"), 0, Home + 6 * n))], crowd = [.. Enumerable.Range(0, 40).Select(_ => world.Add(Type("skiff-lancer"), 0, Home - 20))];
        for (int n = 1; n < 5; n++) Escort(world, row[n - 1], false, row[n]);
        Escort(world, row[0], false, crowd);
        Escort(world, row[4], true, row[0]); // behind nothing, so at once: this closes the row, and somebody has to stop
        world.Give(new Command(0, OrderKind.Move, Home + 45, -1, [world.IdOf(row[0])]));
        int searches = 0;
        for (int t = 0; t < 1600; t++) { world.Step(); searches += world.Searches; }
        Assert.False(HasCircle(world));
        Assert.All(crowd, i => Assert.True(Grid.Between(world.CellOf(i), world.CellOf(row[0])) < 60_000L * 60_000));
        Assert.All(crowd, i => Assert.Equal(row[0], world.WardOf(i)));
        Assert.True(searches < 1600 * 4, $"{searches} path searches");
    }

    /// <summary>The same with an enemy in one place and in another one, both out of sight: everybody does the same.</summary>
    [Fact]
    public void Nobody_reacts_to_an_enemy_out_of_sight()
    {
        List<string> Play(int hidden)
        {
            World world = New();
            int[] all = [.. new[] { "halberd", "skiff-lancer", "gull", "engineers", "lightkeeper" }.Select(id => world.Add(Type(id), 0, Home))];
            int friend = world.Add(Type("halberd"), 0, Home), guard = world.Add(Type("skiff-lancer"), 0, Home);
            int enemy = world.Add(Type("gun-truck"), 1, hidden);
            world.Stances[enemy] = Stance.HoldFire;
            world.OpenEyes(mapKnown: true);
            Patrol(world, Home + 30, false, all);
            Patrol(world, Home + 20 - 18 * Grid.Width, true, all);
            Escort(world, friend, false, guard);
            world.Give(new Command(0, OrderKind.Move, Home + 25, -1, [world.IdOf(friend)]));
            var track = new List<string>();
            for (int t = 0; t < 1500; t++)
            {
                world.Step();
                Assert.False(world.Views[0].CanSee(enemy));
                track.Add(string.Join(" ", all.Append(friend).Append(guard).Select(i => $"{world.X[i]},{world.Y[i]},{world.Order[i]}")));
            }
            return track;
        }
        int far = Today.Home(1, Mover.Land);
        Assert.Equal(Play(far), Play(far - 25));
    }

    /// <summary>
    /// Real matches between two computers, and each side has a friend who gives random orders to units of every kind. No order may
    /// throw, go on for ever or lose somebody to the sea on patrol, and the match can be played again from its orders.
    /// </summary>
    [Theory]
    [InlineData("Wadden Sea", SeaSpeed.Normal, 1)]
    [InlineData("Strait of Malacca", SeaSpeed.Slow, 2)]
    [InlineData("White Sea", SeaSpeed.HighWater, 3)]
    public void Random_orders_in_real_matches(string title, SeaSpeed sea, int seed)
    {
        const int Ticks = 3600;
        var setup = new MatchSetup((ulong)seed, [new(0, BotLevel.Medium), new(1, BotLevel.Medium, Army: Union.Soviet), new(0, Army: Union.Soviet), new(1)], StartMoney: 15_000, Map: title, Mode: MatchMode.Bases, Sea: sea);
        Match match = Start(setup, false);
        World world = match.World;
        world.KeepEvents = true;
        var random = new Random(seed);
        var told = new OrderKind[world.X.Length];
        int most = 0;
        for (int t = 0; t < Ticks; t++)
        {
            if (t % 20 == 0) for (byte player = 2; player < 4; player++) Order(player);
            for (int i = 0; i < world.Count; i++) told[i] = world.OrderOf(i);
            match.Step();
            most = Math.Max(most, world.Waiting);
            foreach (Event e in world.Events) Assert.False(e.Kind == EventKind.Drowned && told[e.Unit] is (OrderKind.Patrol or OrderKind.Escort), $"unit {e.Unit} drowned in tick {t}");
            world.Events.Clear();
            if (t % 100 == 0) Assert.False(HasCircle(world));
        }
        Assert.True(most < 120, $"{most} wait for a way");
        Match again = Start(setup, true);
        int next = 0;
        while (again.World.Tick < Ticks)
        {
            for (; next < match.Log.Count && match.Log[next].Tick == again.World.Tick; next++) again.Give(match.Log[next].Command);
            again.Step();
        }
        Assert.Equal(match.Fingerprint(), again.Fingerprint());

        static Match Start(MatchSetup setup, bool replay)
        {
            var match = new Match(setup, replay);
            for (byte player = 2; player < 4; player++)
                foreach (UnitType type in match.World.Types.All.Where(t => !t.IsBuilding)) match.World.Add(type.Index, player, match.World.Map.Home(player & 1, type.Mover));
            return match;
        }

        void Order(byte player)
        {
            int[] mine = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && world.Kind[i] != Mover.Fixed)];
            if (mine.Length == 0) return;
            int[] units = [.. Enumerable.Range(0, 1 + random.Next(5)).Select(_ => mine[random.Next(mine.Length)]).Distinct()], ids = [.. units.Select(world.IdOf)];
            int here = world.CellOf(units[0]), wide = world.Map.Width, dice = random.Next(100);
            bool queue = random.Next(3) == 0;
            int Cell() => Math.Clamp(here / wide + random.Next(-60, 61), 0, world.Map.High - 1) * wide + Math.Clamp(here % wide + random.Next(-60, 61), 0, world.Map.Wide - 1);
            if (dice < 40)
            {
                for (int n = 0, points = 1 + random.Next(4); n < points; n++) match.Give(new Command(player, OrderKind.Patrol, Cell(), -1, ids, Queue: queue || n > 0));
                if (random.Next(3) == 0) match.Give(new Command(player, OrderKind.Patrol, here, -1, ids, CellEnd: here, Queue: true));
            }
            else if (dice < 75)
            {
                int[] friends = [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Team[i] == (player & 1))];
                match.Give(new Command(player, OrderKind.Escort, -1, world.IdOf(random.Next(2) == 0 ? friends[random.Next(friends.Length)] : mine[random.Next(mine.Length)]), ids, Queue: queue));
            }
            else if (dice < 80) match.Give(new Command(player, OrderKind.None, -1, -1, ids));
            else if (dice < 87) match.Give(new Command(player, OrderKind.Ability, -1, -1, ids, Queue: queue));
            else if (dice < 93) match.Give(new Command(player, OrderKind.SetStance, random.Next(4), -1, ids));
            else match.Give(new Command(player, OrderKind.Move, Cell(), -1, ids, Queue: queue));
        }
    }
}
