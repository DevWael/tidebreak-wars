using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using TidebreakWars.NewCoast;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The land of a new coast: one number gives the same coast for ever and on every computer, and what the drawing believes about the rules is true.</summary>
public class CoastLandTests
{
    // If this fails, a number that somebody has saved or sent to a friend gives another land. Then Coast.Version has to go up by one, and only then these change.
    [Theory]
    [InlineData(32, 0xBD2370028226FF9EUL)] // a volcano, 4 players
    [InlineData(34, 0x6C56633572835381UL)] // a strait, 4
    [InlineData(36, 0x4752BCFBCA48E030UL)] // a bay, 4
    [InlineData(38, 0x31B780C48EEBFEF9UL)] // a chain of islands, 4
    [InlineData(40, 0xDC04A277D165A56EUL)] // a river, 4
    [InlineData(42, 0x0657AB7EFB2E375CUL)] // a peninsula, 4
    [InlineData(45, 0xCA161B7C726369E5UL)] // a fjord, 8
    [InlineData(47, 0x1CEBFB6F04EAB5BAUL)] // a lagoon, 8
    public void A_number_gives_the_same_land_for_ever(int number, ulong print) => Assert.Equal($"{print:X16}", $"{Coast.Of(number).Print():X16}");

    [Fact]
    public void The_land_is_worked_out_with_what_every_computer_counts_alike()
    {
        // Root, floor and whole numbers are the same everywhere. Sines, powers and logarithms come from the system and differ in the last digit; Exact.cs has its own.
        var bad = new Regex(@"MathF?\.(Sin|Cos|Tan|Asin|Acos|Atan|Atan2|Exp|Log|Log2|Log10|Pow|Cbrt|Sinh|Cosh|Tanh|FusedMultiplyAdd|SinCos|Hypot)\b|new Random\b|Random\.Shared|DateTime|Stopwatch|Environment\.|HashCode|GetHashCode");
        string folder = Path.Combine(Path.GetDirectoryName(Here())!, "../../src/NewCoast");
        string[] files = [.. Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("/obj/") && !f.Contains("/bin/"))];
        Assert.True(files.Length > 8);
        Assert.Equal([], files.SelectMany(f => File.ReadLines(f).Where(l => !l.TrimStart().StartsWith("//") && bad.IsMatch(l)).Select(l => $"{Path.GetFileName(f)}: {l.Trim()}")));
    }

    private static string Here([CallerFilePath] string path = "") => path;

    [Fact]
    public void The_kinds_of_ground_are_those_of_the_table() =>
        Assert.Equal(GroundKind.All.Select(k => k.Id), Enum.GetNames<Soil>().Select(n => n.ToLowerInvariant()));

    [Theory]
    [InlineData(32)]
    [InlineData(38)]
    public void The_drawing_knows_the_land_as_the_rules_do(int number)
    {
        string title = Coast.TitleOf(number);
        var map = new Map(title);
        var coast = Coast.Of(number);
        Assert.Equal((coast.Wide, coast.High), (map.Width, map.Height));
        MapPlan plan = MapFile.Plan(title);
        Assert.Equal(MapFile.PlacesOf(title), plan.Starts.Length);
        Assert.InRange(plan.Forts!.Length, plan.Starts.Length / 2 + 1, 9);
        Assert.InRange(plan.Forts.Count(f => f.Great), 1, 2);
        // Each way that the drawing promises is there at Ebb.
        int ebb = map.Clock.Cycle + 600;
        var tank = Catalogue.Standard.All[Catalogue.Standard.Find("halberd")];
        foreach (StartPlace one in plan.Starts)
        {
            int cell = map.CellAt(one.Land[0], one.Land[1]);
            Assert.True(map.CanPark(tank.Mover, cell) && !map.IsClosed(tank.Mover, cell, ebb));
            Assert.Equal(map.Region(tank.Mover, map.CellAt(plan.Starts[0].Land[0], plan.Starts[0].Land[1])), map.Region(tank.Mover, cell));
        }
    }

    [Theory]
    [InlineData(32)]
    [InlineData(34)]
    [InlineData(36)]
    [InlineData(38)]
    [InlineData(40)]
    [InlineData(42)]
    [InlineData(45)]
    [InlineData(47)]
    public void The_tide_opens_and_closes_ways_and_leaves_something_on_the_flats(int number)
    {
        Coast coast = Coast.Of(number);
        bool Flat(int[] at) => coast.Ground[at[1] / 2000 * coast.Wide + at[0] / 2000] is > 0 and < 1800;
        Assert.True(coast.Vents.Count(v => v.Places.SelectMany(p => p).Any(Flat)) >= 1);
        Assert.True(coast.Salvage.SelectMany(s => s).SelectMany(p => p).Count(Flat) >= coast.Places);
        Assert.Empty(coast.Wrong);

        // The ways for tanks from the first start at Ebb and at Flood, to where people want to go.
        var map = new Map(Coast.TitleOf(number));
        int Cell(int[] at) => map.CellAt(at[0], at[1]);
        int[] Steps(int tick)
        {
            var steps = new int[map.Cells];
            Array.Fill(steps, int.MaxValue);
            var queue = new Queue<int>([Cell(coast.Starts[0].Land)]);
            steps[queue.Peek()] = 0;
            while (queue.TryDequeue(out int n))
                foreach (int to in (int[])[n - 1, n + 1, n - map.Width, n + map.Width])
                    if ((uint)to < (uint)map.Cells && steps[to] == int.MaxValue && map.Region(Mover.Land, to) == map.Region(Mover.Land, n) && !map.IsClosed(Mover.Land, to, tick)) { steps[to] = steps[n] + 1; queue.Enqueue(to); }
            return steps;
        }
        int[] ebb = Steps(map.Clock.Cycle + 600), flood = Steps(map.Clock.Cycle + Tide.FloodAt + 600);
        int[] goals = [.. coast.Starts.Skip(1).Select(s => Cell(s.Land)), .. coast.Forts.SelectMany(f => (int[][])[.. f.Gates, f.Weak]).Select(Cell), .. coast.Vents.Where(v => v.Names.Length == 1).Select(v => Cell(v.Places[0][0]))];
        // The gap in the wall of each small fort looks to the water: who comes that way stands outside it, and only at Ebb.
        int Outside((string Name, int[] Place, int Reach, bool Great, int[][] Gates, int[] Weak) f)
        {
            double dx = f.Weak[0] - f.Place[0], dy = f.Weak[1] - f.Place[1], more = 1 + 46_000 / Math.Sqrt(dx * dx + dy * dy);
            return map.CellAt((int)(f.Place[0] + dx * more), (int)(f.Place[1] + dy * more));
        }
        int gaps = coast.Forts.Where(f => !f.Great).Select(Outside).Count(n => ebb[n] < int.MaxValue && flood[n] == int.MaxValue);
        int changed = goals.Count(n => ebb[n] < int.MaxValue && (flood[n] == int.MaxValue || flood[n] > ebb[n] * 1.2));
        Assert.True(changed + gaps >= 2 && goals.All(n => ebb[n] < int.MaxValue), $"The tide changes {changed} of {goals.Length} ways and {gaps} gaps");
    }

    [Theory]
    [InlineData(2, 4)]
    [InlineData(4, 4)]
    [InlineData(5, 8)]
    [InlineData(6, 8)]
    [InlineData(7, 8)]
    [InlineData(8, 8)]
    public void Each_number_of_players_finds_a_coast_with_room(int players, int places)
    {
        for (int number = 1; number < 200; number++) Assert.Equal(places, Coast.PlacesOf(Coast.WithRoom(number, players)));
        Assert.InRange(Coast.WithRoom(Coast.MostNumber, players), 1, Coast.MostNumber);
    }

    [Fact]
    public void Those_who_play_for_themselves_get_a_ring()
    {
        int[] numbers = [.. Enumerable.Range(1, 200), .. Enumerable.Range(Coast.MostNumber - 40, 41)];
        foreach (int number in numbers)
            for (int players = 2; players <= 8; players++)
            {
                int alone = Coast.Suited(number, players, alone: true), teams = Coast.Suited(number, players, alone: false);
                Assert.InRange(alone, 1, Coast.MostNumber);
                Assert.True(Coast.PlacesOf(alone) >= players && Coast.PlacesOf(teams) >= players);
                Assert.True(players <= 4 || Coast.IsRing(alone));
                Assert.Equal((alone, teams), (Coast.Suited(alone, players, alone: true), Coast.Suited(teams, players, alone: false))); // drawn anew once, and not again
                Assert.Equal(Coast.PlacesOf(number) >= players ? number : Coast.WithRoom(number, players), teams);
            }
        Assert.Equal(["Volcano", "Lagoon"], numbers.Select(n => Coast.Suited(n, 8, alone: true)).Select(n => $"{Plan.Stories[n / 2 % 8].Story}").Distinct());
    }

    [Theory]
    [InlineData("New Coast 1.0")]
    [InlineData("New Coast 1.100000")]
    [InlineData("New Coast 1.007")]
    [InlineData("New Coast 0.7")]
    [InlineData("New Coast 1.7 ")]
    [InlineData("New Coast 1.-7")]
    public void Only_real_numbers_are_coasts(string title) => Assert.Null(Coast.NumberOf(title));
}
