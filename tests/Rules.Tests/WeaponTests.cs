using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Shots that take time to fly, blasts, squads and tanks that drive over them.</summary>
public class WeaponTests
{
    private const string More =
        "howitzer,Howitzer,he,200,1,0,4000,100,20,100,0,rocket,60000,8000,3000,100,100,100,100,0,0,,\n" +
        "arrow,Arrow,ap,100,1,0,4000,80,0,100,0,missile,40000,0,0,100,100,100,100,0,0,,\n";
    private const string Rows =
        "cannon,Cannon,nato,none,land,light,,halberd,howitzer,,,900,300,5000,90,140,2100,0,3400,0,0,0,none,0,0,,,0,0,none\n" +
        "archer,Archer,nato,none,land,light,,halberd,arrow,,,900,300,5000,90,140,2100,0,3400,0,0,0,none,0,0,,,0,0,none\n";
    private static readonly Catalogue Types = new(Catalogue.BuiltIn("units.csv") + Rows, Catalogue.BuiltIn("damage.csv"), Catalogue.BuiltIn("weapons.csv") + More);
    private static readonly int Tank = Types.Find("halberd"), Skiff = Types.Find("skiff-lancer"), Rifles = Types.Find("riflemen"), Rockets = Types.Find("missile-team"), Cannon = Types.Find("cannon"), Archer = Types.Find("archer");
    private static readonly int Home = Today.Home(0, Mover.Land);

    private readonly World _world = new(1, 60, WorldSettings.Match, Types) { KeepEvents = true };
    private void Run(double seconds, Action? each = null) { for (int t = 0; t < seconds * Tide.TicksPerSecond; t++) { _world.Events.Clear(); _world.Step(); each?.Invoke(); } }
    private int Add(int type, int player, int cell, bool quiet = true)
    {
        int unit = _world.Add(type, (byte)player, cell);
        if (quiet) _world.Stances[unit] = Stance.HoldFire;
        return unit;
    }
    private int Full(int unit) => Types[_world.Type[unit]].Health * 100;

    [Fact]
    public void A_missile_follows_its_target_and_hits_when_it_gets_there()
    {
        int archer = Add(Archer, 0, Home - 15), target = Add(Skiff, 1, Home + 15);
        _world.Give(new Command(0, OrderKind.Attack, -1, target, [archer]));
        int fired = -1, landed = -1;
        Run(4, () =>
        {
            if (fired < 0 && _world.Shots.Count > 0) { fired = _world.Tick; _world.Give(new Command(1, OrderKind.Move, Home + 15 * Grid.Width, -1, [target])); }
            if (landed < 0 && _world.Health[target] < Full(target)) landed = _world.Tick;
        });
        Assert.InRange(landed - fired, 25, 40); // about 60 m at 40 m a second
        Assert.Equal(Full(target) - 100 * 100, _world.Health[target]);
        Assert.Contains(_world.Shots.Concat([default]), s => s == default); // nothing stays in the air
    }

    [Fact]
    public void Artillery_hurts_everybody_near_the_place_but_not_who_has_driven_on()
    {
        int cannon = Add(Cannon, 0, Home - 20), near = Add(Skiff, 1, Home + 15), beside = Add(Skiff, 1, Home + 15 + 3 * Grid.Width), friend = Add(Skiff, 0, Home + 15 - 4 * Grid.Width);
        _world.Give(new Command(0, OrderKind.Attack, -1, near, [cannon]));
        Run(2);
        Assert.True(_world.Health[near] < Full(near) && _world.Health[beside] < Full(beside) && _world.Health[friend] < Full(friend));
        Assert.True(Full(friend) - _world.Health[friend] < (Full(near) - _world.Health[near]) / 2, "friends take a quarter");
        Assert.Equal(Full(cannon), _world.Health[cannon]);

        // The next shell is in the air when the target turns away from where it was going.
        int before = _world.Health[near];
        _world.Give(new Command(1, OrderKind.Move, Home + 40, -1, [near]));
        Run(4, () => { if (_world.Shots.Count == 1 && _world.Tick - _world.Shots[0].Start == 1) _world.Give(new Command(1, OrderKind.Move, Home - 20 * Grid.Width + 15, -1, [near])); });
        Assert.True(before - _world.Health[near] < 200 * 75 / 2, "it should get away from most of the blast");
    }

    [Fact]
    public void Artillery_cannot_hit_what_is_too_near()
    {
        int cannon = Add(Cannon, 0, Home), enemy = Add(Tank, 1, Home + 7);
        _world.Stances[cannon] = Stance.HoldGround;
        Run(6);
        Assert.Equal((-1, Full(enemy)), (_world.Aim[cannon], _world.Health[enemy]));
    }

    [Fact]
    public void A_shot_still_lands_when_its_gunner_has_fallen()
    {
        int archer = Add(Archer, 0, Home - 18), target = Add(Tank, 1, Home + 18);
        _world.Give(new Command(0, OrderKind.Attack, -1, target, [archer]));
        while (_world.Shots.Count == 0) _world.Step();
        _world.Remove(archer);
        Run(3);
        Assert.Equal(Full(target) - 100 * 100, _world.Health[target]);
    }

