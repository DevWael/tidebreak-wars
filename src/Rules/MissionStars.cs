namespace TidebreakWars.Rules;

/// <summary>What a mission can count, for its stars and its events.</summary>
/// <remarks>Lost: units of the player and his friends. Drowned: enemies that the sea took, also with a bridge. Shots: volleys of the player. Seconds: of the match.
/// Left: how many of a tag are there. Fell: how many of a tag are gone. Happened: 1 when an event has happened. Wounds: how much health those of a tag have lost, in percent of all. Opened: crates that are open.</remarks>
public enum MissionCount : byte { Lost, Drowned, Shots, Seconds, Left, Fell, Happened, Wounds, Chairs, Windows, Glasses, Opened }

/// <summary>What has to be done, at a glance.</summary>
/// <param name="Sign">The name of a sign: game/Icons.cs.</param>
/// <param name="Number">How many, or how many seconds.</param>
/// <param name="Text">Two to five words.</param>
public sealed record MissionAim(string Sign, string Text, int Number = 0, bool Time = false);

/// <summary>What a star of a sharp battle is for: a number that is at Least or at Most so much when the battle is won.</summary>
/// <param name="Of">A tag, or an event for Happened.</param>
public sealed record MissionStar(string Sign, string Text, MissionCount Count, string? Of = null, int? Least = null, int? Most = null)
{
    public int Wants => Least ?? Most!.Value;
    public bool IsMet(int number) => number >= (Least ?? int.MinValue) && number <= (Most ?? int.MaxValue);
}

public sealed partial class Match
{
    private int FellOf(string tag) => Mission!.Came[Array.IndexOf(TagsOf(MissionPlan!), tag)] - Those(tag).Count();

    /// <summary>What a mission counts, now.</summary>
    /// <param name="of">See <see cref="MissionStar"/>.</param>
    public int CountOf(MissionCount what, string? of) => what switch
    {
        MissionCount.Lost => World.LostInBattle[0] + World.LostToWater[0],
        MissionCount.Drowned => World.LostToWater[1],
        MissionCount.Shots => World.Fired[0],
        MissionCount.Seconds => World.Tick / Tide.TicksPerSecond,
        MissionCount.Left => Those(of!).Count(),
        MissionCount.Fell => FellOf(of!),
        MissionCount.Happened => HasHappened(of!) ? 1 : 0,
        MissionCount.Chairs => ChairsOf(of),
        MissionCount.Windows => Mission!.Windows,
        MissionCount.Glasses => GlassesOf(of!),
        MissionCount.Opened => Mission!.Opened.Count(t => t >= 0),
        _ => WoundsOf(of),
    };

    // Whoever is gone has lost everything.
    private int WoundsOf(string? tag)
    {
        if (tag == null) return 0;
        int came = Mission!.Came[Array.IndexOf(TagsOf(MissionPlan!), tag)], left = Those(tag).Sum(i => World.Health[i] / Math.Max(1, World.TypeOf(i).Health));
        return came == 0 ? 0 : 100 - left / came;
    }

    /// <summary>Which stars a sharp battle has now: bit 0 for winning, bits 1 and 2 for the others. Without a win there are none.</summary>
    public int Stars => Winner != 0 || MissionPlan is not { Stars: { } stars } ? 0
        : 1 | (stars[0].IsMet(CountOf(stars[0].Count, stars[0].Of)) ? 2 : 0) | (stars[1].IsMet(CountOf(stars[1].Count, stars[1].Of)) ? 4 : 0);
}
