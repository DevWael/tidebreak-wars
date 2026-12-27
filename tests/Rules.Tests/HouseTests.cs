using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Soldiers in buildings: in and out, what it is good for, and the three ways to clear a house.</summary>
public class HouseTests
{
    private readonly World _world = new(1, 60, WorldSettings.Match, map: new Map("Nile Delta"));
    private Map Land => _world.Map;
    private void Run(double seconds) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) _world.Step(); }
    private bool RunUntil(Func<bool> done, double seconds) { for (int t = 0; t < seconds * Tide.TicksPerSecond && !done(); t++) _world.Step(); return done(); }

    /// <summary>A house with open ground around it, for four squads.</summary>
    private House Villa => Land.Houses.First(h => !h.IsWall && h.Room == 4 && h.Doors.All(d => Land.NeverCloses(Mover.Land, d)) && new[] { 20, 24, 30, 36, 40 }.All(m => Free(h, m) >= 0));
    /// <summary>A place 20 m or more away, from where one sees and walks to it.</summary>
    private int Free(House h, int metres = 24) => Enumerable.Range(0, 6).Select(n => At(h, metres - 2 * n)).Where(c => c >= 0).DefaultIfEmpty(-1).First();
    private int At(House h, int metres) => Enumerable.Range(0, 16).Select(n => Land.CellAt(h.X + (int)(metres * 1000 * Math.Cos(n * Math.PI / 8)), h.Y + (int)(metres * 1000 * Math.Sin(n * Math.PI / 8))))
        .Where(c => Land.HouseAt(c) < 0 && Land.CanPark(Mover.Land, c) && Land.NeverCloses(Mover.Land, c) && Clear(c, h)).DefaultIfEmpty(-1).First();
    private bool Clear(int from, House to)
    {
        for (int n = 0; n < 40; n++) { int cell = Land.CellAt(Land.CentreX(from) + (to.X - Land.CentreX(from)) * n / 40, Land.CentreY(from) + (to.Y - Land.CentreY(from)) * n / 40); if (Land.HouseAt(cell) == to.Index) return true; if (Land.HouseAt(cell) >= 0 || Land.KindAt(cell).Tall > 0) return false; }
        return true;
    }
    private int Put(string type, byte player, int cell, Stance stance = Stance.Guard) { int i = _world.Add(_world.Types.Find(type), player, cell); _world.Stances[i] = stance; return i; }
    private void Order(OrderKind kind, int cell, params int[] units) => _world.Give(new Command(_world.Player[units[0]], kind, cell, -1, [.. units.Select(_world.IdOf)]));
    private int[] Inside(House h, int side) => [.. Enumerable.Range(0, _world.Count).Where(i => _world.Alive[i] && _world.HouseOf(i) == h.Index && _world.Team[i] == side)];
    private int[] Fill(House h, byte player, int squads, string type = "riflemen")
    {
        int[] men = [.. Enumerable.Range(0, squads).Select(_ => Put(type, player, h.Doors[0]))];
        Order(OrderKind.Enter, h.Cells[0], men);
        Assert.True(RunUntil(() => Inside(h, _world.SideOf(player)).Length == squads && men.All(i => !_world.IsMoving(i)), 40));
        return men;
    }

    [Fact]
    public void Every_house_of_every_map_has_room_and_doors()
    {
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice))
        {
            var map = new Map(plan.Title);
            foreach (House h in map.Houses)
            {
                Assert.InRange(h.Room, 2, 12);
                Assert.Equal(h.Room, h.Doors.Length);
                Assert.True(h.Windows.All(w => map.HouseAt(w) == h.Index) && h.Doors.All(d => map.HouseAt(d) < 0) && h.Windows.Distinct().Count() == h.Room);
                Assert.True(h.IsWall == (h.Health == 0));
            }
        }
        Assert.Empty(new Map().Houses);
    }

    [Fact]
    public void They_walk_in_and_out_again()
    {
        House h = Villa;
        int[] men = [.. Enumerable.Range(0, 6).Select(_ => Put("riflemen", 0, Free(h)))];
        Order(OrderKind.Enter, h.Cells[0], men);
        Run(25);
        Assert.Equal(4, Inside(h, 0).Length);           // the others wait beside it
        Assert.Equal(0, _world.RoomFor(0, h.Index));
        Assert.Equal(4, Inside(h, 0).Select(_world.CellOf).Distinct().Count());
        Assert.All(men, i => Assert.True(_world.Order[i] == OrderKind.None && (_world.IsInside(i) || Land.HouseAt(_world.CellOf(i)) < 0)));
        Order(OrderKind.Leave, -1, men);
        Run(15);
        Assert.Empty(Inside(h, 0));
        Assert.All(men, i => Assert.True(_world.Alive[i] && Land.HouseAt(_world.CellOf(i)) < 0));
    }

    [Fact]
    public void Only_people_on_foot_go_in()
    {
        House h = Villa;
        int tank = Put("halberd", 0, Free(h));
        Order(OrderKind.Enter, h.Cells[0], tank);
        Run(15);
        Assert.True(!_world.IsInside(tank) && _world.Order[tank] == OrderKind.None);
        Assert.False(World.FitsInside(_world.Types[_world.Types.Find("clay-guard")]) || World.FitsInside(_world.Types[_world.Types.Find("wind-rider")]));
    }

    [Fact]
    public void An_order_to_go_elsewhere_takes_them_out_and_a_plan_takes_them_in()
    {
        House h = Villa;
        int man = Fill(h, 0, 1)[0], away = Free(h, 40);
        Order(OrderKind.Move, away, man);
        _world.Give(new Command(0, OrderKind.Enter, h.Cells[0], -1, [_world.IdOf(man)], Queue: true));
        Assert.True(RunUntil(() => !_world.IsInside(man), 10));
        Assert.True(RunUntil(() => _world.IsInside(man), 60));
    }

    [Fact]
    public void Inside_they_reach_further_and_suffer_less()
    {
        House h = Villa;
        int outside = Put("riflemen", 0, Free(h, 40)), inside = Fill(h, 0, 1)[0];
        Assert.Equal(_world.RangeOf(outside) * World.WindowRange / 100, _world.RangeOf(inside));
        Assert.Equal(_world.EyesOf(outside) * World.WindowSight / 100, _world.EyesOf(inside));
    }

    [Fact]
    public void Two_squads_inside_beat_three_outside()
    {
        House h = Villa;
        Fill(h, 0, 2);
        int[] foes = [.. Enumerable.Range(0, 3).Select(_ => Put("riflemen", 1, Free(h, 36)))];
        Order(OrderKind.AttackMove, Free(h, 20), foes);
        Assert.True(RunUntil(() => foes.All(i => !_world.Alive[i]), 120));
        Assert.Equal(2, Inside(h, 0).Length);
    }

    [Fact]
    public void Soldiers_storm_it()
    {
        House h = Villa;
        Fill(h, 0, 1);
        int[] foes = [.. Enumerable.Range(0, 4).Select(_ => Put("riflemen", 1, h.Doors[1]))];
        Order(OrderKind.Enter, h.Cells[0], foes);
        Assert.True(RunUntil(() => Inside(h, 0).Length == 0 && Inside(h, 1).Length > 0, 40));
        Run(0.1);
        Assert.InRange(foes.Count(i => _world.Alive[i]), 3, 4);
        Assert.False(_world.IsStormed(h.Index));
    }

    [Fact]
    public void Too_few_do_not_get_it()
    {
        House h = Villa;
        Fill(h, 0, 3);
        int foe = Put("riflemen", 1, h.Doors[1]);
        Order(OrderKind.Enter, h.Cells[0], foe);
        Assert.True(RunUntil(() => !_world.Alive[foe], 40));
        Assert.Equal(3, Inside(h, 0).Length);
    }

    [Fact]
    public void Fire_drives_them_out()
    {
        House h = Villa;
        int[] men = Fill(h, 0, 3);
        foreach (int i in men) _world.Stances[i] = Stance.HoldFire;
        int stoker = Put("stoker", 1, Free(h, 20));
        _world.Give(new Command(1, OrderKind.Attack, -1, _world.IdOf(men[0]), [_world.IdOf(stoker)]));
        Assert.True(RunUntil(() => _world.Burns(h.Index), 20));
        Assert.True(RunUntil(() => Inside(h, 0).Length == 0, 8));
        Assert.Equal(0, _world.RoomFor(0, h.Index));
        Assert.False(_world.IsRuin(h.Index));
    }

    [Fact]
    public void Tanks_shoot_it_down_and_nobody_gets_in_any_more()
    {
        House h = Villa;
        int[] men = Fill(h, 0, 2);
        int[] tanks = [.. Enumerable.Range(0, 4).Select(_ => Put("halberd", 1, Free(h, 30)))];
        Order(OrderKind.ForceFire, Land.CellAt(h.X, h.Y), tanks);
        Assert.True(RunUntil(() => _world.IsRuin(h.Index), 60));
        Assert.Empty(Inside(h, 0));
        Assert.All(men, i => Assert.True(!_world.Alive[i] || _world.Health[i] <= _world.TypeOf(i).Health * 50));
        foreach (int i in tanks) _world.Remove(i);
        int late = Put("riflemen", 0, Free(h));
        Order(OrderKind.Enter, h.Cells[0], late);
        Run(15);
        Assert.False(_world.IsInside(late));
    }

    [Fact]
    public void Stray_fire_does_nothing_to_an_empty_house()
    {
        House h = Villa;
        int target = Put("bulwark", 0, h.Doors[0], Stance.HoldFire), tank = Put("halberd", 1, Free(h, 36));
        _world.Give(new Command(1, OrderKind.Attack, -1, _world.IdOf(target), [_world.IdOf(tank)]));
        Run(20);
        Assert.Equal(h.Health * 100, _world.Houses[h.Index]);
    }

    [Fact]
    public void Who_attacks_one_inside_goes_on_with_the_next()
    {
        House h = Villa;
        int[] men = Fill(h, 0, 2);
        int tank = Put("halberd", 1, Free(h, 30));
        _world.OpenEyes();
        Run(1);
        _world.Give(new Command(1, OrderKind.Attack, -1, _world.IdOf(men[0]), [_world.IdOf(tank)]));
        Run(1);
        _world.Remove(men[0], EventKind.Destroyed);
        Run(0.2);
        Assert.True(_world.Order[tank] == OrderKind.Attack && _world.TargetOf(tank) == men[1]);
    }

    [Fact]
    public void Who_should_dig_in_inside_still_comes_out()
    {
        House h = Villa;
        int man = Put("riflemen", 0, Free(h));
        Order(OrderKind.Enter, h.Cells[0], man);
        _world.Give(new Command(0, OrderKind.Ability, -1, -1, [_world.IdOf(man)], Queue: true));
        Assert.True(RunUntil(() => _world.IsInside(man), 40));
        Run(5);
        Assert.False(_world.Locked[man]);
        Order(OrderKind.Leave, -1, man);
        Assert.True(RunUntil(() => !_world.IsInside(man) && !_world.IsMoving(man), 15));
        // And one who has dug in on the roof before he is inside.
        int other = Put("riflemen", 0, h.Windows[2]);
        Assert.Equal(h.Index, Land.HouseAt(_world.CellOf(other)));
        _world.Give(new Command(0, OrderKind.Ability, -1, -1, [_world.IdOf(other)]));
        Run(5);
        Assert.True(_world.IsInside(other) && !_world.Locked[other], $"inside {_world.IsInside(other)}, locked {_world.Locked[other]}, order {_world.Order[other]}, moving {_world.IsMoving(other)}, house {Land.HouseAt(_world.CellOf(other))} of {h.Index}, alive {_world.Alive[other]}, room {_world.RoomFor(0, h.Index)}");
    }
}
