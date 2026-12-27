using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Soldiers in buildings in whole matches: forts, allies, the fog, saves, every sea, and a computer that clears a house.</summary>
public class HouseMatchTests
{
    /// <summary>Nobody does anything by himself.</summary>
    private static Match People(string map, string teams = "1v1", SeaSpeed sea = SeaSpeed.Normal)
    {
        MatchSetup setup = MatchSetup.Teams(4, map, teams) with { Sea = sea };
        return new Match(setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] });
    }
    private static void Run(Match match, double seconds, Func<bool>? done = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond && done?.Invoke() != true; t++) match.Step(); }
    private static House Villa(Match match) => match.World.Map.Houses.First(h => !h.IsWall && h.Room >= 4 && h.Doors.All(d => match.World.Map.NeverCloses(Mover.Land, d)) && match.World.Map.Plan.Starts.Length > 0 && FarFromAll(match, h));
    private static bool FarFromAll(Match match, House h) => Enumerable.Range(0, match.World.Count).All(i => !match.World.Alive[i] || Math.Abs(match.World.X[i] - h.X) > 220_000 || Math.Abs(match.World.Y[i] - h.Y) > 220_000);
    private static int Put(Match match, string type, byte player, int cell) => match.World.Add(match.World.Types.Find(type), player, cell);
    private static void Enter(Match match, House h, params int[] units) => match.Give(new Command(match.World.Player[units[0]], OrderKind.Enter, h.Cells[0], -1, [.. units.Select(match.World.IdOf)]));
    private static int Inside(Match match, House h, int side) => Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i] && match.World.HouseOf(i) == h.Index && match.World.Team[i] == side);

    [Fact]
    public void The_wall_of_a_fort_takes_soldiers_in_and_never_falls()
    {
        Match match = People("Great Delta");
        House wall = match.World.Map.Houses.First(h => h.IsWall && h.Room >= 4);
        int[] men = [.. wall.Windows.Take(2).Select(w => Put(match, "riflemen", 0, w))];
        Run(match, 1);
        Assert.All(men, i => Assert.Equal(wall.Index, match.World.HouseOf(i)));
        match.World.HurtHouse(wall.Index, 100_000_000);
        Assert.False(match.World.IsRuin(wall.Index));
        Assert.Equal(2, Inside(match, wall, 0));
    }

    [Fact]
    public void Allies_share_a_house_and_do_not_fight_in_it()
    {
        Match match = People("Nile Delta", "2v2");
        World world = match.World;
        House h = Villa(match);
        byte friend = (byte)Enumerable.Range(1, 3).First(p => match.Setup.Players[p].Side == match.Setup.Players[0].Side);
        int own = Put(match, "riflemen", 0, h.Windows[0]), his = Put(match, "riflemen", friend, h.Windows[1]);
        Run(match, 10);
        Assert.Equal(2, Inside(match, h, world.Team[own]));
        Assert.Equal(h.Room - 2, world.RoomFor(world.Team[own], h.Index));
        Assert.True(!world.IsStormed(h.Index) && world.Health[own] == world.TypeOf(own).Health * 100 && world.Health[his] == world.TypeOf(his).Health * 100);
        // Coming out is an order for one's own soldiers only.
        match.Give(new Command(0, OrderKind.Leave, -1, -1, [world.IdOf(own), world.IdOf(his)]));
        Run(match, 12);
        Assert.True(!world.IsInside(own) && world.IsInside(his));
    }

    [Fact]
    public void A_house_that_falls_out_of_sight_is_not_known()
    {
        Match match = People("Nile Delta");
        World world = match.World;
        House h = Villa(match);
        Run(match, 1);
        world.HurtHouse(h.Index, 100_000_000);
        Run(match, 2);
        TeamView view = world.Views[world.Team[Enumerable.Range(0, world.Count).First(i => world.Player[i] == 0)]];
        Assert.True(world.IsRuin(h.Index) && !view.KnowsRuin(h.Index));
        Assert.Equal(h.Room, view.RoomIn(h.Index));
        // An order to go in tells nothing: he goes there and finds out.
        int man = Put(match, "riflemen", 0, h.Doors[0]);
        Enter(match, h, man);
        Run(match, 0.05);
        Assert.Equal(OrderKind.Enter, world.Order[man]);
        Run(match, 2);
        Assert.True(view.KnowsRuin(h.Index) && view.RoomIn(h.Index) == 0);
    }

    [Theory]
    [InlineData(SeaSpeed.Normal)]
    [InlineData(SeaSpeed.VerySlow)]
    [InlineData(SeaSpeed.LowWater)]
    [InlineData(SeaSpeed.HighWater)]
    public void Everything_goes_on_after_loading_at_every_sea(SeaSpeed sea)
    {
        MatchSetup setup = MatchSetup.Teams(4, "Great Delta", "1v1") with { Sea = sea };
        (Match match, MatchState state) = StateTests.Play(setup with { Players = [.. setup.Players.Select(p => p with { Computer = null })] }, 20);
        World world = match.World;
        House[] near = [.. world.Map.Houses.Where(h => !h.IsWall && h.Room >= 4 && FarFromAll(match, h) && h.Doors.All(d => world.Map.NeverCloses(Mover.Land, d)))];
        House held = near[0], burnt = near.First(h => h.Index != held.Index && world.Map.Between(h.Cells[0], held.Cells[0]) > 30_000L * 30_000);
        foreach (int window in held.Windows.Take(2)) Put(match, "riflemen", 0, window);
        foreach (int window in burnt.Windows.Take(2)) Put(match, "riflemen", 0, window);
        Run(match, 1);
        int[] storm = [.. Enumerable.Range(0, 4).Select(_ => Put(match, "riflemen", 1, held.Doors[1]))];
        Enter(match, held, storm);
        int stoker = Put(match, "stoker", 1, burnt.Doors[0]);
        match.Give(new Command(1, OrderKind.ForceFire, burnt.Cells[0], -1, [world.IdOf(stoker)]));
        var copies = new List<Match>();
        bool stormed = false, burns = false;
        for (int t = 0; t < 40 * Tide.TicksPerSecond; t++)
        {
            bool newStorm = !stormed && world.IsStormed(held.Index), newFire = !burns && world.Burns(burnt.Index);
            if (newStorm || newFire || t == 700) copies.Add(MatchState.Load(state.Save()).Match);
            (stormed, burns) = (stormed || newStorm, burns || newFire);
            match.Step();
            foreach (Match copy in copies) copy.Step();
        }
        Assert.True(stormed && burns, $"stormed {stormed}, burns {burns}");
        Assert.True(copies.Count >= 2);
        foreach (Match copy in copies) StateTests.Same(match, copy, "with soldiers in houses");
    }

    [Theory]
    [InlineData("stoker", 2)]
    [InlineData("halberd", 4)]
    public void A_computer_clears_a_house(string type, int many)
    {
        MatchSetup setup = MatchSetup.Teams(4, "Nile Delta", "1v1", BotLevel.Medium);
        var match = new Match(setup with { Players = [setup.Players[0] with { Computer = null }, setup.Players[1]] });
        World world = match.World;
        House h = Villa(match);
        int[] men = [.. h.Windows.Take(2).Select(w => Put(match, "riflemen", 0, w))];
        Run(match, 2);
        int[] doors = [.. h.Doors.Take(many)];
        foreach (int door in doors) Put(match, type, 1, door);
        bool burnt = false;
        Run(match, 60, () => { burnt |= world.Burns(h.Index); return match.Winner >= 0 || Inside(match, h, world.Team[men[0]]) == 0; });
        Assert.Equal(0, Inside(match, h, world.Team[men[0]]));
        Assert.Equal(type == "stoker", burnt);
    }
}
