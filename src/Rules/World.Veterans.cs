namespace TidebreakWars.Rules;

// Crews that have done much learn from it. What counts is the harm they do and not who fires the last shot, so luck plays
// no part. The steps are small: three levels make a unit about as good as one and a half, after it has destroyed seven
// times what it cost.
public sealed partial class World
{
    public const int Ranks = 3;
    /// <summary>What a unit has to destroy for each level, in times its own price.</summary>
    private static readonly int[] _earned = [0, 2, 4, 7];
    private static readonly int[] _skill = [100, 106, 112, 120], _guile = [100, 95, 90, 84]; // percent of its damage, and of the harm it takes
    private const int BuildingsCount = 50;          // percent: walls do not teach much
    private const int EliteMends = 100;             // what the highest level repairs of itself in a second of peace, in 1/10000

    /// <summary>The level of a unit, from 0 to 3.</summary>
    public readonly int[] Rank;
    private readonly int[] _deeds;                  // what it has destroyed so far, in 1/10 brine-fire

    /// <summary>What a unit has destroyed, in brine-fire: the share of the price of each enemy that it has shot away.</summary>
    public int DeedsOf(int i) => _deeds[i] / 10;
    /// <summary>What it needs for its next level, or 0 when there is none.</summary>
    public int NextRankAt(int i) => Rank[i] == Ranks ? 0 : TypeOf(i).Cost * _earned[Rank[i] + 1];
    /// <summary>The damage of a level, and the harm it takes, in percent.</summary>
    public static int SkillOf(int rank) => _skill[rank];
    public static int GuileOf(int rank) => _guile[rank];

    /// <param name="harm">What the victim really lost, in 1/100 of a hit point.</param>
    private void Learn(int i, int victim, int harm)
    {
        if (Kind[i] == Mover.Fixed || TypeOf(i).OneWay || Rank[i] == Ranks || harm <= 0) return;
        _deeds[i] += (int)((long)TypeOf(victim).Cost * 10 * harm / (TypeOf(victim).Health * 100L) * (Kind[victim] == Mover.Fixed ? BuildingsCount : 100) / 100);
        while (Rank[i] < Ranks && DeedsOf(i) >= TypeOf(i).Cost * _earned[Rank[i] + 1])
        {
            Rank[i]++;
            Note(EventKind.Promoted, i, Rank[i]);
        }
    }
}
