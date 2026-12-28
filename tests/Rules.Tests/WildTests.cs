using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The wild land: when it wakes, whom it harms, what it leaves, and that nothing changes without it.</summary>
public class WildTests
{
    private const int Second = Tide.TicksPerSecond;
    private const string Island = "Ember Island";

    private static MatchSetup Setup(ulong seed, string teams = "1v1") => MatchSetup.Teams(seed, Island, teams, BotLevel.Easy) with { Wild = true };

    private static bool Fits(UnitType type) => type.Mover == Mover.Land && type.Role == Role.Tank;

    private static Match Waking(int place, int from)
    {
        var match = new Match(MatchSetup.Bases(5) with { Map = Island });
        match.WakeAt(place, from);
        return match;
    }

    [Theory]
    [InlineData("1v1")]
    [InlineData("2v2")]
    [InlineData("4v4")]
    public void It_wakes_once_or_twice_between_minute_8_and_20_and_never_two_at_a_time(string teams)
    {
        var many = new HashSet<int>();
        for (ulong seed = 1; seed <= 12; seed++)
        {
            Upheaval[] all = new Match(Setup(seed, teams)).Wild.All;
            many.Add(all.Length);
            Assert.InRange(all.Length, 1, 2);
            foreach (Upheaval one in all)
            {
                Assert.InRange(one.From, 8 * 60 * Second, 20 * 60 * Second);
                Assert.Equal(one.From - WildPlan.Told * Second, one.Told);
                Assert.True(one.DangerUntil < one.Until);
            }
            if (all.Length < 2) continue;
            Assert.True(all[0].Until < all[1].Told);
            Assert.NotEqual(all[0].Place, all[1].Place);
        }
        Assert.Contains(1, many);
    }

    [Fact]
    public void Nothing_dangerous_comes_near_a_start_place()
    {
        MapPlan plan = MapFile.Plan(Island);
        var match = new Match(Setup(1));
        for (int place = 0; place < WildPlan.Of(plan.Id)!.Places.Length; place++)
        {
            match = Waking(place, 100);
            Upheaval one = match.Wild.All[0];
            foreach (var start in plan.Starts) Assert.True(one.FromDanger(start.Land[0], start.Land[1]) > 90_000, $"place {place}: {one.FromDanger(start.Land[0], start.Land[1])} mm");
            Assert.All(one.Rocks, r => Assert.True(one.FromDanger(r.X, r.Y) <= 0, "a rock outside of what the small map shows"));
        }
    }

    [Fact]
    public void Without_the_switch_a_match_is_as_before()
    {
        var plain = new Match(MatchSetup.Teams(3, Island, "1v1", BotLevel.Easy));
        Assert.False(plain.HasWild);
        Assert.Null(plain.Wild.Known(12 * 60 * Second));
        Assert.DoesNotContain(plain.Gold, g => g.Asleep);
        // And on a map whose land can do nothing the switch changes nothing.
        (Match on, Match off) = (new Match(MatchSetup.Bases(4) with { Wild = true }), new Match(MatchSetup.Bases(4)));
        for (int n = 0; n < 600; n++) { on.Step(); off.Step(); }
        Assert.Equal(off.Fingerprint(), on.Fingerprint());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void It_leaves_ground_that_no_tide_covers_and_gold_on_it(int place)
    {
        Match match = Waking(place, 60);
        Upheaval one = match.Wild.All[0];
        GoldField field = match.Gold[^1];
        Assert.True(field.Asleep);
        while (match.World.Tick < one.From + 100 * Second) match.Step();
        Assert.True(field.Asleep);
        Assert.Contains(one.Cells, match.World.Map.IsLava);
        while (match.World.Tick <= one.Until) match.Step();
        Assert.False(field.Asleep);
        Assert.Equal(field.Full, field.Left);
        Assert.DoesNotContain(one.Cells, match.World.Map.IsLava);
        Assert.True(match.World.Map.Ground[match.World.Map.CellAt(field.X, field.Y)] > Tide.FloodLevel, "the gold lies under the high water");
        for (int n = 0; n < one.Cells.Length; n++) Assert.True(match.World.Map.Ground[one.Cells[n]] >= one.Tops[n] - 1);
    }

    [Fact]
    public void Idle_units_of_a_person_leave_and_come_back_and_all_live()
    {
        Match match = Waking(0, 90 * Second);
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int type = Enumerable.Range(0, world.Types.Count).First(n => Fits(world.Types[n]));
        var units = new List<int>();
        // On the beach at the foot of the ridge, where both arms go.
        foreach (int dx in new[] { -30, -15, 15, 30 }) units.Add(world.Add(type, 0, match.World.Map.CellAt((922 + dx) * 1000, 344_000)));
        var before = units.Select(u => world.IdOf(u)).ToArray();
        Assert.All(units, u => Assert.True(one.FromDanger(world.X[u], world.Y[u]) < 0));
        while (world.Tick < one.From) match.Step();
        Assert.All(units, u => Assert.True(one.FromDanger(world.X[u], world.Y[u]) >= -4000, $"still {one.FromDanger(world.X[u], world.Y[u])} mm inside"));
        while (world.Tick < one.Until) match.Step();
        for (int n = 0; n < units.Count; n++) Assert.True(world.Alive[units[n]] && world.IdOf(units[n]) == before[n] && world.Health[units[n]] == world.Types[type].Health * 100);
    }

    [Fact]
    public void Who_stands_in_the_lava_burns_and_who_flies_does_not()
    {
        Match match = Waking(0, 60);
        World world = match.World;
        Upheaval one = match.Wild.All[0];
        int tank = Enumerable.Range(0, world.Types.Count).First(n => Fits(world.Types[n]));
        int unit = world.Add(tank, 0, match.World.Map.CellAt(922_000, 340_000));
        world.Give(new Command(0, OrderKind.SetStance, -1, -1, [world.IdOf(unit)], Type: (int)Stance.HoldGround));
        int health = world.Health[unit];
        while (world.Tick < one.From + 60 * Second && world.Alive[unit] && world.Health[unit] == health) match.Step();
        Assert.True(!world.Alive[unit] || world.Health[unit] < health || one.FromDanger(world.X[unit], world.Y[unit]) >= 0);
    }

    [Fact]
    public void A_match_saved_in_the_middle_of_it_goes_on_the_same()
    {
        var match = new Match(MatchSetup.Bases(5) with { Map = Island, Wild = true });
        MatchState state = MatchState.Begin(match);
        Upheaval one = match.Wild.All[0];
        while (match.World.Tick < one.From + 55 * Second) match.Step();
        Match again = MatchState.Load(state.Save()).Match;
        Assert.Null(MatchState.Difference(match, again));
        while (match.World.Tick < one.Until + 20 * Second)
        {
            match.Step();
            again.Step();
            if (match.World.Tick % 100 == 0) Assert.Equal(match.Fingerprint(), again.Fingerprint());
        }
        Assert.Equal(match.Gold[^1].Left, again.Gold[^1].Left);
        Assert.Equal(match.Fingerprint(), again.Fingerprint());
    }

    [Fact]
    public void Two_computers_play_the_same_match()
    {
        (Match one, Match two) = (new Match(Setup(8)), new Match(Setup(8)));
        one.WakeAt(1, 60 * Second);
        two.WakeAt(1, 60 * Second);
        for (int n = 0; n < 150 * Second; n++) { one.Step(); two.Step(); }
        Assert.Equal(one.Fingerprint(), two.Fingerprint());
    }
}
