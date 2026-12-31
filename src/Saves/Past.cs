namespace TidebreakWars.Saves;

/// <summary>
/// What the screen of a match together knows of its past and the state of the match no longer tells. It goes along with the state, so whoever
/// comes late or comes back finds the same wrecks on the floor of the sea, and at the end the same table and the same curve as everybody else.
/// </summary>
/// <param name="Sunken">Every ship that went down, with the sides that know of it.</param>
/// <param name="Course">Every few seconds: the tick, then for each side what it has earned, then for each side its vents.</param>
/// <param name="FellAt">For each side the tick in which it was out, or -1.</param>
public sealed record Past(Sunk[] Sunken, int[][] Course, int[] FellAt)
{
    /// <summary>Where great blows have burnt the ground, as the screen keeps it: StrikeMarks.Kept. Each has the same number of values.</summary>
    public int[][] Burnt { get; init; } = [];
    public const int OfBurnt = 7, MostBurnt = 40;
    public static readonly Past None = new([], [], []);
}
