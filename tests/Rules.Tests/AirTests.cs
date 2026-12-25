using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

public class AirTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private readonly Match _match = new(Today.Bases(5) with { StartMoney = 20_000 });
    private World World => _match.World;
    private int Type(string id) => World.Types.Find(id);
    private void Run(double seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _match.Step(); each?.Invoke(); } }
    private int Full(int unit) => World.TypeOf(unit).Health * 100;
    private void Quiet() { for (int i = 0; i < World.Count; i++) World.Stances[i] = Stance.HoldFire; }
    private int Field() => World.Add(Type("airfield"), 0, Home + 22 * Grid.Width);
    private double Far(int a, int b) => Math.Sqrt(World.DistanceBetween(a, b)) / 1000;

    [Fact]
    public void A_bomber_flies_out_drops_everything_comes_home_and_goes_again()
    {
        int field = Field(), bomber = World.Add(Type("nightjar"), 0, Home + 22 * Grid.Width), target = World.Add(Type("war-hangar"), 1, Home + 70);
        Quiet();
        int start = World.Health[target];
        World.OpenEyes(mapKnown: true);
        _match.Give(new Command(0, OrderKind.Attack, -1, World.IdOf(target), [World.IdOf(bomber)]));
        var states = new List<AirState>();
        int sorties = 0;
        Run(75, () =>
        {
            if (states.Count == 0 || states[^1] != World.Air[bomber]) { states.Add(World.Air[bomber]); if (states[^1] == AirState.Landed) sorties++; }
            if (World.Air[bomber] == AirState.Landed) Assert.True(Far(bomber, field) < 20);
        });
        Assert.True(sorties >= 2, string.Join(" ", states));
        Assert.True(World.Health[target] < start - 4 * 200 * 100, $"{(start - World.Health[target]) / 100} harm");
    }

    [Fact]
    public void A_fighter_meets_what_comes_near_its_field_and_a_landed_one_burns_with_it()
    {
        int field = Field(), fighter = World.Add(Type("kestrel"), 0, Home + 22 * Grid.Width);
        Run(60);
        Assert.Equal(AirState.Landed, World.Air[fighter]); // nothing to do, so it has gone home
        int drone = World.Add(Type("gull"), 1, Home + 60);
        Run(20);
        Assert.False(World.Alive[drone]);
        Run(60);
        Assert.Equal(AirState.Landed, World.Air[fighter]);
        World.Remove(field, EventKind.Destroyed);
        Assert.False(World.Alive[fighter]);
    }

    [Fact]
    public void An_airfield_has_room_for_three()
    {
        int field = Field();
        World.Add(Type("radar-uplink"), 0, Home - 22 * Grid.Width);
        World.Add(Type("fusion-plant"), 0, Home - 22);
        for (int n = 0; n < 4; n++) _match.Give(new Command(0, OrderKind.Build, -1, -1, [World.IdOf(field)], Type: Type("nightjar")));
        Run(200);
        Assert.Equal(3, Enumerable.Range(0, World.Count).Count(i => World.Alive[i] && World.Type[i] == Type("nightjar")));
        Assert.Equal(JobState.NoPad, _match.Players[0].Queue.Single().State);
        int[] places = [.. Enumerable.Range(0, World.Count).Where(i => World.Alive[i] && World.Type[i] == Type("nightjar")).Select(World.CellOf).Distinct()];
        Assert.Equal(3, places.Length);
    }

    [Fact]
    public void A_drone_flies_over_cliffs_and_water_sees_over_everything_and_is_seen_by_everybody_below()
    {
        Quiet();
        int drone = World.Add(Type("gull"), 0, Home), goal = 30 * Grid.Width + 150;
        int guard = World.Add(Type("skiff-lancer"), 1, 34 * Grid.Width + 110);
        World.Stances[guard] = Stance.HoldFire;
        World.Stances[drone] = Stance.HoldFire;
        _match.Give(new Command(0, OrderKind.Move, goal, -1, [World.IdOf(drone)]));
        bool seen = false;
        Run(16, () => seen |= World.Views[1].CanSee(drone));
        Assert.True(World.DistanceBetween(drone, drone) == 0 && Math.Abs(World.X[drone] - Grid.CentreX(goal)) + Math.Abs(World.Y[drone] - Grid.CentreY(goal)) < 6000, $"{World.CellOf(drone) % Grid.Width} {World.CellOf(drone) / Grid.Width}");
        Assert.True(seen);
        Assert.True(World.Views[0].Knows(goal + 40));
    }

    [Fact]
    public void A_rifle_hits_a_drone_but_no_jet_and_anti_air_hits_both()
    {
        Catalogue types = World.Types;
        Assert.NotNull(types.GunFor(Type("riflemen"), Type("gull")));
        Assert.Null(types.GunFor(Type("riflemen"), Type("kestrel")));
        Assert.Null(types.GunFor(Type("halberd"), Type("gull")));
        Assert.NotNull(types.GunFor(Type("skyguard"), Type("kestrel")));
        Assert.Equal("sea-missiles", types.GunFor(Type("lamplighter"), Type("nightjar"))!.Id);
        Assert.Equal("deck-gun", types.GunFor(Type("lamplighter"), Type("halberd"))!.Id);
    }

    [Fact]
    public void A_match_with_aircraft_can_be_played_again()
    {
        ulong Play()
        {
            var match = new Match(Today.Bases(9));
            World world = match.World;
            for (byte player = 0; player < 2; player++)
            {
                int home = Today.Home(player, Mover.Land), way = player == 0 ? 1 : -1;
                world.Add(world.Types.Find("airfield"), player, home + way * 22 * Grid.Width);
                foreach (string id in new[] { "kestrel", "nightjar", "gull" }) world.Add(world.Types.Find(id), player, home + way * 22 * Grid.Width);
            }
            for (int t = 0; t < 1200; t++)
            {
                if (t % 300 == 10) for (byte player = 0; player < 2; player++) match.Give(new Command(player, OrderKind.AttackMove, Today.Home(1 - player, Mover.Land), -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player && world.Kind[i] == Mover.Air).Select(world.IdOf)]));
                match.Step();
            }
            return match.Fingerprint();
        }
        Assert.Equal(Play(), Play());
    }
}
