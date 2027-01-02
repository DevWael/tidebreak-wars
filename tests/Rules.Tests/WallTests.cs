using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Walls and gates: how a line is laid, who gets through and how, and that nobody is ever shut in.</summary>
public class WallTests
{
    private readonly Match _match = new(new MatchSetup(4, [new PlayerSetup(0, null), new PlayerSetup(0, null), new PlayerSetup(1, null), new PlayerSetup(1, null)], Map: Map.PracticeEight, Mode: MatchMode.Bases, MapKnown: true));
    private World World => _match.World;
    private Map Land => World.Map;
    private void Run(double seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _match.Step(); each?.Invoke(); } }
    private int Hall(int player) => Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == player && World.TypeOf(i).Role == Role.Command);
    private int At(int cell, int x, int y) => cell + y * Land.Width + x;
    private void Order(OrderKind kind, int cell, int end = -1, int player = 0) => _match.Give(new Command((byte)player, kind, cell, -1, [], CellEnd: end));
    private IEnumerable<Wall> Standing => World.Walls.Where(w => !w.Gone);

    /// <summary>A place in the circle of the main building of a player with so much free ground around it, in cells.</summary>
    private int Field(int player, int around)
    {
        int hall = World.CellOf(Hall(player));
        return Enumerable.Range(0, Land.Cells).Where(c => Land.Has(c) && c % 2 == 0 && c / Land.Width % 2 == 0 && Land.Between(c, hall) < 75_000L * 75_000).OrderBy(c => Land.Between(c, hall)).ThenBy(c => c)
            .First(c => Enumerable.Range(-around, 2 * around + 1).All(x => Enumerable.Range(-around, 2 * around + 1).All(y => World.Views[World.SideOf(player)].Sees(At(c, x, y)) && Land.CanPark(Mover.Land, At(c, x, y)) && Land.NeverCloses(Mover.Land, At(c, x, y))
                && (Math.Abs(x) < around - 3 && Math.Abs(y) < around - 3 || true))) && _match.PlanWall(player, At(c, -8, -8), At(c, 8, -8)).Metres == 36 && _match.PlanWall(player, At(c, -8, 8), At(c, 8, 8)).Metres == 36 && _match.PlanWall(player, At(c, -8, -8), At(c, -8, 8)).Metres == 36 && _match.PlanWall(player, At(c, 8, -8), At(c, 8, 8)).Metres == 36);
    }

    public WallTests()
    {
        Run(0.5);
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.TypeOf(i).Damage > 0) World.Remove(i); // nobody shoots at the visitors
        Run(0.1);
    }

    [Theory]
    [InlineData(20, 0, 11, 0)]
    [InlineData(20, 3, 11, 0)]          // one piece aside: a hand is not steady
    [InlineData(20, 10, 16, 1)]
    [InlineData(-8, 14, 12, 1)]
    [InlineData(0, 0, 1, 0)]
    [InlineData(400, 0, Wall.Longest, 0)]
    public void A_line_is_whole_and_has_at_most_one_corner(int x, int y, int pieces, int corners)
    {
        int from = 200 * 1024 + 300;
        List<int> line = Wall.Between(1024, from, from + y * 1024 + x);
        Assert.Equal(pieces, line.Count);
        Assert.Equal(line.Count, line.Distinct().Count());
        int[] ways = [.. line.Zip(line.Skip(1), (a, b) => b - a)];
        Assert.All(ways, way => Assert.Contains(way, new[] { 2, -2, 2048, -2048 }));
        Assert.Equal(corners, ways.Zip(ways.Skip(1), (a, b) => a == b ? 0 : 1).Sum());
    }

    [Fact]
    public void A_line_is_paid_comes_up_and_is_sold_as_a_whole()
    {
        int at = Field(0, 12), money = _match.Players[0].Money;
        WallPlan plan = _match.PlanWall(0, At(at, -8, -8), At(at, 8, -8));
        Assert.Equal((Site.Fine, 9 * Wall.Price, 36), (plan.Problem, plan.Price, plan.Metres));
        Assert.DoesNotContain(plan.Pieces, p => p.Gate);
        Order(OrderKind.Wall, At(at, -8, -8), At(at, 8, -8));
        Run(0.1);
        Assert.Equal(9, Standing.Count());
        Assert.InRange(_match.Players[0].Money, money - plan.Price, money - plan.Price + 5);
        Assert.True(Standing.All(w => w.Health < Wall.Full * 30));
        Run(5);
        Assert.True(Standing.All(w => w.Health == Wall.Full * 100 && w.Rises == 0));
        int before = _match.Players[0].Money;
        Order(OrderKind.SellWall, At(at, 1, -7), player: 1);            // an ally may not
        Run(0.1);
        Assert.Equal(9, Standing.Count());
        Order(OrderKind.SellWall, At(at, 1, -7));
        Run(0.1);
        Assert.Empty(Standing);
        Assert.InRange(_match.Players[0].Money - before, plan.Price / 2 - 9, plan.Price / 2 + 8);
        Assert.False(Land.IsWalled(1, At(at, 0, -8)));
    }

    /// <summary>Four lines around a place. The one that closes the ring gets a gate by itself.</summary>
    private void Ring(int player, int at)
    {
        (int X, int Y)[] corners = [(-8, -8), (8, -8), (8, 8), (-8, 8), (-8, -8)];
        for (int n = 0; n < 4; n++) { Order(OrderKind.Wall, At(at, corners[n].X, corners[n].Y), At(at, corners[n + 1].X, corners[n + 1].Y), player); Run(0.1); }
    }

    [Fact]
    public void Who_closes_a_ring_gets_a_gate_and_only_friends_go_through_it()
    {
        int at = Field(0, 12);
        Ring(0, at);
        Assert.Equal(32, Standing.Count());
        Assert.Equal(Wall.GateWide, Standing.Count(w => w.Gate));
        int gate = Standing.First(w => w.Gate).Cell;
        Assert.False(Land.IsWalled(0, gate));
        Assert.True(Land.IsWalled(1, gate));
        // A tank of the player and one of his ally drive in and out, and never through the wall.
        foreach (int player in (int[])[0, 1])
        {
            int tank = World.Add(_match.Own(player, Role.Tank), (byte)player, At(at, 0, -14));
            _match.Give(new Command((byte)player, OrderKind.Move, at, -1, [World.IdOf(tank)]));
            Run(25, () => Assert.False(Land.IsWalled(0, World.CellOf(tank))));
            Assert.True(Inside(at, tank), $"player {player}");
            _match.Give(new Command((byte)player, OrderKind.Move, At(at, 0, -16), -1, [World.IdOf(tank)]));
            Run(25, () => Assert.False(Land.IsWalled(0, World.CellOf(tank))));
            Assert.False(Inside(at, tank));
        }
        // The gate cannot be closed for ever: turning it into a wall would shut the ground in.
        Order(OrderKind.Gate, gate);
        Run(0.1);
        Assert.Equal(Wall.GateWide, Standing.Count(w => w.Gate));
    }

    private string Say(int at, int i) => $"alive {World.Alive[i]} health {World.Health[i]} at {World.CellOf(i) % Land.Width - at % Land.Width} {World.CellOf(i) / Land.Width - at / Land.Width} order {World.Order[i]} moving {World.IsMoving(i)} aim {World.Aim[i]} wall {World.BreaksAt(i)} standing {Standing.Count()}";

    private bool Inside(int at, int unit) => World.CellOf(unit) is var c && Math.Abs(c % Land.Width - at % Land.Width) < 8 && Math.Abs(c / Land.Width - at / Land.Width) < 8;

    [Fact]
    public void An_enemy_breaks_through_and_harms_no_friend_beside_the_wall()
    {
        int at = Field(0, 12);
        Ring(0, at);
        Run(5);
        int[] tanks = [.. Enumerable.Range(0, 3).Select(n => World.Add(_match.Own(2, Role.Tank), 2, At(at, n * 4 - 4, 16)))];
        _match.Give(new Command(2, OrderKind.Move, at, -1, [.. tanks.Select(World.IdOf)]));
        int first = -1;
        Run(60, () => { if (first < 0 && Standing.Count() < 32) first = World.Tick; });
        Assert.True(first > 0);
        Assert.All(tanks, t => Assert.True(Inside(at, t), Say(at, t)));
        Assert.All(tanks, t => Assert.Equal(World.TypeOf(t).Health * 100, World.Health[t]));
        Assert.InRange(32 - Standing.Count(), 1, 4);
    }

    [Fact]
    public void An_enemy_goes_round_a_short_wall()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -4, 0), At(at, 4, 0));
        Run(5);
        int tank = World.Add(_match.Own(2, Role.Tank), 2, At(at, 0, 12));
        _match.Give(new Command(2, OrderKind.Move, At(at, 0, -12), -1, [World.IdOf(tank)]));
        Run(20);
        Assert.Equal(5, Standing.Count());
        Assert.True(World.CellOf(tank) / Land.Width < at / Land.Width, Say(at, tank));
        Assert.All(Standing, w => Assert.Equal(Wall.Full * 100, w.Health));
    }

    /// <summary>A gold truck had its place under a wall of its own side: nobody gets there, so it looked over the whole map again and again.</summary>
    [Fact]
    public void Who_goes_to_a_place_on_which_his_side_builds_a_wall_stops_beside_it()
    {
        int at = Field(0, 12), tank = World.Add(_match.Own(0, Role.Tank), 0, At(at, 0, 12));
        _match.Give(new Command(0, OrderKind.Move, at, -1, [World.IdOf(tank)]));
        Run(0.5);
        Assert.True(World.IsMoving(tank));
        World.RaiseWall(at, 0, World.NextLine(), false, 0);
        int most = 0;
        Run(20, () => most = Math.Max(most, World.CellsSearched));
        Assert.False(World.IsMoving(tank));
        Assert.False(Land.IsWalled(0, World.CellOf(tank)));
        Assert.True(Land.Between(World.CellOf(tank), at) < 10_000L * 10_000, Say(at, tank));
        Assert.True(most < 2000, $"{most} cells in one tick");
    }

    [Fact]
    public void Who_has_no_weapon_gives_up_before_an_enemy_wall()
    {
        int at = Field(0, 12);
        Ring(0, at);
        int truck = World.Add(_match.Own(2, Role.BaseVehicle), 2, At(at, 0, 16));
        _match.Give(new Command(2, OrderKind.Move, at, -1, [World.IdOf(truck)]));
        Run(60);
        Assert.Equal((OrderKind.None, false), (World.Order[truck], World.IsMoving(truck)));
        Assert.Equal(32, Standing.Count());
    }

    [Fact]
    public void Enemies_beside_the_target_of_a_shell_and_not_friends_are_hurt_and_the_fallen_wall_frees_the_ground()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -8, 0), At(at, 8, 0));
        Run(5);
        int corner = Land.WallAt(at), friend = World.Add(_match.Own(2, Role.Tank), 2, At(at, 0, 3)), gun = World.Add(_match.Own(2, Role.Tank), 2, At(at, 0, 14));
        _match.Give(new Command(2, OrderKind.ForceFire, at, -1, [World.IdOf(gun)]));
        Run(50);
        Assert.True(World.Walls[corner].Gone);
        Assert.Equal(World.TypeOf(friend).Health * 100, World.Health[friend]);
        Assert.True(Land.CanPark(Mover.Land, at));
    }

    /// <summary>Whoever is inside of an enemy ring gets out again, whatever he is and whatever he was told.</summary>
    [Theory]
    [InlineData("halberd", OrderKind.Move, false)]
    [InlineData("halberd", OrderKind.Reverse, true)]
    [InlineData("halberd", OrderKind.ForceFire, false)]
    [InlineData("thunderhead", OrderKind.Move, false)]
    [InlineData("gun-truck", OrderKind.Move, false)]
    public void Nobody_is_held_by_an_enemy_ring(string type, OrderKind kind, bool holdsFire)
    {
        int at = Field(0, 12), unit = World.Add(World.Types.Find(type), 2, at), far = Land.Front(World.StartOf(2));
        Ring(0, at);
        Assert.True(Inside(at, unit), Say(at, unit));
        if (holdsFire) World.Give(new Command(2, OrderKind.SetStance, (int)Stance.HoldFire, -1, [World.IdOf(unit)]));
        _match.Give(new Command(2, kind, far, -1, [World.IdOf(unit)]));
        Run(80);
        Assert.False(Inside(at, unit), Say(at, unit));
    }

    [Fact]
    public void A_new_order_in_front_of_a_wall_is_obeyed_at_once()
    {
        int at = Field(0, 12), tank = World.Add(_match.Own(2, Role.Tank), 2, at);
        Ring(0, at);
        _match.Give(new Command(2, OrderKind.Move, At(at, 0, 40), -1, [World.IdOf(tank)]));
        for (int t = 0; t < 400 && World.BreaksAt(tank) < 0; t++) _match.Step();
        Assert.True(World.BreaksAt(tank) >= 0);
        _match.Give(new Command(2, OrderKind.ForceFire, At(at, 0, 5), -1, [World.IdOf(tank)]));
        int shots = 0;
        World.KeepEvents = true;
        Run(8, () => { shots += World.Events.Count(e => e.Kind == EventKind.GroundShot && e.Unit == tank && Math.Abs(e.Y - Land.CentreY(At(at, 0, 5))) < 1000); World.Events.Clear(); });
        Assert.True(shots > 0, Say(at, tank));
    }

    [Theory]
    [InlineData(WeatherKind.Clear)]
    [InlineData(WeatherKind.Rain)]
    public void The_weather_weakens_a_laser_against_a_wall_as_against_all_else(WeatherKind kind)
    {
        if (kind != WeatherKind.Clear) World.Sky = new WeatherClock(new Spell(kind, World.Tick, 100_000));
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -8, 0), At(at, 8, 0));
        Run(5);
        int piece = Land.WallAt(at), full = World.Walls[piece].Health, tank = World.Add(World.Types.Find("halberd"), 2, At(at, 0, 9));
        _match.Give(new Command(2, OrderKind.ForceFire, at, -1, [World.IdOf(tank)]));
        Run(20, () => { if (World.Alive[tank] && World.Walls[piece].Health < full) World.Remove(tank); });
        Assert.Equal(World.Types.Harm(World.TypeOf(tank).Guns[0], World.Types.All.First(t => t.Role == Role.Command).Index) * Toll.Of(kind).Lasers / 100, full - World.Walls[piece].Health);
    }

    [Fact]
    public void Nobody_repairs_under_fire_and_a_repair_gives_what_was_paid_for()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -8, 0), At(at, 8, 0));
        Run(5);
        int piece = Land.WallAt(at);
        World.HurtWall(piece, Wall.Full * 10);
        Assert.Equal(-1, _match.LineOf(piece).Mends);
        Order(OrderKind.MendWall, at);
        Run(3);
        Assert.Equal(Wall.Full * 90, World.Walls[piece].Health);
        Run(3);
        Order(OrderKind.MendWall, at);
        Run(0.2);
        World.HurtWall(piece, Wall.Full * 50);
        Run(5);
        Assert.InRange(World.Walls[piece].Health, Wall.Full * 49, Wall.Full * 50);
    }

    [Fact]
    public void A_gate_brings_half_of_its_price_and_a_shell_hits_only_where_it_lands()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -8, 0), At(at, 8, 0));
        Order(OrderKind.Gate, at);
        Run(5);
        Assert.InRange(_match.LineOf(Land.WallAt(at)).Sells, (9 * Wall.Price + Wall.GatePrice) / 2 - 9, (9 * Wall.Price + Wall.GatePrice) / 2);
        // The number of a piece that was sold goes to a new one while the shell for the old one flies.
        Order(OrderKind.SellWall, at);
        Order(OrderKind.Wall, At(at, 0, -8), At(at, 6, -8));
        Run(5);
        World.Shots.Add(new Shot(World.TypeOf(World.Add(_match.Own(2, Role.Tank), 2, At(at, 0, 20))).Guns[0].Index, 0, 1, 100, -1, -2, 0, 0, Land.CentreX(at), Land.CentreY(at), World.Tick, World.Tick, true));
        Run(0.2);
        Assert.All(Standing, w => Assert.Equal(Wall.Full * 100, w.Health));
    }

    [Theory]
    [InlineData("Great Delta")]
    [InlineData("Northern Fjords")]
    [InlineData("Coral Isles")]
    [InlineData("Amber Estuary")]
    [InlineData("Ember Island")]
    [InlineData("Sunken Harbour", 4)]
    [InlineData("Crane Harbour", 4)]
    public void Looking_at_a_line_costs_little(string name, int players = 8)
    {
        var match = new Match(new MatchSetup(4, [.. Enumerable.Range(0, players).Select(n => new PlayerSetup((byte)n, null))], Map: name, Mode: MatchMode.Bases, MapKnown: true));
        match.Step();
        var dice = new Random64(3);
        Map map = match.World.Map;
        long most = 0;
        for (int n = 0; n < 160; n++)
        {
            int hall = map.Front(match.World.StartOf(n % players)), from = hall + (dice.Next(80) - 40) * map.Width + dice.Next(80) - 40, to = from + (dice.Next(60) - 30) * map.Width + dice.Next(60) - 30;
            if (!map.InGrid(from) || !map.InGrid(to)) continue;
            int before = map.WallSpread;
            match.PlanWall(n % players, from, to);
            most = Math.Max(most, map.WallSpread - before);
        }
        Assert.InRange(most, 1, 250_000);
    }

    [Fact]
    public void Soldiers_climb_slowly_and_leave_it_whole()
    {
        int at = Field(0, 12);
        Ring(0, at);
        Run(5);
        int squad = World.Add(_match.Own(2, Role.Rifles), 2, At(at, 0, 14)), up = 0;
        World.Give(new Command(2, OrderKind.SetStance, (int)Stance.HoldFire, -1, [World.IdOf(squad)]));
        _match.Give(new Command(2, OrderKind.Move, at, -1, [World.IdOf(squad)]));
        Run(40, () => { if (World.IsOnWall(squad)) up++; });
        Assert.True(Inside(at, squad), Say(at, squad));
        Assert.InRange(up, 3 * Tide.TicksPerSecond, 15 * Tide.TicksPerSecond);
        Assert.Equal(32, Standing.Count());
    }

    [Fact]
    public void An_order_to_break_a_wall_ends_when_it_is_broken()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -4, 0), At(at, 4, 0));
        Run(5);
        int gun = World.Add(World.Types.Find("thunderhead"), 2, At(at, 0, 14));
        _match.Give(new Command(2, OrderKind.ForceFire, at, -1, [World.IdOf(gun)]));
        Run(60);
        Assert.False(Land.IsWalled(0 + 1, at));
        Assert.Equal(OrderKind.None, World.Order[gun]);
        Assert.InRange(Standing.Count(), 2, 4);
    }

    [Fact]
    public void A_wall_becomes_a_gate_and_a_wall_again_and_is_repaired()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -8, 0), At(at, 8, 0));
        Run(5);
        int money = _match.Players[0].Money;
        Order(OrderKind.Gate, at);
        Run(0.1);
        Assert.Equal(Wall.GateWide, Standing.Count(w => w.Gate));
        Assert.InRange(_match.Players[0].Money, money - Wall.GatePrice, money - Wall.GatePrice + 5);
        Order(OrderKind.Gate, at);
        Run(0.1);
        Assert.DoesNotContain(Standing, w => w.Gate);
        World.HurtWall(Land.WallAt(at), Wall.Full * 60);
        Run(5.5);
        Assert.InRange(_match.LineOf(Land.WallAt(at)).Mends, 7, 9);
        Order(OrderKind.MendWall, At(at, 8, 0));
        Run(4);
        Assert.Equal(Wall.Full * 100, World.Walls[Land.WallAt(at)].Health);
    }

    [Fact]
    public void Nothing_is_built_where_it_may_not_stand()
    {
        int at = Field(0, 12), enemy = World.CellOf(Hall(2)), hall = World.CellOf(Hall(0));
        Assert.NotEqual(Site.Fine, _match.PlanWall(0, enemy, At(enemy, 20, 0)).Problem);
        Assert.Equal(Site.Fine, _match.PlanWall(1, At(at, -8, 0), At(at, 8, 0)).Problem);      // around the base of an ally
        WallPlan through = _match.PlanWall(0, At(hall, -30, 0), At(hall, 30, 0));             // it leaves out the building and its doors
        Assert.All(through.Pieces.Where(p => p.Site == Site.Fine), p => Assert.True(Math.Abs(p.Cell % Land.Width - hall % Land.Width) >= 9));
        _match.Players[0].Money = 110;
        WallPlan poor = _match.PlanWall(0, At(at, -8, 0), At(at, 8, 0));
        Assert.Equal((4, 100), (poor.Pieces.Count(p => p.Site == Site.Fine), poor.Price));
        _match.Players[0].Money = 10;
        Assert.Equal(Site.NoMoney, _match.PlanWall(0, At(at, -8, 0), At(at, 8, 0)).Problem);
        Assert.Equal(Site.Uneven, _match.PlanWall(0, -5, 10_000_000).Problem);
    }

    [Fact]
    public void A_side_only_knows_what_it_has_seen()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -4, 0), At(at, 4, 0));
        Run(1);
        Wall wall = World.Walls[0];
        Assert.True(wall.IsKnownTo(0));
        Assert.False(wall.IsKnownTo(1));
        int spy = World.Add(_match.Own(2, Role.Scout), 2, At(at, 0, 6));
        Run(1);
        Assert.True(wall.IsKnownTo(1));
        World.Remove(spy);
        Run(2);
        Order(OrderKind.SellWall, at);
        Run(2);
        Assert.True(wall.Gone && wall.IsKnownTo(1) && !wall.IsKnownTo(0)); // he believes in it until he looks again
        World.Add(_match.Own(2, Role.Scout), 2, At(at, 0, 6));
        Run(1);
        Assert.False(wall.IsKnownTo(1));
    }

    [Fact]
    public void Chance_lines_never_shut_anybody_in()
    {
        // Walls everywhere around the base, as somebody would draw them who does not think. Every tank still gets out, and the same after loading.
        var dice = new Random64(7);
        int hall = World.CellOf(Hall(0)), front = Land.Front(World.StartOf(0));
        _match.Players[0].Money = 100_000;
        for (int n = 0; n < 60; n++)
        {
            int from = At(hall, dice.Next(90) - 45, dice.Next(90) - 45), to = At(from, dice.Next(50) - 25, dice.Next(50) - 25);
            if (Land.InGrid(from) && Land.InGrid(to)) Order(OrderKind.Wall, from, to);
            Run(0.1);
        }
        Assert.True(Standing.Count() > 100);
        var finder = new PathFinder(Land) { Margin = 100 };
        int away = Land.Front(World.StartOf(1)), tried = 0;
        for (int n = 0; n < 4000 && tried < 60; n++)
        {
            int from = At(hall, dice.Next(100) - 50, dice.Next(100) - 50);
            if (!Land.InGrid(from) || !Land.CanPark(Mover.Land, from) || !Land.NeverCloses(Mover.Land, from) || Land.Region(Mover.Land, from) != Land.Region(Mover.Land, away)) continue;
            int room = Room(from);
            if (room < 20) continue;    // a nook that no tank is in
            tried++;
            Assert.True(finder.Find(0, Tread.Tracks, 150, from, away, World.Tick, []), Picture(from));
        }
        Assert.Equal(60, tried);
    }

    private string Picture(int at) => string.Join("\n", Enumerable.Range(-45, 90).Select(y => string.Concat(Enumerable.Range(-60, 120).Select(x => At(at, x, y) is var c && x == 0 && y == 0 ? 'X' : !Land.InGrid(c) ? '?' : Land.WallAt(c) >= 0 ? World.Walls[Land.WallAt(c)].Gate ? '=' : '#' : Land.IsBlocked(c) ? 'B' : !Land.EverOpen(Mover.Land, c) ? '~' : !Land.NeverCloses(Mover.Land, c) ? ',' : Land.StepsFrom(Mover.Land, c) != 255 ? '^' : '.'))));

    private int Room(int from)
    {
        var seen = new HashSet<int> { from };
        var queue = new Queue<int>([from]);
        while (queue.TryDequeue(out int at) && seen.Count < 100)
            foreach (int next in (int[])[at - 1, at + 1, at - Land.Width, at + Land.Width]) if (Land.InGrid(next) && !Land.IsWalled(0, next) && Land.CanStep(Mover.Land, at, next) && seen.Add(next)) queue.Enqueue(next);
        return seen.Count;
    }

    [Fact]
    public void It_goes_on_in_the_same_way_after_loading()
    {
        MatchSetup setup = new(9, [new PlayerSetup(0, BotLevel.Medium), new PlayerSetup(1, BotLevel.Medium)], Map: Map.PracticeBases, Mode: MatchMode.Bases, MapKnown: true);
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        for (int t = 0; t < 20; t++) match.Step();
        int hall = Enumerable.Range(0, match.World.Count).First(i => match.World.Player[i] == 0 && match.World.TypeOf(i).Role == Role.Command), cell = match.World.CellOf(hall);
        for (int n = 0; n < 8; n++) match.Give(new Command(0, OrderKind.Wall, cell + (n - 4) * 6 * match.World.Map.Width - 30, -1, [], CellEnd: cell + (n - 4) * 6 * match.World.Map.Width + 30));
        for (int t = 0; t < 30; t++) match.Step();
        Assert.NotEmpty(match.World.Walls);
        MatchState loaded = MatchState.Load(state.Save());
        Assert.Null(MatchState.Difference(match, loaded.Match));
        for (int t = 0; t < 1200; t++) { match.Step(); loaded.Match.Step(); }
        Assert.Equal(match.Fingerprint(), loaded.Match.Fingerprint());
    }

    /// <summary>
    /// Found by the hunt: match 452 of kind=giants. A truck was pushed into the wall of its own side. The free cell beside it was so near that it called itself there
    /// without a move, again and again.
    /// </summary>
    [Fact]
    public void Who_was_pushed_into_an_own_wall_comes_out_of_it()
    {
        int at = Field(0, 12);
        Order(OrderKind.Wall, At(at, -8, -8), At(at, 8, -8));
        Run(6);
        // Wherever in the piece it stands: also less than 1.5 m from a cell beside the wall.
        foreach ((int x, int y) in (ReadOnlySpan<(int, int)>)[(0, 0), (0, 700), (0, 1800), (0, -900), (500, 2900)])
        {
            int tank = World.Add(World.Types.Find("halberd"), 0, at);
            (World.X[tank], World.Y[tank]) = (Land.CentreX(At(at, 0, -8)) + x, Land.CentreY(At(at, 0, -8)) + y);
            Assert.True(Land.IsWalled(World.Team[tank], World.CellOf(tank)));
            Run(12);
            Assert.False(Land.IsWalled(World.Team[tank], World.CellOf(tank)), $"{x}, {y}: still in the wall");
            World.Remove(tank);
        }
    }
}
