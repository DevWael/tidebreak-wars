using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// King of the harbour: a match with bases, for any number of teams. The maps to choose from all have harbours.
public static partial class MatchChoice
{
    /// <summary>The next match is about the harbour.</summary>
    public static bool Harbour { get; private set; }

    public static void SetHarbour() { (_bases, Survival, Harbour, Isle) = (true, false, true, false); Save(); }

    /// <summary>What kind of match a set-up is, for the screens.</summary>
    public static string KindOf(MatchSetup setup) => setup.War != 0 ? Conquests.IsLast(setup.War) ? T("The last battle") : T("Conquest") : setup.Day != 0 ? T("Daily challenge") : setup.Survival ? T("Survival") : setup.Isle ? T("The walking island") : setup.Harbour ? T("King of the harbour") : RivalMatch.Of(setup) != null ? T("Rivals") : setup.Mode == MatchMode.Bases ? T("With bases") : T("Vents only");
}
