using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Hackers stop buildings from afar for a while, and can be stopped themselves.</summary>
public class HackerTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private readonly World _world = new(1, 60, WorldSettings.WithBases);

    private int Add(string id, byte player, int cell, Stance stance = Stance.HoldFire)
    {
        int unit = _world.Add(_world.Types.Find(id), player, cell);
        _world.Stances[unit] = stance;
        return unit;
    }

    private void Run(int ticks, Action? each = null) { for (int t = 0; t < ticks; t++) { _world.Step(); each?.Invoke(); } }

    /// <summary>A hacker with a turret of the enemy in reach, ordered to break in.</summary>
    private (int Hacker, int Turret) Set(int cells = 36, string what = "sentinel-turret")
    {
        int turret = Add(what, 1, Home, Stance.Guard), hacker = Add("hacker", 0, Home + cells);
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Views[0].Light(-1, _world.X[turret], _world.Y[turret], TeamView.FromAbove, 20_000, int.MaxValue);
        _world.Give(new Command(0, OrderKind.Attack, -1, turret, [hacker]));
        return (hacker, turret);
    }

    [Fact]
    public void A_turret_is_silent_for_a_while_and_then_has_new_passwords()
    {
        (int hacker, int turret) = Set();
        Run(World.BreakInTicks / 2);
        Assert.False(_world.IsHacked(turret));
        Assert.InRange(_world.BreakInOf(hacker), 300, 700);
        Run(World.BreakInTicks / 2 + 5);
        Assert.True(_world.IsHacked(turret));
        Assert.Equal(hacker, _world.HackerOf(turret));
        int prey = Add("halberd", 0, Home + 15);
        Run(World.HackTicks - 20);
        Assert.Equal(_world.TypeOf(prey).Health * 100, _world.Health[prey]);    // it does not fire
        Run(60);
        Assert.False(_world.IsHacked(turret));
        Assert.True(_world.Health[prey] < _world.TypeOf(prey).Health * 100);    // and now it does
        Run(World.PasswordTicks - 60);
        Assert.False(_world.IsHacked(turret));
        Assert.Equal(0, _world.BreakInOf(hacker));
        Run(World.BreakInTicks + 40);
        Assert.True(_world.IsHacked(turret));                                   // the order still stands
    }

    [Fact]
    public void One_hit_cuts_the_link()
    {
        (int hacker, int turret) = Set();
        Run(World.BreakInTicks + 10);
        Assert.True(_world.IsHacked(turret));
        int rifles = Add("riflemen", 1, Home + 50);
        _world.Give(new Command(1, OrderKind.Attack, -1, hacker, [rifles]));
        for (int t = 0; t < 60 && _world.Health[hacker] == _world.TypeOf(hacker).Health * 100; t++) _world.Step();
        Run(3);
        Assert.False(_world.IsHacked(turret));
        Assert.True(_world.PasswordsLeft(turret) > World.PasswordTicks - 100);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_link_shows_where_he_is_unless_he_covers_his_tracks(bool covers)
    {
        (int hacker, int turret) = Set(45, "fusion-plant");
        _world.Auto[hacker] = false;
        Run(5);
        Assert.False(_world.Views[1].CanSee(hacker));
        for (int t = 0; t < 300 && _world.BreakInOf(hacker) < 700; t++) _world.Step();
        if (covers) _world.Give(new Command(0, OrderKind.Ability, -1, -1, [hacker]));
        bool seen = false;
        int eyes = _world.TypeOf(turret).Sight;
        Run(80, () => seen |= _world.Views[1].CanSee(hacker));
        Assert.True(_world.IsHacked(turret), $"{Numbers.Sqrt(_world.DistanceBetween(hacker, turret))} of {eyes}");
        Assert.Equal(!covers, seen);
    }

    [Fact]
    public void A_jammer_beside_the_building_keeps_him_out_and_cuts_a_link()
    {
        (int hacker, int turret) = Set();
        Run(World.BreakInTicks + 10);
        Assert.True(_world.IsHacked(turret));
        int jammer = Add("hush", 1, Home - 5);
        Run(5);
        Assert.False(_world.IsHacked(turret));
        Assert.True(_world.IsSealed(turret));
        Run(World.PasswordTicks + World.BreakInTicks + 40);
        Assert.False(_world.IsHacked(turret));
        _world.Health[jammer] = 0;
        _world.Remove(jammer);
        Run(World.BreakInTicks + 40);
        Assert.True(_world.IsHacked(turret));
    }

    [Fact]
    public void Without_an_order_he_breaks_into_what_is_in_reach_and_not_when_told_to_hold()
    {
        int plant = Add("fusion-plant", 1, Home), hacker = Add("hacker", 0, Home + 25, Stance.Guard);
        Run(World.BreakInTicks + 40);
        Assert.True(_world.IsHacked(plant));
        _world.Stances[hacker] = Stance.HoldFire;
        Run(10);
        Assert.False(_world.IsHacked(plant));
    }

    [Fact]
    public void On_an_attack_he_stops_turrets_from_outside_their_reach()
    {
        int turret = Add("sentinel-turret", 1, Home + 60, Stance.Guard), hacker = Add("hacker", 0, Home, Stance.Guard);
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Give(new Command(0, OrderKind.AttackMove, Home + 60, -1, [hacker]));
        bool hacked = false;
        Run(60 * Tide.TicksPerSecond, () => hacked |= _world.IsHacked(turret));
        Assert.True(hacked);
        Assert.True(_world.Alive[hacker]);
    }

    [Fact]
    public void A_friend_who_brushes_past_does_not_cut_the_link()
    {
        (int hacker, int turret) = Set();
        Run(World.BreakInTicks + 10);
        Assert.True(_world.IsHacked(turret));
        int tank = Add("halberd", 0, _world.CellOf(hacker) + 12 * Map.Width), x = _world.X[hacker], y = _world.Y[hacker];
        _world.Give(new Command(0, OrderKind.Move, _world.CellOf(hacker) - 14 * Map.Width, -1, [tank]));
        Run(8 * Tide.TicksPerSecond);
        Assert.True(Math.Abs(_world.X[hacker] - x) + Math.Abs(_world.Y[hacker] - y) > 100, "nobody pushed him");
        Assert.True(_world.IsHacked(turret));
    }

    [Fact]
    public void What_was_planned_behind_a_hack_is_done()
    {
        (int hacker, int turret) = Set();
        int plant = Add("fusion-plant", 1, Home + 12 * Map.Width);
        _world.Views[0].Light(-1, _world.X[plant], _world.Y[plant], TeamView.FromAbove, 20_000, int.MaxValue);
        _world.Give(new Command(0, OrderKind.Attack, -1, plant, [hacker], Queue: true));
        _world.Give(new Command(0, OrderKind.Move, Home + 60, -1, [hacker], Queue: true));
        bool both = false;
        Run(60 * Tide.TicksPerSecond, () => both |= _world.IsHacked(plant));
        Assert.True(both);
        Assert.Empty(_world.PlanOf(hacker));
        Assert.True(World.DistanceTo(_world.CellOf(hacker), Home + 60) < 10_000L * 10_000);
    }

    [Theory]
    [InlineData("pillbox", 60)]
    [InlineData("sentinel-turret", 70)]
    public void On_guard_he_holds_the_whole_link(string what, int metres)
    {
        int turret = Add(what, 1, Home, Stance.Guard), hacker = Add("hacker", 0, Home + metres / 2, Stance.Guard);
        _world.OpenEyes(mapKnown: true, light: false);
        _world.Views[0].Light(-1, _world.X[turret], _world.Y[turret], TeamView.FromAbove, 20_000, int.MaxValue);
        int longest = 0, now = 0;
        Run(40 * Tide.TicksPerSecond, () => { now = _world.IsHacked(turret) ? now + 1 : 0; longest = Math.Max(longest, now); });
        Assert.True(_world.Alive[hacker]);
        Assert.InRange(longest, World.HackTicks - 5, World.HackTicks);
    }

    [Fact]
    public void He_opens_turrets_that_reach_further_than_usual()
    {
        var match = new Match(Today.Bases(5).With("egypt", "france"));
        World world = match.World;
        int turret = world.Add(world.Types.Find("sentinel-turret"), 1, Home + 90), hacker = world.Add(world.Types.Find("codebreaker"), 0, Home + 30);
        world.Add(world.Types.Find("fusion-plant"), 1, Today.Home(1, Mover.Land) + 25);
        match.Step();
        match.Give(new Command(0, OrderKind.AttackMove, Home + 90, -1, [world.IdOf(hacker)]));
        bool hacked = false;
        for (int t = 0; t < 70 * Tide.TicksPerSecond && !hacked; t++) { match.Step(); hacked = world.IsHacked(turret); }
        Assert.True(hacked, $"{Numbers.Sqrt(world.DistanceBetween(turret, hacker)) / 1000} m, alive {world.Alive[hacker]}, {world.Order[hacker]}");
    }

    [Fact]
    public void Who_swims_goes_on_to_dry_land()
    {
        while (Tide.Phase(_world.Tick) != TidePhase.Flood) _world.Step();
        // A building on dry land, and a hacker in the water that is too far away to reach it.
        Map map = _world.Map;
        bool Wet(int c) => map.Has(c) && map.IsClosed(Mover.Land, c, _world.Tick) && map.CanPark(Mover.Foot, c);
        int Metres(int a, int b) => Numbers.Sqrt(World.DistanceTo(a, b)) / 1000;
        int[] shore = [.. Enumerable.Range(0, Map.Cells).Where(c => map.Has(c) && !Wet(c) && map.CanPark(Mover.Foot, c) && Metres(c, Home) is > 45 and < 60)];
        int wet = Enumerable.Range(0, Map.Cells).Where(c => Wet(c) && Metres(c, Home) is > 78 and < 84).MinBy(c => shore.Min(s => World.DistanceTo(s, c)));
        int plant = Add("fusion-plant", 1, Home), hacker = Add("hacker", 0, wet);
        (_world.X[hacker], _world.Y[hacker]) = (Map.CentreX(wet), Map.CentreY(wet));
        Assert.True(_world.IsSwimming(hacker));
        _world.Give(new Command(0, OrderKind.Attack, -1, plant, [hacker]));
        // The way up may be long, but he never treads water while there is one.
        int idle = 0;
        Run(100 * Tide.TicksPerSecond, () => idle = _world.IsSwimming(hacker) && !_world.IsMoving(hacker) ? idle + 1 : 0);
        Assert.InRange(idle, 0, 60);
        Assert.True(World.DistanceTo(_world.CellOf(hacker), wet) > 20_000L * 20_000);
    }

    [Fact]
    public void A_hacked_base_has_no_power_no_income_and_no_countdown()
    {
        var match = new Match(Today.Bases(4));
        World world = match.World;
        int Mine(Func<UnitType, bool> wanted, int player) => Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == player && wanted(world.TypeOf(i)));
        int vent = Enumerable.Range(0, world.Map.Vents.Length).First(v => Map_.Dry(world, world.Map.Vents[v].Cell));
        int extractor = world.Add(world.Types.Find("brine-extractor"), 1, world.Map.Vents[vent].Cell), silo = world.Add(world.Types.Find("missile-silo"), 1, world.Map.Home(1, Mover.Land) + 20 * Map.Width);
        for (int n = 0; n < 3; n++) world.Add(world.Types.Find("fusion-plant"), 1, world.Map.Home(1, Mover.Land) + 20 + n * 8 * Map.Width);
        for (int t = 0; t < 40; t++) match.Step();
        Assert.False(match.IsHeld(1));
        int near = world.Map.Vents[vent].Cell + 12, first = world.Add(world.Types.Find("hacker"), 0, near), second = world.Add(world.Types.Find("hacker"), 0, world.CellOf(silo) + 22);
        match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(extractor), [world.IdOf(first)]));
        match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(silo), [world.IdOf(second)]));
        foreach (int i in Enumerable.Range(0, world.Count)) if (world.Player[i] == 1) world.Stances[i] = Stance.HoldFire;
        for (int t = 0; t < 400 && !(world.IsHacked(extractor) && world.IsHacked(silo)); t++) match.Step();
        Assert.True(world.IsHacked(extractor) && world.IsHacked(silo), $"{world.IsHacked(extractor)} {world.IsHacked(silo)}");
        Assert.True(match.IsHeld(1));
        long mine = match.Players[0].Earned, theirs = match.Players[1].Earned;
        for (int t = 0; t < 100; t++) match.Step();
        Assert.True(world.IsHacked(extractor));
        long got = match.Players[0].Earned - mine, left = match.Players[1].Earned - theirs;
        Assert.True(got > left + 40, $"{got} and {left}"); // 12 a second, to the one who has hacked it
    }

    private static class Map_ { public static bool Dry(World world, int cell) => world.Map.CanPark(Mover.Land, cell + 12) && !world.Map.IsClosed(Mover.Land, cell, 0) && !world.Map.IsClosed(Mover.Land, cell + 12, 0); }

    [Fact]
    public void The_computer_catches_a_hacker_who_has_shown_himself()
    {
        var match = new Match(Today.Bases(6, null, BotLevel.Medium));
        World world = match.World;
        int home = world.Map.Home(1, Mover.Land);
        for (int t = 0; t < 40; t++) match.Step();
        int command = Enumerable.Range(0, world.Count).First(i => world.Player[i] == 1 && world.TypeOf(i).Role == Role.Command);
        int hacker = world.Add(world.Types.Find("hacker"), 0, home + 20 * Map.Width);
        match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(command), [world.IdOf(hacker)]));
        for (int t = 0; t < 60 * Tide.TicksPerSecond && world.Alive[hacker]; t++) match.Step();
        Assert.False(world.Alive[hacker]);
    }
}
