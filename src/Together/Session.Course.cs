using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The part of one computer in a tournament: it counts each match of it by itself, as those of the evening. docs/evening.md
public sealed partial class Session
{
    private Course? _course;                                        // as this computer has counted it

    /// <summary>The host begins a tournament with all who sit here, or ends it.</summary>
    public void SetCourse(bool on) { lock (_door) if (Stage == Stage.Table) _referee?.SetCourse(on); }

    /// <summary>A match of the tournament is over.</summary>
    /// <returns>The tournament as one match of the evening when it was the last one, or null.</returns>
    private (Played Game, Companion[] There)? FinishDuel(Course course, Match match)
    {
        int next = course.Next;
        if (next < 0 || Persons.FirstOrDefault(p => match.Setup.Players[p.Player].Side == match.Winner) is not { } winner) return null;
        _course = course.With(next, Array.IndexOf(course.People, winner.Key), match.World.Tick / Tide.TicksPerSecond);
        _referee?.SetCourse(_course);
        Note($"match {next} of the tournament goes to {winner.Name}");
        if (_course.Champion is not (>= 0 and var champion)) return null;
        ulong best = _course.People[champion];
        var there = _course.People.Select(k => (Key: k, Chair: SeatOf(k))).Where(p => p.Chair != null).Select(p => new Companion(p.Key, p.Chair!.Name, p.Chair.Country, p.Chair.Colour));
        return (new Played(Way.Tournament, NewCoast.OwnCoast.Card(match.Setup.Map), match.Setup.Seed, _course.Duels.Sum(d => Math.Min(d.Seconds, 100_000)), [.. _course.People], [best]), [.. there]);
    }

    private readonly Dictionary<ulong, string> _names = [];         // of all who have sat here tonight

    // The table has no keys, and the list of the persons in a match lacks those who only watch.
    private Chair? SeatOf(ulong key) => _names.TryGetValue(key, out string? name) ? Table?.Chairs.FirstOrDefault(c => c.Kind == ChairKind.Person && c.Name == name) : null;
    /// <summary>The name of somebody who has sat here tonight.</summary>
    public string? NameOf(ulong key) => _names.GetValueOrDefault(key) ?? Evening?.Find(key)?.Name;
}
