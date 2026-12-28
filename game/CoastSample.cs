using TidebreakWars.Conquest;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Wars for pictures and for the self-test: the player wins three of four, and the same number gives the same war.</summary>
internal static class CoastSample
{
    /// <summary>The region that brings the most.</summary>
    public static int Best(War war) => Coast.Regions.Select(r => r.Number).Where(r => war.FightFor(r) != null).MaxBy(r => war.FallAlong(r).Length * 2 + (war.CanAttack(r) ? 1 : 0));

    /// <param name="threatened">It goes on until somebody attacks the player.</param>
    public static War After(int rounds, bool threatened = false, ulong seed = 7)
    {
        War war = War.Begin(seed, "egypt", BotLevel.Medium); // no text
        for (int n = 0; !war.Over && (n < rounds || threatened && war.Threat == null); n++) { war.Choose(Best(war)); war.Finish(n % 4 != 2); }
        return war;
    }
}
