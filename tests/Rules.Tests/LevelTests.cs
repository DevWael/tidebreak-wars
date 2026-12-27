using Xunit;

namespace TidebreakWars.Rules.Tests;

/// <summary>What a computer gets for its level, beside its brain: docs/object-reference.md, "Difficulty levels".</summary>
public class LevelTests
{
    [Fact]
    public void Each_level_above_Easy_gets_more_than_the_one_below_and_the_country_stays()
    {
        Bonus egypt = Country.Find("egypt")!.Bonus;
        Bonus Of(BotLevel? level) => new PlayerSetup(1, level, Country: "egypt").BonusIn(MatchMode.Bases);
        Assert.Equal(egypt, Of(null));
        Assert.Equal(egypt, Of(BotLevel.Easy));
        Assert.Equal((100, 100), (Of(BotLevel.Medium).Taken, Of(BotLevel.Medium).Damage));
        Assert.Equal((65, 110), (Of(BotLevel.Hard).Taken, Of(BotLevel.Hard).Damage));
        for (BotLevel level = BotLevel.Medium; level <= BotLevel.Admiral; level++)
            Assert.True(Of(level).Taken <= Of(level - 1).Taken && Of(level).Speed > Of(level - 1).Speed && Of(level).Income > Of(level - 1).Income, $"{level}");
        Bonus admiral = Of(BotLevel.Admiral);
        Assert.Equal((50, 120, egypt.Speed * 150 / 100, egypt.Income * 150 / 100, egypt.Sight), (admiral.Taken, admiral.Damage, admiral.Speed, admiral.Income, admiral.Sight));
        Assert.Equal((50, 100), (new PlayerSetup(1, BotLevel.Admiral, Country: "egypt").BonusIn(MatchMode.Vents) is var vents ? vents.Taken : 0, vents.Sight));
    }

    /// <summary>The same tank under the same fire: that of an Admiral lives about twice as long, and his building a third longer.</summary>
    [Theory]
    [InlineData("halberd", 50)]
    [InlineData("harbour-command", 75)]
    public void A_hit_takes_less_from_an_Admiral(string victim, int percent)
    {
        double Harm(BotLevel? level)
        {
            var match = new Match(new MatchSetup(3, [new(0), new(1, level)], Map: Map.PracticeBases, Mode: MatchMode.Bases, MapKnown: true), replay: true);
            World world = match.World;
            int home = world.Map.Home(1, Mover.Land), target = world.Types.Find(victim) is var type && world.Types[type].IsBuilding
                ? Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Team[i] == 1 && world.TypeOf(i).Role == Role.Command)
                : world.Add(type, 1, home + 14);
            for (int i = 0; i < world.Count; i++) world.Stances[i] = Stance.HoldFire;
            int gun = world.Add(world.Types.Find("bulwark"), 0, world.CellOf(target) + 14 * world.Map.Width);
            int full = world.Health[target];
            match.Give(new Command(0, OrderKind.Attack, -1, world.IdOf(target), [world.IdOf(gun)]));
            for (int n = 0; n < 60 * 20 && world.Health[target] == full; n++) match.Step();
            return full - world.Health[target];
        }
        double usual = Harm(null);
        Assert.True(usual > 0);
        Assert.InRange(100 * Harm(BotLevel.Admiral) / usual, percent - 1, percent + 1);
    }
}
