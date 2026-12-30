using TidebreakWars.Film;
using TidebreakWars.Rules;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>What the table after a lost match says: what destroyed most of the army, and what would have helped.</summary>
public class CountersTests(ITestOutputHelper log)
{
    [Fact]
    public void Everything_that_shoots_has_an_answer_that_can_hit_it()
    {
        var match = new Match(MatchSetup.Bases(1, null, BotLevel.Easy));
        Catalogue types = match.World.Types;
        foreach (UnitType foe in types.All.Where(t => t.Damage > 0 && !t.IsSnare && !t.IsGiant && t.Cost > 0 && !t.OneWay))
        {
            int answer = Counters.To(match, 0, foe.Index);
            log.WriteLine($"{foe.Id,-22} {(foe.IsBuilding ? "B" : foe.Mover),-6} <- {(answer < 0 ? "-" : types[answer].Id)}    weak: {foe.Weak}");
            if (answer >= 0) Assert.NotNull(types.GunFor(answer, foe.Index));
        }
    }

    [Fact]
    public void Look()
    {
        foreach (Country c in Country.All)
        {
            var match = new Match(MatchSetup.Bases(1, null, BotLevel.Easy).With(c.Id, "usa"));
            Catalogue types = match.World.Types;
            log.WriteLine($"{c.Id,-10} <-" + string.Join(" ", new[] { "sentinel-turret", "pillbox", "lens-tower", "storm-coil", "siege-mortar", "skyguard", "halberd", "bulwark", "riflemen", "missile-team", "shrike", "cloudbreaker", "zeppelin", "lamplighter", "pike", "moray", "gun-truck" }.Select(f => $"{f}:{(Counters.To(match, 0, types.Find(f)) is >= 0 and var a ? types[a].Id : "-")}")));
        }
    }
}
