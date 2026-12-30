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
        for (int n = 0; !war.Over && (n < rounds || rounds < 0 && !war.IsLast || threatened && war.Threat == null); n++) { war.Choose(Best(war)); war.Finish(n % 4 != 2); }
        return war;
    }

    /// <summary>One round of a war with friends as in a picture: two or three of them are there, and three of four are won.</summary>
    /// <param name="most">So many friends at most.</param>
    public static void Round(Alliance all, int n, int most = 3)
    {
        Friend[] friends = [new(Together.Passport.PrintOf(1), "Nour", "egypt", 0), new(Together.Passport.PrintOf(2), "Sami", "germany", 6), new(Together.Passport.PrintOf(3), "Lena", "iran", 7)]; // no text
        all.Choose(Best(all.War), friends[..(n % 3 == 1 ? most : 2)]);
        all.Finish(all.War.Mark, n % 4 != 2, [.. all.Here.Select((f, at) => new Conquest.Deed(f, 24 + (n * 17 + at * 31) % 60, 12 + (n * 13 + at * 7) % 40))]);
    }
}
