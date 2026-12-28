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
    [InlineData(32, 0xA402F4C37C48E72BUL)] // a volcano, 4 players
    [InlineData(38, 0xDC48F6DFC941DF39UL)] // a chain of islands, 4
    [InlineData(45, 0x5A3877919796929DUL)] // a fjord, 8
    public void A_number_gives_the_same_land_for_ever(int number, ulong print) => Assert.Equal($"{print:X16}", $"{Coast.Of(number).Print():X16}");

    [Fact]
    public void The_land_is_worked_out_with_what_every_computer_counts_alike()
    {
        // Root, floor and whole numbers are the same everywhere. Sines, powers and logarithms come from the system and differ in the last digit; Exact.cs has its own.
        var bad = new Regex(@"MathF?\.(Sin|Cos|Tan|Asin|Acos|Atan|Atan2|Exp|Log|Log2|Log10|Pow|Cbrt|Sinh|Cosh|Tanh|FusedMultiplyAdd|SinCos|Hypot)\b|new Random\b|Random\.Shared|DateTime|Stopwatch|Environment\.|HashCode|GetHashCode");
        string folder = Path.Combine(Path.GetDirectoryName(Here())!, "../../src/NewCoast");
        string[] files = [.. Directory.GetFiles(folder, "*.cs")];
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
    [InlineData(38)]
    [InlineData(45)]
    public void The_tide_opens_and_closes_ways_and_leaves_something_on_the_flats(int number)
    {
        Coast coast = Coast.Of(number);
        bool Flat(int[] at) => coast.Ground[at[1] / 2000 * coast.Wide + at[0] / 2000] is > 0 and < 1800;
        Assert.True(coast.Vents.Count(v => v.Places.SelectMany(p => p).Any(Flat)) >= 1);
        Assert.True(coast.Salvage.SelectMany(s => s).SelectMany(p => p).Count(Flat) >= coast.Places);
        Assert.Empty(coast.Wrong);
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

    [Theory]
    [InlineData("New Coast 1.0")]
    [InlineData("New Coast 1.100000")]
    [InlineData("New Coast 1.007")]
    [InlineData("New Coast 0.7")]
    [InlineData("New Coast 1.7 ")]
    [InlineData("New Coast 1.-7")]
    public void Only_real_numbers_are_coasts(string title) => Assert.Null(Coast.NumberOf(title));
}
