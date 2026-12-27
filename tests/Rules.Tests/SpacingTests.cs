using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>Large aircraft keep apart in the air, and drift there softly instead of jumping.</summary>
public class SpacingTests(ITestOutputHelper output)
{
    private const int Second = Tide.TicksPerSecond;
    private static readonly int Home = Today.Home(1, Mover.Land);
    private readonly World _world = new(1, 60, WorldSettings.WithBases);

    private int Put(string id, byte player, int x, int y) => _world.Add(_world.Types.Find(id), player, Home + x / 2 + y / 2 * _world.Map.Width);

    /// <summary>How far two hulls reach into each other, in m: the hull of the picture is a line with round ends.</summary>
    private double Inside(int a, int b, double length, double wide)
    {
        double best = double.MaxValue;
        for (int m = -4; m <= 4; m++)
            for (int n = -4; n <= 4; n++)
            {
                double along = (length - wide) * m / 4, other = (length - wide) * n / 4;
                double dx = _world.X[a] / 1000.0 + _world.FaceX[a] / 1000.0 * along - _world.X[b] / 1000.0 - _world.FaceX[b] / 1000.0 * other;
                double dy = _world.Y[a] / 1000.0 + _world.FaceY[a] / 1000.0 * along - _world.Y[b] / 1000.0 - _world.FaceY[b] / 1000.0 * other;
                best = Math.Min(best, Math.Sqrt(dx * dx + dy * dy));
            }
        return 2 * wide - best;
    }

    /// <summary>Share of time in which some two of them are more than 3 m inside each other, and the largest change of speed from one tick to the next, in m/s.</summary>
    private (double Share, double Jolt) Watch(int[] ships, int seconds, double length, double wide)
    {
        int bad = 0, all = 0;
        double jolt = 0;
        var last = new (double X, double Y)[ships.Length];
        var way = new (double X, double Y)[ships.Length];
        for (int t = 0; t < seconds * Second; t++)
        {
            for (int n = 0; n < ships.Length; n++) last[n] = (_world.X[ships[n]] / 1000.0, _world.Y[ships[n]] / 1000.0);
            _world.Step();
            for (int n = 0; n < ships.Length; n++)
            {
                if (!_world.Alive[ships[n]]) continue;
                (double X, double Y) now = ((_world.X[ships[n]] / 1000.0 - last[n].X) * Second, (_world.Y[ships[n]] / 1000.0 - last[n].Y) * Second);
                if (t > 0) jolt = Math.Max(jolt, Math.Sqrt((now.X - way[n].X) * (now.X - way[n].X) + (now.Y - way[n].Y) * (now.Y - way[n].Y)));
                way[n] = now;
            }
            if (t < 10 * Second) continue;
            all++;
            bool inside = false;
            for (int a = 0; a < ships.Length; a++) for (int b = a + 1; b < ships.Length; b++) if (_world.Alive[ships[a]] && _world.Alive[ships[b]]) inside |= Inside(ships[a], ships[b], length, wide) > 3;
            if (inside) bad++;
        }
        return ((double)bad / all, jolt);
    }

    [Theory]
    [InlineData("zeppelin", 14.6, 5.9, 3)]
    [InlineData("zeppelin", 14.6, 5.9, 5)]
    [InlineData("simurgh", 8.2, 7.5, 3)]
    [InlineData("cloudbreaker", 9.5, 8.5, 3)]
    [InlineData("solar-ibis", 11.4, 7, 2)]
    public void They_do_not_hang_inside_each_other(string id, double length, double wide, int many)
    {
        int target = Put("fusion-plant", 1, -100, 0);
        int[] ships = [.. Enumerable.Range(0, many).Select(n => Put(id, 0, n * 3 - 6, n % 2 * 4))];
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Give(new Command(0, OrderKind.AttackMove, _world.CellOf(target), -1, [.. ships.Select(_world.IdOf)]));
        (double share, double jolt) = Watch(ships, 90, length, wide);
        output.WriteLine($"{many} {id}: inside each other {100 * share:F0}% of the time, jolt {jolt:F1} m/s, target {(_world.Alive[target] ? _world.Health[target] / 100 : 0)}");
        // Every unit starts and stops at once. More than that would be a jump.
        Assert.True(share < 0.05 && jolt < _world.TypeOf(ships[0]).Speed * Second / 1000.0 + 2.5, $"{100 * share:F0}% of the time, {jolt:F1} m/s");
    }
}
