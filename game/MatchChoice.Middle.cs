using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Where the sea stands as the match begins. In the usual sea of 16 minutes a match that began at low water was dry for the five minutes in which nobody
// has an army, and then no tank got across until minute 16: it stood on the beach and said "in 7:38". Now the match begins at high water. The sea leaves
// after three minutes, before the eyes of who builds his base, and from minute 6 to 11 the way is open: just when the first army is ready. docs/middle-game.md.
public static partial class MatchChoice
{
    /// <summary>The second of the normal tide at which a usual match begins. 180 and 240 were measured too: the matches with them were not shorter.</summary>
    public const int SeaAtFirst = 300;

    /// <summary>A quicker sea is dry again soon enough, and in one of 32 minutes this would close the way until minute 12. The others stand still.</summary>
    private static int SeaBegins => Bases && !Survival && !Isle && !Harbour && Sea == SeaSpeed.Slow ? SeaAtFirst : 0;
}
