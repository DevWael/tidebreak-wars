namespace TidebreakWars.Rules;

/// <summary>The powers of a commander. The screen calls them powers; in the code a Power is a big weapon, so these are boons.</summary>
/// <remarks>The numbers go into orders and saves: add new ones at the end.</remarks>
public enum BoonKind : byte { Smoke, Repair, Photo, Hold, Drop, Rush, Dark }

/// <summary>What one power costs and does. The one table with all numbers.</summary>
/// <param name="Step">In which of the two choices it can be taken, from 0 on.</param>
/// <param name="Price">Points for each use.</param>
/// <param name="Radius">Of the circle that it works in, in mm. 0: everywhere.</param>
/// <param name="Delay">Ticks from the click until it works. Then whoever sees the place is warned.</param>
/// <param name="Lasts">Ticks for which it works.</param>
/// <param name="Rest">Ticks until the same player can use it again.</param>
public sealed record Boon(BoonKind Kind, int Step, int Price, int Radius, int Delay, int Lasts, int Rest)
{
    private const int Second = Tide.TicksPerSecond;

    public static readonly Boon[] All =
    [
        new(BoonKind.Smoke, 0, 15, 28_000, 1 * Second, 25 * Second, 40 * Second),
        new(BoonKind.Repair, 0, 20, 26_000, 2 * Second, 10 * Second, 40 * Second),
        new(BoonKind.Photo, 0, 15, 60_000, 1 * Second, 15 * Second, 40 * Second),
        new(BoonKind.Hold, 1, 40, 0, 0, 30 * Second, 120 * Second),
        new(BoonKind.Drop, 1, 45, 9_000, 4 * Second, 1, 90 * Second),
        new(BoonKind.Rush, 1, 30, 28_000, Second / 2, 15 * Second, 60 * Second),
        new(BoonKind.Dark, 1, 35, 26_000, 2 * Second, 12 * Second, 60 * Second),
    ];

    /// <summary>How many choices a player has in a match, and the points he must have earned in all before each one opens.</summary>
    public static readonly int[] Opens = [10, 100];

    public static Boon Of(BoonKind kind) => All[(int)kind];
}

/// <summary>Why a player cannot use a power, there or at all.</summary>
/// <remarks>Rests: he used it a moment ago. SeaHeld: somebody holds the sea or has just done it. Unknown: he has never seen the place. Wet: nobody can land there.</remarks>
public enum BoonLack : byte { None, NotChosen, Points, Rests, SeaHeld, OffMap, Unknown, Wet, Full }

/// <summary>What a player has earned and chosen.</summary>
public sealed class BoonState
{
    /// <summary>What he has destroyed and lost counts for this much, in brine-fire.</summary>
    public long Worth { get; internal set; }
    /// <summary>Points earned in the whole match, and those that he has spent.</summary>
    public int Earned => (int)(Worth / Match.WorthOfPoint);
    public int Spent { get; internal set; }
    public int Points => Earned - Spent;
    /// <summary>The powers he has, in the order in which he took them.</summary>
    public readonly List<BoonKind> Chosen = [];
    /// <summary>The tick from which he can use each power again.</summary>
    internal readonly int[] ReadyAt = new int[Boon.All.Length];
    /// <summary>The choices that have opened so far.</summary>
    internal int Opened;
}

/// <summary>A power that somebody has used.</summary>
/// <param name="Works">The tick in which it begins to work.</param>
/// <param name="Until">The tick in which it ends.</param>
public readonly record struct UsedBoon(int Number, BoonKind Kind, byte Player, int X, int Y, int Since, int Works, int Until);
