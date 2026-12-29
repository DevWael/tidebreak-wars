using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The special units of the countries, and the traits that make them special.</summary>
public class SpecialUnitTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Home = Today.Home(0, Mover.Land);
    private static int Type(string id) => Types.Find(id);
    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }

    [Fact]
    public void A_country_has_its_own_tank_instead_of_the_one_of_the_union()
    {
        var match = new Match(Today.Bases(1).With("germany", "france"));
        Assert.True(match.IsFor(0, Type("panther")));
        Assert.False(match.IsFor(0, Type("halberd")));
        Assert.False(match.IsFor(1, Type("panther")));
        Assert.True(match.IsFor(1, Type("halberd")));
        // It also starts with it.
        Assert.Contains(Enumerable.Range(0, match.World.Count), i => match.World.Player[i] == 0 && match.World.Type[i] == Type("panther"));
        Assert.DoesNotContain(Enumerable.Range(0, match.World.Count), i => match.World.Player[i] == 0 && match.World.Type[i] == Type("halberd"));
    }

    [Fact]
    public void What_moves_in_another_way_comes_on_top()
    {
        var match = new Match(Today.Bases(1).With("ukraine", "usa"));
        Assert.True(match.IsFor(0, Type("steppe-raider")) && match.IsFor(0, Type("skiff-lancer")));
        Assert.False(match.IsFor(1, Type("steppe-raider")));
        Assert.True(match.IsFor(1, Type("ghost")) && !match.IsFor(1, Type("nightjar")));
    }

    [Fact]
    public void Active_protection_stops_one_missile_and_then_needs_time()
    {
        var match = new Match(Today.Bases(1).With("germany", "egypt"));
        World world = match.World;
        // At Ebb, far from everybody else, 40 m from each other.
        int cell = Enumerable.Range(0, Grid.Cells - 30).Where(c => c % Grid.Width < Grid.Width - 30 && new[] { 0, 10, 20 }.All(n => !world.Map.IsClosed(Mover.Tank, c + n, 0)))
            .First(c => Enumerable.Range(0, world.Count).All(i => Grid.Between(c, world.CellOf(i)) > 90_000L * 90_000));
        int tank = world.Add(Type("panther"), 0, cell), full = world.Health[tank], team = world.Add(Type("missile-team"), 1, cell + 20);
        match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(tank)]));
        Assert.True(world.IsShielded(tank));
        for (int t = 0; t < 60 && world.IsShielded(tank); t++) match.Step();
        Assert.False(world.IsShielded(tank));
        Run(match, 20);
        Assert.Equal(full, world.Health[tank]);
        // It cannot stop the next one so soon.
        world.Add(Type("missile-team"), 1, cell + 20 + 2 * Grid.Width);
        for (int t = 0; t < 100 && world.Health[tank] == full; t++) match.Step();
        Assert.True(world.Health[tank] < full);
        Assert.True(world.Alive[team]);
    }

    [Fact]
    public void A_stealth_bomber_is_seen_only_from_near()
    {
        var match = new Match(Today.Bases(1).With("usa", "egypt"));
        World world = match.World;
        int theirs = Today.Home(1, Mover.Land);
        // In sight of the base, and not near to anybody.
        int[] others = [.. Enumerable.Range(0, world.Count).Where(i => world.Team[i] == 1)];
        int cell = Enumerable.Range(0, Grid.Cells).Where(c => others.All(i => Grid.Between(c, world.CellOf(i)) > 60_000L * 60_000)).MinBy(c => Grid.Between(c, theirs));
        int ghost = world.Add(Type("ghost"), 0, cell), plain = world.Add(Type("nightjar"), 0, cell);
        match.Step();
        Assert.True(world.Views[1].CanSee(plain));
        Assert.False(world.Views[1].CanSee(ghost));
        // Somebody right below it sees it.
        world.Add(Type("riflemen"), 1, cell);
        match.Step();
        match.Step();
        Assert.True(world.Views[1].CanSee(ghost));
    }

    [Fact]
    public void The_raider_repairs_itself_when_it_is_left_in_peace()
    {
        var match = new Match(Today.Bases(1).With("ukraine", "usa"));
        int raider = match.World.Add(Type("steppe-raider"), 0, Home + 40 * Grid.Width + 30);
        match.World.Health[raider] /= 2;
        int before = match.World.Health[raider];
        Run(match, 200);
        Assert.InRange(match.World.Health[raider], before + 1, Types[Type("steppe-raider")].Health * 100);
    }

    /// <summary>A place on the flats, dry at Ebb and under water at Flood, far from everybody.</summary>
    private static int Flat(World world) => Enumerable.Range(0, Grid.Cells).First(c => !world.Map.IsClosed(Mover.Tank, c, 0) && !world.Map.NeverCloses(Mover.Tank, c) && world.Map.CanPark(Mover.Tank, c) && world.Map.CanPark(Mover.Tank, c + 5)
        && Enumerable.Range(0, world.Count).All(i => Grid.Between(c, world.CellOf(i)) > 90_000L * 90_000));

    [Fact]
    public void Tanks_beside_a_floating_rig_stay_there_by_themselves()
    {
        var match = new Match(Today.Bases(1).With("egypt", "usa"));
        World world = match.World;
        int cell = Flat(world), tank = world.Add(Type("halberd"), 0, cell), rig = world.Add(Type("crossing-rig"), 0, cell + 5), at = world.CellOf(tank);
        var log = new List<string>();
        while (Tide.Phase(world.Tick) != TidePhase.Flood)
        {
            match.Step();
            if (world.IsMoving(tank) || world.IsMoving(rig)) log.Add($"{world.Tick}: tank {world.IsMoving(tank)} {world.Order[tank]} rig {world.IsMoving(rig)} {world.Order[rig]} far {Math.Sqrt(world.DistanceBetween(tank, rig)) / 1000:F1} carried {world.IsCarried(tank)}");
        }
        Assert.True(Grid.Between(world.CellOf(tank), at) < 8000L * 8000, string.Join(" | ", log.Take(12)));
        Assert.False(world.IsCaught(tank));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tanks_beside_a_floating_rig_ride_out_the_flood(bool rig)
    {
        var match = new Match(Today.Bases(1).With("egypt", "usa"));
        World world = match.World;
        int cell = Flat(world), tank = world.Add(Type("halberd"), 0, cell);
        if (rig) world.Add(Type("crossing-rig"), 0, cell + 5);
        match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldGround, -1, [world.IdOf(tank)]));
        var rigs = new List<int>();
        while (Tide.Phase(world.Tick) != TidePhase.Flood)
        {
            match.Step();
            // Whoever asks about everybody at once gets the same answers.
            world.ListRigs(rigs);
            for (int i = 0; i < world.Count; i++) Assert.Equal(world.IsCarried(i), world.IsCarried(i, rigs));
        }
        Assert.Equal(rig, world.IsCarried(tank));
        Run(match, 20);
        Assert.Equal(!rig, world.IsCaught(tank) || !world.Alive[tank]);
        if (rig) Assert.Equal(Types[Type("halberd")].Health * 100, world.Health[tank]);
    }

    [Fact]
    public void A_guard_shoots_down_missiles_at_its_friends_and_needs_time_between_them()
    {
        var match = new Match(Today.Bases(1).With("pakistan", "egypt"));
        World world = match.World;
        int cell = Enumerable.Range(0, Grid.Cells - 30).Where(c => c % Grid.Width < Grid.Width - 30 && new[] { 0, 10, 20 }.All(n => !world.Map.IsClosed(Mover.Tank, c + n, 0)))
            .First(c => Enumerable.Range(0, world.Count).All(i => Grid.Between(c, world.CellOf(i)) > 90_000L * 90_000));
        int tank = world.Add(Type("halberd"), 0, cell), guard = world.Add(Type("markhor"), 0, cell + 4 * Grid.Width), full = world.Health[tank];
        world.Add(Type("missile-team"), 1, cell + 20);
        match.Give(new Command(0, OrderKind.SetStance, (int)Stance.HoldFire, -1, [world.IdOf(tank)]));
        for (int t = 0; t < 60 && world.IsShielded(guard); t++) match.Step();
        Assert.False(world.IsShielded(guard));
        int used = world.Tick, shield = Types[Type("markhor")].Shield;
        Run(match, 20);
        Assert.Equal(full, world.Health[tank]);
        while (!world.IsShielded(guard) && world.Tick < used + 2 * shield) match.Step(); // the next missile uses it up again at once
        Assert.InRange(world.Tick - used, shield - 1, shield + 1);
    }

    [Fact]
    public void Air_defence_can_stop_the_nuclear_missile_but_never_surely()
    {
        int stopped = 0, hits = 0;
        for (ulong seed = 1; seed <= 24; seed++)
        {
            var match = new Match(Today.Bases(seed).With("egypt", "pakistan"));
            int theirs = Today.Home(1, Mover.Land);
            foreach (int side in new[] { -1, 1 }) match.World.Add(Type("markhor"), 1, theirs + side * 16);
            for (int n = 0; n < 2; n++) match.World.Add(Type("fusion-plant"), 0, Home - 20 + (n * 14 - 7) * Grid.Width);
            match.World.Add(Type("missile-silo"), 0, Today.Nearest(match.World.Map, Home, 0, c => match.World.CanPlace(Type("missile-silo"), c)));
            Run(match, 5);
            match.Players[0].Charge = Power.FirstCharge;
            match.Give(new Command(0, OrderKind.Strike, theirs, -1, [], Type: Type("missile-silo")));
            match.Step();
            Strike strike = Assert.Single(match.Strikes);
            while (match.Strikes.Count > 0 && strike.Done == 0) match.Step();
            if (strike.Done > 0) hits++; else stopped++;
            Assert.Equal(strike.Done == 0, strike.Stopped.Count == 1);
        }
        // Two guards stop about 58 of 100.
        Assert.InRange(stopped, 7, 20);
        Assert.Equal(24, stopped + hits);
    }
}
