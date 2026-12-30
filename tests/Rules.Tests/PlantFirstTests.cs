using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>A power plant that is ordered while power is short goes before everything else.</summary>
public class PlantFirstTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Plant = Types.Find("fusion-plant"), Extractor = Types.Find("brine-extractor"), Barracks = Types.All.First(t => t.Role == Role.Barracks && t.MadeBy.SequenceEqual(Types[Plant].MadeBy)).Index, Turret = Types.Find("sentinel-turret");
    private readonly Match _match = new(Today.Bases(1) with { StartMoney = 50_000 });
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];
    private int Hall => Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).IsCore);

    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private void Build(params int[] types) { foreach (int type in types) _match.Give(new Command(0, OrderKind.Build, -1, -1, [World.IdOf(Hall)], Type: type)); }
    private int[] Ordered => [.. Me.Queue.Select(j => j.Type)];
    private int PlaceFor(int type) => Enumerable.Range(0, Grid.Cells).Where(c => _match.CheckPlace(0, type, c, false) == Site.Fine).MinBy(c => Math.Abs(c % Grid.Width - World.CellOf(Hall) % Grid.Width) + Math.Abs(c / Grid.Width - World.CellOf(Hall) / Grid.Width));

    public PlantFirstTests()
    {
        Run(1);
        World.Add(Plant, 0, PlaceFor(Plant)); // barracks ask for one
        Run(1);
    }

    /// <summary>More turrets than the first plant can feed.</summary>
    private void TakePower()
    {
        while (!Me.LowPower) { Assert.True(World.Add(Turret, 0, PlaceFor(Turret)) >= 0); Run(1); }
    }

    [Fact]
    public void With_enough_power_it_waits_behind_the_others()
    {
        Assert.False(Me.LowPower);
        Build(Barracks, Plant);
        Run(1);
        Assert.Equal([Barracks, Plant], Ordered);
    }

    [Fact]
    public void What_was_begun_waits_and_loses_nothing()
    {
        TakePower();
        Build(Barracks);
        Run(60);
        (int work, int paid, int spent) = (Me.Queue[0].Work, Me.Queue[0].Paid, Me.Spent);
        Assert.True(work > 0 && paid > 0);
        Build(Plant, Barracks);
        Run(100);
        Assert.Equal([Plant, Barracks, Barracks], Ordered); // nothing else is moved
        Assert.Equal((JobState.Working, JobState.Waiting, work, paid), (Me.Queue[0].State, Me.Queue[1].State, Me.Queue[1].Work, Me.Queue[1].Paid));
        Assert.Equal(spent + Me.Queue[0].Paid, Me.Spent);
        Run(_match.TicksLeft(0, 0));
        Assert.True(Me.Queue[0].Ready);
        _match.Give(new Command(0, OrderKind.Place, PlaceFor(Plant), -1, [], Type: Plant));
        Run(5);
        Assert.Equal([Barracks, Barracks], Ordered);
        Assert.True(Me.Queue[0].State == JobState.Working && Me.Queue[0].Work > work);
        Run(_match.TicksLeft(0, 0));
        Assert.Equal((true, _match.PriceOf(0, Barracks)), (Me.Queue[0].Ready, Me.Queue[0].Paid));
    }

    [Fact]
    public void Plants_keep_their_order_among_each_other()
    {
        TakePower();
        Build(Barracks, Extractor, Plant);
        Run(50);
        int work = Me.Queue[0].Work;
        Build(Plant, Plant);
        Run(1);
        Assert.Equal([Plant, Plant, Plant, Barracks, Extractor], Ordered);
        Assert.True(Me.Queue[0].Work > work && Me.Queue[1].Work == 0 && Me.Queue[2].Work == 0);
    }

    [Fact]
    public void A_plant_from_before_the_shortage_is_not_overtaken()
    {
        Build(Plant, Extractor, Plant, Barracks);
        Run(50);
        int work = Me.Queue[0].Work;
        TakePower();
        Assert.Equal([Plant, Extractor, Plant, Barracks], Ordered); // it is the order that moves something, not the shortage
        Build(Plant);
        Run(1);
        Assert.Equal([Plant, Plant, Plant, Extractor, Barracks], Ordered);
        Assert.True(Me.Queue[0].Work > work && Me.Queue[1].Work == 0);
    }

    [Fact]
    public void A_building_that_waits_for_its_place_does_not_hold_it_up()
    {
        TakePower();
        Build(Barracks);
        Run(2);
        Run(_match.TicksLeft(0, 0));
        Assert.True(Me.Queue[0].Ready);
        Build(Plant);
        Run(40);
        Assert.Equal((Plant, JobState.Working, true), (Me.Queue[0].Type, Me.Queue[0].State, Me.Queue[0].Work > 0));
        Assert.Equal((Barracks, JobState.Ready), (Me.Queue[1].Type, Me.Queue[1].State));
        int stood = Enumerable.Range(0, World.Count).Count(i => World.Alive[i] && World.Type[i] == Barracks);
        _match.Give(new Command(0, OrderKind.Place, PlaceFor(Barracks), -1, [], Type: Barracks));
        Run(1);
        Assert.Equal(stood + 1, Enumerable.Range(0, World.Count).Count(i => World.Alive[i] && World.Type[i] == Barracks));
        Assert.Equal([Plant], Ordered);
    }

    [Fact]
    public void A_job_without_money_waits_and_no_longer_says_that_the_money_is_gone()
    {
        TakePower();
        Build(Barracks);
        Run(20);
        Me.Money = 0;
        Run(20);
        Assert.Equal(JobState.NoMoney, Me.Queue[0].State);
        Me.Money = 50_000;
        Build(Plant);
        Run(2);
        Assert.Equal((JobState.Working, JobState.Waiting), (Me.Queue[0].State, Me.Queue[1].State));
    }

    [Fact]
    public void Defences_go_on_beside_it_and_every_army_has_such_a_plant()
    {
        TakePower();
        Build(Turret, Plant);
        Run(5);
        Assert.Equal([Plant, Turret], Ordered);
        Assert.All(Me.Queue, j => Assert.Equal(JobState.Working, j.State));
        Assert.All(new[] { "nato", "soviet" }, army => Assert.Contains(Types.All, t => t.Role == Role.Power && t.Army.ToString().Equals(army, StringComparison.OrdinalIgnoreCase)));
    }
}
