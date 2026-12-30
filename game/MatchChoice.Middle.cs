using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where the sea stands as the match begins. In the usual sea of 16 minutes a match that began at low water was dry for the five minutes in which nobody
// has an army, and then nobody got across until minute 16: tanks stood on the beach and said "in 7:38". Now it begins at high water. At minute 5 the
// sea leaves, from minute 8 to 13 the way is open, and that is the middle of the match. See docs/middle-game.md.
public static partial class MatchChoice
{
    /// <summary>The second of the normal tide at which a usual match begins: high water.</summary>
    public const int HighWaterFirst = 240;

    /// <summary>A quicker sea is dry again soon enough, and in one of 32 minutes the first low water would come at minute 16. The others stand still.</summary>
    private static int SeaBegins => Bases && !Survival && !Isle && !Harbour && Sea == SeaSpeed.Slow ? HighWaterFirst : 0;
}
