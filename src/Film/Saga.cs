using TidebreakWars.Rules;

namespace TidebreakWars.Film;

/// <summary>Everything that the living map shows of a match, worked out once when its tape has been played. It does not change any more.</summary>
public sealed class Saga
{
    public required Chart Chart { get; init; }
    public required int Ticks { get; init; }
    /// <summary>Who won, or -1.</summary>
    public required int Winner { get; init; }
    public required long[][] Strength { get; init; }
    public required Chart.House[] Houses { get; init; }
    public required Chart.Loss[] Losses { get; init; }
    public required Chart.Fight[] Fights { get; init; }
    public required Chart.Push[] Pushes { get; init; }
    public required Chart.Blow[] Blows { get; init; }
    /// <summary>What was drawn on the side of whoever looks: "we wanted this, and this came".</summary>
    public required Chart.Drawn[] Plans { get; init; }
    public required (int Tick, int Vent, int Side)[] Vents { get; init; }
    /// <summary>Where the vents are, in a match about nothing else.</summary>
    public required Vent[] Places { get; init; }
    public required Tipping.Point? Turned { get; init; }
    public required StoryClock Clock { get; init; }
    /// <summary>What turned it and what decided, few and in their order: the turning point, a big weapon, a giant or a main building that fell, a side that was out, the end.</summary>
    public required Turn[] Signs { get; init; }
    /// <summary>What was different in this match, the most different first.</summary>
    public required Lesson[] Lessons { get; init; }

    /// <summary>The sea of this match, with every time that somebody held it.</summary>
    public required SeaClock Sea { get; init; }

    /// <param name="sides">The side of each player.</param>
    /// <param name="map">Of the match at its end: its vents and its sea.</param>
    /// <param name="own">The side of whoever looks at it.</param>
    public static Saga Of(Chart chart, Story story, byte[] sides, int winner, int own, Map map)
    {
        Vent[] places = map.Vents;
        Chart.Fight[] fights = chart.Fights();
        Chart.Blow[] blows = chart.Blows;
        Chart.Loss[] losses = chart.Losses;
        long[][] points = chart.Points, strength = points.Length > 0 ? points : chart.Sight ?? story.Strength;
        // Whoever only saw his own side cannot know when it turned.
        Tipping.Point? turned = chart.Eyes >= 0 ? null : points.Length > 0 ? Tipping.InRace(points, chart.Vents, v => (places[v].X, places[v].Y), winner) : Tipping.Find(chart.Worth(strength, sides), fights, blows, winner);
        return new Saga
        {
            Sea = map.Clock, Chart = chart, Ticks = chart.Ticks, Winner = winner, Strength = strength, Houses = chart.Houses, Losses = losses, Fights = fights,
            Pushes = chart.Pushes(fights), Blows = blows, Plans = [.. chart.Plans.Where(p => p.Side == own)], Vents = chart.Vents, Places = points.Length > 0 ? places : [], Turned = turned, Clock = new StoryClock(chart.Ticks, losses, turned),
            Signs = Few(story, turned, chart, own), Lessons = Lesson.Of(chart, story, strength, losses, sides, own),
        };
    }

    private const int Others = 2; // signs beside the turning point and the end

    private static Turn[] Few(Story story, Tipping.Point? turned, Chart chart, int own)
    {
        if (chart.Eyes >= 0) return [];
        Turn[] all = story.Turns();
        var signs = new List<Turn>(all.Where(t => t.Kind == TurnKind.End));
        if (turned is { } point) signs.Add(new Turn(point.Tick, point.Kind, point.Side, point.X, point.Y, long.MaxValue));
        // For whoever fell before the end, that is the moment he looks for. A side that is out has its sign in its own colour.
        Turn[] outs = story.Outs;
        signs.AddRange(outs.Where(t => t.Side == own));
        int apart = chart.Ticks / 14;
        foreach (Turn turn in all.Where(t => t.Kind is TurnKind.Strike or TurnKind.GiantFalls or TurnKind.MainLost or TurnKind.Out).OrderByDescending(t => t.Worth).ThenBy(t => t.Tick))
            if (signs.Count < Others + 2 && signs.All(s => Math.Abs(s.Tick - turn.Tick) >= apart)) signs.Add(turn.Kind == TurnKind.Out ? outs.First(o => o.Tick == turn.Tick) : turn);
        return [.. signs.OrderBy(s => s.Tick)];
    }

    /// <summary>Where one should look at a moment: at the largest fight that goes on or is about to, else at the largest crowd. In mm.</summary>
    public (int X, int Y)? Focus(int tick)
    {
        const int soon = 12 * Tide.TicksPerSecond;
        if (Turned is { X: >= 0 } point && tick >= point.From - soon && tick <= point.Until) return (point.X, point.Y);
        if (Fights.Where(f => f.From <= tick + soon && f.Until >= tick).MaxBy(f => (f.All, -f.From)) is { } fight) return (fight.X, fight.Y);
        Chart.Mark[] marks = Chart.At(tick).Before;
        if (marks.Length == 0) return null;
        const int size = 80_000 / Film.Chart.Grain;
        var crowd = marks.GroupBy(m => (m.X / size, m.Y / size)).OrderByDescending(g => g.Sum(m => m.Worth)).ThenBy(g => g.Key).First();
        return ((int)crowd.Average(m => m.X) * Film.Chart.Grain, (int)crowd.Average(m => m.Y) * Film.Chart.Grain);
    }
}
