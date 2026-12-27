using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>Units get better by what they destroy, in small steps.</summary>
public class VeteranTests
{
    private static readonly int Home = Today.Home(0, Mover.Land);
    private readonly World _world = new(1, 60, WorldSettings.WithBases);

    private int Add(string id, byte player, int cell, Stance stance = Stance.HoldFire)
    {
        int unit = _world.Add(_world.Types.Find(id), player, cell);
        _world.Stances[unit] = stance;
        return unit;
    }

    private void Run(int ticks) { for (int t = 0; t < ticks; t++) _world.Step(); }

    [Fact]
    public void A_tank_rises_when_it_has_destroyed_twice_its_price()
    {
        int tank = Add("halberd", 0, Home, Stance.Guard), price = _world.TypeOf(tank).Cost, victims = 0;
        while (_world.Rank[tank] == 0 && victims < 9)
        {
            int prey = Add("mule", 1, Home + 20);
            for (int t = 0; t < 600 && _world.Alive[prey]; t++) _world.Step();
            Assert.False(_world.Alive[prey]);
            victims++;
            int worth = victims * _world.Types[_world.Types.Find("mule")].Cost;
            Assert.InRange(_world.DeedsOf(tank), worth - 40, worth + 5);
        }
        Assert.Equal(1, _world.Rank[tank]);
        Assert.True(_world.DeedsOf(tank) >= 2 * price);
        Assert.Equal(4 * price, _world.NextRankAt(tank));
    }

    [Fact]
    public void Two_who_share_the_work_share_the_credit()
    {
        int one = Add("halberd", 0, Home, Stance.Guard), other = Add("halberd", 0, Home + 4 * Grid.Width, Stance.Guard), prey = Add("bulwark", 1, Home + 22);
        for (int t = 0; t < 900 && _world.Alive[prey]; t++) _world.Step();
        Assert.False(_world.Alive[prey]);
        int cost = _world.Types[_world.Types.Find("bulwark")].Cost;
        Assert.InRange(_world.DeedsOf(one) + _world.DeedsOf(other), cost - 40, cost + 5);
        Assert.True(Math.Min(_world.DeedsOf(one), _world.DeedsOf(other)) > cost / 4);
    }

    /// <summary>What a tank of a level loses to one volley, and what its own volley does.</summary>
    private static (int Loses, int Does) Volley(int rank)
    {
        var world = new World(3, 20, WorldSettings.WithBases);
        int tank = world.Add(world.Types.Find("halberd"), 0, Home), enemy = world.Add(world.Types.Find("halberd"), 1, Home + 20);
        world.Rank[tank] = rank;
        for (int t = 0; t < 30; t++) world.Step();
        return (world.TypeOf(tank).Health * 100 - world.Health[tank], world.TypeOf(enemy).Health * 100 - world.Health[enemy]);
    }

    [Fact]
    public void Each_level_is_a_small_step()
    {
        (int loses, int does) = Volley(0);
        Assert.True(loses > 0 && does > 0);
        for (int rank = 1; rank <= World.Ranks; rank++)
        {
            (int less, int more) = Volley(rank);
            Assert.InRange(less * 100 / loses, World.GuileOf(rank) - 1, World.GuileOf(rank));
            Assert.InRange(more * 100 / does, World.SkillOf(rank) - 1, World.SkillOf(rank));
        }
        // The best one is not worth more than one and a half of the others.
        Assert.True(World.SkillOf(World.Ranks) * 100 / World.GuileOf(World.Ranks) <= 150);
    }

    [Fact]
    public void Two_new_tanks_still_beat_the_best_one()
    {
        int best = Add("halberd", 0, Home, Stance.Guard);
        _world.Rank[best] = World.Ranks;
        for (int n = 0; n < 2; n++) Add("halberd", 1, Home + 22 + n * 5 * Grid.Width, Stance.Guard);
        // Left alone, the best one steps back from two.
        _world.Give(new Command(0, OrderKind.Attack, -1, _world.IdOf(best + 1), [_world.IdOf(best)]));
        _world.Give(new Command(1, OrderKind.Attack, -1, _world.IdOf(best), [_world.IdOf(best + 1), _world.IdOf(best + 2)]));
        Run(60 * Tide.TicksPerSecond);
        Assert.False(_world.Alive[best]);
    }

    [Fact]
    public void Turrets_and_one_way_drones_learn_nothing_and_a_new_unit_starts_afresh()
    {
        int turret = Add("sentinel-turret", 0, Home, Stance.Guard);
        for (int n = 0; n < 5; n++) { int prey = Add("mule", 1, Home + 25); for (int t = 0; t < 600 && _world.Alive[prey]; t++) _world.Step(); }
        Assert.Equal(0, _world.Rank[turret]);
        int old = Add("halberd", 0, Home - 20);
        _world.Rank[old] = 3;
        _world.Remove(old);
        Run(World.SlotFree + 5);
        for (int n = 0; n < 7; n++)
        {
            int next = Add("halberd", 0, Home - 20);
            Assert.Equal(0, _world.Rank[next]);
            Assert.Equal(0, _world.DeedsOf(next));
        }
        Assert.True(_world.Generation[old] > 0); // one of them has its slot
    }
}
