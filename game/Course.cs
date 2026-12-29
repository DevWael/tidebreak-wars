using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How a match went, for the chart at its end: every few seconds the points or the brine-fire of each team, and its vents. And in which order the teams fell.</summary>
public sealed class Course(int sides)
{
    private const int Every = 5 * Tide.TicksPerSecond;
    /// <param name="Worth">Of each side: its points, or all the brine-fire it has earned.</param>
    public readonly record struct Moment(int Tick, int[] Worth, int[] Vents);
    public readonly List<Moment> Moments = [];
    /// <summary>The tick in which a side lost its last building while others went on, or -1.</summary>
    public readonly int[] FellAt = [.. Enumerable.Repeat(-1, sides)];

    /// <summary>How many sides it counts.</summary>
    public int Count => sides;

    /// <summary>The most vents that a side held at the same time.</summary>
    public int MostVents(int side) => Moments.Select(m => m.Vents[side]).DefaultIfEmpty(0).Max();

    /// <summary>What a side has earned with all its players, or its points.</summary>
    public static int WorthOf(Match match, int side) => match.HasBases ? match.Setup.Players.Select((p, n) => p.Side == side ? match.Players[n].Earned : 0).Sum() : match.Points[side] / Tide.TicksPerSecond;

    /// <summary>Called after every tick, while the rules rest.</summary>
    public void Note(Match match)
    {
        int tick = match.World.Tick;
        if (sides > 2) for (int side = 0; side < sides; side++) if (FellAt[side] < 0 && match.IsOut(side)) FellAt[side] = tick;
        if (match.Winner < 0 && Moments.Count > 0 && tick - Moments[^1].Tick < Every || Moments.Count > 0 && tick == Moments[^1].Tick) return;
        Moments.Add(new Moment(tick, [.. Enumerable.Range(0, sides).Select(side => WorthOf(match, side))], [.. Enumerable.Range(0, sides).Select(side => match.Owner.Count(o => o == side))]));
    }

    /// <summary>For whoever comes to a match together later: what the others have written down until this tick, in the form of <see cref="TidebreakWars.Saves.Past"/>.</summary>
    internal (int[][] Course, int[] FellAt) Until(int tick) => ([.. Moments.Where(m => m.Tick <= tick).Select(m => (int[])[m.Tick, .. m.Worth, .. m.Vents])], [.. FellAt.Select(f => f > tick ? -1 : f)]);

    internal void Know(int[][] course, int[] fellAt)
    {
        if (fellAt.Length != sides) return;
        fellAt.CopyTo(FellAt, 0);
        Moments.InsertRange(0, course.Where(m => Moments.Count == 0 || m[0] < Moments[0].Tick).Select(m => new Moment(m[0], m[1..(1 + sides)], m[(1 + sides)..])).ToArray());
    }

    /// <summary>All sides, the winner first, then who was still there at the end, then the others: who fell last stands higher.</summary>
    public int[] Ranking(Match match) => [.. Enumerable.Range(0, sides).OrderBy(side => side == match.Winner ? 0 : FellAt[side] < 0 ? 1 : 2).ThenByDescending(side => FellAt[side]).ThenByDescending(side => match.Harbour?.Held[side] ?? 0).ThenByDescending(side => WorthOf(match, side))];
}
