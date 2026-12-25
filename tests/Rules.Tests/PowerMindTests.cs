using TidebreakWars.Rules;
using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>The computer and weapons of mass destruction: it builds one when it can afford it, strikes where it hurts, and leaves a target area.</summary>
public class PowerMindTests
{
    private static readonly Catalogue Types = Catalogue.Standard;
    private static readonly int Silo = Types.Find("missile-silo"), Plant = Types.Find("fusion-plant"), Tank = Types.Find("halberd"), Command = Types.Find("harbour-command");
    private static readonly int Home = Today.Home(0, Mover.Land), Theirs = Today.Home(1, Mover.Land);
    private static readonly Power Nuke = Power.All.First(p => p.Nuclear);

    private static void Run(Match match, int ticks) { for (int t = 0; t < ticks; t++) match.Step(); }

    [Theory]
    [InlineData(BotLevel.Medium)]
    [InlineData(BotLevel.Admiral)]
    public void Its_units_leave_the_target_area_in_time(BotLevel level)
    {
        // Player 0 is a person with a silo. The computer's tanks stand where the missile will fall.
        var match = new Match(Today.Bases(3, red: level));
        for (int n = 0; n < 2; n++) match.World.Add(Plant, 0, Home - 20 + (n * 14 - 7) * Grid.Width);
        match.World.Add(Silo, 0, Home + 24 * Grid.Width - 4);
        for (int t = 0; match.Countdown(0) != 0; t++) { match.Step(); Assert.True(t < 2 * Power.FirstCharge); foreach (int i in Enumerable.Range(0, match.World.Count)) if (match.World.Player[i] == 0 && match.World.Alive[i]) match.World.Health[i] = match.World.TypeOf(i).Health * 100; }
        int[] tanks = [.. Enumerable.Range(0, 5).Select(n => match.World.Add(Tank, 1, Theirs + 14 + n * 3 * Grid.Width))];
        Run(match, 5);
        match.Give(new Command(0, OrderKind.Strike, Theirs, -1, [], Type: Silo));
        Run(match, Nuke.Warning + 5);
        Assert.Equal(1, match.Strikes[0].Done);
        int alive = tanks.Count(i => match.World.Alive[i] && match.World.Type[i] == Tank);
        Assert.True(alive >= 4, $"{alive} of 5 tanks got away");
    }

    [Fact]
    public void It_strikes_where_most_of_the_enemy_stands_as_far_as_it_knows()
    {
        var match = new Match(Today.Bases(3, blue: BotLevel.Hard));
        World world = match.World;
        for (int n = 0; n < 2; n++) world.Add(Plant, 0, Home - 20 + (n * 14 - 7) * Grid.Width);
        world.Add(Silo, 0, Home + 24 * Grid.Width - 4);
        // It has seen the enemy's base: a hovercraft stands there and looks.
        int scout = world.Add(Types.Find("skiff-lancer"), 0, Theirs + 20 * Grid.Width);
        world.Give(new Command(1, OrderKind.SetStance, (int)Stance.HoldFire, -1, [.. Enumerable.Range(0, world.Count).Where(i => world.Player[i] == 1).Select(world.IdOf)]));
        for (int n = 0; n < 3; n++) world.Add(Plant, 1, Theirs - 26 + (n - 1) * 14 * Grid.Width);
        Strike? strike = null;
        for (int t = 0; t < Power.FirstCharge + 5000 && strike == null; t++)
        {
            foreach (int i in Enumerable.Range(0, world.Count)) if (world.Alive[i]) world.Health[i] = world.TypeOf(i).Health * 100;
            match.Step();
            strike = match.Strikes.FirstOrDefault();
        }
        Assert.NotNull(strike);
        Assert.True(world.Alive[scout]);
        int inside = Enumerable.Range(0, world.Count).Count(i => world.Alive[i] && world.Player[i] == 1 && world.Kind[i] == Mover.Fixed && world.DistanceTo(i, strike.Places[0].X, strike.Places[0].Y) < Nuke.Inner * 2);
        Assert.True(inside >= 3, $"only {inside} buildings near the middle");
        Assert.DoesNotContain(Enumerable.Range(0, world.Count), i => world.Alive[i] && world.Player[i] == 0 && world.Kind[i] == Mover.Fixed && world.DistanceTo(i, strike.Places[0].X, strike.Places[0].Y) < Nuke.Outer);
    }

    [Fact]
    public void It_builds_a_silo_in_a_long_match_unless_it_is_forbidden()
    {
        foreach ((MassWeapons weapons, bool builds) in new[] { (MassWeapons.All, true), (MassWeapons.None, false) })
        {
            // Nobody attacks it, so it grows as it likes.
            var match = new Match(Today.Bases(4, blue: BotLevel.Hard) with { Weapons = weapons });
            bool built = false;
            for (int t = 0; t < 16 * 1200 && !built && match.Winner < 0; t++)
            {
                foreach (int i in Enumerable.Range(0, match.World.Count)) if (match.World.Type[i] == Command && match.World.Alive[i]) match.World.Health[i] = Types[Command].Health * 100;
                match.Step();
                if (t % 100 == 0) built = match.PowersOf(0).Any();
            }
            Assert.Equal(builds, built);
        }
    }
}
