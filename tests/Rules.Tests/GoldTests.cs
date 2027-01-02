using TidebreakWars.NewCoast;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Gold on the map, the trucks that fetch it, and refineries that earn out of the base.</summary>
public class GoldTests
{
    private const int Second = Tide.TicksPerSecond;
    private readonly Match _match = new(People("Storm Coast", 2) with { MapKnown = true });
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];

    /// <summary>Four players, and nobody of them is a computer.</summary>
    private static MatchSetup People(string map, ulong seed) => new(seed, [.. Enumerable.Range(0, 4).Select(p => new PlayerSetup((byte)p, null))], Map: map, Mode: MatchMode.Bases);

    private int Own(Role role) => _match.Own(0, role);
    private int[] Mine(Role role) => [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).Role == role)];
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private bool RunUntil(Func<bool> done, int seconds) { for (int t = 0; t < seconds * Second && !done(); t++) _match.Step(); return done(); }
    private int Home => World.Map.Home(World.StartOf(0), Mover.Land);
    private int Nearest => Enumerable.Range(0, _match.Gold.Length).OrderBy(f => World.Map.Between(_match.Gold[f].Cell, Home)).First();
    private int Free(int type, int around, long from = 0) => Enumerable.Range(0, World.Map.Cells).Where(c => World.Map.Has(c) && World.Map.Between(c, around) < 150_000L * 150_000 && World.Map.Between(c, around) >= from * from).OrderBy(c => World.Map.Between(c, around)).ThenBy(c => c).First(c => _match.CheckPlace(0, type, c, false) == Site.Fine);
    private int Refinery() => World.Add(Own(Role.GoldRefinery), 0, Free(Own(Role.GoldRefinery), _match.Gold[Nearest].Cell));
    private int TruckBeside(int refinery)
    {
        int truck = World.Add(Own(Role.GoldTruck), 0, World.CellOf(refinery) + World.Map.South(World.StartOf(0)) * 14 * World.Map.Width);
        Run(Second + 4);
        Assert.NotNull(_match.TruckOf(truck));
        return truck;
    }

    [Theory]
    [InlineData("Salt Coast")]
    [InlineData("Northern Fjords")]
    [InlineData("Coral Isles")]
    [InlineData("Amber Estuary")]
    [InlineData("Ember Island")]
    [InlineData("Great Delta")]
    [InlineData("Storm Coast")]
    [InlineData("Sunken Harbour")]
    [InlineData("Crane Harbour")]
    public void The_seed_deals_gold_out_and_everybody_has_his_share(string map)
    {
        GoldField[] first = new Match(People(map, 5)).Gold, again = new Match(People(map, 5)).Gold, other = new Match(People(map, 6)).Gold;
        Assert.Equal(first.Select(g => (g.Size, g.Cell)), again.Select(g => (g.Size, g.Cell)));
        Assert.NotEqual(first.Select(g => g.Cell), other.Select(g => g.Cell));
        var match = new Match(People(map, 5));
        Map ground = match.World.Map;
        Assert.Equal(2 * ground.Plan.Starts.Length, first.Count(g => g.Size == GoldSize.Small));
        Assert.Equal(4, first.Count(g => g.Size == GoldSize.Large));
        Assert.Equal(1, first.Count(g => g.Size == GoldSize.Great));
        for (int s = 0; s < ground.Plan.Starts.Length; s++) Assert.Equal(2, first.Count(g => g.Size == GoldSize.Small && ground.Between(g.Cell, ground.Home(s, Mover.Land)) < 230_000L * 230_000));
        foreach (GoldField field in first) Assert.DoesNotContain(ground.Vents, v => ground.Between(v.Cell, field.Cell) < 40_000L * 40_000);
    }

    [Fact]
    public void There_is_none_without_bases_for_two_or_with_unlimited_money()
    {
        Match[] without = [new(People("Storm Coast", 1) with { Mode = MatchMode.Vents }), new(People("Storm Coast", 1) with { UnlimitedMoney = true }), new(MatchSetup.Bases(1))];
        foreach (Match match in without)
        {
            Assert.Empty(match.Gold);
            Assert.False(match.HasGold);
            Assert.DoesNotContain(match.World.Types.All, t => t.Role is Role.GoldRefinery or Role.GoldTruck or Role.OilRefinery && match.HasBases && match.IsFor(0, t.Index));
        }
    }

    [Fact]
    public void A_truck_works_by_itself()
    {
        World.KeepEvents = true;
        int refinery = Refinery(), truck = TruckBeside(refinery), field = Nearest, before = _match.Gold[field].Left;
        Assert.True(RunUntil(() => Me.EarnedFrom(Source.Gold) > 0, 120));
        Assert.Equal(World.TypeOf(truck).Holds * Me.Bonus.Income / 100, Me.EarnedFrom(Source.Gold));
        Assert.Contains(World.Events, e => e.Kind == EventKind.GoldBrought && e.Unit == 0);
        Assert.InRange(before - _match.Gold[field].Left, World.TypeOf(truck).Holds - 120, World.TypeOf(truck).Holds);
        // And it drives out again without a word.
        Assert.True(RunUntil(() => Me.EarnedFrom(Source.Gold) >= 2 * World.TypeOf(truck).Holds * Me.Bonus.Income / 100, 120));
    }

    [Fact]
    public void A_hurt_truck_that_may_drive_to_repair_goes_on_with_its_round()
    {
        int truck = TruckBeside(Refinery());
        World.Add(World.Types.Find("war-hangar"), 0, Free(World.Types.Find("war-hangar"), Home));
        Assert.True(RunUntil(() => _match.TruckOf(truck)!.Value.Job == TruckJob.Digging, 90));
        World.Health[truck] = World.TypeOf(truck).Health * 30;
        _match.Give(new Command(0, OrderKind.SetCare, 1, -1, [World.IdOf(truck)]));
        Run(3 * Second);
        Assert.Equal(TruckJob.Digging, _match.TruckOf(truck)!.Value.Job);
        Assert.False(World.IsGoneForRepairs(truck));
        Assert.True(RunUntil(() => Me.EarnedFrom(Source.Gold) > 0, 120));
    }

    [Fact]
    public void Shot_at_it_drives_home_and_says_so_once()
    {
        World.KeepEvents = true;
        int truck = TruckBeside(World.Add(Own(Role.GoldRefinery), 0, Free(Own(Role.GoldRefinery), _match.Gold[Nearest].Cell, 45_000))); // not right at the gold: there it is home at once
        Assert.True(RunUntil(() => _match.TruckOf(truck)!.Value.Job == TruckJob.Digging, 90));
        World.Events.Clear();
        World.Harm(truck, 1000, -1);
        Run(5);
        Assert.Equal(TruckJob.Home, _match.TruckOf(truck)!.Value.Job);
        World.Harm(truck, 1000, -1);
        Run(5);
        Assert.Single(World.Events, e => e.Kind == EventKind.TruckHit);
    }

    /// <summary>One shot, and the truck of a player drove over the whole map to another field, although nobody was at the gold beside the base any more.</summary>
    [Fact]
    public void Shot_at_once_the_truck_of_a_person_goes_back_to_the_gold_beside_the_base()
    {
        int truck = TruckBeside(World.Add(Own(Role.GoldRefinery), 0, Free(Own(Role.GoldRefinery), _match.Gold[Nearest].Cell, 45_000)));
        Assert.True(RunUntil(() => _match.TruckOf(truck)!.Value.Job == TruckJob.Digging, 90));
        int field = _match.TruckOf(truck)!.Value.Field;
        World.Harm(truck, 100, -1);
        Run(5);
        for (int t = 0; t < 50 * Second && _match.TruckOf(truck)!.Value.Job != TruckJob.Digging; t++)
        {
            Assert.True(_match.TruckOf(truck)!.Value.Field is -1 || _match.TruckOf(truck)!.Value.Field == field, "it goes to another field");
            _match.Step();
        }
        Assert.Equal((TruckJob.Digging, field), (_match.TruckOf(truck)!.Value.Job, _match.TruckOf(truck)!.Value.Field));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Its_wreck_leaves_half_of_the_load(int later)
    {
        int truck = TruckBeside(Refinery());
        Assert.True(RunUntil(() => _match.TruckOf(truck)!.Value.Load > 300, 90));
        Run(later); // trucks are looked at every four ticks: it must not matter when it falls
        int load = _match.TruckOf(truck)!.Value.Load, lies = _match.Wrecks.Sum(w => w.Amount);
        World.Harm(truck, 10_000_000, -1);
        Run(6);
        Assert.False(World.Alive[truck]);
        Assert.InRange(_match.Wrecks.Sum(w => w.Amount) - lies, load / 2, load / 2 + World.Types[Own(Role.GoldTruck)].Cost);
        Assert.Empty(_match.Trucks);
    }

    [Fact]
    public void An_empty_field_grows_again_and_who_does_not_look_does_not_know()
    {
        GoldField field = _match.Gold.First(g => g.Size == GoldSize.Great);
        field.Left = 0;
        Run(2 * 60 * Second + 1);
        Assert.InRange(field.Left, field.Grows * 9 / 5, field.Grows * 11 / 5);
        Assert.False(World.Views[0].Sees(field.Cell));
        Assert.Equal(field.Full, field.Seen[0]);
        World.Add(Own(Role.Tank), 0, field.Cell);
        Run(2 * Second);
        Assert.InRange(field.Seen[0], 1, field.Full / 10);
        // Nobody looks any more, but everybody knows that it grows.
        int seen = field.Seen[0];
        foreach (int tank in Mine(Role.Tank)) World.Remove(tank);
        Run(2 * 60 * Second);
        Assert.False(World.Views[0].Sees(field.Cell));
        Assert.InRange(field.Seen[0], seen + field.Grows * 9 / 5, field.Left);
    }

    [Fact]
    public void The_player_can_choose_the_field_and_stop_the_truck()
    {
        int truck = TruckBeside(Refinery());
        int second = Enumerable.Range(0, _match.Gold.Length).Where(f => _match.Gold[f].Size == GoldSize.Small && f != Nearest).OrderBy(f => World.Map.Between(_match.Gold[f].Cell, Home)).First();
        _match.Give(new Command(0, OrderKind.Harvest, _match.Gold[second].Cell, -1, [World.IdOf(truck)]));
        Run(10);
        Assert.Equal(second, _match.TruckOf(truck)!.Value.Field);
        _match.Give(new Command(0, OrderKind.None, -1, -1, [World.IdOf(truck)]));
        Run(20 * Second);
        Assert.Equal(TruckJob.Rests, _match.TruckOf(truck)!.Value.Job);
        // In the pause two orders can come before the next tick: the last one counts.
        _match.Give(new Command(0, OrderKind.Harvest, _match.Gold[second].Cell, -1, [World.IdOf(truck)]));
        _match.Give(new Command(0, OrderKind.None, -1, -1, [World.IdOf(truck)]));
        Run(5);
        Assert.Equal(TruckJob.Rests, _match.TruckOf(truck)!.Value.Job);
        // Those of others do not listen.
        _match.Give(new Command(1, OrderKind.Harvest, _match.Gold[second].Cell, -1, [World.IdOf(truck)]));
        Run(5);
        Assert.Equal(TruckJob.Rests, _match.TruckOf(truck)!.Value.Job);
    }

    [Fact]
    public void Nobody_builds_in_the_gold_but_a_refinery_may_stand_beside_it()
    {
        Assert.Equal(Site.OnGold, _match.CheckPlace(0, Own(Role.Power), _match.Gold[Nearest].Cell, false));
        int cell = Free(Own(Role.GoldRefinery), _match.Gold[Nearest].Cell);
        Assert.InRange(World.Map.Between(cell, _match.Gold[Nearest].Cell), 0, 60_000L * 60_000);
    }

    [Fact]
    public void A_refinery_stands_only_where_its_truck_can_drive_out()
    {
        UnitType refinery = World.Types[Own(Role.GoldRefinery)], tower = World.Types[Own(Role.Power)];
        Map map = World.Map;
        int deep = Enumerable.Range(0, map.Cells).First(c => map.Has(c) && map.SiteFor(tower, c, true, World.Tick) == Site.Fine && map.FootingOf(refinery, c, false) == Footing.Deep);
        Assert.Equal(Site.NeedsLand, map.SiteFor(refinery, deep, true, World.Tick));
        int flood = Enumerable.Range(0, Tide.Cycle).Select(t => World.Tick + t).First(t => map.Clock.Phase(t) == TidePhase.Flood) + 5 * Second;
        int flats = Enumerable.Range(0, map.Cells).First(c => map.Has(c) && map.FootingOf(refinery, c, false) == Footing.Floods && map.IsClosed(Mover.Land, c, flood) && map.SiteFor(tower, c, true, flood) == Site.Fine);
        Assert.Equal(Site.UnderWater, map.SiteFor(refinery, flats, true, flood));
    }

    [Fact]
    public void Shot_at_without_a_refinery_it_drives_to_the_base()
    {
        int refinery = Refinery(), truck = TruckBeside(refinery);
        Assert.True(RunUntil(() => _match.TruckOf(truck)!.Value.Job == TruckJob.Digging, 90));
        World.Remove(refinery);
        long before = World.DistanceBetween(truck, Mine(Role.Command)[0]);
        World.Harm(truck, 1000, -1);
        Run(10 * Second);
        Assert.True(World.DistanceBetween(truck, Mine(Role.Command)[0]) < before - 20_000);
    }

    [Fact]
    public void Each_further_oil_refinery_of_a_base_earns_less()
    {
        int oil = Own(Role.OilRefinery);
        int first = World.Add(oil, 0, Free(oil, Home, 40_000));
        Run(2);
        int second = World.Add(oil, 0, Free(oil, Home, 40_000));
        Run(Second);
        Assert.Equal((100, 75, 55), (_match.OilShareOf(first), _match.OilShareOf(second), _match.NextOilShare(0, Home)));
        int before = Me.EarnedFrom(Source.Oil);
        Run(60 * Second);
        int whole = World.Types[oil].Income * Me.Bonus.Income / 100;
        Assert.InRange(Me.EarnedFrom(Source.Oil) - before, whole * 7 / 4 - 12, whole * 7 / 4 + 12);
        World.Remove(first);
        Run(Second);
        Assert.Equal(100, _match.OilShareOf(second));
    }

    [Fact]
    public void One_that_falls_burns_its_neighbours()
    {
        World.KeepEvents = true;
        int oil = Own(Role.OilRefinery), cell = Free(oil, Home, 40_000), works = World.Add(oil, 0, cell);
        Run(2);
        int near = World.Add(Own(Role.Power), 0, Free(Own(Role.Power), cell)), far = Mine(Role.Command)[0];
        Run(2);
        int whole = World.Health[near], hall = World.Health[far];
        World.Harm(works, 10_000_000, -1);
        Run(3);
        Assert.Contains(World.Events, e => e.Kind == EventKind.OilBurst);
        int after = World.Health[near];
        Assert.InRange(after, 1, whole - 300 * 100);
        Run(5 * Second);
        Assert.True(World.Health[near] < after);
        Run(10 * Second);
        Assert.Empty(_match.Blazes);
        Assert.Equal(hall, World.Health[far]);
    }

    [Fact]
    public void One_lights_the_next()
    {
        World.KeepEvents = true;
        int oil = Own(Role.OilRefinery), cell = Free(oil, Home, 40_000), first = World.Add(oil, 0, cell);
        Run(2);
        int second = World.Add(oil, 0, Free(oil, cell));
        Run(2);
        World.Health[second] = 1000;
        World.Harm(first, 10_000_000, -1);
        Run(4);
        Assert.False(World.Alive[second]);
        Assert.Equal(2, World.Events.Count(e => e.Kind == EventKind.OilBurst));
        Assert.Equal(2, _match.Blazes.Count);
    }

    [Fact]
    public void A_match_with_trucks_is_saved_and_goes_on_the_same()
    {
        MatchSetup setup = MatchSetup.Teams(3, "Storm Coast", "1v1v1", BotLevel.Hard);
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        while (match.World.Tick < 5 * 60 * Second) match.Step();
        Assert.NotEmpty(match.Trucks);
        Match other = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, other));
        for (int t = 0; t < 40 * Second; t++) { match.Step(); other.Step(); }
        Assert.Null(MatchState.Difference(match, other));
        Assert.Equal(match.Fingerprint(), other.Fingerprint());
        Assert.All(match.Players, p => Assert.True(p.EarnedFrom(Source.Gold) > 1000));
    }

    [Fact]
    public void A_computer_that_lost_what_earns_saves_for_it_and_has_it_again()
    {
        string[] pumps = [.. Catalogue.Standard.All.Where(t => t.Role is Role.Extractor or Role.OilRefinery).Select(t => t.Id)];
        // In some matches the two others overrun it before its first gold; not in this one.
        var match = new Match(MatchSetup.Teams(3, "Storm Coast", "1v1v1", BotLevel.Hard) with { Forbidden = pumps });
        World world = match.World;
        while (world.Tick < 5 * 60 * Second) match.Step();
        Assert.All(match.Players, p => Assert.Equal(0, p.EarnedFrom(Source.Vents)));
        foreach (int i in Enumerable.Range(0, world.Count)) if (world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).Role is Role.GoldRefinery or Role.GoldTruck) world.Remove(i);
        int before = match.Players[0].EarnedFrom(Source.Gold);
        for (int t = 0; t < 10 * 60 * Second && match.Players[0].EarnedFrom(Source.Gold) == before; t++) match.Step();
        Assert.True(match.Players[0].EarnedFrom(Source.Gold) > before);
    }

    [Fact]
    public void In_survival_there_is_gold_but_not_for_the_raiders()
    {
        var match = new Match(MatchSetup.Survive(3, "Storm Coast", BotLevel.Medium, BotLevel.Hard, null));
        while (match.World.Tick < 8 * 60 * Second && match.Winner < 0) match.Step();
        Assert.True(match.HasGold);
        Assert.True(match.Players[0].EarnedFrom(Source.Gold) > 1000);
        Assert.All(match.Trucks, t => Assert.False(match.IsRaider(match.World.Player[match.World.SlotOf(t.Unit)])));
    }

    [Fact]
    public void Where_no_gold_can_lie_nobody_can_buy_what_fetches_it()
    {
        // No truck gets from every start place to every other one: four islands, and the bay of the walking island with its rock far out.
        Drawing islands = OwnSamples.All.First(d => d.Name == "Only islands");
        foreach (Match match in new[] { new Match(MatchSetup.Bases(5) with { Map = OwnCoast.TitleOf(islands) }), new Match(MatchSetup.AgainstIsle(5, SkerryBay.Title, BotLevel.Medium, [null])) })
        {
            Assert.Empty(match.Gold);
            Assert.DoesNotContain(match.World.Types.All, t => t.Role is Role.GoldRefinery or Role.GoldTruck && match.IsFor(0, t.Index));
            Assert.Contains(match.World.Types.All, t => t.Role == Role.OilRefinery && match.IsFor(0, t.Index)); // oil lies everywhere
        }
        Assert.Contains(_match.World.Types.All, t => t.Role == Role.GoldRefinery && _match.IsFor(0, t.Index));
    }
}
