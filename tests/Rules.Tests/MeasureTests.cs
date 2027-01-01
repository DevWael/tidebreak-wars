using System.Reflection;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A search that finds no quick way measures the map from its goal outwards, only as far as it asks (PathFinder.Far.cs). It has to find what it would find if it measured all at once.</summary>
public class MeasureTests
{
    [Theory]
    [InlineData("Great Delta", Tread.Tracks)]
    [InlineData("Great Delta", Tread.Foot)]
    [InlineData("Great Delta", Tread.Hover)]
    [InlineData("Nile Delta", Tread.Wheels)]
    public void As_far_as_asked_is_the_same_as_all_at_once(string name, Tread tread)
    {
        var dice = new Random64(11);
        int early = 0;
        for (int round = 0; round < 10; round++)
        {
            var world = new World(1, 20, WorldSettings.Match, map: new Map(name));
            Map map = world.Map;
            if (map.Blocks == null) return; // a small coast needs none of this
            UnitType[] buildings = [.. world.Types.All.Where(t => t is { IsBuilding: true, OnVent: false })];
            int goal = map.Home(round % map.Plan.Starts.Length, Mover.Land);
            while (!map.CanPark(Mover.Land, goal)) goal += map.Width;
            // The sea is somewhere else each time: at low water, rising, high, and while it leaves, when farmland is muddy.
            int tick = Tide.Cycle + round * Tide.Cycle / 10;
            PathFinder all = new(map), little = new(map) { Unhurried = true };
            all.MeasureFrom(tread, 330, goal, tick);
            little.MeasureFrom(tread, 330, goal, tick);
            Assert.Equal(all.Opened, little.Opened); // the time of a tick is shared out by it
            int[] asked = [.. Enumerable.Range(0, 400).Select(_ => dice.Next(map.Cells))];
            // The nearest first, or the first question measures nearly all.
            Array.Sort(asked, (a, b) => map.Between(a, goal) != map.Between(b, goal) ? map.Between(a, goal).CompareTo(map.Between(b, goal)) : a.CompareTo(b));
            for (int n = 0; n < asked.Length; n++)
            {
                if (n == 12)
                {
                    if (map.Measuring.Count > 0) early++;
                    // While it measures the world goes on.
                    switch (round % 5)
                    {
                        case 0: world.HoldSea(2000); break;
                        case 1: world.SkipSea(400); break;
                        case 2: map.SetBridge(0, false); break;
                        case 3: int[] wood = [.. Enumerable.Range(0, 120 * 120).Select(c => goal + (c / 120 - 60) * map.Width + c % 120 - 60).Where(c => c > 0 && c < map.Cells && map.BridgeAt(c) < 0)]; map.Scorch(wood); break;
                        default: map.Pave(map.CentreX(asked[60]), map.CentreY(asked[60]), 60_000, tick); break;
                    }
                    for (int b = 0; b < 60; b++) if (dice.Next(map.Cells) is var cell && buildings[dice.Next(buildings.Length)] is var type && map.SiteFor(type, cell, false, 0) == Site.Fine) map.Block(type, cell, true);
                    Assert.Equal(0, map.Measuring.Count);
                }
                Assert.Equal(all.DistanceFrom(asked[n]), little.DistanceFrom(asked[n]));
            }
        }
        Assert.InRange(early, 5, 10);
    }

    [Fact]
    public void It_is_forgotten_when_the_search_is_over()
    {
        var map = new Map("Great Delta");
        int goal = map.Home(0, Mover.Land);
        while (!map.CanPark(Mover.Land, goal)) goal += map.Width;
        var finder = new PathFinder(map) { Unhurried = true };
        finder.MeasureFrom(Tread.Tracks, 330, goal, 0);
        Assert.Single(map.Measuring);
        finder.Find(0, Tread.Tracks, 330, goal, goal + 1, 0, []);
        Assert.Empty(map.Measuring);
    }

    /// <summary>A side gets the searcher that measures in the middle of a match. In a loaded match nobody has constructed it, and the match stopped with an error when it was first asked.</summary>
    [Fact]
    public void After_loading_it_measures_too()
    {
        var match = new Match(Today.Bases(3) with { Map = "Great Delta" });
        MatchState state = MatchState.Begin(match);
        Map map = match.World.Map;
        int goal = map.Home(0, Mover.Land), far = map.Home(1, Mover.Land);
        while (!map.CanPark(Mover.Land, goal)) goal += map.Width;
        while (!map.CanPark(Mover.Land, far)) far += map.Width;
        PathFinder finder = new(map) { Unhurried = true }, all = new(map);
        SearchersOf(match)[0] = finder;
        finder.MeasureFrom(Tread.Tracks, 330, goal, 0);
        Assert.Single(map.Measuring);
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Empty(map.Measuring); // what was not measured yet is, before it is written
        PathFinder there = Assert.IsType<PathFinder>(SearchersOf(loaded)[0]);
        Assert.True(there.Unhurried);
        all.MeasureFrom(Tread.Tracks, 330, far, 100);
        there.MeasureFrom(Tread.Tracks, 330, far, 100);
        Assert.Equal(all.DistanceFrom(goal), there.DistanceFrom(goal));
    }

    private static PathFinder?[] SearchersOf(Match match) => (PathFinder?[])typeof(World).GetField("_patient", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(match.World)!;
}
