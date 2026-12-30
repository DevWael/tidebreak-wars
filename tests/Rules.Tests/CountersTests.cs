using TidebreakWars.Film;
using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the table after a lost match says: what destroyed most of the army, and what would have helped.</summary>
public class CountersTests(ITestOutputHelper log)
{
    // The page says to the player: this would have helped. So it has to win, unit against unit for the same money, on open ground.
    [Theory]
    [InlineData("usa")]
    [InlineData("russia")]
    [InlineData("egypt")]
    [InlineData("germany")]
    public void The_answer_beats_it_for_the_same_money(string country)
    {
        var match = new Match(MatchSetup.Bases(1, null, BotLevel.Easy).With(country, "usa"));
        Catalogue types = match.World.Types;
        int won = 0, all = 0;
        foreach (string foe in (string[])["halberd", "skiff-lancer", "riflemen", "missile-team", "conscripts", "grenadiers", "bulwark", "mule", "gun-truck", "thunderhead", "sentinel-turret", "pillbox", "shrike"])
        {
            int enemy = types.Find(foe), answer = Counters.To(match, 0, enemy);
            if (answer < 0) continue;
            (int mine, int theirs) = Counters.Duel(types, answer, enemy, 150_000); // not from as far away as it was chosen
            log.WriteLine($"{country}: {types[answer].Id} against {foe}: {mine} % and {theirs} % left");
            all++;
            if (mine > theirs) won++;
        }
        Assert.True(all >= 9 && won * 10 >= all * 9, $"{won} of {all}");
    }
}