    [Fact]
    public void A_squad_that_has_lost_men_fires_less()
    {
        int Harm(int health)
        {
            var world = new World(1, 10, WorldSettings.Match, Types);
            int squad = world.Add(Rifles, 0, 96 * Grid.Width + 60), enemy = world.Add(Tank, 1, 96 * Grid.Width + 72); // away from home, where they would be healed
            world.Stances[enemy] = Stance.HoldFire;
            world.Health[squad] = health * 100;
            for (int t = 0; t < 200; t++) world.Step();
            return Types[Tank].Health * 100 - world.Health[enemy];
        }
        int full = Harm(375);
        Assert.InRange(Harm(100), full / 3 - 100, full / 3 + 200);
        Assert.InRange(Harm(250), full * 2 / 3 - 200, full * 2 / 3 + 200);
    }

    [Fact]
    public void Rifles_beat_rockets_rockets_beat_a_tank_and_a_tank_beats_rifles()
    {
        // The same money on both sides.
        Assert.Equal(0, Winner(Rifles, 7, Rockets, 4));
        Assert.Equal(0, Winner(Rockets, 6, Tank, 2));
        Assert.Equal(0, Winner(Tank, 2, Rifles, 11));
    }

    private static int Winner(int blue, int blues, int red, int reds)
    {
        const int flats = 100 * Grid.Width + 112; // where nobody is repaired
        var world = new World(3, 40, WorldSettings.WithBases, Types);
        foreach ((int type, int count, byte player) in new[] { (blue, blues, (byte)0), (red, reds, (byte)1) })
            for (int n = 0; n < count; n++) world.Add(type, player, flats + (player == 0 ? -18 : 18) + (n - count / 2) * 3 * Grid.Width);
        for (byte player = 0; player < 2; player++) world.Give(new Command(player, OrderKind.AttackMove, flats + (player == 0 ? 10 : -10), -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Player[i] == player)]));
        // Beaten is who has less than a sixth left: the last one hides and does not come back.
        long Left(int player) => Enumerable.Range(0, world.Count).Where(i => world.Alive[i] && world.Player[i] == player).Sum(i => (long)world.Health[i]);
        long all0 = Left(0), all1 = Left(1);
        bool Lives(int player) => Left(player) * 6 >= (player == 0 ? all0 : all1);
        for (int t = 0; t < 2400 && Lives(0) && Lives(1); t++) world.Step();
        return Lives(0) == Lives(1) ? -1 : Lives(0) ? 0 : 1;
    }

    [Fact]
    public void A_tank_drives_over_infantry_that_does_not_move_and_not_over_its_own()
    {
        int tank = Add(Tank, 0, Home - 15), enemy = Add(Rifles, 1, Home), friend = Add(Rifles, 0, Home + 8);
        _world.Stances[enemy] = _world.Stances[friend] = Stance.HoldGround;
        _world.Stances[enemy] = Stance.HoldFire;
        _world.Give(new Command(0, OrderKind.Move, Home + 25, -1, [tank]));
        Run(14);
        Assert.False(_world.Alive[enemy]);
        Assert.Equal(Full(friend), _world.Health[friend]);
        Assert.True(_world.X[tank] > Grid.CentreX(Home + 20));
    }

    [Fact]
    public void Infantry_on_guard_jumps_out_of_the_way_of_a_tank()
    {
        int tank = Add(Tank, 0, Home - 20), enemy = Add(Rockets, 1, Home, quiet: false);
        _world.Give(new Command(0, OrderKind.Move, Home + 25, -1, [tank]));
        Run(9);
        Assert.True(_world.Alive[enemy]);
        Assert.Equal(Full(enemy), _world.Health[enemy]);
    }

    [Fact]
    public void Infantry_swims_through_the_flood_without_harm_but_cannot_shoot()
    {
        // The middle of the flats, under water at Flood.
        while (Tide.Phase(_world.Tick) != TidePhase.Flood) _world.Step();
        int flats = 100 * Grid.Width + 112;
        int squad = Add(Rifles, 0, flats, quiet: false), skiff = Add(Skiff, 1, flats + 12);
        Assert.True(_world.IsSwimming(squad));
        _world.Give(new Command(0, OrderKind.Move, flats - 20, -1, [squad]));
        Run(20);
        Assert.Equal((Full(squad), Full(skiff)), (_world.Health[squad], _world.Health[skiff]));
        Assert.InRange(Grid.CentreX(flats) - _world.X[squad], 18_000, 32_000); // 40% of 3.2 m a second
    }

    [Fact]
    public void Idle_infantry_leaves_the_flats_before_the_flood()
    {
        int squad = Add(Rifles, 0, 96 * Grid.Width + 60);
        Run(Tide.FloodAt / Tide.TicksPerSecond);
        Assert.False(_world.IsSwimming(squad));
        Assert.True(_world.Map.NeverCloses(Mover.Land, _world.CellOf(squad)));
    }

    [Fact]
    public void Digging_in_halves_the_damage()
    {
        int Left(bool dig)
        {
            var world = new World(1, 10, WorldSettings.Match, Types);
            int squad = world.Add(Rifles, 0, Home), enemy = world.Add(Tank, 1, Home + 24);
            world.Stances[squad] = Stance.HoldFire;
            world.Auto[squad] = false;
            world.Stances[enemy] = Stance.HoldFire;
            if (dig) world.Give(new Command(0, OrderKind.Ability, -1, -1, [squad]));
            for (int t = 0; t < 60; t++) world.Step();
            world.Give(new Command(1, OrderKind.Attack, -1, squad, [enemy]));
            for (int t = 0; t < 110; t++) world.Step();
            return Types[Rifles].Health * 100 - world.Health[squad];
        }
        Assert.Equal(Left(false), 2 * Left(true));
    }
}
