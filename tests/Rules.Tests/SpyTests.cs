using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Spies: who sees through the mask, what a door costs, and what each building gives.</summary>
public class SpyTests
{
    private const int Second = Tide.TicksPerSecond;
    private readonly Match _match;
    private readonly int _home;                     // of player 1, who is robbed

    public SpyTests()
    {
        _match = new Match(Today.Bases(1) with { MapKnown = true });
        _match.World.KeepEvents = true;
        for (int i = 0; i < World.Count; i++) if (World.Alive[i] && !World.TypeOf(i).IsCore) World.Remove(i);
        _home = World.Map.Home(World.StartOf(1), Mover.Land);
    }

    private World World => _match.World;
    private void Run(int ticks, Action? each = null) { for (int t = 0; t < ticks; t++) { World.Events.Clear(); _match.Step(); each?.Invoke(); } }
    private int Until(Func<bool> done, int most) { int t = 0; for (; t < most && !done(); t++) Run(1); return t; }
    private bool Masked(int spy) => !World.Views[1].CanSee(spy);

    private int Put(string id, byte player, int cell, Stance stance = Stance.HoldFire)
    {
        int unit = World.Add(World.Types.Find(id), player, cell);
        World.Stances[unit] = stance;
        return unit;
    }

    /// <summary>A building of player 1 near his base, on ground that carries it.</summary>
    private int Building(string id)
    {
        int type = World.Types.Find(id);
        for (int ring = 6; ring < 40; ring++)
            for (int n = 0; n < 24; n++)
            {
                int cell = _home + (int)Math.Round(ring * Math.Cos(n * Math.PI / 12)) + (int)Math.Round(ring * Math.Sin(n * Math.PI / 12)) * World.Map.Width;
                if (World.Map.Has(cell) && _match.CheckPlace(1, type, cell, false) == Site.Fine) { int b = World.Add(type, 1, cell); World.Stances[b] = Stance.HoldFire; return b; }
            }
        throw new InvalidOperationException("no place for " + id);
    }

    /// <summary>A free cell so many metres from a unit.</summary>
    private int Beside(int unit, int metres)
    {
        for (int n = 0; n < 32; n++)
        {
            int cell = World.Map.CellAt(World.X[unit] + (int)(metres * 1000 * Math.Cos(n * Math.PI / 16)), World.Y[unit] + (int)(metres * 1000 * Math.Sin(n * Math.PI / 16)));
            if (World.Map.CanPark(Mover.Foot, cell) && !World.Map.IsBlocked(cell) && World.Map.Region(Mover.Foot, cell) == World.Map.Region(Mover.Foot, _home) && !World.Map.IsClosed(Mover.Land, cell, World.Tick)) return cell;
        }
        throw new InvalidOperationException("no ground there");
    }

    private void Rob(int spy, int building)
    {
        Run(2);                                     // his side has to see the building first
        _match.Give(new Command(World.Player[spy], OrderKind.Attack, -1, World.IdOf(building), [World.IdOf(spy)]));
    }

    private int Robbed(string id, string spy = "understudy")
    {
        int building = Building(id), thief = Put(spy, 0, Beside(building, 24));
        Rob(thief, building);
        Assert.True(Until(() => _match.Thefts.Any(t => t.Building == World.IdOf(building)), 40 * Second) < 40 * Second);
        return building;
    }

    [Fact]
    public void Nobody_shoots_at_a_masked_spy_and_everybody_at_one_who_is_found_out()
    {
        int plant = Building("fusion-plant"), guard = Put("riflemen", 1, Beside(plant, 45), Stance.Guard), spy = Put("understudy", 0, Beside(guard, 20));
        // He walks to and fro, so he does not stand around.
        bool there = false;
        int a = World.CellOf(spy), b = Beside(guard, 34);
        Run(20 * Second, () => { if (World.Tick % (3 * Second) == 0) { _match.Give(new Command(0, OrderKind.Move, (there = !there) ? b : a, -1, [World.IdOf(spy)])); } Assert.True(Masked(spy)); });
        Assert.Equal(World.TypeOf(spy).Health * 100, World.Health[spy]);
        Put("gull", 1, World.CellOf(spy));
        Assert.True(Until(() => !World.Alive[spy], 20 * Second) < 20 * Second);
    }

