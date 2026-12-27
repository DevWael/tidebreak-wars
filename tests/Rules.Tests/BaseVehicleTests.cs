using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A vehicle that becomes a base anywhere, and the circle around a base in which one builds.</summary>
public class BaseVehicleTests
{
    private const int Second = Tide.TicksPerSecond;
    private readonly Match _match = new(Today.Bases(1) with { MapKnown = true });
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];

    private int Own(Role role) => _match.Own(0, role);
    private int[] Mine(Role role) => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).Role == role)];
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private int Home => World.Map.Home(0, Mover.Land);
    /// <summary>The place nearest to the base for which something is true.</summary>
    private int Near(Func<int, bool> wanted) => Enumerable.Range(0, World.Map.Cells).Where(c => World.Map.Has(c) && wanted(c)).OrderBy(c => World.Map.Between(c, Home)).First();
    private int Vehicle() => World.Add(Own(Role.BaseVehicle), 0, Home + 14);
    private void Give(OrderKind kind, int cell, int unit, bool legs = false) => _match.Give(new Command(0, kind, cell, -1, [World.IdOf(unit)], Legs: legs));
    /// <summary>A place well outside the first circle, and dry.</summary>
    private int Outside(int vehicle) => Near(c => World.Map.Between(c, Home) > 150_000L * 150_000 && World.Map.NeverCloses(Mover.Land, c) && _match.CheckUnfold(0, vehicle, c, false) == Site.Fine);

    [Fact]
    public void It_drives_out_unfolds_and_carries_buildings_there()
    {
        World.KeepEvents = true;
        // The only other high ground of this small map is that of the enemy, so his guns have to go.
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == 1 && World.TypeOf(i).Damage > 0) World.Remove(i);
        int vehicle = Vehicle(), cell = Outside(vehicle), plant = Own(Role.Power);
        World.Health[vehicle] /= 2;
        Give(OrderKind.Unfold, cell, vehicle);
        for (int t = 0; t < 180 * Second && Mine(Role.Command).Length < 2; t++) Run(1);
        int second = Mine(Role.Command).Single(i => World.CellOf(i) == cell);
        Assert.Empty(Mine(Role.BaseVehicle));
        Assert.InRange(World.Health[second], World.TypeOf(second).Health * 48, World.TypeOf(second).Health * 52);
        // For ten seconds it does nothing.
        Assert.True(World.IsStopped(second));
        Assert.DoesNotContain(Enumerable.Range(0, World.Map.Cells), c => World.Map.Between(c, cell) < 40_000L * 40_000 && _match.CheckPlace(0, plant, c, false) == Site.Fine);
        Run(World.FoldTicks - 5);
        Assert.True(World.IsFolding(second));
        Run(10);
        Assert.False(World.IsStopped(second));
        Assert.Contains(World.Events, e => e.Kind == EventKind.Unfolded && e.Unit == second);
        Assert.Contains(Enumerable.Range(0, World.Map.Cells), c => World.Map.Between(c, cell) < 40_000L * 40_000 && _match.CheckPlace(0, plant, c, false) == Site.Fine);
    }

    [Fact]
    public void One_that_a_magnet_holds_unfolds_only_when_it_is_free()
    {
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).Damage > 0) World.Remove(i); // they would shoot the crane
        int vehicle = Vehicle(), crane = World.Add(World.Types.Find("magnet-crane"), 1, World.CellOf(vehicle) + 20);
        _match.Give(new Command(1, OrderKind.Attack, -1, World.IdOf(vehicle), [World.IdOf(crane)]));
        for (int t = 0; t < 10 * Second && World.HolderOf(vehicle) < 0; t++) Run(1);
        Assert.Equal(crane, World.HolderOf(vehicle));
        while (World.CrossingOf(vehicle) != Crossing.None) Run(1);
        int here = World.CellOf(vehicle), cell = Enumerable.Range(0, World.Map.Cells).Where(c => World.Map.Has(c) && _match.CheckUnfold(0, vehicle, c, false) == Site.Fine).OrderBy(c => World.Map.Between(c, here)).First();
        Assert.InRange(World.Map.Between(cell, here), 0, 7_000L * 7_000);
        Give(OrderKind.Unfold, cell, vehicle);
        Run(2 * Second);
        Assert.True(World.Alive[vehicle] && World.HolderOf(vehicle) == crane);
        World.Remove(crane);
        for (int t = 0; t < 30 * Second && Mine(Role.Command).Length < 2; t++) Run(1);
        Assert.Equal(2, Mine(Role.Command).Length);
    }

    [Fact]
    public void It_folds_up_with_the_same_health_and_leaves_the_rest_standing()
    {
        int hall = Mine(Role.Command)[0], plant = World.Add(Own(Role.Power), 0, Near(c => _match.CheckPlace(0, Own(Role.Power), c, false) == Site.Fine));
        World.Health[hall] = World.Health[hall] * 3 / 4;
        Me.Queue.Add(new Job(Own(Role.Barracks), World.IdOf(hall), 200, 100));
        int money = Me.Money;
        Give(OrderKind.FoldUp, 1, hall);
        Run(World.FoldTicks + 2);
        int vehicle = Assert.Single(Mine(Role.BaseVehicle));
        Assert.Empty(Mine(Role.Command));
        Assert.InRange(World.Health[vehicle], World.TypeOf(vehicle).Health * 74, World.TypeOf(vehicle).Health * 76);
        Assert.True(World.Alive[plant]);
        Assert.Empty(Me.Queue);
        Assert.InRange(Me.Money, money + 195, money + 250);
        // He has a base to come, so he needs no new one, and he is not out.
        Assert.False(_match.LacksCommand(0));
        Assert.Equal(Lack.NoMaker, _match.WhyNot(0, Own(Role.Power)));
        World.Remove(plant);
        Run(5);
        Assert.Equal(-1, _match.Winner);
        // Without the vehicle he is.
        World.Remove(vehicle);
        Run(2);
        Assert.Equal(1, _match.Winner);
    }

    [Fact]
    public void Turning_round_halfway_takes_as_long_as_it_has_taken()
    {
        int hall = Mine(Role.Command)[0];
        Give(OrderKind.FoldUp, 1, hall);
        Run(60);
        Give(OrderKind.FoldUp, 0, hall);
        Run(30);
        Assert.True(World.IsFolding(hall));
        Run(35);
        Assert.False(World.IsFolding(hall));
        Assert.Equal(hall, Mine(Role.Command).Single());
    }

    [Fact]
    public void A_new_order_takes_the_place_of_the_old_one()
    {
        int vehicle = Vehicle(), cell = Outside(vehicle);
        Give(OrderKind.Unfold, cell, vehicle);
        Give(OrderKind.Move, Home + 20, vehicle); // in the same tick
        Run(5);
        Assert.Empty(_match.Settlers);
        Give(OrderKind.Unfold, cell, vehicle);
        Run(20);
        Assert.Single(_match.Settlers);
        Give(OrderKind.None, -1, vehicle);
        Run(60 * Second);
        Assert.Empty(_match.Settlers);
        Assert.Single(Mine(Role.BaseVehicle));
    }

    [Fact]
    public void It_does_not_unfold_where_a_base_does_not_fit_or_it_cannot_go()
    {
        int vehicle = Vehicle();
        World.KeepEvents = true;
        int sea = Near(c => World.Map.NeverCloses(Mover.Ship, c) && World.Map.FootingOf(World.Types[Own(Role.Command)], c, rough: true) == Footing.Deep);
        Assert.Equal((Site.NeedsLand, Site.NoWay), (_match.CheckUnfold(0, vehicle, sea, false), _match.CheckUnfold(0, vehicle, sea, true)));
        Assert.Equal(Site.Taken, _match.CheckUnfold(0, vehicle, Home, false));
        Give(OrderKind.Unfold, sea, vehicle);
        Run(1);
        Assert.Contains(World.Events, e => e.Kind == EventKind.Refused);
        Assert.Empty(_match.Settlers);
    }

    [Fact]
    public void Only_base_buildings_carry_the_base()
    {
        foreach (UnitType type in World.Types.All) Assert.Equal(type.Role == Role.Command ? 120_000 : 0, type.BuildRange);
        int plant = Own(Role.Power), edge = Enumerable.Range(0, World.Map.Cells).Where(c => _match.CheckPlace(0, plant, c, false) == Site.Fine).MaxBy(c => World.Map.Between(c, Home));
        World.Add(plant, 0, edge);
        Run(2);
        foreach (int cell in Enumerable.Range(0, World.Map.Cells))
            if (_match.CheckPlace(0, plant, cell, false) == Site.Fine) Assert.True(World.Map.Between(cell, Home) <= 122_000L * 122_000);
    }

    [Fact]
    public void Both_unions_have_one_and_it_becomes_the_base_of_its_own()
    {
        foreach (string union in (string[])["nato", "soviet"])
        {
            int vehicle = World.Types.Find(union, Role.BaseVehicle), command = World.Types.Find(union, Role.Command);
            Assert.Equal((command, vehicle), (_match.BaseOf(vehicle), _match.VehicleOf(command)));
            Assert.Equal([World.Types.Find(union, Role.Factory)], World.Types[vehicle].MadeBy);
        }
    }

    [Theory]
    [InlineData(40)]
    [InlineData(-1)]
    public void A_saved_match_goes_on_with_it(int unfolds)
    {
        MatchSetup setup = Today.Bases(3) with { MapKnown = true };
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        int vehicle = match.World.Add(match.Own(0, Role.BaseVehicle), 0, Home + 14), type = match.Own(0, Role.Command);
        int cell = Enumerable.Range(0, match.World.Map.Cells).Where(c => match.CheckUnfold(0, vehicle, c, false) == Site.Fine).OrderBy(c => match.World.Map.Between(c, match.World.CellOf(vehicle))).First();
        match.Give(new Command(0, OrderKind.Unfold, cell, -1, [match.World.IdOf(vehicle)]));
        if (unfolds < 0) for (int t = 0; t < 20; t++) match.Step();
        else
        {
            while (Enumerable.Range(0, match.World.Count).Count(i => match.World.Alive[i] && match.World.Player[i] == 0 && match.World.Type[i] == type) < 2) match.Step();
            for (int t = 0; t < unfolds; t++) match.Step();
        }
        Match loaded = MatchState.Load(state.Save()).Match;
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
        for (int t = 0; t < 60 * Second; t++) { match.Step(); loaded.Step(); }
        Assert.Equal(match.Fingerprint(), loaded.Fingerprint());
    }
}
