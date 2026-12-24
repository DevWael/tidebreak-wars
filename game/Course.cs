using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>How a match went, for the chart at its end: every few seconds the points or the brine-fire of both sides, and their vents.</summary>
public sealed class Course
{
    private const int Every = 5 * Tide.TicksPerSecond;
    public readonly record struct Moment(int Tick, int Own, int Enemy, int OwnVents, int EnemyVents);
    public readonly List<Moment> Moments = [];

    /// <summary>The most vents that a side held at the same time.</summary>
    public int MostVents(int side) => Moments.Select(m => side == 0 ? m.OwnVents : m.EnemyVents).DefaultIfEmpty(0).Max();

    /// <summary>Called after every tick, while the rules rest.</summary>
    public void Note(Match match)
    {
        int tick = match.World.Tick;
        if (match.Winner < 0 && Moments.Count > 0 && tick - Moments[^1].Tick < Every || Moments.Count > 0 && tick == Moments[^1].Tick) return;
        int Worth(int side) => match.HasBases ? match.Players[side].Earned : match.Points[side] / Tide.TicksPerSecond;
        Moments.Add(new Moment(tick, Worth(0), Worth(1), match.Owner.Count(o => o == 0), match.Owner.Count(o => o == 1)));
    }
}