    [Fact]
    public void A_scout_a_turret_and_standing_around_give_him_away()
    {
        int spy = Put("understudy", 0, Beside(Building("radar-uplink"), 20));
        int took = Until(() => !World.IsMasked(spy), 20 * Second);
        Assert.InRange(took, World.LoiterTicks - 2, World.LoiterTicks + 5);
        Run(World.BareTicks + 5);
        Assert.False(World.IsMasked(spy));          // he still stands there
        _match.Give(new Command(0, OrderKind.Move, World.Map.Home(World.StartOf(0), Mover.Foot), -1, [World.IdOf(spy)]));
        Run(World.BareTicks + 5);
        Assert.True(World.IsMasked(spy));
        int turret = Building("sentinel-turret"), plant = Building("fusion-plant"), other = Put("rusalka", 0, Beside(turret, 12));
        Run(World.LookTicks - 5);
        Assert.True(World.IsMasked(other));         // time to turn round
        Assert.InRange(World.LookedAt(other), 500, 999);
        Run(8);
        Assert.False(World.IsMasked(other));
        Assert.False(Masked(other));
    }

    [Fact]
    public void His_mask_slips_for_half_a_second_in_six()
    {
        int spy = Put("understudy", 0, World.Map.Home(World.StartOf(0), Mover.Foot)), slips = 0;
        int from = World.Tick;
        Run(60 * Second, () => { if (World.Slips(spy)) slips++; });
        Assert.Equal(10 * World.SlipTicks, slips);
        Assert.Equal(10, World.SlipsBetween(spy, from, World.Tick));
    }

    [Fact]
    public void At_the_door_he_wears_no_mask_and_a_guard_there_saves_the_building()
    {
        int plant = Building("fusion-plant");
        for (int n = 0; n < 2; n++) Put("riflemen", 1, Beside(plant, 14), Stance.Guard);
        int spy = Put("understudy", 0, Beside(plant, 24));
        Rob(spy, plant);
        Until(() => !World.Alive[spy], 30 * Second);
        Assert.False(World.Alive[spy]);
        Assert.Empty(_match.Thefts);
    }

    [Fact]
    public void One_comes_out_again_and_the_other_is_gone()
    {
        int one = Building("fusion-plant"), spy = Put("understudy", 0, Beside(one, 24));
        Rob(spy, one);
        Until(() => _match.Thefts.Count > 0, 40 * Second);
        Assert.True(World.Alive[spy]);
        Assert.False(World.IsMasked(spy));
        Assert.InRange(World.LocksLeft(one), World.LockTicks - 5, World.LockTicks);
        int two = Building("fusion-plant"), diver = Put("rusalka", 0, Beside(two, 24));
        Rob(diver, two);
        Until(() => _match.Thefts.Count > 1, 40 * Second);
        Assert.False(World.Alive[diver]);
    }

    [Fact]
    public void A_refinery_gives_money_a_plant_the_dark_and_a_radar_a_frozen_map()
    {
        int before = _match.Players[0].Money, theirs = _match.Players[1].Money;
        Robbed("oil-refinery");
        Assert.InRange(_match.Players[0].Money - before, Match.StolenMoney, Match.StolenMoney + 200);
        Assert.InRange(theirs - _match.Players[1].Money, Match.StolenMoney - 200, Match.StolenMoney);
        Building("war-hangar");
        Robbed("fusion-plant");
        Run(2);
        Assert.True(_match.IsDark(1) && _match.Players[1].LowPower && _match.Players[1].LowPower && !_match.IsDark(0));
        Run(Match.DarkTicks);
        Assert.False(_match.IsDark(1) || _match.Players[1].PowerMade == 0);
        Robbed("radar-uplink");
        Assert.True(_match.IsMapFrozen(1));
        Run(Match.FrozenTicks);
        Assert.False(_match.IsMapFrozen(1));
    }

