using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Buildings that work on several jobs at the same time.</summary>
public class AtOnceTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Plant = Types.Find("fusion-plant"), Hangar = Types.Find("war-hangar"), Extractor = Types.Find("brine-extractor"), Skiff = Types.Find("skiff-lancer");
    private readonly Match _match = new(Today.Bases(1) with { StartMoney = 50_000 });
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];
    private int Hall => Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).IsCore);

    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private void Set(int count, byte player = 0) => _match.Give(new Command(player, OrderKind.SetAtOnce, count, -1, []));
    private void Build(int type, int maker) => _match.Give(new Command(0, OrderKind.Build, -1, -1, [World.IdOf(maker)], Type: type));

    [Fact]
    public void One_by_one_unless_the_player_says_otherwise()
    {
        Build(Plant, Hall);
        Build(Extractor, Hall);
        Run(20);
        Assert.Equal((1, JobState.Working, JobState.Waiting, 0), (Me.AtOnce, Me.Queue[0].State, Me.Queue[1].State, Me.Queue[1].Work));
        Assert.Equal(Types[Plant].BuildTicks + Types[Extractor].BuildTicks - 20, _match.TicksLeft(0, 1));
    }

    [Fact]
    public void Two_are_made_together_and_a_third_waits_for_the_first_that_is_done()
    {
        Set(2);
        Build(Plant, Hall);
        Build(Extractor, Hall);
        Build(Plant, Hall);
        Run(1);
        Assert.Equal((JobState.Working, JobState.Working, JobState.Waiting), (Me.Queue[0].State, Me.Queue[1].State, Me.Queue[2].State));
        int plant = Types[Plant].BuildTicks, extractor = Types[Extractor].BuildTicks;
        Assert.Equal((plant - 1, extractor - 1, Math.Min(plant, extractor) + plant - 1), (_match.TicksLeft(0, 0), _match.TicksLeft(0, 1), _match.TicksLeft(0, 2)));
        Run(Math.Max(plant, extractor) - 1);
        Assert.Equal((true, true), (Me.Queue[0].Ready, Me.Queue[1].Ready));
        Assert.Equal(_match.PriceOf(0, Plant) + _match.PriceOf(0, Extractor), Me.Spent);
        Assert.Equal(1, _match.Players[1].AtOnce); // everybody decides for himself
    }

    [Fact]
    public void Fewer_at_once_lets_the_later_ones_wait_with_what_is_done()
    {
        Set(30);
        Build(Plant, Hall);
        Build(Extractor, Hall);
        Run(50);
        int done = Me.Queue[1].Work;
        Set(1);
        Run(50);
        Assert.Equal((JobState.Waiting, done, true), (Me.Queue[1].State, Me.Queue[1].Work, done > 0));
        Assert.True(Me.Queue[0].Work > done);
    }

    [Fact]
    public void Many_units_that_are_ready_in_the_same_tick_drive_apart()
    {
        int home = World.Map.Home(0, Mover.Land);
        int hangar = World.Add(Hangar, 0, Enumerable.Range(0, Grid.Cells).Where(c => _match.CheckPlace(0, Hangar, c, false) == Site.Fine).MinBy(c => Math.Abs(c % Grid.Width - home % Grid.Width) + Math.Abs(c / Grid.Width - home / Grid.Width)));
        World.Add(Plant, 0, Enumerable.Range(0, Grid.Cells).Where(c => _match.CheckPlace(0, Plant, c, false) == Site.Fine).MinBy(c => Math.Abs(c % Grid.Width - home % Grid.Width) + Math.Abs(c / Grid.Width - home / Grid.Width)));
        int before = _match.ArmySize(0);
        Set(30);
        for (int n = 0; n < 12; n++) Build(Skiff, hangar);
        Run(Types[Skiff].BuildTicks + 1);
        Assert.Equal((before + 12, 0), (_match.ArmySize(0), Me.Queue.Count));
        Run(40 * Tide.TicksPerSecond);
        int[] units = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.Type[i] == Skiff && World.Born[i] > 0)];
        Assert.Equal(12, units.Length);
        foreach (int a in units)
        {
            Assert.False(Math.Abs(World.X[a] - World.X[hangar]) < 8000 && Math.Abs(World.Y[a] - World.Y[hangar]) < 8000, "one is still inside");
            foreach (int b in units) if (a < b) Assert.True(Math.Abs(World.X[a] - World.X[b]) + Math.Abs(World.Y[a] - World.Y[b]) > 1500, $"{a} and {b} stand in each other");
        }
        Assert.All(units, i => Assert.False(World.IsMoving(i)));
    }

    [Fact]
    public void It_is_an_order_so_the_match_can_be_played_again()
    {
        Set(3);
        for (int n = 0; n < 3; n++) Build(n == 1 ? Extractor : Plant, Hall);
        Run(300);
        var again = new Match(_match.Setup, replay: true);
        foreach (int tick in Enumerable.Range(0, 300)) { foreach ((int at, Command order) in _match.Log) if (at == tick) again.Give(order); again.Step(); }
        Assert.Equal(_match.Fingerprint(), again.Fingerprint());
    }
}
