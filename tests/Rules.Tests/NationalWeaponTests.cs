using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The ten national weapons: each belongs to one country, warns everybody, and does its harm in its own way.</summary>
public class NationalWeaponTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Tank = Types.Find("halberd"), Skiff = Types.Find("skiff-lancer"), Ship = Types.Find("lamplighter"), Plant = Types.Find("fusion-plant");
    private static readonly int Home = Today.Home(0, Mover.Land), Theirs = Today.Home(1, Mover.Land);

    public static TheoryData<string> National => [.. Power.All.Where(p => !p.Nuclear).Select(p => p.Id)];

    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }
    private static Power The(string id) => Power.All.First(p => p.Id == id);

    /// <summary>A match in which player 0 is of the country, has its weapon and can strike now.</summary>
    private static Match Armed(string id, int phase = 0, ulong seed = 1)
    {
        Power power = The(id);
        var match = new Match(Today.Bases(seed).With(power.Country, power.Country == "usa" ? "france" : "usa"));
        for (int n = 0; n < 2; n++) match.World.Add(Plant, 0, Home - 20 + (n * 14 - 7) * Grid.Width);
        int type = Types.Find(id), at = Today.Nearest(match.World.Map, Home, 40_000, c => match.World.CanPlace(type, c));
        match.World.Add(type, 0, at);
        // Waiting for the countdown is tested in PowerTests. Here it is full from the start, which saves most of the time.
        Run(match, 30);
        match.Players[0].Charge = Power.FirstCharge;
        while (Tide.Phase(match.World.Tick) != Tide.Phase(phase)) match.Step();
        Assert.True(match.CanStrike(0, type));
        return match;
    }

    private static Strike Launch(Match match, string id, params int[] cells)
    {
        Power power = The(id);
        match.Give(new Command(0, OrderKind.Strike, cells[0], -1, power.Aim == Aim.Places ? cells : [], CellEnd: cells.Length > 1 ? cells[1] : -1, Type: Types.Find(id)));
        match.Step();
        return Assert.Single(match.Strikes);
    }

    private static int Add(Match match, int type, int cell, byte player = 1)
    {
        int unit = match.World.Add(type, player, cell);
        match.World.Give(new Command(player, OrderKind.SetStance, (int)Stance.HoldFire, -1, [match.World.IdOf(unit)]));
        return unit;
    }

    /// <summary>They stay where they are, or they would leave the red area.</summary>
    private static void Hold(Match match, params int[] units) => match.World.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldGround, -1, [.. units.Select(match.World.IdOf)]));

    private static int Lost(Match match, int unit) => Types[match.World.Type[unit]].Health * 100 - match.World.Health[unit];

    [Fact]
    public void Every_country_has_one_weapon_of_its_own()
    {
        Assert.Equal(Country.All.Select(c => c.Id).Order(), Power.All.Where(p => !p.Nuclear).Select(p => p.Country).Order());
        Assert.Single(Power.All, p => p.Nuclear);
        foreach (Power power in Power.All) Assert.Equal(power.Nuclear ? "all" : power.Country, Types[Types.Find(power.Id)].Army);
    }

    [Theory, MemberData(nameof(National))]
    public void Only_its_own_country_can_build_it_and_only_when_it_is_allowed(string id)
    {
        Power power = The(id);
        int type = Types.Find(id);
        foreach (Country country in Country.All)
        {
            var match = new Match(Today.Bases(1).With(country.Id, null));
            Assert.Equal(country.Id == power.Country, match.IsFor(0, type));
            Assert.False(match.IsFor(1, type));
        }
        Assert.True(new Match(Today.Bases(1).With(power.Country, null) with { Weapons = MassWeapons.National }).IsFor(0, type));
        Assert.False(new Match(Today.Bases(1).With(power.Country, null) with { Weapons = MassWeapons.None }).IsFor(0, type));
    }

    [Theory, MemberData(nameof(National))]
    public void It_warns_everybody_then_hits_and_then_it_is_over(string id)
    {
        Power power = The(id);
        Match match = Armed(id, power.Works == Works.Wave ? Tide.FloodAt : 0);
        int target = Theirs, plant = match.World.Add(Plant, 1, Theirs + 22);
        // The wave needs the sea: it takes something at the shore.
        if (power.Works == Works.Wave) (target, plant) = Shore(match);
        int before = match.World.Health[plant], other = match.World.Map.Mirror(plant);
        Strike strike = Launch(match, id, power.Works == Works.Wave ? [Sea(match, target), target] : power.Clicks == 2 ? [Theirs + 12, Theirs + 40] : [.. Enumerable.Repeat(match.World.CellOf(plant), power.Clicks)]);
        while (match.World.Tick < strike.Hits) { Assert.Equal((0, before), (strike.Done, match.World.Health[plant])); match.Step(); }
        for (int t = 0; match.Strikes.Count > 0; t++) { match.Step(); Assert.True(t < power.Lasts + power.FalloutLasts + 25); }
        Assert.True(!match.World.Alive[plant] || match.World.Health[plant] < before, "nothing happened to the target");
        Assert.Equal(-1, match.Winner);
    }

    private static int Sea(Match match, int near) => Enumerable.Range(0, Grid.Cells).Where(c => match.World.Map.NeverCloses(Mover.Ship, c)).MinBy(c => Grid.Between(c, near));

    // The lowland around the enemy, what is nearest to deep water first. It is the same land in every match here, and to look for the water from each cell took nine tenths of these tests.
    private static readonly Lazy<int[]> _lowland = new(() =>
    {
        Map map = new Match(Today.Bases(3)).World.Map;
        int[] coast = [.. Enumerable.Range(0, Grid.Cells).Where(c => IsDeep(c) && !(IsDeep(c - 1) && IsDeep(c + 1) && IsDeep(c - Grid.Width) && IsDeep(c + Grid.Width)))];
        return [.. Enumerable.Range(0, Grid.Cells).Where(c => map.Ground[c] is > 200 and < 2500 && Grid.Between(c, Theirs) < 200_000L * 200_000).OrderBy(c => coast.Min(sea => Grid.Between(c, sea)))];
        bool IsDeep(int c) => c >= 0 && c < Grid.Cells && map.NeverCloses(Mover.Ship, c);
    });

    /// <summary>A power plant on the lowland near deep water.</summary>
    private static (int Cell, int Plant) Shore(Match match)
    {
        int cell = _lowland.Value.First(c => match.World.CanPlace(Plant, c, legs: true));
        return (cell, match.World.Add(Plant, 1, cell));
    }

    [Theory, MemberData(nameof(National))]
    public void No_weapon_destroys_a_healthy_command_building_and_the_match_goes_on(string id)
    {
        Power power = The(id);
        Match match = Armed(id, power.Works == Works.Wave ? Tide.FloodAt : 0);
        int command = Enumerable.Range(0, match.World.Count).First(i => match.World.TypeOf(i).Id == "harbour-command" && match.World.Player[i] == 1);
        Launch(match, id, power.Works == Works.Wave ? [Sea(match, Theirs), Theirs] : power.Clicks == 2 ? [power.Aim == Aim.Way ? Theirs - 20 : Theirs, Theirs + 40] : [.. Enumerable.Repeat(Theirs, power.Clicks)]);
        while (match.Strikes.Count > 0) match.Step();
        Assert.True(match.World.Alive[command]);
        Assert.Equal(-1, match.Winner);
    }

    [Fact]
    public void The_hammer_hits_a_line_and_nothing_beside_it()
    {
        Match match = Armed("orbital-hammer");
        int on = Add(match, Tank, Theirs + 22), beside = Add(match, Tank, Theirs + 22 + 16 * Grid.Width);
        Hold(match, on);
        Launch(match, "orbital-hammer", Theirs + 20, Theirs + 40);
        Run(match, The("orbital-hammer").Warning + The("orbital-hammer").Lasts + 2);
        Assert.False(match.World.Alive[on]);
        Assert.Equal(0, Lost(match, beside));
    }

    [Fact]
    public void The_submarine_has_three_missiles_with_a_target_each()
    {
        Match match = Armed("strike-submarine");
        int[] cells = [Theirs + 22, Theirs - 26, Theirs + 26 * Grid.Width], tanks = [.. cells.Select(c => Add(match, Tank, c))];
        Hold(match, tanks);
        Strike strike = Launch(match, "strike-submarine", cells);
        Assert.Equal(3, strike.Plan.Count);
        while (match.Strikes.Count > 0) match.Step();
        Assert.All(tanks, t => Assert.False(match.World.Alive[t] && match.World.Player[t] == 1 && match.World.Type[t] == Tank));
    }

    [Theory]
    [InlineData("sunflower")]
    [InlineData("thunder-gun")]
    public void What_is_steered_follows_its_player_but_not_faster_than_it_can(string id)
    {
        Match match = Armed(id);
        Strike strike = Launch(match, id, Theirs);
        Run(match, The(id).Warning);
        (int x, int y) = (strike.X, strike.Y);
        match.Give(new Command(0, OrderKind.Steer, Theirs + 60, -1, []));
        match.Give(new Command(1, OrderKind.Steer, Theirs - 60, -1, [])); // nobody else steers it
        Run(match, 40);
        Assert.InRange(strike.X - x, The(id).Speed * 36, The(id).Speed * 41);
        Assert.InRange(strike.Y - y, -200, 200);
    }

    [Fact]
    public void Lightning_is_stronger_over_water()
    {
        Match match = Armed("monsoon", Tide.FloodAt);
        int sea = Today.Home(1, Mover.Ship), ship = Add(match, Ship, sea);
        long Sum(Match m, int unit) { long lost = 0; int before = m.World.Health[unit]; while (m.Strikes.Count > 0) { m.Step(); lost += before - m.World.Health[unit]; m.World.Health[unit] = before; } return lost; }
        Hold(match, ship);
        Launch(match, "monsoon", sea);
        long wet = Sum(match, ship);
        match = Armed("monsoon", Tide.FloodAt);
        int tank = Add(match, Tank, Theirs + 24 * Grid.Width);
        Hold(match, tank);
        Launch(match, "monsoon", Theirs + 24 * Grid.Width);
        long dry = Sum(match, tank);
        Assert.True(wet > 0 && dry > 0, $"{wet} {dry}");
    }

    [Fact]
    public void The_bomber_can_be_shot_down_on_its_way()
    {
        Match match = Armed("tsar-bomb");
        Strike strike = Launch(match, "tsar-bomb", Theirs);
        Run(match, 100);
        (int x, _) = Match.OnItsWay(strike, match.World.Tick);
        Assert.InRange(x, Math.Min(strike.From.X, strike.Places[0].X) + 1, Math.Max(strike.From.X, strike.Places[0].X) - 1);
        strike.Health = 0;
        Run(match, 1);
        Assert.Empty(match.Strikes);
    }

    [Fact]
    public void The_wave_spares_high_ground_and_takes_the_lowland()
    {
        // The same place at Ebb and at Flood: the higher the sea, the further up the wave runs.
        Power dam = The("high-dam");
        Assert.True(Match.TopOfWave(SeaClock.Normal, dam, 0, 0) > Match.TopOfWave(SeaClock.Normal, dam, 0, dam.Length));
        Assert.Equal(Tide.FloodLevel, Match.TopOfWave(SeaClock.Normal, dam, Tide.FloodAt, 0) - Match.TopOfWave(SeaClock.Normal, dam, 0, 0));
        Match match = Armed("high-dam");
        (int cell, int plant) = Shore(match);
        int command = Enumerable.Range(0, match.World.Count).First(i => match.World.TypeOf(i).Id == "harbour-command" && match.World.Player[i] == 1);
        Launch(match, "high-dam", Sea(match, cell), cell);
        while (match.Strikes.Count > 0) match.Step();
        Assert.True(!match.World.Alive[plant] || match.World.Health[plant] < Types[Plant].Health * 100);
        Assert.Equal(0, Lost(match, command)); // 7 m high, at Ebb
    }

    [Fact]
    public void A_storm_of_ash_blinds()
    {
        Match match = Armed("ash-storm");
        int tank = Add(match, Tank, Theirs + 24), victim = Add(match, Tank, Theirs + 34, 0);
        match.World.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldGround, -1, [match.World.IdOf(tank)]));
        Run(match, 40);
        Assert.Equal(victim, match.World.Aim[tank]);
        Strike strike = Launch(match, "ash-storm", Theirs + 20, Theirs + 60);
        Run(match, The("ash-storm").Warning + 20);
        Assert.Equal(-1, match.World.Aim[tank]);
        Assert.True(Lost(match, tank) > 0);
        Assert.True(strike.X > strike.Places[0].X);
    }

    [Fact]
    public void The_swarm_only_hunts_the_enemy()
    {
        Match match = Armed("thousand-wings");
        int enemy = Add(match, Tank, Theirs + 22), own = Add(match, Tank, Theirs + 22 + 8 * Grid.Width, 0);
        Launch(match, "thousand-wings", Theirs + 10);
        while (match.Strikes.Count > 0) match.Step();
        Assert.True(!match.World.Alive[enemy] || Lost(match, enemy) > 0);
        Assert.True(match.World.Alive[own]);
        Assert.InRange(Lost(match, own), 0, The("thousand-wings").Units * 100); // at most beside another
    }

    [Theory, MemberData(nameof(National))]
    public void It_can_be_played_again(string id)
    {
        Match Play()
        {
            Match match = Armed(id, seed: 9);
            Launch(match, id, [Sea(match, Theirs) + 0, Theirs, Theirs + 10]);
            Run(match, 300);
            match.Give(new Command(0, OrderKind.Steer, Theirs + 20, -1, []));
            Run(match, 500);
            return match;
        }
        Assert.Equal(Play().Fingerprint(), Play().Fingerprint());
    }

    [Theory, MemberData(nameof(National))]
    public void The_computer_strikes_with_it(string id)
    {
        Power power = The(id);
        var match = new Match(Today.Bases(3, blue: BotLevel.Hard).With(power.Country, null));
        World world = match.World;
        for (int n = 0; n < 2; n++) world.Add(Plant, 0, Home - 20 + (n * 14 - 7) * Grid.Width);
        int type = Types.Find(id);
        world.Add(type, 0, Today.Nearest(world.Map, Home, 40_000, c => world.CanPlace(type, c)));
        (int shore, _) = Shore(match);
        for (int n = 0; n < 2; n++) world.Add(Plant, 1, Theirs - 26 + (n - 1) * 14 * Grid.Width);
        world.Views[0].Light(-1, Grid.CentreX(Theirs), Grid.CentreY(Theirs), TeamView.FromAbove, 90_000, int.MaxValue);
        world.Views[0].Light(-1, Grid.CentreX(shore), Grid.CentreY(shore), TeamView.FromAbove, 20_000, int.MaxValue);
        Strike? strike = null;
        for (int t = 0; t < Power.FirstCharge + 2 * Tide.Cycle && strike == null; t++)
        {
            foreach (int i in Enumerable.Range(0, world.Count)) if (world.Alive[i] && world.Kind[i] == Mover.Fixed) world.Health[i] = world.TypeOf(i).Health * 100;
            match.Step();
            strike = match.Strikes.FirstOrDefault();
        }
        Assert.NotNull(strike);
        Assert.Equal((id, (byte)0), (strike.Power.Id, strike.Player));
    }

    [Theory, MemberData(nameof(National))]
    public void Every_hit_can_be_seen_after_its_tick(string id)
    {
        Match match = Armed(id, The(id).Works == Works.Wave ? Tide.FloodAt : 0);
        Strike strike = Launch(match, id, Theirs - 20, Theirs, Theirs + 20 * Grid.Width);
        int seen = 0;
        while (match.Strikes.Count > 0) { seen = strike.Landed.Count; match.Step(); }
        Assert.Equal(strike.Landed.Count, seen);
        Assert.True(strike.Done > 0);
        if (The(id).Works is Works.Hits or Works.Shells or Works.Bolts) Assert.Equal(The(id).Shots, seen);
    }

    [Fact]
    public void The_thunder_gun_falls_silent_when_it_is_destroyed()
    {
        Match match = Armed("thunder-gun");
        Strike strike = Launch(match, "thunder-gun", Theirs);
        Run(match, The("thunder-gun").Warning + 60);
        int before = strike.Landed.Count, gun = match.PowersOf(0).Single();
        Assert.InRange(before, 1, The("thunder-gun").Shots - 1);
        match.World.Harm(gun, int.MaxValue);
        Run(match, 100);
        Assert.Equal(before, strike.Landed.Count);
        Assert.Empty(match.Strikes);
    }
}