    [Fact]
    public void The_main_building_shows_the_whole_base()
    {
        int hall = Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 1 && World.TypeOf(i).Role == Role.Command), plant = Building("fusion-plant");
        int spy = Put("understudy", 0, Beside(hall, 28));
        Rob(spy, hall);
        Until(() => _match.Thefts.Count > 0, 40 * Second);
        World.Remove(spy);
        Run(3 * Second);
        Assert.True(_match.IsWatched(1, 0));
        Assert.True(World.Views[0].CanSee(plant));
        Run(Match.EyesTicks);
        Assert.False(_match.IsWatched(1, 0) || World.Views[0].CanSee(plant));
    }

    [Fact]
    public void The_next_unit_of_a_factory_drives_to_the_thief()
    {
        Building("fusion-plant");
        int barracks = Robbed("barracks");
        _match.Give(new Command(1, OrderKind.Build, -1, -1, [World.IdOf(barracks)], Type: World.Types.Find("riflemen")));
        _match.Give(new Command(1, OrderKind.Build, -1, -1, [World.IdOf(barracks)], Type: World.Types.Find("riflemen")));
        int Of(int player) => Enumerable.Range(0, World.Count).Count(i => World.Alive[i] && World.Player[i] == player && World.TypeOf(i).Id == "riflemen");
        Until(() => Of(0) + Of(1) == 2, 60 * Second);
        Assert.Equal((1, 1), (Of(0), Of(1)));
        int stolen = Enumerable.Range(0, World.Count).First(i => World.Alive[i] && World.Player[i] == 0 && World.TypeOf(i).Id == "riflemen");
        Assert.Equal((OrderKind.Move, (byte)0), (World.Order[stolen], World.Team[stolen]));
    }

    [Fact]
    public void In_deep_water_only_who_is_near_finds_the_diver()
    {
        int sea = Enumerable.Range(0, World.Map.Cells).First(c => World.Map.Has(c) && World.Map.CanPark(Mover.Foot, c) && World.Map.IsClosed(Mover.Land, c, World.Tick) && World.Map.NeverCloses(Mover.Ship, c));
        int diver = Put("rusalka", 0, sea), actor = Put("understudy", 0, sea);
        World.Views[1].Light(-1, World.X[diver], World.Y[diver], TeamView.FromAbove, 40_000, int.MaxValue);
        Run(20);
        Assert.True(World.IsSunk(diver) && !World.IsSunk(actor));
        Assert.True(Masked(diver));
        Assert.True(Masked(actor));                 // one of their own, who swims
        Put("gull", 1, World.CellOf(actor));
        Run(5);
        Assert.False(Masked(actor));
        Assert.True(Masked(diver) || World.DistanceBetween(diver, actor) < 12_000L * 12_000);
    }

    [Fact]
    public void There_are_none_in_missions_and_survival()
    {
        Assert.False(_match.IsForbidden(World.Types.Find("understudy")));
        var waves = new Match(MatchSetup.Survive(1, "Storm Coast", BotLevel.Easy));
        Assert.True(waves.IsForbidden(waves.World.Types.Find("understudy")));
    }

    [Fact]
    public void A_save_keeps_mask_locks_and_thefts()
    {
        var match = new Match(MatchSetup.Bases(3, BotLevel.Hard, BotLevel.Hard));
        MatchState state = MatchState.Begin(match);
        World world = match.World;
        int spy = world.Add(world.Types.Find("rusalka"), 0, world.Map.Home(1, Mover.Foot));
        for (int t = 0; t < 15 * Second; t++) match.Step();
        Match again = MatchState.Load(state.Save()).Match;
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
        for (int t = 0; t < 60 * Second; t++) { match.Step(); again.Step(); }
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
        _ = spy;
    }

    [Fact]
    public void In_the_armoury_he_robs_what_stands_there()
    {
        Match match = Match.ForTrial("usa", "russia");
        World world = match.World;
        int plant = world.Add(world.Types.Find("heat-plant"), 1, world.Map.CellAt(900_000, 160_000), quietly: true), spy = world.Add(world.Types.Find("understudy"), 0, world.Map.CellAt(860_000, 206_000), quietly: true);
        for (int t = 0; t < 40; t++) match.Step();
        match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(plant), [world.IdOf(spy)]));
        for (int t = 0; t < 40 * Second && world.LocksLeft(plant) == 0; t++) match.Step();
        Assert.True(world.LocksLeft(plant) > 0, world.Order[spy] + " " + world.X[spy] + " " + world.Y[spy] + " sees " + world.Views[0].CanSee(plant));
    }

    /// <summary>Whoever waits in the base of the enemy with his mask on does nothing by himself: no step aside for a tank, no way to a friend in need, no going home.</summary>
    [Theory]
    [InlineData("understudy", "tank")]
    [InlineData("rusalka", "tank")]
    [InlineData("understudy", "building")]
    [InlineData("rusalka", "building")]
    [InlineData("understudy", "hurt")]
    public void A_masked_one_waits_where_he_was_told_to(string id, string what)
    {
        Array.Fill(World.Wits, Wit.All);
        int plant = Building("fusion-plant"), spy = Put(id, 0, Enumerable.Range(45, 80).Select(far => Beside(plant, far)).First(Lonely), Stance.Guard);
        Run(5);
        (int x, int y) = (World.X[spy], World.Y[spy]);
        int foe = Put("halberd", 1, Beside(spy, 40), Stance.Guard);
        if (what == "tank") _match.Give(new Command(1, OrderKind.Move, Beside(spy, 12), -1, [World.IdOf(foe)]));
        if (what == "building") { int friend = World.Add(World.Types.Find("heat-plant"), 0, Beside(spy, 34)); World.Stances[foe] = Stance.Aggressive; _match.Give(new Command(1, OrderKind.Attack, -1, World.IdOf(friend), [World.IdOf(foe)])); }
        if (what == "hurt") { World.Health[spy] /= 5; World.Cares[spy] = true; }
        Run(25 * Second, () => {
            Assert.True(World.Order[spy] == OrderKind.None, $"goes by himself: {World.Order[spy]}");
            Assert.True(World.IsMasked(spy), $"found after {World.Tick / 20f} s, health {World.Health[spy]}, {Math.Abs(World.X[spy] - x) / 1000} and {Math.Abs(World.Y[spy] - y) / 1000} m away");
        });
        bool Lonely(int cell) => Enumerable.Range(0, World.Count).All(b => !World.Alive[b] || World.Kind[b] != Mover.Fixed || Math.Sqrt(World.Map.Between(World.CellOf(b), cell)) > 48_000); // or he would stand around beside it
        double far = Math.Sqrt(Math.Pow(World.X[spy] - x, 2) + Math.Pow(World.Y[spy] - y, 2)) / 1000;
        Assert.True(far < 2.5, $"he went {far:F1} m"); // a hull may push him a little
    }

    /// <summary>A building in the sea has no dry ground at its walls. Whoever swims works on its door from the water.</summary>
    [Theory]
    [InlineData("rusalka")]
    [InlineData("understudy")]
    public void A_building_in_deep_water_can_be_robbed_too(string id)
    {
        int type = World.Types.Find("strike-submarine"), width = World.Map.Width, home = World.Map.Region(Mover.Foot, _home);
        int cell = Enumerable.Range(0, width * World.Map.Height).Where(c => _match.CheckPlace(1, type, c, false) is Site.Fine or Site.TooFar && Wet(c, 14)).OrderBy(c => World.Map.Between(c, _home)).First();
        int pen = World.Add(type, 1, cell);
        int spy = Put(id, 0, Enumerable.Range(0, width * World.Map.Height).Where(c => World.Map.CanPark(Mover.Foot, c) && World.Map.Region(Mover.Foot, c) == home && !World.Map.IsClosed(Mover.Land, c, World.Tick)).OrderBy(c => World.Map.Between(c, cell)).First());
        Rob(spy, pen);
        Assert.True(Until(() => World.LocksLeft(pen) > 0, 90 * Second) < 90 * Second, $"{World.Order[spy]}, {World.Alive[spy]}, {Math.Sqrt(World.Map.Between(World.CellOf(spy), cell)) / 1000:F0} m away");
        bool Wet(int c, int far) => Enumerable.Range(-far, far * 2 + 1).All(d => World.Map.Has(c + d) && World.Map.Has(c + d * width) && World.Map.IsClosed(Mover.Land, c + d, World.Tick) && World.Map.IsClosed(Mover.Land, c + d * width, World.Tick));
    }
}
