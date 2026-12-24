using System.Text.RegularExpressions;
using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class RulesTests
{
    private static readonly Map Map = new();

    [Theory]
    [InlineData(0, TidePhase.Ebb)]
    [InlineData(89, TidePhase.Ebb)]
    [InlineData(90, TidePhase.Rising)]
    [InlineData(150, TidePhase.Flood)]
    [InlineData(240, TidePhase.Falling)]
    [InlineData(300, TidePhase.Ebb)]
    public void Tide_follows_the_five_minute_clock(int second, TidePhase phase) =>
        Assert.Equal(phase, Tide.Phase(second * Tide.TicksPerSecond));

    [Fact]
    public void Same_seed_gives_the_same_match()
    {
        World a = Play(1961, 2000), b = Play(1961, 2000), other = Play(1962, 2000);
        Assert.Equal(a.Fingerprint(), b.Fingerprint());
        Assert.NotEqual(a.Fingerprint(), other.Fingerprint());
    }

    [Fact]
    public void Closed_times_agree_with_the_water_level()
    {
        for (int cell = 0; cell < Map.Cells; cell += 97)
            for (int tick = 0; tick < Tide.Cycle; tick += 53)
            {
                int depth = Tide.Level(tick) - Map.Ground[cell];
                Assert.Equal(depth > Map.WadeDepth, Map.IsClosed(Mover.Tank, cell, tick));
                Assert.Equal(depth < Map.ShipDraft, Map.IsClosed(Mover.Ship, cell, tick));
            }
    }

    [Fact]
    public void A_tank_waits_for_the_tide_instead_of_driving_into_it()
    {
        // From one base to the other, ordered as the flats go under.
        int start = 45 * Map.Width + 50, goal = (Map.Height - 1 - 45) * Map.Width + Map.Width - 1 - 50, tick = Tide.RisingAt + 400;
        var finder = new PathFinder(Map);
        var path = new List<PathFinder.Stop>();
        Assert.True(finder.Find(Mover.Tank, MoverData.Speed[0], start, goal, tick, path));
        Assert.True(tick + finder.Duration > Tide.FallingAt, "it should arrive after the flood");
        Assert.Equal(goal, path[^1].Cell);

        Assert.True(finder.Find(Mover.Tank, MoverData.Speed[0], start, goal, 0, path));
        Assert.True(finder.Duration < Tide.RisingAt, "at Ebb it should cross straight away");
    }

    [Fact]
    public void Few_units_are_caught_by_the_water()
    {
        World world = Play(7, Tide.Cycle);
        Assert.True(world.CaughtByWater * 50 < world.UnitTicks, $"{100.0 * world.CaughtByWater / world.UnitTicks:F1}% of unit time");
    }

    [Fact]
    public void Square_root_is_exact()
    {
        for (long root = 0; root < 60_000; root += 7)
        {
            Assert.Equal(root, Numbers.Sqrt(root * root));
            Assert.Equal(root, Numbers.Sqrt(root * root + 2 * root));
        }
    }

    [Fact]
    public void The_rules_never_use_fractions()
    {
        string folder = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(folder, "src"))) folder = Path.GetDirectoryName(folder)!;
        foreach (string file in Directory.GetFiles(Path.Combine(folder, "src/Rules"), "*.cs"))
        {
            string code = Regex.Replace(File.ReadAllText(file), "//.*", "");
            Assert.False(Regex.IsMatch(code, @"\b(float|double|decimal|Math\.Sqrt|MathF|DateTime|Stopwatch)\b"), Path.GetFileName(file));
        }
    }

    private static World Play(ulong seed, int ticks)
    {
        var world = new World(300, seed);
        for (int t = 0; t < ticks; t++) world.Step();
        return world;
    }
}
