using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The match behind the armoury: the rules of every match, but nobody wins, and the sea turns when somebody wants it.</summary>
public class TrialTests
{
    private static int Put(Match match, string id, byte player, int x, int y) => match.World.Add(match.World.Types.Find(id), player, match.World.Map.CellAt(x * 1000, y * 1000), quietly: true);

    [Fact]
    public void Nobody_is_there_and_nobody_wins()
    {
        Match match = Match.ForTrial(null, null);
        for (int t = 0; t < 400; t++) match.Step();
        Assert.Equal(-1, match.Winner);
        Assert.DoesNotContain(true, match.World.Alive.Take(match.World.Count));
    }

    [Fact]
    public void Whoever_is_put_there_fights_as_in_every_match()
    {
        Match match = Match.ForTrial("usa", "russia");
        int tank = Put(match, "halberd", 0, 872, 240), foe = Put(match, "bulwark", 1, 900, 240);
        Assert.True(tank >= 0 && foe >= 0);
        int health = match.World.Health[foe];
        for (int t = 0; t < 300; t++) match.Step();
        Assert.True(!match.World.Alive[foe] || match.World.Health[foe] < health);
        Assert.Equal(-1, match.Winner);
        match.Take(tank);
        Assert.False(match.World.Alive[tank]);
    }

    [Fact]
    public void A_wall_stands_at_once_and_goes_again()
    {
        Match match = Match.ForTrial("usa", "russia");
        Map map = match.World.Map;
        match.Fence(1, map.CellAt(900_000, 204_000), map.CellAt(900_000, 222_000));
        Wall[] wall = [.. match.World.Walls.Where(w => !w.Gone)];
        Assert.True(wall.Length >= 4 && wall.All(w => w.Rises == 0 && w.Side == 1));
        match.TakeWalls();
        Assert.All(match.World.Walls, w => Assert.True(w.Gone));
    }

    [Fact]
    public void Nobody_is_taken_away_in_a_match()
    {
        var match = new Match(MatchSetup.Duel(1, null, null));
        int unit = Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i]);
        match.Take(unit);
        Assert.True(match.World.Alive[unit] && !match.Trial);
    }

    [Fact]
    public void The_sea_turns_when_it_is_told_to()
    {
        Match match = Match.ForTrial(null, null);
        SeaClock sea = match.World.Map.Clock;
        Assert.Equal(TidePhase.Ebb, sea.Phase(match.World.Tick));
        sea.Shift(Tide.FloodAt + 10 - sea.At(match.World.Tick));
        Assert.Equal(TidePhase.Flood, sea.Phase(match.World.Tick));
        // The next one begins with its own sea.
        Assert.Equal(TidePhase.Ebb, Match.ForTrial(null, null).World.Map.Clock.Phase(0));
        Assert.Equal(TidePhase.Ebb, new Match(MatchSetup.Duel(1, null, null)).World.Map.Clock.Phase(0));
    }

    [Fact]
    public void Its_map_is_in_no_list()
    {
        Assert.DoesNotContain(MapFile.All, m => m.Id == MapFile.Armoury.Id);
        Assert.Equal(MapFile.Armoury, MapFile.Plan(MapFile.Armoury.Title));
    }
}
