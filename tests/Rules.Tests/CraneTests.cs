using TidebreakWars.Rules;
using TidebreakWars.Saves;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Cranes over deep water: who holds one sends his vehicles over it at every tide, and nobody else.</summary>
public class CraneTests
{
    private const string Harbour = "Crane Harbour";
    private static MatchSetup Two(bool places = true) => MatchSetup.Teams(5, Harbour, "1v1") is var two ? two with { Landmarks = places, Players = [.. two.Players.Select(p => p with { Computer = null })] } : two;
    private readonly Match _match = new(Two());
    private World World => _match.World;
    private Map Land => World.Map;
    private Landmark Crane(int n = 0) => _match.Landmarks.First(l => l.Kind == LandmarkKind.Crane && l.Bridge == n);
    private static int At(Map map, int[] mm) => map.CellAt(mm[0], mm[1]);

    private void Run(double seconds, Func<bool>? until = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond && until?.Invoke() != true; t++) _match.Step(); }

    /// <summary>A place on the quay behind one end of a crane.</summary>
    private static int Behind(Map map, BridgePlan plan, bool far, int metres = 26)
    {
        int[] end = far ? plan.To : plan.From, other = far ? plan.From : plan.To;
        long dx = end[0] - other[0], dy = end[1] - other[1], length = Numbers.Sqrt(dx * dx + dy * dy);
        return map.CellAt((int)(end[0] + dx * metres * 1000 / length), (int)(end[1] + dy * metres * 1000 / length));
    }

    [Fact]
    public void A_crane_carries_the_tanks_of_its_side_at_high_water()
    {
        Assert.Equal(4, _match.Landmarks.Count(l => l.Kind == LandmarkKind.Crane));
        BridgePlan plan = Land.Bridges[0].Plan;
        int from = Behind(Land, plan, false), to = Behind(Land, plan, true);
        Run(260); // the sea is high
        int[] tanks = [.. Enumerable.Range(0, 6).Select(n => World.Add(Mover.Tank, 0, from + (n % 3 - 1) * 4 + n / 3 * 4 * Land.Width))];
        World.Give(new Command(0, OrderKind.Move, to, -1, [.. tanks.Select(World.IdOf)]));
        Run(20);
        Assert.All(tanks, t => Assert.True(Land.Between(World.CellOf(t), to) > 50_000L * 50_000)); // nobody holds the crane
        _match.HandTo(Crane(), 0);
        World.Give(new Command(0, OrderKind.Move, to, -1, [.. tanks.Select(World.IdOf)]));
        bool high = false;
        Run(60, () => { high |= tanks.Any(t => World.CraneOf(t) == 0 && World.HangsHigh(t) == 1000); return tanks.All(t => !World.IsMoving(t)); });
        Assert.True(high);
        Assert.All(tanks, t => Assert.True(World.Alive[t] && Land.Between(World.CellOf(t), to) < 30_000L * 30_000));
        // The other side takes it: no way back.
        _match.HandTo(Crane(), 1);
        World.Give(new Command(0, OrderKind.Move, from, -1, [.. tanks.Select(World.IdOf)]));
        Run(20);
        Assert.All(tanks, t => Assert.True(World.CraneOf(t) < 0 && Land.Between(World.CellOf(t), from) > 50_000L * 50_000));
    }

    [Fact]
    public void Ships_and_hovercraft_pass_below_it()
    {
        BridgePlan plan = Land.Bridges[0].Plan;
        int middle = Land.CellAt((plan.From[0] + plan.To[0]) / 2, (plan.From[1] + plan.To[1]) / 2);
        Assert.True(Land.IsDeck(middle) && Land.EverOpen(Mover.Ship, middle) && Land.NeverCloses(Mover.Ship, middle));
        int step = 20 * Land.Width, ship = World.Add(Mover.Ship, 0, middle - step), glider = World.Add(Mover.Hover, 1, middle + step);
        World.Give(new Command(0, OrderKind.Move, middle + step, -1, [World.IdOf(ship)]));
        World.Give(new Command(1, OrderKind.Move, middle - step, -1, [World.IdOf(glider)]));
        Run(40);
        Assert.True(Land.Between(World.CellOf(ship), middle + step) < 14_000L * 14_000, "the ship did not get through");
        Assert.True(!World.Alive[glider] || Land.Between(World.CellOf(glider), middle - step) < 14_000L * 14_000, "the hovercraft did not get through");
    }

    [Fact]
    public void Without_places_to_capture_a_crane_works_for_everybody()
    {
        var match = new Match(Two(places: false));
        Map map = match.World.Map;
        BridgePlan plan = map.Bridges[2].Plan;
        int from = Behind(map, plan, true), to = Behind(map, plan, false);
        int tank = match.World.Add(Mover.Tank, 1, from);
        match.World.Give(new Command(1, OrderKind.Move, to, -1, [match.World.IdOf(tank)]));
        for (int t = 0; t < 60 * Tide.TicksPerSecond; t++) match.Step();
        Assert.True(map.Between(match.World.CellOf(tank), to) < 14_000L * 14_000);
    }

    [Fact]
    public void A_match_is_saved_while_a_tank_hangs_on_the_hook()
    {
        var state = MatchState.Begin(new Match(Two()));
        Match match = state.Match;
        Map map = match.World.Map;
        BridgePlan plan = map.Bridges[1].Plan;
        match.HandTo(match.Landmarks.First(l => l.Bridge == 1), 0);
        int tank = match.World.Add(Mover.Tank, 0, Behind(map, plan, false));
        match.World.Give(new Command(0, OrderKind.Move, Behind(map, plan, true), -1, [match.World.IdOf(tank)]));
        for (int t = 0; t < 30 * Tide.TicksPerSecond && match.World.HangsHigh(tank) < 1000; t++) match.Step();
        Assert.Equal(1, match.World.CraneOf(tank));
        MatchState loaded = MatchState.Load(state.Save());
        for (int t = 0; t < 20 * Tide.TicksPerSecond; t++) { match.Step(); loaded.Match.Step(); }
        Assert.Equal(match.Fingerprint(), loaded.Match.Fingerprint());
    }
}
