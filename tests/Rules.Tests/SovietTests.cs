using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The second union has an army and buildings of its own.</summary>
public class SovietTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Home = Today.Home(0, Mover.Land);

    [Fact]
    public void Each_union_has_everything_that_a_base_needs()
    {
        foreach (string army in new[] { "nato", "soviet" })
            foreach (Role role in new[] { Role.Command, Role.Power, Role.Extractor, Role.Barracks, Role.Factory, Role.Yard, Role.Airfield, Role.Tech, Role.Turret, Role.AntiAir, Role.Rifles, Role.Rockets, Role.Engineer, Role.Scout, Role.Raider, Role.Tank, Role.Warship, Role.Bomber, Role.Drone, Role.Support })
                Assert.True(Types.Find(army, role) >= 0, $"{army} has no {role}");
    }

    [Fact]
    public void A_country_starts_with_the_base_of_its_union_and_cannot_make_things_of_the_other()
    {
        var match = new Match(Today.Bases(1).With("china", "france"));
        for (int i = 0; i < match.World.Count; i++) Assert.Equal(match.World.Player[i] == 0 ? "soviet" : "nato", match.World.TypeOf(i).Army);
        Assert.True(match.IsFor(0, Types.Find("bulwark")) && !match.IsFor(0, Types.Find("halberd")));
        Assert.True(match.IsFor(1, Types.Find("halberd")) && !match.IsFor(1, Types.Find("bulwark")));
        // What belongs to a country or to everybody comes out of the same kind of building in both unions.
        foreach (string id in new[] { "missile-silo", "dragon-rain" }) Assert.Contains(Types.Find("bastion"), Types[Types.Find(id)].MadeBy);
        Assert.Contains(Types.Find("foundry"), Types[Types.Find("carrier-hunter")].MadeBy);
    }

    [Fact]
    public void Each_drone_of_a_swarm_dives_once_and_is_gone()
    {
        var world = new World(1, 20, WorldSettings.WithBases);
        int swarm = world.Add(Types.Find("hornets"), 0, Home), target = world.Add(Types.Find("bastion"), 1, Home + 24);
        world.Give(new Command(0, OrderKind.Attack, -1, target, [swarm]));
        int shots = 0, before = 0;
        for (int t = 0; t < 400; t++)
        {
            world.Step();
            if (world.Shots.Count > before) { shots++; Assert.True(!world.Alive[swarm] || world.FiguresOf(swarm) == 4 - shots); }
            before = world.Shots.Count;
        }
        Assert.Equal((4, false), (shots, world.Alive[swarm]));
        Assert.True(world.Health[target] < Types[Types.Find("bastion")].Health * 100);
    }

    [Fact]
    public void A_pillbox_fires_without_power()
    {
        Assert.Equal(0, Types[Types.Find("pillbox")].Power);
        Assert.True(Types[Types.Find("sentinel-turret")].Power < 0);
    }
}
