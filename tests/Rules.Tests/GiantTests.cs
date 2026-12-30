using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The giants: docs/giants.md. Each rule has a test of its own.</summary>
public class GiantTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static int Type(string id) => Types.Find(id);
    private static readonly int Home = Today.Home(0, Mover.Land);
    private const int Second = Tide.TicksPerSecond;

    private readonly World _world = new(1, 120, WorldSettings.Match) { KeepEvents = true };
    private Map Ground => _world.Map;
    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private int Quiet(int unit) { _world.Give(new Command(_world.Player[unit], OrderKind.SetStance, (int)Stance.HoldFire, -1, [_world.IdOf(unit)])); return unit; }
    private int Put(string id, byte player, int right, int down = 0) => _world.Add(Type(id), player, Home + right + down * Grid.Width);
    private void Order(OrderKind kind, int unit, int cell, int target = -1) => _world.Give(new Command(_world.Player[unit], kind, cell, target < 0 ? -1 : _world.IdOf(target), [_world.IdOf(unit)]));
    private bool Heard(EventKind kind) => _world.Events.Exists(e => e.Kind == kind);
    private int Awake(int giant) { _world.GiantOf(giant).WakesAt = 0; return giant; }
    /// <summary>The nearest cell to home that is under deep water all the time.</summary>
    private int Sea() => Enumerable.Range(0, Ground.Cells).Where(c => Ground.Has(c) && !Ground.EverOpen(Mover.Land, c) && c % Ground.Width is > 20 && c / Ground.Width is > 20).MinBy(c => Ground.Between(c, Home));

    [Theory, InlineData("longlight"), InlineData("domna")]
    public void It_wakes_for_nine_seconds_and_then_obeys(string id)
    {
        int giant = Put(id, 0, 0), goal = Home + 40;
        Order(OrderKind.Move, giant, goal);
        Run(World.Wakes - 5);
        Assert.Equal(Home, _world.CellOf(giant));
        Assert.True(_world.IsHelpless(giant));
        Until(() => _world.Order[giant] == OrderKind.None, 60 * Second);
        Assert.True(Ground.Between(_world.CellOf(giant), goal) < 5000L * 5000);
        Assert.True(Heard(EventKind.GiantStep));
    }

    [Theory, InlineData("longlight"), InlineData("domna")]
    public void Idle_near_the_base_it_goes_to_whoever_shoots_at_it(string id)
    {
        // Seen in a match: it stood idle beside the base while five ships shot down the headquarters.
        int Nearest(bool helps)
        {
            var world = new World(1, 120, WorldSettings.Match);
            if (!helps) world.Wits[0] &= ~Wit.HelpsFar;
            int hall = world.Add(Type("harbour-command"), 0, Home), giant = world.Add(Type(id), 0, Home - 45);
            int[] tanks = [.. Enumerable.Range(0, 3).Select(n => world.Add(Type("halberd"), 1, Home + 24 + (n - 1) * 5 * Grid.Width))];
            world.GiantOf(giant).WakesAt = 0;
            int before = Numbers.Sqrt(world.Map.Between(world.CellOf(giant), Home)) / 1000, nearest = before;
            world.Give(new Command(1, OrderKind.Attack, -1, world.IdOf(hall), [.. tanks.Select(world.IdOf)]));
            for (int t = 0; t < 40 * Second && world.Alive[giant]; t++) { world.Step(); nearest = Math.Min(nearest, Numbers.Sqrt(world.Map.Between(world.CellOf(giant), Home)) / 1000); }
            return before - nearest;
        }
        (int now, int then) = (Nearest(true), Nearest(false));
        Assert.True(now >= 15 && then < 8, $"{now} m nearer, and {then} m without the habit");
    }

    [Theory, InlineData("longlight"), InlineData("domna")]
    public void It_walks_from_every_place_to_every_other(string id)
    {
        // Across the whole map, over cliffs, sea and walls: straight on, and never stuck.
        int giant = Awake(Put(id, 0, 0));
        int[] goals = [Ground.CellAt(20_000, 20_000), Ground.CellAt((Ground.Wide - 12) * 2000, 30_000), Ground.CellAt((Ground.Wide - 12) * 2000, (Ground.High - 12) * 2000), Ground.CellAt(24_000, (Ground.High - 12) * 2000)];
        foreach (int goal in goals)
        {
            int metres = Numbers.Sqrt(Ground.Between(_world.CellOf(giant), goal)) / 1000;
            Order(OrderKind.Move, giant, goal);
            Run(1);
            int took = Until(() => _world.Order[giant] == OrderKind.None, 600 * Second);
            Assert.True(Ground.Between(_world.CellOf(giant), goal) < 5000L * 5000);
            Assert.InRange(took, 0, metres * 1000 / Types[Type(id)].Speed * 8 / 5 + 15 * Second); // with its fire out it is slow
        }
    }

    [Fact]
    public void Its_feet_stand_where_the_rules_say_and_follow_the_body()
    {
        int giant = Awake(Put("longlight", 0, 0));
        Giant legs = _world.GiantOf(giant);
        Order(OrderKind.Move, giant, Home + 90);
        for (int t = 0; t < 40 * Second; t++)
        {
            int[] x = [.. legs.FootX], since = [.. legs.Lifted];
            Run(1);
            int up = 0;
            for (int n = 0; n < 4; n++)
            {
                if (legs.Lifted[n] > 0) up++;
                if (legs.Lifted[n] == since[n] || legs.Lifted[n] == 0) Assert.Equal(x[n], legs.FootX[n]); // a foot on the ground never slides
                Assert.True(Numbers.Sqrt((long)(legs.FootX[n] - _world.X[giant]) * (legs.FootX[n] - _world.X[giant]) + (long)(legs.FootY[n] - _world.Y[giant]) * (legs.FootY[n] - _world.Y[giant])) < 36_000);
            }
            Assert.True(up <= 1);
        }
    }

    [Fact]
    public void A_foot_crushes_soldiers_and_spares_friends()
    {
        int giant = Awake(Put("domna", 0, 0));
        Quiet(giant);
        List<int> foes = [], friends = [];
        for (int n = 0; n < 6; n++) for (int side = -1; side <= 1; side += 2) { foes.Add(Quiet(Put("riflemen", 1, 14 + n * 4, side * 8))); friends.Add(Quiet(Put("conscripts", 0, 16 + n * 4, side * 8))); }
        foreach (int i in foes.Concat(friends)) _world.Give(new Command(_world.Player[i], OrderKind.SetStance, (int)Stance.HoldFire, -1, [_world.IdOf(i)]));
        Order(OrderKind.Move, giant, Home + 60);
        Run(45 * Second);
        Assert.Contains(foes, i => !_world.Alive[i]);
        Assert.All(friends, i => Assert.True(_world.Alive[i]));
    }

    [Fact]
    public void Everybody_aims_at_a_part_of_his_own()
    {
        Assert.Equal(GiantPart.Leg, World.AimsAt(Types[Type("riflemen")]));
        Assert.Equal(GiantPart.Leg, World.AimsAt(Types[Type("lamplighter")]));
        Assert.Equal(GiantPart.Side, World.AimsAt(Types[Type("halberd")]));
        Assert.Equal(GiantPart.Back, World.AimsAt(Types[Type("zeppelin")]));
    }

    [Fact]
    public void Tanks_shoot_the_hammer_off_and_what_falls_is_worth_money()
    {
        int giant = Quiet(Awake(Put("domna", 1, 0)));
        for (int n = 0; n < 8; n++) Put("halberd", 0, n * 5 - 18, 20);
        Until(() => !_world.GiantOf(giant).Has(GiantPart.Side), 120 * Second);
        Assert.False(_world.GiantOf(giant).Has(GiantPart.Side));
        Assert.True(_world.GiantOf(giant).Has(GiantPart.Leg));
        Assert.True(_world.Alive[giant]);
        Assert.True(Heard(EventKind.GiantPart));
        Assert.Single(_world.Scrap);
    }

    [Fact]
    public void With_a_leg_less_it_limps()
    {
        int whole = Awake(Put("domna", 0, 0, -20)), lame = Awake(Put("domna", 0, 0, 20));
        _world.GiantOf(lame).Parts[(int)GiantPart.Leg] = 0;
        _world.GiantOf(lame).LostLeg = 2;
        int a = _world.X[whole], b = _world.X[lame];
        Order(OrderKind.Move, whole, Home + 120);
        Order(OrderKind.Move, lame, Home + 120);
        Run(20 * Second);
        Assert.InRange((_world.X[lame] - b) * 100 / (_world.X[whole] - a), 45, 65);
    }

    [Fact]
    public void The_sea_feeds_the_shield_of_the_one_and_puts_out_the_fire_of_the_other()
    {
        int dry = Quiet(Awake(Put("longlight", 0, 0))), wet = Quiet(Awake(_world.Add(Type("longlight"), 0, Sea())));
        _world.GiantOf(dry).Shield = _world.GiantOf(wet).Shield = 100_000;
        Run(20 * Second);
        Assert.True(_world.GiantOf(dry).Shield < 100_000);
        Assert.True(_world.GiantOf(wet).Shield > 100_000);
        Assert.False(_world.IsCold(wet));
        Assert.False(_world.IsCold(Awake(Put("domna", 0, 40))));
        Assert.True(_world.IsCold(_world.Add(Type("domna"), 0, Sea() )));
    }

    [Fact]
    public void Its_fall_takes_ten_seconds_and_crushes_what_lies_below()
    {
        int giant = Quiet(Awake(Put("longlight", 1, 0))), tank = Quiet(Put("halberd", 0, 0, 22)), below = Quiet(Put("halberd", 1, 0, -14));
        _world.GiantOf(giant).Shield = 0;
        _world.Health[giant] = 100;
        Order(OrderKind.Attack, tank, -1, giant);
        Until(() => _world.IsFalling(giant), 20 * Second);
        Assert.True(_world.IsFalling(giant));
        Assert.True(Heard(EventKind.GiantFalls));
        Assert.True(_world.GiantOf(giant).FallY < -900); // away from the tank
        Run(World.HitsGround - 5);
        Assert.True(_world.Alive[giant] && _world.Alive[below]);
        Run(10);
        Assert.False(_world.Alive[below]);
        Assert.True(_world.Alive[tank]);
        Run(World.Topples);
        Assert.False(_world.Alive[giant]);
        Assert.Single(_world.GiantWrecks);
        Assert.Empty(_world.Giants);
        Assert.Equal(4, _world.Scrap.Count(s => s.Whole));
        // Soldiers behind it suffer less.
        int hidden = Quiet(Put("riflemen", 1, 0, -10)), open = Quiet(Put("riflemen", 1, 60, -10));
        Assert.True(Blow(hidden) < Blow(open));

        int Blow(int victim)
        {
            int before = _world.Health[victim], gun = Put("halberd", 0, victim == open ? 60 : 0, 12);
            Order(OrderKind.Attack, gun, -1, victim);
            Until(() => _world.Health[victim] < before, 20 * Second);
            int harm = before - _world.Health[victim];
            _world.Remove(gun);
            return harm;
        }
    }

    [Fact]
    public void Two_giants_meet_and_fight()
    {
        int one = Awake(Put("longlight", 0, 0)), other = Awake(Put("domna", 1, 45));
        int apart = Numbers.Sqrt(_world.DistanceBetween(one, other));
        Until(() => _world.IsFalling(one) || _world.IsFalling(other), 400 * Second);
        Assert.True(_world.IsFalling(one) || _world.IsFalling(other));
        Assert.True(Numbers.Sqrt(_world.DistanceBetween(one, other)) < apart);
        Assert.True(Heard(EventKind.GiantStrikes));
    }

    [Fact]
    public void The_great_light_takes_everybody_his_aim()
    {
        int giant = Awake(Put("longlight", 0, 0));
        int[] tanks = [.. Enumerable.Range(0, 5).Select(n => Put("bulwark", 1, n * 5 - 10, 24))];
        Until(() => _world.IsActive(giant), 10 * Second);
        Assert.True(_world.IsActive(giant)); // it uses it by itself
        Run(Second);
        Assert.All(tanks.Where(t => _world.Alive[t]), t => Assert.Equal(-1, _world.Aim[t]));
    }

    [Fact]
    public void The_eruption_falls_where_most_enemies_are_and_not_in_deep_water()
    {
        int giant = Awake(Put("domna", 0, 0));
        for (int n = 0; n < 8; n++) Quiet(Put("halberd", 1, n % 4 * 5 + 20, n / 4 * 6 + 20));
        Until(() => _world.IsActive(giant), 10 * Second);
        Assert.True(_world.IsActive(giant));
        Run(3 * Second);
        int rock = Array.Find(Types.Weapons, w => w.Id == "eruption-rock")!.Index;
        Assert.Contains(_world.Shots, s => s.Gun == rock);
        int cold = Awake(_world.Add(Type("domna"), 0, Sea()));
        Order(OrderKind.Ability, cold, -1);
        Run(2);
        Assert.False(_world.IsActive(cold));
    }

    [Fact]
    public void Nothing_holds_or_takes_over_a_giant()
    {
        int giant = Awake(Put("domna", 1, 0));
        foreach (Condition what in Types.Conditions) Assert.False(_world.Afflict(giant, what, 0));
    }

    // ---- In a match ----

    private static (Match Match, int Dock) WithDock(byte player = 0, string country = "france", string other = "russia")
    {
        MatchSetup setup = MatchSetup.Bases(5).With(country, other) with { Giants = true, StartMoney = 100_000, MapKnown = true };
        var match = new Match(setup);
        match.World.KeepEvents = true;
        int type = match.Own(player, Role.GiantDock), home = match.World.Map.Home(match.World.StartOf(player), Mover.Land);
        int cell = Enumerable.Range(0, match.World.Map.Cells).Where(c => match.CheckPlace(player, type, c, false) == Site.Fine).MinBy(c => match.World.Map.Between(c, home));
        match.Players[player].Queue.Add(new Job(type, match.World.IdOf(0), State: JobState.Ready));
        match.Give(new Command(player, OrderKind.Place, cell, -1, [], Type: type));
        for (int t = 0; t < 3; t++) match.Step();
        return (match, Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.Type[i] == type));
    }

    [Theory, InlineData(0), InlineData(1)]
    public void The_dock_begins_by_itself_and_everybody_hears_and_sees_it(byte player)
    {
        (Match match, int dock) = WithDock(player);
        Assert.InRange(match.GiantAt(dock), 0, 10);
        for (int t = 0; t < 2 * Second; t++) match.Step();
        Assert.Contains(match.World.Events, e => e.Kind == EventKind.GiantBegun && e.Unit == player);
        Assert.True(match.World.Views[1 - player].CanSee(dock));
        Assert.True(match.World.Views[1 - player].Notices(match.World.Events.First(e => e.Kind == EventKind.GiantBegun)));
    }

    [Fact]
    public void One_giant_in_a_match_and_no_second()
    {
        (Match match, int dock) = WithDock();
        int giant = match.Own(0, Role.Giant);
        while (match.GiantAt(dock) >= 0 && match.World.Tick < 700 * Second) match.Step();
        int walker = Enumerable.Range(0, match.World.Count).First(i => match.World.Alive[i] && match.World.Type[i] == giant);
        Assert.True(match.HasRaised(0));
        match.World.Remove(walker);
        match.Step();
        Assert.Equal(Lack.OnlyOne, match.WhyNot(0, giant));
        Assert.Equal(Lack.OnlyOne, match.WhyNot(0, match.Own(0, Role.GiantDock)));
    }

    [Fact]
    public void Who_breaks_the_dock_stops_the_giant()
    {
        (Match match, int dock) = WithDock();
        for (int t = 0; t < 20 * Second; t++) match.Step();
        match.World.Harm(dock, int.MaxValue / 2);
        match.Step();
        match.Step();
        Assert.Empty(match.Players[0].Queue);
        Assert.False(match.HasRaised(0));
        Assert.Equal(Lack.NeedsBuilding, match.WhyNot(0, match.Own(0, Role.GiantDock)));
    }

    [Fact]
    public void Without_the_switch_nobody_has_one()
    {
        var match = new Match(MatchSetup.Bases(5));
        Assert.Equal(Lack.Forbidden, match.WhyNot(0, match.Own(0, Role.GiantDock)));
    }

    [Fact]
    public void A_dock_keeps_nobody_in_the_match() => Assert.False(Types[Type("deep-cradle")].KeepsAlive);

    [Fact]
    public void A_match_with_giants_is_saved_in_every_state()
    {
        MatchSetup setup = MatchSetup.Bases(7, BotLevel.Medium, BotLevel.Medium).With("france", "russia") with { Giants = true, StartMoney = 9000 };
        var match = new Match(setup);
        MatchState state = MatchState.Begin(match);
        World world = match.World;
        int middle = world.Map.CellAt(world.Map.Wide * 1000, world.Map.High * 1000);
        for (int t = 0; t < 50; t++) match.Step();
        int one = world.Add(Type("longlight"), 0, middle), two = world.Add(Type("domna"), 1, middle + 40);
        foreach (int moment in (int[])[60, 200, 900])
        {
            for (int t = 0; t < moment; t++) match.Step();
            if (moment == 900 && world.Alive[two]) world.Harm(two, 1_000_000_000); // it falls while it is saved
            match.Step();
            Match copy = MatchState.Load(state.Save()).Match;
            Assert.Null(MatchState.Difference(match, copy));
            for (int t = 0; t < 300; t++) { match.Step(); copy.Step(); }
            Assert.Equal(match.Fingerprint(), copy.Fingerprint());
        }
    }

    [Fact]
    public void Without_a_weapon_it_walks_on_and_crushes()
    {
        int giant = Awake(Put("domna", 0, 0)), wall = Quiet(Put("pillbox", 1, 40, 8));
        (_world.GiantOf(giant).Parts[(int)GiantPart.Main], _world.GiantOf(giant).Parts[(int)GiantPart.Side]) = (0, 0);
        Order(OrderKind.AttackMove, giant, Home + 70);
        Run(2);
        Until(() => _world.Order[giant] == OrderKind.None, 120 * Second);
        Assert.True(Ground.Between(_world.CellOf(giant), Home + 70) < 6000L * 6000);
        Assert.True(!_world.Alive[wall] || _world.Health[wall] < _world.TypeOf(wall).Health * 100);
    }

    [Fact]
    public void An_order_to_the_edge_of_the_map_comes_to_an_end()
    {
        int giant = Awake(Put("longlight", 0, 0)), corner = Ground.CellAt(1000, 1000);
        Order(OrderKind.Move, giant, corner);
        Run(2);
        Until(() => _world.Order[giant] == OrderKind.None, 400 * Second);
        Assert.Equal(OrderKind.None, _world.Order[giant]);
        Assert.True(Ground.Between(_world.CellOf(giant), corner) < 12_000L * 12_000);
    }

    [Fact]
    public void Nobody_runs_after_one_that_falls()
    {
        int giant = Awake(Put("domna", 1, 30)), tank = Put("halberd", 0, 0);
        Order(OrderKind.Attack, tank, -1, giant);
        Run(5);
        _world.Health[giant] = 100;
        Until(() => _world.IsFalling(giant), 30 * Second);
        Assert.True(_world.IsFalling(giant));
        Run(5);
        Assert.NotEqual(OrderKind.Attack, _world.Order[tank]);
    }

    // ---- The computers and the long night ----

    [Fact]
    public void A_computer_saves_for_a_giant_and_leads_it()
    {
        // It has what a dock needs and a good income. The match ends for this test when the giant has left its dock, or somebody has won.
        for (ulong seed = 100; seed < 110; seed++)
        {
            var match = new Match(MatchSetup.Teams(seed, Map.WaddenSea, "1v1", BotLevel.Medium) with { Giants = true });
            int from = -1, giant = -1;
            while (match.Winner < 0 && match.World.Tick < 26 * 60 * Second)
            {
                match.Step();
                if (giant < 0 && match.World.Giants.Count > 0) { giant = match.World.SlotOf(match.World.Giants[0].Unit); from = match.World.CellOf(giant); }
                if (giant >= 0 && match.World.Alive[giant] && match.World.Map.Between(from, match.World.CellOf(giant)) > 40_000L * 40_000) return;
            }
        }
        Assert.Fail("in ten matches no computer has led a giant away from its dock");
    }

    [Theory, InlineData(19, false), InlineData(20, true), InlineData(21, false), InlineData(30, true)]
    public void The_last_wave_of_the_night_brings_a_giant(int wave, bool comes)
    {
        var match = new Match(MatchSetup.Survive(3, "Storm Coast", BotLevel.Medium) with { Giants = true });
        match.Step();
        match.Survival!.Wave = wave;
        match.Give(new Command(0, OrderKind.CallWave, -1, -1, []));
        for (int t = 0; t < 40 * Second && match.Winner < 0 && match.World.Giants.Count == 0; t++) match.Step();
        Assert.Equal(comes, match.World.Giants.Count == 1);
    }
}
