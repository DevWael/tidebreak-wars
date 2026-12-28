using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A side that cannot make units any more shows its last buildings to its enemies.</summary>
public class LastStandTests
{
    private readonly Match _match = new((Today.Bases(1) with { MapKnown = true }).With("france", "china"));
    private World World => _match.World;
    private bool Sees(int side, int slot) => World.Views[side].CanSee(slot);
    private int[] Buildings(int side) => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Team[i] == side && World.TypeOf(i).IsBuilding)];
    private int Marks { get; set; }
    public LastStandTests() => World.KeepEvents = true;

    private void Run(int ticks)
    {
        for (int t = 0; t < ticks; t++) { _match.Step(); Marks += World.Events.Count(e => e.Kind == EventKind.LastShown && e.Other == 1); World.Events.Clear(); }
    }

    private int Barracks()
    {
        int type = _match.Own(1, Role.Barracks), home = World.Map.Home(1, Mover.Land), wide = World.Map.Width;
        int cell = Enumerable.Range(0, World.Map.Cells).Where(c => _match.CheckPlace(1, type, c, false) == Site.Fine).MinBy(c => Math.Abs(c % wide - home % wide) + Math.Abs(c / wide - home / wide));
        return World.Add(type, 1, cell);
    }

    [Fact]
    public void Who_cannot_make_units_any_more_shows_his_last_buildings_and_they_are_marked_once()
    {
        int barracks = Barracks();
        Run(2 * Tide.TicksPerSecond);
        World.Remove(barracks);
        Run(Match.ShowsLastAfter - Tide.TicksPerSecond);
        int[] left = Buildings(1);
        Assert.NotEmpty(left);
        Assert.All(left, i => Assert.False(Sees(0, i)));
        Assert.Equal(0, Marks);
        Run(3 * Tide.TicksPerSecond);
        Assert.True(_match.ShowsLast(1));
        Assert.All(left, i => Assert.True(Sees(0, i)));
        Assert.Equal(left.Length, Marks);
        Run(60 * Tide.TicksPerSecond);
        Assert.All(left, i => Assert.True(Sees(0, i)));
        Assert.Equal(left.Length, Marks);
        Assert.All(Buildings(0), i => Assert.False(Sees(1, i))); // the other side has nothing that makes units either, but it never had
        // He makes units again, so he is hidden again.
        Barracks();
        Run(10 * Tide.TicksPerSecond);
        Assert.False(_match.ShowsLast(1));
        Assert.All(left, i => Assert.False(Sees(0, i)));
    }

    [Fact]
    public void Who_has_not_built_anything_yet_is_not_shown()
    {
        Run(Match.ShowsLastAfter + 60 * Tide.TicksPerSecond);
        Assert.False(_match.ShowsLast(0) || _match.ShowsLast(1));
        Assert.All(Buildings(1), i => Assert.False(Sees(0, i)));
    }

    [Fact]
    public void A_saved_match_goes_on_with_it_as_the_one_that_was_not_saved()
    {
        MatchState state = MatchState.Begin(_match);
        int barracks = Barracks();
        Run(2 * Tide.TicksPerSecond);
        World.Remove(barracks);
        Run(Match.ShowsLastAfter / 2);
        Match copy = MatchState.Load(state.Save()).Match;
        Run(Match.ShowsLastAfter / 2 + 2 * Tide.TicksPerSecond);
        while (copy.World.Tick < World.Tick) { copy.Step(); copy.World.Events.Clear(); }
        Assert.True(copy.ShowsLast(1));
        Assert.Equal(_match.Fingerprint(), copy.Fingerprint());
    }
}
