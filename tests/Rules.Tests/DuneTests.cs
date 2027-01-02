using TidebreakWars.Rules;
using Xunit;

namespace Rules.Tests;

/// <summary>Dunes that walk from one gate of a ridge to the other: docs/rust-coast.md.</summary>
public class DuneTests
{
    private const string Rust = "Rust Coast";
    private static Match Quiet(ulong seed = 5) => new(MatchSetup.Teams(seed, Rust, "1v1") with { Players = [new(0), new(1)] });

    /// <summary>Whether tanks get from one gate's west side to its east side through it, without going further than the gate.</summary>
    private static bool IsOpen(Map map, DuneGate gate, Mover mover)
    {
        int At(int far) => map.CellAt(gate.Place[0] + gate.Way[0] * far, gate.Place[1] + gate.Way[1] * far);
        (int from, int to) = (At(-75), At(75));
        int reach = 90_000;
        var seen = new HashSet<int> { from };
        var next = new Queue<int>([from]);
        ReadOnlySpan<int> ways = [-map.Width - 1, -map.Width, -map.Width + 1, -1, 1, map.Width - 1, map.Width, map.Width + 1];
        while (next.TryDequeue(out int cell))
        {
            if (cell == to) return true;
            int steps = map.StepsFrom(mover, cell);
            for (int bit = 0; bit < 8; bit++)
                if ((steps >> bit & 1) != 0 && cell + ways[bit] is var near && !map.IsBarred(mover, near) && map.Between(near, map.CellAt(gate.Place[0], gate.Place[1])) < (long)reach * reach && seen.Add(near)) next.Enqueue(near);
        }
        return false;
    }

    private static string Picture(Map map, DuneGate gate)
    {
        int middle = map.CellAt(gate.Place[0], gate.Place[1]);
        return string.Join("\n", Enumerable.Range(-34, 69).Where(y => y % 2 == 0).Select(y => string.Concat(Enumerable.Range(-44, 89).Select(x => middle + y * map.Width + x is var cell && map.IsBarred(Mover.Land, cell) ? '#' : map.StepsFrom(Mover.Land, cell) == 255 ? '.' : '-'))));
    }

    [Fact]
    public void Of_two_gates_one_is_always_buried_and_every_storm_changes_that()
    {
        foreach (ulong seed in (ulong[])[1, 2, 3, 4])
        {
            Match match = Quiet(seed);
            Map map = match.World.Map;
            DuneGate[] gates = map.Plan.Dunes!;
            bool[] buried = [.. gates.Select((_, n) => match.Wild.Buried.Contains(n))];
            Assert.True(match.Wild.All.Length > 10);
            foreach (Upheaval? storm in (Upheaval?[])[null, .. match.Wild.All.Take(3)])
            {
                if (storm != null)
                {
                    while (match.World.Tick <= storm.DangerUntil) match.Step();
                    (buried[storm.Place], buried[storm.Place ^ 1]) = (true, false);
                }
                for (int n = 0; n < gates.Length; n++)
                {
                    Assert.True(!buried[n] == IsOpen(map, gates[n], Mover.Land), $"seed {seed}, gate {n}, buried {buried[n]}, tick {match.World.Tick}\n{Picture(map, gates[n])}");
                    Assert.Equal(!buried[n], IsOpen(map, gates[n], Mover.Hover));
                    Assert.True(IsOpen(map, gates[n], Mover.Foot), $"soldiers do not get over gate {n}");
                    Assert.Equal(buried[n] ? 1000 : 0, match.Wild.Lies(n, match.World.Tick + 1));
                }
            }
        }
    }

    [Fact]
    public void What_follows_from_the_ground_is_right_after_a_storm()
    {
        Match match = Quiet(9);
        while (match.World.Tick <= match.Wild.All[0].DangerUntil) match.Step();
        Assert.Null(match.World.Map.WrongTime());
    }

    [Fact]
    public void Nobody_sees_through_a_dune_and_everybody_through_an_open_gate()
    {
        Match match = Quiet(5);
        DuneGate gate = match.World.Map.Plan.Dunes![match.Wild.All[0].Place];
        World world = match.World;
        int At(int far) => match.World.Map.CellAt(gate.Place[0] + gate.Way[0] * far, gate.Place[1] + gate.Way[1] * far);
        world.Add(match.Own(0, Role.Tank), 0, At(-62));
        for (int n = 0; n < 40; n++) match.Step();
        Assert.True(world.Views[0].Sees(At(18)), $"{world.SightOf(0, match.Own(0, Role.Tank))} {string.Join(' ', Enumerable.Range(-30, 30).Select(n => match.World.Map.Ground[At(n * 2)] / 100))}");
        while (world.Tick <= match.Wild.All[0].Until + 40) match.Step();
        int own = Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).Role == Role.Tank);
        Assert.False(world.Views[0].Sees(At(18)), $"tank at {world.X[own] / 1000},{world.Y[own] / 1000}, gate {gate.Place[0] / 1000},{gate.Place[1] / 1000}: {string.Join(' ', Enumerable.Range(-30, 60).Select(n => world.Map.Ground[At(n * 2)] / 100))} all {string.Join(' ', Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == 0).Select(i => world.TypeOf(i).Id + world.X[i] / 1000 + "," + world.Y[i] / 1000))}");
    }
}
