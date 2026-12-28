using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// How a match about the harbour was decided, when it was not by the bases.
public sealed partial class ResultScreen
{
    private static string ReasonOf(Battle battle, bool won) => won ? T("You are king of the harbour") : T($"{(Sides.Many ? Sides.FullName(battle.Now.Winner) : T("The enemy"))} is king of the harbour");
}
