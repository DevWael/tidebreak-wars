using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>Friends keep a little air between them (World.Room.cs), but not where somebody has to stand where he stands.</summary>
public class StandCloseTests(ITestOutputHelper output)
{
    private const int Second = Tide.TicksPerSecond;
    private readonly World _world = new(1, 80, WorldSettings.WithBases) { KeepEvents = true };
    private Map Map => _world.Map;
    private int Home => Map.Home(0, Mover.Land);
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int[] Heap(string id, int count, int middle, int step = 2) => [.. Enumerable.Range(0, count).Select(n => _world.Add(_world.Types.Find(id), 0, middle + n % 4 * step + n / 4 * step * Map.Width))];
    private (int X, int Y)[] Places(int[] units) => [.. units.Select(i => (_world.X[i], _world.Y[i]))];
    private double Most((int X, int Y)[] before, int[] units) => units.Select((i, n) => Math.Sqrt(Math.Pow(_world.X[i] - before[n].X, 2) + Math.Pow(_world.Y[i] - before[n].Y, 2)) / 1000).Max();

    [Theory]
    [InlineData("halberd")]
    [InlineData("panther")]
    public void Who_is_locked_down_makes_no_room(string id)
    {
        int[] tanks = Heap(id, 4, Home + 20, 3); // hulls that do not touch, but nearer than the air they like
        _world.Give(new Command(0, OrderKind.Ability, -1, -1, [.. tanks.Select(_world.IdOf)]));
        Run(3 * Second);
        Assert.All(tanks, i => Assert.True(_world.Locked[i]));
        var before = Places(tanks);
        Run(60 * Second);
        Assert.True(Most(before, tanks) < 0.05, $"{Most(before, tanks):F2} m");
        // The same tanks without it do make room, or this test proves nothing.
        _world.Give(new Command(0, OrderKind.Ability, -1, -1, [.. tanks.Select(_world.IdOf)]));
        Run(60 * Second);
        Assert.True(Most(before, tanks) > 0.2, $"{Most(before, tanks):F2} m");
    }

    [Fact]
    public void Nobody_makes_room_into_mines_that_his_side_knows()
    {
        int[] tanks = Heap("halberd", 8, Home + 20);
        int crew = _world.Add(_world.Types.Find("engineers"), 1, Map.Home(1, Mover.Land));
        for (int n = -1; n < 6; n++) foreach (int at in (int[])[Home + 14 + n * 3 * Map.Width, Home + 32 + n * 3 * Map.Width]) if (_world.CanLieAt(false, at)) _world.PutMine(crew, at);
        Assert.NotEmpty(_world.Mines);
        foreach (Mine mine in _world.Mines) Map.MarkMine(0, false, mine.X, mine.Y, 6_000, Map.EnemyMine);
        ushort[] mines = Map.MineCost(0, Mover.Land)!;
        bool[] free = [.. tanks.Select(i => mines[_world.CellOf(i)] < Map.EnemyMine)];
        Assert.Contains(true, free);
        Run(60 * Second);
        Assert.All(tanks.Where((_, n) => free[n]), i => Assert.True(mines[_world.CellOf(i)] < Map.EnemyMine));
    }

    [Fact]
    public void Nobody_leaves_a_wood_to_make_room()
    {
        (int all, int with) = Leave(true);
        (_, int without) = Leave(false); // one or two are pushed out by hulls that touch: that was always so
        output.WriteLine($"{all} tanks, {with} left the wood, and {without} when nobody makes room");
        Assert.True(all > 10 && with <= without, $"{with} of {all}, and {without}");
    }

    private static (int All, int Left) Leave(bool room)
    {
        var map = new Map("Nile Delta", 1, MatchMode.Bases);
        var world = new World(1, 200, WorldSettings.WithBases, map: map);
        if (!room) Array.Fill(world.Wits, Wit.All & ~Wit.Room);
        var tanks = new List<int>();
        foreach (int c in Enumerable.Range(0, map.Cells).Where(c => map.Has(c) && map.Hides(c) && map.CanPark(Mover.Land, c) && map.NeverCloses(Mover.Land, c)))
            if (tanks.TrueForAll(i => map.Between(world.CellOf(i), c) > 64_000_000)) tanks.Add(world.Add(world.Types.Find("halberd"), 0, c));
        for (int t = 0; t < 40 * Second; t++) world.Step();
        return (tanks.Count, tanks.Count(i => !map.Hides(world.CellOf(i))));
    }
}
