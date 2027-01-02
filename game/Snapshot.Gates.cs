namespace TidebreakWars.Game;

// Trucks behind the shut gate of a refinery: Match.Gates.cs in the rules.
public sealed partial class Snapshot
{
    private const float DriveInTicks = 14;
    /// <summary>The building in which a unit waits behind a shut gate, or -1.</summary>
    public readonly int[] Housed = [.. Enumerable.Repeat(-1, Capacity)];
    /// <summary>How far it has driven in, from 0 to 1.</summary>
    public readonly float[] DrivesIn = new float[Capacity];

    /// <summary>Whether nobody sees it any more.</summary>
    public bool IsInside(int i) => Housed[i] >= 0 && DrivesIn[i] >= 1;
}
