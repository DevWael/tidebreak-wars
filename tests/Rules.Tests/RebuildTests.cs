using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Who loses his last command structure can build a new one from whatever is left that makes something.</summary>
public class RebuildTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private const int Second = Tide.TicksPerSecond;

    private readonly bool _soviet;
    private Match _match = null!;
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];

    public RebuildTests() => Start(false);
    private RebuildTests(bool soviet) => Start(_soviet = soviet);

    private void Start(bool soviet, string? map = null, bool known = true)
    {
        MatchSetup setup = map == null ? Today.Bases(1) : MatchSetup.Bases(1) with { Map = map };
        _match = new Match((setup with { MapKnown = known }).With(soviet ? "china" : "france", soviet ? "france" : "china"));
    }

    private int Own(Role role) => _match.Own(0, role);
    private int[] Mine(int type) => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.Type[i] == type)];
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private void Build(int type, int maker) => _match.Give(new Command(0, OrderKind.Build, -1, -1, [maker], Type: type));
    private int Place(int type)
    {
        int home = World.Map.Home(0, Mover.Land);
        return Enumerable.Range(0, World.Map.Cells).OrderBy(c => Math.Abs(c % World.Map.Width - home % World.Map.Width) + Math.Abs(c / World.Map.Width - home / World.Map.Width)).ToArray()
            .FirstOrDefault(c => _match.CheckPlace(0, type, c, false) == Site.Fine, -1); // that question takes long, so only until one is found
    }
    private int Add(Role role) { int slot = World.Add(Own(role), 0, Place(Own(role))); Assert.True(slot >= 0); return slot; }
    private void LoseCommand() { foreach (int i in Mine(Own(Role.Command))) World.Remove(i); }

    [Theory]
    [InlineData(false, Role.Barracks)]
    [InlineData(false, Role.Factory)]
    [InlineData(false, Role.Yard)]
    [InlineData(false, Role.Airfield)]
    [InlineData(true, Role.Barracks)]
    [InlineData(true, Role.Factory)]
    [InlineData(true, Role.Yard)]
    [InlineData(true, Role.Airfield)]
    public void Whatever_makes_something_makes_a_new_command_structure_and_then_everything_else(bool soviet, Role left)
    {
        var test = new RebuildTests(soviet);
        test.Rebuild(left);
    }

    private void Rebuild(Role left)
    {
        int command = Own(Role.Command), plant = Own(Role.Power), last = Add(left);
        Assert.Equal((Lack.NeedsBuilding, false), (left == Role.Factory ? Lack.NeedsBuilding : _match.WhyNot(0, command), _match.LacksCommand(0)));
        LoseCommand();
        Run(2);
        Assert.True(_match.LacksCommand(0));
        Assert.Equal((Lack.None, World.IdOf(last), -1), (_match.WhyNot(0, command), _match.MakerFor(0, command), _match.Missing(0, command)));
        Assert.Equal(Lack.NoMaker, _match.WhyNot(0, plant));
        int money = Me.Money;
        Build(command, World.IdOf(last));
        Build(command, World.IdOf(last)); // twice is once
        Run(1);
        Assert.Single(Me.Queue);
        Assert.Equal(Lack.OnlyOne, _match.WhyNot(0, command));
        Run(2 * Types[command].BuildTicks + 2); // without power it takes twice the time
        Assert.True(Me.Queue[0].Ready);
        Assert.InRange(money + 400 - Me.Money, _match.PriceOf(0, command), _match.PriceOf(0, command) + 400);
        int cell = Place(command);
        _match.Give(new Command(0, OrderKind.Place, cell, -1, [], Type: command));
        Run(2);
        Assert.Single(Mine(command));
        Assert.False(_match.LacksCommand(0));
        Assert.Equal((Lack.None, World.IdOf(Mine(command)[0])), (_match.WhyNot(0, plant), _match.MakerFor(0, plant)));
        // And a second one is made by the first again, with its needs.
        Assert.Equal(World.IdOf(Mine(command)[0]), _match.MakerFor(0, command));
    }

    [Fact]
    public void While_one_stands_nothing_else_makes_a_second()
    {
        int barracks = Add(Role.Barracks), command = Own(Role.Command);
        Assert.Equal(Lack.NeedsBuilding, _match.WhyNot(0, command));
        Build(command, World.IdOf(barracks));
        Run(1);
        Assert.Empty(Me.Queue);
    }

    [Fact]
    public void A_barracks_goes_on_with_its_squads_while_it_makes_the_command()
    {
        int barracks = Add(Role.Barracks), id = World.IdOf(barracks), command = Own(Role.Command), rifles = Own(Role.Rifles);
        for (int n = 0; n < 5; n++) Build(rifles, id);
        LoseCommand();
        Run(1);
        Build(command, id);
        Run(20);
        Assert.Equal(JobState.Working, Me.Queue.Single(j => j.Type == command).State);
        Assert.Equal(1, Me.Queue.Count(j => j.Type == rifles && j.State == JobState.Working));
    }

    [Fact]
    public void What_was_begun_is_paid_back_and_what_was_finished_waits_for_its_place()
    {
        World.KeepEvents = true;
        int barracks = Add(Role.Barracks), hall = World.IdOf(Mine(Own(Role.Command))[0]), plant = Own(Role.Power), turret = Own(Role.Turret);
        Me.Queue.Add(new Job(plant, hall, 700, 0, JobState.Ready));
        Me.Queue.Add(new Job(plant, hall, 300, 100));
        Me.Queue.Add(new Job(turret, hall, 50, 100));
        int money = Me.Money;
        LoseCommand();
        _match.Step();
        Assert.Equal([new Job(plant, World.IdOf(barracks), 700, 0, JobState.Ready)], Me.Queue);
        Assert.Equal(money + 350, Me.Money);
        // It keeps nobody from working, and it can be placed as soon as there is a base again to stand by.
        Build(Own(Role.Rifles), World.IdOf(barracks));
        Run(5);
        Assert.Equal(JobState.Working, Me.Queue[1].State);
        Assert.Equal(-1, Place(plant));
        World.Add(Own(Role.Command), 0, World.Map.Home(0, Mover.Land));
        Run(1);
        _match.Give(new Command(0, OrderKind.Place, Place(plant), -1, [], Type: plant));
        Run(2);
        Assert.Single(Mine(plant));
    }

    [Fact]
    public void The_player_is_told_once()
    {
        World.KeepEvents = true;
        Add(Role.Barracks);
        int hall = World.IdOf(Mine(Own(Role.Command))[0]), told = 0;
        Me.Queue.Add(new Job(Own(Role.Power), hall, 300, 100));
        LoseCommand();
        for (int t = 0; t < 100; t++)
        {
            World.Events.Clear();
            _match.Step();
            foreach (Event e in World.Events.Where(e => e.Kind == EventKind.CommandLost)) { told++; Assert.Equal((0, Own(Role.Command), 1, 300), (e.Unit, e.Other, e.X, e.Y)); }
        }
        Assert.Equal(1, told);
    }

    [Theory]
    [InlineData("falls")]
    [InlineData("sold")]
    [InlineData("captured")]
    public void The_work_goes_on_in_another_building_when_its_maker_is_gone(string how)
    {
        int barracks = Add(Role.Barracks), factory = Add(Role.Factory), command = Own(Role.Command);
        LoseCommand();
        Run(1);
        Build(command, World.IdOf(barracks));
        Run(200);
        int done = Me.Queue[0].Work;
        if (how == "falls") World.Remove(barracks);
        else if (how == "sold") _match.Give(new Command(0, OrderKind.Sell, -1, -1, [World.IdOf(barracks)]));
        else World.Handovers.Add((barracks, 1));
        Run(2);
        Assert.Equal(World.IdOf(factory), Me.Queue[0].Maker);
        Assert.True(Me.Queue[0].Work >= done && done > 0);
    }

    [Fact]
    public void The_work_goes_on_in_a_dry_building_when_the_sea_stops_its_maker()
    {
        int barracks = Add(Role.Barracks), factory = Add(Role.Factory), command = Own(Role.Command);
        LoseCommand();
        Run(1);
        Build(command, World.IdOf(barracks));
        Run(100);
        int done = Me.Queue[0].Work;
        World.Offline[barracks] = true;
        Run(1);
        Assert.Equal(World.IdOf(factory), Me.Queue[0].Maker);
        Assert.True(Me.Queue[0].Work >= done && done > 0);
    }

    [Fact]
    public void It_gets_its_money_before_squads_that_were_ordered_earlier()
    {
        int id = World.IdOf(Add(Role.Barracks)), command = Own(Role.Command);
        for (int n = 0; n < 5; n++) Build(Own(Role.Rifles), id);
        LoseCommand();
        Run(1);
        Build(command, id);
        Run(1);
        Assert.Equal(command, Me.Queue[0].Type);
        Me.Money = 0;
        int squads = Me.Queue[1].Work;
        Run(20 * Second);
        Assert.Equal(squads, Me.Queue[1].Work);
        Assert.InRange(Me.Money, 0, 3);
    }

    [Fact]
    public void The_question_for_a_place_does_not_betray_a_hidden_enemy()
    {
        Start(false, Map.WaddenSea, known: false);
        Run(25);
        int command = Own(Role.Command), home = World.Map.Home(0, Mover.Land), yard = World.Add(Own(Role.Yard), 0, World.Map.Harbour(0));
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == 0 && i != yard) World.Remove(i);
        Run(40);
        int tank = World.Add(_match.Own(1, Role.Tank), 1, home);
        Run(2);
        Assert.False(World.Views[0].CanSee(tank));
        Assert.Equal(Site.Fine, _match.CheckPlace(0, command, home, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Sold_or_captured_it_tells_what_came_back(bool sold)
    {
        World.KeepEvents = true;
        Add(Role.Barracks);
        int hall = Mine(Own(Role.Command))[0];
        Build(Own(Role.Power), World.IdOf(hall));
        Run(100);
        int paid = Me.Queue[0].Paid, stopped = -1, back = -1;
        if (sold) _match.Give(new Command(0, OrderKind.Sell, -1, -1, [World.IdOf(hall)])); else World.Handovers.Add((hall, 1));
        for (int t = 0; t < 3; t++)
        {
            World.Events.Clear();
            _match.Step();
            foreach (Event e in World.Events) if (e.Kind == EventKind.CommandLost) (stopped, back) = (e.X, e.Y);
        }
        Assert.Equal(1, stopped);
        Assert.InRange(back, paid, paid + 10);
    }

    [Fact]
    public void Of_two_in_the_queue_the_finished_one_stays()
    {
        Add(Role.Barracks);
        int command = Own(Role.Command), hall = World.IdOf(Mine(command)[0]);
        Me.Queue.Add(new Job(command, hall));
        Me.Queue.Add(new Job(command, hall, 3500, 120_000, JobState.Ready));
        LoseCommand();
        Run(1);
        Assert.True(Assert.Single(Me.Queue).Ready);
    }

    [Fact]
    public void Who_takes_the_old_one_back_gets_the_money_for_the_new_one_back()
    {
        int id = World.IdOf(Add(Role.Barracks)), command = Own(Role.Command), old = World.CellOf(Mine(command)[0]), money = Me.Money;
        LoseCommand();
        Run(1);
        Build(command, id);
        Run(100);
        World.Add(command, 0, old);
        Run(2);
        Assert.Empty(Me.Queue);
        Assert.InRange(Me.Money, money, money + 20);
    }

    [Fact]
    public void A_command_structure_of_the_other_union_makes_a_new_own_one_but_does_not_count_as_one()
    {
        LoseCommand();
        int taken = World.Add(_match.Own(1, Role.Command), 0, Place(Own(Role.Command)) is >= 0 and var c ? c : World.Map.Home(0, Mover.Land));
        Run(1);
        Assert.True(_match.LacksCommand(0));
        Assert.Equal((Lack.NoMaker, World.IdOf(taken)), (_match.WhyNot(0, Own(Role.Power)), _match.MakerFor(0, Own(Role.Command))));
    }

    [Fact]
    public void Without_money_and_extractors_there_is_a_way_back()
    {
        int barracks = Add(Role.Barracks), command = Own(Role.Command);
        LoseCommand();
        Me.Money = 0;
        Build(command, World.IdOf(barracks));
        Run(60 * Second + 1);
        Assert.InRange(Me.Earned, 149, 151);
        Run(26 * 60 * Second);
        Assert.True(Me.Queue[0].Ready);
    }

    [Fact]
    public void The_last_building_that_makes_something_still_decides()
    {
        int barracks = Add(Role.Barracks);
        Add(Role.Power);
        LoseCommand();
        Build(Own(Role.Command), World.IdOf(barracks));
        Run(5);
        Assert.Equal(-1, _match.Winner);
        World.Remove(barracks);
        Run(1);
        Assert.Equal(1, _match.Winner);
    }

    public static TheoryData<string> Maps => [.. MapFile.All.Select(m => m.Title)];

    /// <summary>The yard floats in the harbour. From there the old place on the high ground is in reach, without sea legs.</summary>
    [Theory]
    [MemberData(nameof(Maps))]
    public void There_is_a_place_for_it_on_every_map_when_only_the_yard_is_left(string map)
    {
        Start(false, map, known: false);
        Run(25);
        int command = Own(Role.Command), yard = World.Add(Own(Role.Yard), 0, World.Map.Harbour(0));
        Assert.True(yard >= 0);
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == 0 && i != yard) World.Remove(i);
        Run(25);
        Assert.True(_match.LacksCommand(0));
        Assert.True(Place(command) >= 0, string.Join(", ", Enumerable.Range(0, World.Map.Cells).GroupBy(c => _match.CheckPlace(0, command, c, false)).Select(g => $"{g.Key} {g.Count()}")));
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void The_computer_goes_back_to_the_high_ground_from_the_yard(string map)
    {
        _match = new Match(MatchSetup.Bases(1, BotLevel.Medium) with { Map = map });
        Run(25);
        int command = Own(Role.Command), yard = World.Add(Own(Role.Yard), 0, World.Map.Harbour(0));
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && World.Player[i] == 0 && i != yard) World.Remove(i);
        Me.Queue.Clear();
        for (int t = 0; t < 5 * 60 * Second && Mine(command).Length == 0; t++) _match.Step();
        Assert.Equal(Footing.Dry, _match.GroundUnder(command, World.CellOf(Assert.Single(Mine(command)))));
    }

    [Theory]
    [InlineData(BotLevel.Easy)]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Hard)]
    [InlineData(BotLevel.Admiral)]
    public void The_computer_builds_a_new_one_and_goes_on(BotLevel level)
    {
        // Its opponent does nothing, so a single boat can beat it early. With this seed that takes long enough. A match that is over stands still: nothing may wait for its clock then.
        _match = new Match(Today.Bases(4, level));
        while (_match.Winner < 0 && World.Tick < 20 * 60 * Second && Mine(Own(Role.Barracks)).Length == 0) _match.Step();
        LoseCommand();
        int from = World.Tick, plants = Mine(Own(Role.Power)).Length;
        while (_match.Winner < 0 && World.Tick < from + 8 * 60 * Second && Mine(Own(Role.Command)).Length == 0) _match.Step();
        Assert.Equal(-1, _match.Winner);
        Assert.Single(Mine(Own(Role.Command)));
        int buildings = Buildings();
        Run(4 * 60 * Second);
        Assert.True(Buildings() > buildings);

        int Buildings() => Enumerable.Range(0, World.Count).Count(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).IsBuilding);
    }

    /// <summary>
    /// A computer that has only a second base far from its first one went on looking for a place for its turret at the old front. The turret was
    /// never placed, and everything finished behind it waited too: 35,000 in the pocket, five buildings ready, and nothing done for ten minutes.
    /// </summary>
    [Fact]
    public void A_computer_builds_on_in_its_second_base_when_the_first_is_gone()
    {
        _match = new Match(new MatchSetup(5, [new PlayerSetup(0, BotLevel.Hard, Country: "iran", Start: 0), new PlayerSetup(1, BotLevel.Hard, Country: "egypt", Start: 1)], Map: "Great Delta", Mode: MatchMode.Bases));
        const byte player = 1;
        Run(3 * 60 * Second);
        int start = Enumerable.Range(2, World.Map.Plan.Starts.Length - 2).MaxBy(s => World.Map.Between(World.Map.Home(s, Mover.Land), World.Map.Home(World.StartOf(player), Mover.Land)));
        int[] old = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == player)];
        Assert.True(World.Add(_match.Own(player, Role.Command), player, World.Map.Home(start, Mover.Land)) >= 0);
        foreach (int i in old) World.Remove(i);
        // Its rival looks on.
        foreach (int i in Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && !World.TypeOf(i).IsBuilding).ToArray()) World.Remove(i);
        PlayerState it = _match.Players[player];
        it.Money = 20_000;
        it.Queue.Clear();
        int turret = _match.Own(player, Role.Turret), command = Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == player && World.TypeOf(i).Role == Role.Command);
        it.Queue.Add(new Job(turret, World.IdOf(command), 0, Types[turret].BuildTicks, JobState.Ready));
        Run(4 * 60 * Second);
        int[] built = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == player && World.TypeOf(i).IsBuilding)];
        Assert.True(built.Length >= 5, $"{built.Length} buildings ({string.Join(" ", built.Select(i => World.TypeOf(i).Id))}), waiting: {string.Join(" ", it.Queue.Select(j => $"{Types[j.Type].Id} {j.State}"))}, money {it.Money}");
    }
}
