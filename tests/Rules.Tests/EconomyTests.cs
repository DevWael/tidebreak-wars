using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Money, power, building and the sea in a match with bases.</summary>
public class EconomyTests
{
    // The Harbour Command earns nothing here, so that the sums stay easy.
    private static readonly Catalogue Types = new(Catalogue.BuiltIn("units.csv").Replace(",120,150,ground", ",120,0,ground"), Catalogue.BuiltIn("damage.csv"));
    private static readonly int Command = Types.Find("harbour-command"), Plant = Types.Find("fusion-plant"), Extractor = Types.Find("brine-extractor"), Hangar = Types.Find("war-hangar"),
        Yard = Types.Find("naval-yard"), Uplink = Types.Find("radar-uplink"), Turret = Types.Find("sentinel-turret"), Skiff = Types.Find("skiff-lancer"), Tank = Types.Find("halberd"), Ship = Types.Find("lamplighter");
    private static readonly int Home = Today.Home(0, Mover.Land);
    private const int Second = Tide.TicksPerSecond;

    private readonly Match _match = new(Today.Bases(1) with { MapKnown = true }, types: Types);
    private World World => _match.World;
    private PlayerState Me => _match.Players[0];
    private Map Map_ => World.Map;
    private int Hall => Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && World.Type[i] == Command);

    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _match.Step(); }
    private void Give(OrderKind kind, int type = -1, int cell = -1, int? maker = null, bool legs = false, byte player = 0) =>
        _match.Give(new Command(player, kind, cell, -1, maker is { } m ? [World.IdOf(m)] : [], Type: type, Legs: legs));
    private void Build(int type, int maker) => Give(OrderKind.Build, type, maker: maker);
    private int Add(int type, int cell, bool legs = false, byte player = 0) => World.Add(type, player, cell, legs);
    /// <summary>A place near the base where a building may stand.</summary>
    private int Place(int type) => Enumerable.Range(0, Grid.Cells).OrderBy(c => Math.Abs(c % Grid.Width - Home % Grid.Width) + Math.Abs(c / Grid.Width - Home / Grid.Width)).ToArray().First(c => _match.CheckPlace(0, type, c, false) == Site.Fine);
    /// <summary>Takes the first units away, so that nobody mixes in.</summary>
    private void Alone() { for (int i = 0; i < World.Count; i++) if (World.Alive[i] && !World.TypeOf(i).IsCore) World.Remove(i); }
    private int Vent(string name) => Array.FindIndex(Map_.Vents, v => v.Name == name);

    [Fact]
    public void Each_side_starts_with_a_base_and_gets_no_free_units()
    {
        int units = _match.ArmySize(0);
        Run(Match.ReinforceEvery + 1);
        Assert.Equal((units, units), (_match.ArmySize(0), _match.ArmySize(1)));
        Assert.Equal((6000, 6000, 0), (Me.Money, _match.Players[1].Money, _match.Score(0)));
        Assert.Equal(-1, _match.Winner);
    }

    [Fact]
    public void The_command_earns_a_little_so_nobody_is_stuck_for_good()
    {
        var match = new Match(Today.Bases(1));
        for (int t = 0; t < 60 * Second; t++) match.Step();
        Assert.Equal((6150, 6150), (match.Players[0].Money, match.Players[1].Money));
    }

    [Fact]
    public void The_price_is_taken_bit_by_bit_and_comes_out_exact()
    {
        Build(Plant, Hall);
        Run(1);
        Assert.InRange(Me.Money, 5990, 5999);
        Run(Types[Plant].BuildTicks / 2 - 1);
        Assert.InRange(Me.Money - 6000 + Types[Plant].Cost / 2, -1, 1);
        Assert.Equal((500, Types[Plant].BuildTicks / 2), (_match.Progress(Me.Queue[0]), _match.TicksLeft(0, 0)));
        Run(Types[Plant].BuildTicks / 2);
        Assert.Equal(6000 - Types[Plant].Cost, Me.Money);
        Assert.True(Me.Queue[0].Ready);
    }

    [Fact]
    public void Work_stops_without_money_and_goes_on_when_some_comes()
    {
        Me.Money = 100;
        Build(Plant, Hall);
        Run(200);
        Assert.InRange(Me.Money, 0, 2);
        Assert.Equal(JobState.NoMoney, Me.Queue[0].State);
        int done = Me.Queue[0].Work;
        Run(100);
        Assert.Equal(done, Me.Queue[0].Work);
        Me.Money += Types[Plant].Cost - 100;
        Run(Types[Plant].BuildTicks);
        Assert.InRange(Me.Money, 0, 2);
        Assert.True(Me.Queue[0].Ready);
    }

    [Fact]
    public void A_cancelled_job_gives_back_what_was_paid()
    {
        Build(Plant, Hall);
        Run(100);
        Give(OrderKind.Cancel, Plant, maker: Hall);
        Run(1);
        Assert.Equal((6000, 0), (Me.Money, Me.Queue.Count));
    }

    [Fact]
    public void Defences_are_built_beside_the_other_buildings_and_jobs_of_one_kind_wait_for_each_other()
    {
        Add(Plant, Home - 20);
        Build(Plant, Hall);
        Build(Extractor, Hall);
        Build(Turret, Hall);
        Run(20);
        Assert.Equal([JobState.Working, JobState.Waiting, JobState.Working], Me.Queue.Select(j => j.State));
        // A building that waits for its place holds up the next one.
        Run(Types[Plant].BuildTicks + 50);
        Assert.True(Me.Queue[0].Ready);
        Assert.Equal(0, Me.Queue[1].Work);
        Give(OrderKind.Place, Plant, Place(Plant));
        Run(20);
        Assert.True(Me.Queue[0].Type == Extractor && Me.Queue[0].Work > 0);
    }

    [Fact]
    public void What_can_be_ordered_depends_on_the_buildings()
    {
        Assert.Equal((Lack.None, Lack.NeedsBuilding, Lack.NoMaker), (_match.WhyNot(0, Plant), _match.WhyNot(0, Hangar), _match.WhyNot(0, Tank)));
        Assert.Equal(Plant, _match.Missing(0, Hangar));
        Build(Hangar, Hall);
        Build(Tank, Hall);
        Run(1);
        Assert.Empty(Me.Queue);
        Add(Plant, Home - 20);
        int hangar = Add(Hangar, Home + 20);
        Assert.Equal((Lack.None, Lack.NeedsBuilding), (_match.WhyNot(0, Skiff), _match.WhyNot(0, Tank)));
        Add(Uplink, Home + 20 * Grid.Width);
        Assert.Equal((Lack.None, World.IdOf(hangar)), (_match.WhyNot(0, Tank), _match.MakerFor(0, Tank)));
        for (int n = 0; n < Match.LongestQueue; n++) Build(Tank, hangar);
        Run(1);
        Assert.Equal(Lack.QueueFull, _match.WhyNot(0, Tank));
    }

    [Fact]
    public void A_match_can_leave_something_out()
    {
        var match = new Match(Today.Bases(1) with { Forbidden = ["fusion-plant"] });
        int maker = match.MakerFor(0, Plant);
        match.Give(new Command(0, OrderKind.Build, -1, -1, [maker], Type: Plant));
        match.Step();
        Assert.Equal((Lack.Forbidden, 0), (match.WhyNot(0, Plant), match.Players[0].Queue.Count));
        Assert.DoesNotContain(Plant, match.Offers(0, Command));
    }

    [Fact]
    public void Too_little_power_halves_the_work_and_silences_turrets_and_that_is_told_once()
    {
        Alone();
        World.KeepEvents = true;
        int hangar = Add(Hangar, Home + 20), turret = Add(Turret, Home + 30 * Grid.Width + 20);
        Build(Skiff, hangar);
        Run(1);
        Assert.Equal((20, 25, true), (Me.PowerMade, Me.PowerUsed, Me.LowPower));
        int work = Me.Queue[0].Work;
        Run(100);
        Assert.Equal(5000, Me.Queue[0].Work - work);
        int enemy = Add(Tank, World.CellOf(turret) + 10, player: 1);
        World.Stances[enemy] = Stance.HoldFire;
        Run(60);
        Assert.Equal(Types[Tank].Health * 100, World.Health[enemy]);
        Add(Plant, Home - 20);
        work = Me.Queue[0].Work;
        Run(50);
        Assert.InRange(Me.Queue[0].Work - work, 4900, 5000);
        Assert.True(World.Health[enemy] < Types[Tank].Health * 100);
        Assert.Equal((1, 1), (World.Events.Count(e => e.Kind == EventKind.LowPower), World.Events.Count(e => e.Kind == EventKind.PowerBack)));
    }

    [Theory]
    [InlineData("Storm Coast"), InlineData("Salt Coast"), InlineData("Great Delta"), InlineData("Northern Fjords"), InlineData("Coral Isles"), InlineData("Amber Estuary"), InlineData("Ember Island"), InlineData("Sunken Harbour"), InlineData("Crane Harbour")]
    public void The_vent_beside_his_base_is_a_persons_from_the_start(string coast)
    {
        for (int start = 0; start < new Match(MatchSetup.Bases(1) with { Map = coast }).World.Map.Plan.Starts.Length; start++)
        {
            MatchSetup setup = MatchSetup.Bases(1, null, BotLevel.Hard) with { Map = coast };
            int other = start == 0 ? 1 : 0;
            var match = new Match(setup with { Players = [setup.Players[0] with { Start = start }, setup.Players[1] with { Start = other }] });
            int mine = Array.IndexOf(match.Owner, 0);
            int hall = Enumerable.Range(0, match.World.Count).First(i => match.World.Player[i] == 0 && match.World.TypeOf(i).Role == Role.Command);
            Assert.True(mine >= 0, $"{coast}, start {start}: " + string.Join(" ", match.World.Map.Vents.Select(v => (int)Math.Sqrt(Math.Pow(v.X - match.World.X[hall], 2) + Math.Pow(v.Y - match.World.Y[hall], 2)) / 1000).Order().Take(3)) + " m");
            Assert.Single(match.Owner, o => o == 0);
            Assert.DoesNotContain(1, match.Owner);
        }
    }

    [Fact]
    public void A_held_vent_with_an_extractor_earns_and_nobody_can_take_it()
    {
        Alone();
        int vent = Vent("North Terrace"), cell = Map_.Vents[vent].Cell;
        (_match.Owner[vent], _match.Taker[vent], _match.Capture[vent]) = (-1, -1, 0);
        Assert.Equal(Site.NeedsVent, _match.CheckPlace(0, Extractor, cell, false));
        _match.Owner[vent] = 0;
        (_match.Taker[vent], _match.Capture[vent]) = (0, Match.CaptureTime);
        Assert.Equal(Site.Fine, _match.CheckPlace(0, Extractor, cell, false));
        Assert.Equal(Site.NeedsVent, _match.CheckPlace(0, Extractor, cell + 1, false));
        int extractor = Add(Extractor, cell);
        Run(60 * Second);
        Assert.InRange(Me.Money - 6000, Types[Extractor].Income - 1, Types[Extractor].Income);
        Assert.InRange(Me.Income, Types[Extractor].Income * 9 / 10, Types[Extractor].Income * 11 / 10);
        Assert.Equal(Site.Taken, _match.CheckPlace(0, Extractor, cell, false));
        int thief = Add(Skiff, cell + 6, player: 1);
        World.Stances[thief] = Stance.HoldFire;
        Run(Match.CaptureTime + 20);
        Assert.Equal(0, _match.Owner[vent]);
        World.Remove(extractor);
        Run(2 * Match.CaptureTime + 20);
        Assert.Equal(1, _match.Owner[vent]);
    }

    [Fact]
    public void A_new_unit_drives_out_to_the_rally_point()
    {
        Add(Plant, Home - 20);
        int hangar = Add(Hangar, Home + 20), goal = Home + 20 + 25 * Grid.Width;
        Give(OrderKind.SetRally, cell: goal, maker: hangar);
        Build(Skiff, hangar);
        Run(Types[Skiff].BuildTicks + 2);
        int unit = World.Count - 1;
        Assert.Equal((Skiff, 6000 - Types[Skiff].Cost), (World.Type[unit], Me.Money));
        Run(12 * Second);
        Assert.InRange(Math.Abs(World.X[unit] - Grid.CentreX(goal)) + Math.Abs(World.Y[unit] - Grid.CentreY(goal)), 0, 8000);
        Assert.Equal(5, Me.Supply);
    }

    [Fact]
    public void An_army_has_no_limit()
    {
        Add(Plant, Home - 20);
        int hangar = Add(Hangar, Home + 20);
        for (int n = 0; n < 700; n++) Add(Skiff, Home + 30 * Grid.Width);
        int before = World.Count;
        Build(Skiff, hangar);
        Run(Types[Skiff].BuildTicks + 2);
        Assert.Equal((before + 1, Types[Skiff].Cost, 0), (World.Count, Me.Spent, Me.Queue.Count));
        Assert.True(Me.Supply > 700 && World.Alive[before], $"{Me.Supply}");
    }

    [Fact]
    public void When_the_match_has_no_place_left_a_factory_waits_and_nothing_is_paid()
    {
        Add(Plant, Home - 20);
        int hangar = Add(Hangar, Home + 20), gull = Types.Find("gull"), last = -1;
        while (World.FreeSlots > 100) last = Add(gull, Home);
        Build(Skiff, hangar);
        Run(5);
        Assert.Equal((JobState.MapFull, 6000), (Me.Queue[0].State, Me.Money));
        Assert.True(Add(Plant, Home - 40) >= 0); // buildings still have room
        World.Remove(last);
        World.Remove(last - 1);
        Run(5);
        Assert.Equal(JobState.Working, Me.Queue[0].State);
    }

    [Fact]
    public void A_match_with_a_thousand_units_plays_and_can_be_played_again()
    {
        ulong Play()
        {
            var match = new Match(Today.Bases(3));
            int[] types = [match.World.Types.Find("skiff-lancer"), match.World.Types.Find("halberd"), match.World.Types.Find("gull")];
            for (int n = 0; n < 1000; n++) Assert.True(match.World.Add(types[n / 2 % 3], (byte)(n % 2), match.World.Map.Home(n % 2, Mover.Land)) >= 0);
            for (byte side = 0; side < 2; side++)
                match.Give(new Command(side, OrderKind.AttackMove, match.World.Map.Vents[0].Cell, -1, [.. Enumerable.Range(0, match.World.Count).Where(i => match.World.Player[i] == side && !match.World.TypeOf(i).IsBuilding).Select(match.World.IdOf)]));
            for (int t = 0; t < 10 * Second; t++) match.Step();
            Assert.True(match.World.Count > 1000 && match.Players.All(p => p.Supply > 400));
            return match.Fingerprint();
        }
        var prints = new ulong[2];
        Parallel.For(0, 2, n => prints[n] = Play());
        Assert.Equal(prints[0], prints[1]);
    }

    [Fact]
    public void A_country_can_be_better_at_something()
    {
        var match = new Match(new MatchSetup(1, [new(0, Bonus: new(Speed: 110, Price: 85, Income: 120)), new(1)], Map: Map.PracticeBases, Mode: MatchMode.Bases), types: Catalogue.Standard);
        for (byte player = 0; player < 2; player++) match.Give(new Command(player, OrderKind.Build, -1, -1, [match.MakerFor(player, Plant)], Type: Plant));
        match.Step();
        int cost = Types[Plant].Cost, less = cost * 85 / 100;
        Assert.Equal((less, cost), (match.PriceOf(0, Plant), match.PriceOf(1, Plant)));
        Assert.Equal((272, 299), (match.TicksLeft(0, 0), match.TicksLeft(1, 0)));
        for (int t = 0; t < 60 * Second - 1; t++) match.Step();
        Assert.Equal((6000 - less + 180, 6000 - cost + 150), (match.Players[0].Money, match.Players[1].Money));
    }

    // ---- The sea ----

    private const int Lowland = 90 * Grid.Width + 30, Flats = 62 * Grid.Width + 112, Deep = 16 * Grid.Width + 101;

    [Fact]
    public void The_ground_says_what_the_sea_will_do()
    {
        Assert.Equal([Footing.Dry, Footing.Floods, Footing.Floods, Footing.Deep], new[] { Home + 20, Lowland, Flats, Deep }.Select(c => _match.GroundUnder(Plant, c)));
        // The edge of the plateau is a slope: nothing for level ground, but gentle enough for a foundation. Its cliff is not.
        int edge = 45 * Grid.Width + 90;
        Assert.Equal((Footing.Uneven, Footing.Dry), (Map_.FootingOf(Types[Plant], edge), _match.GroundUnder(Plant, edge)));
        Assert.Contains(Enumerable.Range(0, Grid.Cells), c => _match.GroundUnder(Plant, c) == Footing.Uneven && !Map_.EverOpen(Mover.Ship, c));
        Assert.Equal([false, true, true, true], new[] { Home + 20, Lowland, Flats, Deep }.Select(c => _match.WantsLegs(Plant, c)));
        Assert.False(_match.WantsLegs(Yard, Deep));
    }

    [Fact]
    public void A_yard_needs_deep_water_and_other_buildings_need_legs_there()
    {
        Assert.Equal((Site.Fine, Site.NeedsWater, Site.NeedsWater), (_match.CheckPlace(0, Yard, Deep, false), _match.CheckPlace(0, Yard, Home + 20, false), Map_.SiteFor(Types[Yard], 100 * Grid.Width + 100, true, 0)));
        Assert.Equal((Site.NeedsLegs, Site.Fine), (_match.CheckPlace(0, Plant, Deep - 8 - 2 * Grid.Width, false), _match.CheckPlace(0, Plant, Deep - 8 - 2 * Grid.Width, true)));
    }

    [Fact]
    public void A_flood_stops_a_building_without_legs_and_lets_it_go_again()
    {
        World.KeepEvents = true;
        int low = Add(Plant, Lowland), high = Add(Plant, Lowland + 12 * Grid.Width, legs: true);
        Run(Tide.FloodAt + 10);
        Assert.Equal((true, false), (World.Offline[low], World.Offline[high]));
        Run(1);
        Assert.Equal(20 + 50, Me.PowerMade);
        Assert.True(World.IsFlooded(low, Tide.FloodAt) && !World.IsFlooded(low, 0));
        // Nothing can be put on the sea bed now, except on legs.
        Assert.Equal((Site.UnderWater, Site.Fine), (_match.CheckPlace(0, Plant, Lowland - 10 - 8 * Grid.Width, false), _match.CheckPlace(0, Plant, Lowland - 10 - 8 * Grid.Width, true)));
        Run(Tide.Cycle - Tide.FloodAt);
        Assert.False(World.Offline[low]);
        Assert.Equal((1, 1), (World.Events.Count(e => e.Kind == EventKind.Offline), World.Events.Count(e => e.Kind == EventKind.Online)));
        Assert.Equal(Types[Plant].Health * 100, World.Health[low]); // it does no harm
    }

    [Fact]
    public void A_flooded_factory_waits_and_a_flooded_turret_is_silent()
    {
        Add(Plant, Home - 20);
        int hangar = Add(Hangar, Lowland), turret = Add(Turret, Flats);
        Run(Tide.FloodAt);
        Build(Skiff, hangar);
        int enemy = Add(Skiff, Flats + 10, player: 1);
        World.Stances[enemy] = Stance.HoldFire;
        Run(100);
        Assert.Equal((0, JobState.Waiting, -1), (Me.Queue[0].Work, Me.Queue[0].State, World.Aim[turret]));
        Assert.Equal(Types[Skiff].Health * 100, World.Health[enemy]);
    }

    [Fact]
    public void Legs_are_paid_from_what_is_being_made_when_there_is_no_money()
    {
        int hangar = Add(Hangar, Home - 20), legs = _match.LegsCost(0, Plant), price = _match.PriceOf(0, Skiff);
        Me.Queue.Add(new Job(Plant, World.IdOf(Hall), 700, 30_000, JobState.Ready));
        Me.Queue.Add(new Job(Skiff, World.IdOf(hangar), price / 2, 10_000));
        Me.Money = 0;
        int spent = Me.Spent;
        Assert.Equal(Site.Fine, _match.CheckPlace(0, Plant, Lowland, true));
        Give(OrderKind.Place, Plant, Lowland, legs: true);
        Run(1);
        Assert.True(World.Legs[World.Count - 1]);
        Job skiff = Assert.Single(Me.Queue);
        Assert.InRange(Me.Money, 0, 20);
        Assert.InRange(skiff.Paid, price / 2 - legs, price / 2 - legs + 20);
        Assert.InRange(skiff.Work, 1, 9_999);
        Assert.InRange(Me.Spent - spent, 0, 20);
    }

    [Fact]
    public void Legs_cost_a_quarter_more_when_the_building_is_placed()
    {
        Me.Queue.Add(new Job(Plant, World.IdOf(Hall), 700, 30_000, JobState.Ready));
        int legs = Types[Plant].Cost / 4;
        Me.Money = legs - 1;
        Assert.Equal((legs, Site.NoMoney), (_match.LegsCost(0, Plant), _match.CheckPlace(0, Plant, Lowland, true)));
        World.KeepEvents = true;
        Give(OrderKind.Place, Plant, Lowland, legs: true);
        Run(1);
        Assert.Single(World.Events, e => e.Kind == EventKind.Refused);
        Me.Money = 1000;
        Give(OrderKind.Place, Plant, Lowland, legs: true);
        Run(1);
        int plant = World.Count - 1;
        Assert.Equal((1000 - legs, true, 0), (Me.Money, World.Legs[plant], Me.Queue.Count));
        Give(OrderKind.Sell, maker: plant);
        Run(1);
        Assert.Equal(1000 - legs + (Types[Plant].Cost + legs) / 2, Me.Money);
    }

    [Fact]
    public void On_high_ground_legs_cost_nothing_because_they_do_nothing()
    {
        Me.Queue.Add(new Job(Plant, World.IdOf(Hall), 700, 30_000, JobState.Ready));
        Give(OrderKind.Place, Plant, Place(Plant), legs: true);
        Run(1);
        Assert.Equal((6000, false), (Me.Money, World.Legs[World.Count - 1]));
    }

    // ---- Where a building may stand ----

    [Fact]
    public void A_building_stands_near_another_one_with_a_street_between()
    {
        Assert.Equal(Site.Unseen, _match.CheckPlace(0, Plant, Today.Home(1, Mover.Land), false));
        int far = 100 * Grid.Width + 100;
        Add(Skiff, far);
        Run(1);
        Assert.Equal(Site.TooFar, _match.CheckPlace(0, Turret, far, true));
        // A tidy base has a road between its buildings and keeps its ramps free. A player may build closer, but leaves a gap.
        Assert.Equal((Site.Taken, Site.Fine), (_match.CheckPlace(0, Plant, Home + 12, false, tidy: true), _match.CheckPlace(0, Plant, Home + 13, false, tidy: true)));
        int near = Enumerable.Range(1, 14).First(n => _match.CheckPlace(0, Plant, Home + n, false) == Site.Fine);
        Assert.Equal((11, Site.Taken), (near, _match.CheckPlace(0, Plant, Home + near - 1, false)));
        Assert.Equal(Site.OnRamp, _match.CheckPlace(0, Turret, 45 * Grid.Width + 86, false, tidy: true));
        Assert.Equal(Site.NearVent, _match.CheckPlace(0, Turret, Map_.Vents[Vent("North Terrace")].Cell + 6, false));
    }

    [Fact]
    public void A_whole_army_makes_room_for_a_building()
    {
        Alone();
        int place = Place(Hangar);
        int[] tanks = [.. Enumerable.Range(0, 40).Select(n => Add(Tank, place + (n % 8 - 4) * 2 + (n / 8 - 2) * 2 * Grid.Width))];
        Run(1);
        Assert.Equal(Site.Fine, _match.CheckPlace(0, Hangar, place, false));
        Me.Queue.Add(new Job(Hangar, World.IdOf(Hall), 2000, 30_000, JobState.Ready));
        Give(OrderKind.Place, Hangar, place);
        Run(1);
        int hangar = World.Count - 1;
        Assert.Equal(Hangar, World.Type[hangar]);
        Run(12 * Second);
        Assert.Empty(tanks.Where(t => Map_.IsBlocked(World.CellOf(t))));
        Assert.All(tanks, t => Assert.True(World.Alive[t]));
    }

    [Fact]
    public void An_enemy_in_the_way_keeps_a_building_out_and_an_own_unit_drives_away()
    {
        int own = Add(Tank, Home + 20);
        Assert.Equal(Site.Fine, _match.CheckPlace(0, Plant, Home + 20, false));
        World.Remove(own);
        Add(Tank, Home + 20, player: 1);
        Assert.Equal(Site.Taken, _match.CheckPlace(0, Plant, World.CellOf(World.Count - 1), false));
    }

    [Fact]
    public void Nobody_can_be_shut_in()
    {
        // Fill the plateau with turrets wherever the rules allow it. From every one of its open places a tank still gets out.
        int count = 0;
        for (int cell = 0; cell < Map_.High / 2 * Grid.Width; cell++)
            if (Map_.NeverCloses(Mover.Land, cell) && World.CanPlace(Turret, cell) && count < 300) { Map_.Block(Types[Turret], cell, true); count++; }
        Assert.True(count > 40, $"{count} turrets");
        var reached = new HashSet<int>();
        var queue = new Queue<int>([Flats]);
        while (queue.TryDequeue(out int cell))
        {
            if (!reached.Add(cell)) continue;
            int steps = Map_.StepsFrom(Mover.Land, cell);
            foreach ((int bit, int way) in new[] { (1, -Grid.Width), (3, -1), (4, 1), (6, Grid.Width) }) if ((steps >> bit & 1) != 0) queue.Enqueue(cell + way);
        }
        int lost = Enumerable.Range(0, Map_.High / 2 * Grid.Width).Count(c => Map_.NeverCloses(Mover.Land, c) && !Map_.IsBlocked(c) && Map_.Region(Mover.Land, c) == Map_.Region(Mover.Land, Flats) && !reached.Contains(c));
        Assert.True(lost < 60, $"{lost} cells are shut in");
    }

    [Fact]
    public void A_wall_across_the_only_way_is_refused()
    {
        // Two long rows of plants from the edge of the plateau towards each other. The last one would close the gap.
        var match = new Match(Today.Bases(1) with { MapKnown = true });
        bool refused = false;
        for (int cell = 0; cell < Map_.High / 2 * Grid.Width; cell++)
        {
            Site site = match.World.Map.SiteFor(Types[Turret], cell, false, 0);
            if (site == Site.Fine && match.World.Map.NeverCloses(Mover.Land, cell)) match.World.Map.Block(Types[Turret], cell, true);
            refused |= site == Site.ShutsIn;
        }
        Assert.True(refused);
    }

    // ---- Selling, repairing, salvage, the end ----

    [Fact]
    public void Repair_costs_half_the_price_and_stops_when_it_is_whole()
    {
        int plant = Add(Plant, Home + 20);
        World.Health[plant] = Types[Plant].Health * 50;
        Give(OrderKind.Repair, cell: 1, maker: plant);
        Run(26 * Second);
        Assert.Equal((Types[Plant].Health * 100, false), (World.Health[plant], World.Repairing[plant]));
        Assert.InRange(6000 - Me.Money, Types[Plant].Cost / 4 - 5, Types[Plant].Cost / 4 + 5);
    }

    [Fact]
    public void A_factory_repairs_what_it_makes()
    {
        Add(Hangar, Home + 20);
        int near = Add(Tank, Home + 35), far = Add(Tank, Home - 30);
        World.Health[near] = World.Health[far] = 50_000;
        Run(10 * Second);
        Assert.InRange(World.Health[near], 60_000, 80_000);
        Assert.Equal(50_000, World.Health[far]);
    }

    [Fact]
    public void Salvage_is_collected_while_it_lies_dry()
    {
        Alone();
        int field = Map_.Salvage[0];
        Add(Skiff, field);
        Run(10 * Second);
        Assert.InRange(Me.Money - 6000, 245, 255);
        Assert.Equal(Match.FieldFull - (Me.Money - 6000), _match.Fields[0]);
        Add(Skiff, field + 3, player: 1);
        foreach (int i in new[] { World.Count - 1, World.Count - 2 }) World.Stances[i] = Stance.HoldFire;
        int money = Me.Money;
        Run(5 * Second);
        Assert.InRange(Me.Money - money, 0, 5); // both sides are there
        World.Remove(World.Count - 1);
        Run(Tide.FloodAt - World.Tick);
        money = Me.Money;
        Run(10 * Second);
        Assert.Equal(money, Me.Money);
        Run(Tide.FallingAt - World.Tick + 1);
        Assert.Equal(1000, _match.Fields[0]);
    }

    [Fact]
    public void A_ship_that_sank_is_money_at_Ebb()
    {
        Alone();
        World.KeepEvents = true;
        Run(Tide.FloodAt);
        int ship = Add(Ship, Flats);
        World.Health[ship] = 1;
        World.X[ship] = Grid.CentreX(Flats);
        World.Y[ship] = Grid.CentreY(Flats);
        int turret = Add(Turret, Flats + 12, legs: true, player: 1);
        Run(5 * Second);
        Assert.False(World.Alive[ship]);
        int scrap = Types[Ship].Cost * 15 / 100;
        Assert.Equal(scrap, Assert.Single(_match.Wrecks).Amount);
        World.Remove(turret);
        Add(Skiff, Flats);
        Run(20 * Second);
        Assert.Equal(6000, Me.Money);
        Run(Tide.Cycle - World.Tick);
        Assert.Equal((6000 + scrap, 0), (Me.Money, _match.Wrecks.Count));
    }

    [Fact]
    public void Who_has_nothing_left_that_builds_has_lost()
    {
        int hall = Enumerable.Range(0, World.Count).First(i => World.Player[i] == 1 && World.TypeOf(i).IsCore), hangar = Add(Hangar, Today.Mirror(Home + 20), player: 1);
        Add(Turret, Today.Mirror(Home - 20), player: 1);
        World.Remove(hall);
        Run(2);
        Assert.Equal(-1, _match.Winner);
        World.Remove(hangar);
        Run(2);
        Assert.Equal(0, _match.Winner);
    }

    [Fact]
    public void The_same_orders_give_the_same_match()
    {
        Match Play(Match? from)
        {
            var match = new Match(Today.Bases(7) with { MapKnown = true }, replay: true);
            var log = from?.Log.ToLookup(l => l.Tick, l => l.Command);
            var dice = new Random(8);
            for (int t = 0; t < 4000; t++)
            {
                if (log != null) foreach (Command order in log[t]) match.Give(order);
                else if (t % 10 == 0)
                {
                    byte player = (byte)dice.Next(2);
                    int[] can = [.. Enumerable.Range(0, Types.Count).Where(n => match.MakerFor(player, n) >= 0)]; // so that a longer table leaves as many orders that work
                    int type = can.Length > 0 ? can[dice.Next(can.Length)] : 0, maker = match.MakerFor(player, type), cell = Today.Home(player, Mover.Land) + dice.Next(-35, 35) * Grid.Width + dice.Next(-35, 35);
                    OrderKind kind = (OrderKind)dice.Next((int)OrderKind.SetRally, (int)OrderKind.Repair + 1);
                    if (dice.Next(4) == 0 && !(kind == OrderKind.Sell && maker >= 0 && match.World.TypeOf(match.World.SlotOf(maker)).Id == "harbour-command")) match.Give(new Command(player, kind, cell, -1, [maker], Type: type, Legs: dice.Next(2) == 0));
                    if (maker >= 0) match.Give(new Command(player, OrderKind.Build, -1, -1, [maker], Type: type));
                    foreach (Job job in match.Players[player].Queue.Where(j => j.Ready).ToArray()) match.Give(new Command(player, OrderKind.Place, cell, -1, [], Type: job.Type, Legs: true));
                }
                match.Step();
            }
            return match;
        }
        Match first = Play(null);
        Assert.Contains(Enumerable.Range(0, first.World.Count), i => first.World.TypeOf(i).IsBuilding && first.World.Born[i] > 0);
        Assert.Equal(first.Fingerprint(), Play(first).Fingerprint());
    }

    // ---- What an independent review found ----

    [Fact]
    public void A_factory_for_tanks_cannot_float_and_keeps_them_inside_while_the_sea_is_there()
    {
        Assert.Equal(Site.NeedsLand, Map_.SiteFor(Types[Hangar], Deep, true, 0));
        Add(Plant, Home - 20);
        Add(Uplink, Home + 20);
        int hangar = Add(Hangar, Lowland, legs: true);
        Run(Tide.FloodAt - Types[Tank].BuildTicks + 100);
        Build(Tank, hangar);
        Build(Skiff, hangar);
        Run(Types[Tank].BuildTicks + 50);
        Assert.Equal((JobState.WaitsForEbb, 2), (Me.Queue[0].State, Me.Queue.Count));
        Run(Tide.Cycle - World.Tick);
        int tank = Enumerable.Range(0, World.Count).Single(i => World.Alive[i] && World.Type[i] == Tank && World.Born[i] > 0);
        Assert.Equal(Types[Tank].Health * 100, World.Health[tank]);
    }

    [Fact]
    public void An_idle_tank_that_the_sea_has_caught_crawls_out()
    {
        Alone();
        Run(Tide.FloodAt);
        int tank = Add(Tank, Lowland + 6);
        World.X[tank] = Grid.CentreX(Lowland + 6);
        World.Y[tank] = Grid.CentreY(Lowland + 6);
        Run(60 * Second);
        Assert.True(World.Alive[tank] && !World.IsCaught(tank));
    }

    [Fact]
    public void A_finished_building_goes_over_to_another_maker_or_waits_in_the_last_building_that_makes_something()
    {
        int first = Hall, second = Add(Command, Home + 30 * Grid.Width);
        Me.Queue.Add(new Job(Turret, World.IdOf(first), 800, 30_000, JobState.Ready));
        World.Remove(first);
        Run(1);
        Assert.Equal(World.IdOf(second), Me.Queue[0].Maker);
        Give(OrderKind.Cancel, Turret, maker: second);
        Run(1);
        Assert.Equal((6800, 0), (Me.Money, Me.Queue.Count));
        int hangar = Add(Hangar, Home - 30);
        Me.Queue.Add(new Job(Turret, World.IdOf(second), 800, 30_000, JobState.Ready));
        World.Remove(second);
        Run(1);
        Assert.Equal((6800, World.IdOf(hangar), true), (Me.Money, Me.Queue[0].Maker, Me.Queue[0].Ready)); // see RebuildTests
    }

    [Fact]
    public void A_job_stops_when_what_it_needs_is_gone()
    {
        Add(Plant, Home - 20);
        int hangar = Add(Hangar, Home + 20), uplink = Add(Uplink, Home + 20 * Grid.Width);
        Build(Tank, hangar);
        Build(Tank, hangar);
        Run(10);
        World.Remove(uplink);
        Run(Types[Tank].BuildTicks + 10);
        Assert.Equal((1, JobState.NeedsBuilding, 0), (Me.Queue.Count, Me.Queue[0].State, Me.Queue[0].Paid)); // the one that was begun is finished
        Add(Uplink, Home + 20 * Grid.Width);
        Run(2);
        Assert.Equal(JobState.Working, Me.Queue[0].State);
    }

    [Fact]
    public void Repairing_before_a_sale_wins_nothing()
    {
        int plant = Add(Plant, Home + 20);
        World.Health[plant] = Types[Plant].Health;
        Give(OrderKind.Repair, cell: 1, maker: plant);
        Run(60 * Second);
        Assert.Equal(Types[Plant].Health * 100, World.Health[plant]);
        Give(OrderKind.Sell, maker: plant);
        Run(1);
        Assert.InRange(Me.Money, 5990, 6010);
    }

    [Fact]
    public void Equal_jobs_are_ready_one_after_the_other()
    {
        for (int n = 0; n < 4; n++) Build(Plant, Hall);
        Run(1);
        int one = Types[Plant].BuildTicks;
        Assert.Equal([one - 1, 2 * one - 1, 3 * one - 1, 4 * one - 1], Enumerable.Range(0, 4).Select(n => _match.TicksLeft(0, n)));
    }

    [Theory]
    [InlineData(OrderKind.Ability)]
    [InlineData(OrderKind.AwaitTide)]
    [InlineData(OrderKind.ForceFire)]
    [InlineData(OrderKind.SetStance)]
    public void Nobody_stays_under_a_new_building(OrderKind order)
    {
        int tank = Add(Tank, Home + 20), cell = World.CellOf(tank);
        World.Give(new Command(0, order, order switch { OrderKind.ForceFire => cell + 15, OrderKind.SetStance => (int)Stance.HoldGround, _ => (int)TidePhase.Flood }, -1, [World.IdOf(tank)]));
        Run(3 * Second);
        Add(Plant, cell);
        Run(15 * Second);
        Assert.False(Map_.IsBlocked(World.CellOf(tank)));
    }

    [Fact]
    public void Shells_hurt_a_building_wherever_they_hit_it()
    {
        int hangar = Add(Hangar, Home + 20), tank = Add(Tank, Home + 20 + 20 * Grid.Width), health = World.Health[hangar];
        World.Give(new Command(0, OrderKind.ForceFire, World.CellOf(hangar) + 4 + 5 * Grid.Width, -1, [World.IdOf(tank)]));
        Run(5 * Second);
        Assert.True(World.Health[hangar] < health);
    }

    [Fact]
    public void Legs_are_where_a_building_breaks()
    {
        Alone();
        int Loss(bool legs)
        {
            int plant = Add(Plant, Lowland, legs), tank = Add(Tank, Lowland + 14, player: 1);
            World.X[tank] = Grid.CentreX(Lowland + 14);
            World.Y[tank] = Grid.CentreY(Lowland + 14);
            Run(Types[Tank].Reload + 10);
            int lost = Types[Plant].Health * 100 - World.Health[plant];
            World.Remove(plant);
            World.Remove(tank);
            return lost;
        }
        int bare = Loss(false), legs = Loss(true);
        Assert.True(bare > 0);
        Assert.Equal(bare * 4 / 3, legs);
    }

    [Fact]
    public void Allies_share_salvage_and_a_bonus_counts_to_the_last_coin()
    {
        var match = new Match(new MatchSetup(1, [new(0, Bonus: new(Income: 110)), new(0), new(1)], MapKnown: true, Map: Map.PracticeBases, Mode: MatchMode.Bases), types: Types);
        for (int i = 0; i < match.World.Count; i++) if (match.World.Alive[i] && !match.World.TypeOf(i).IsCore) match.World.Remove(i);
        match.World.Add(Skiff, 0, match.World.Map.Salvage[0]);
        match.World.Add(Skiff, 1, match.World.Map.Salvage[0] + 3);
        for (int t = 0; t < 20 * Second + 2; t++) match.Step();
        int first = match.Players[0].Money - 6000, second = match.Players[1].Money - 6000;
        Assert.InRange(first + second, 480, 540);
        Assert.InRange(first * 100 / second, 105, 115);
    }

    [Fact]
    public void A_player_who_is_out_leaves_everything_to_his_ally()
    {
        var match = new Match(new MatchSetup(1, [new(0), new(0), new(1)], Map: Map.PracticeBases, Mode: MatchMode.Bases), types: Types);
        int hall = Enumerable.Range(0, match.World.Count).First(i => match.World.Player[i] == 0 && match.World.TypeOf(i).IsCore);
        match.World.Remove(hall);
        match.Step();
        Assert.True(match.Players[0].Out);
        Assert.Equal((0, 12_000, -1), (match.Players[0].Money, match.Players[1].Money, match.Winner));
        Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Alive[i] && match.World.Player[i] == 0);
    }
}
