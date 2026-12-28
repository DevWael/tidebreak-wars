using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// A tournament at the table: only two of those who sit here play the next match. docs/evening.md
public sealed partial record Table
{
    /// <summary>The tournament that is played here, or null.</summary>
    public Course? Course { get; init; }

    /// <summary>What a tournament waits for: also who only watches has to be there and to have the coast.</summary>
    private string? MissingInCourse => Course!.Next < 0 ? "enemy" : Chairs.Any(c => c is { Kind: ChairKind.Person, Ready: false }) ? "ready" : Chairs.Any(c => c.Kind == ChairKind.Person && c.Land != LandState.Same) ? "land" : null;

    /// <summary>Only these kinds of matches are about two against each other.</summary>
    public static bool MayHaveCourse(MatchSetup frame) => frame is { Survival: false, Mission: null, War: 0 };

    /// <summary>The next match of the tournament.</summary>
    /// <param name="sideOf">For each chair 0 or 1 when he plays now, or -1.</param>
    internal MatchSetup DealCourse(ulong seed, Func<int, int> sideOf, out int[] players)
    {
        int next = Course!.Next;
        Chair[] two = [.. Chairs.Select((c, n) => c.Kind == ChairKind.Person && sideOf(n) is >= 0 and var side ? c with { Team = side, Start = -1 } : c with { Kind = ChairKind.Closed })];
        return (this with { Chairs = two, Course = null }).Deal(seed + (ulong)next, out players);
    }
}
