using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>What destroyed the most of a player's army, by its worth.</summary>
/// <param name="Type">Its number in the catalogue: a unit or a turret.</param>
/// <param name="Count">How many it destroyed, of how many that fell in all.</param>
public readonly record struct Bane(int Type, int Count, int All)
{
    private const int Few = 5;   // whoever lost so few did not lose an army
    private const int Part = 5;  // less than a fifth of it was not the reason

    /// <param name="fallen">Each unit of the player that is gone: what destroyed it, or -1, and what it was worth.</param>
    internal static Bane? Of((int By, long Worth)[] fallen)
    {
        if (fallen.Length < Few) return null;
        IGrouping<int, (int By, long Worth)>? most = fallen.Where(f => f.By >= 0).GroupBy(f => f.By).OrderByDescending(g => g.Sum(f => f.Worth)).ThenBy(g => g.Key).FirstOrDefault();
        return most == null || most.Sum(f => f.Worth) * Part < fallen.Sum(f => f.Worth) ? null : new Bane(most.Key, most.Count(), fallen.Length);
    }
}
