using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The part of one computer in a tournament: it counts each match of it by itself, as those of the evening. docs/evening.md
public sealed partial class Session
{
    private Tourney? _tourney;                                        // as this computer has counted it

    /// <summary>The host begins a tournament with all who sit here, or ends it.</summary>
    public void SetTourney(bool on) { lock (_door) if (Stage == Stage.Table) _referee?.SetTourney(on); }

    /// <summary>A match of the tournament is over.</summary>
    /// <returns>The tournament as one match of the evening when it was the last one, or null.</returns>
    private (Played Game, Companion[] There)? FinishDuel(Tourney tourney, Match match)
    {
        int next = tourney.Next;
        if (next < 0 || Persons.FirstOrDefault(p => match.Setup.Players[p.Player].Side == match.Winner) is not { } winner) return null;
        // Whoever has gone home and is led by a computer has lost.
        if (winner.Presence == Presence.Led && Persons.FirstOrDefault(p => p.Player != winner.Player && p.Presence != Presence.Led) is { } still) winner = still;
        _tourney = tourney.With(next, Array.IndexOf(tourney.People, winner.Key), match.World.Tick / Tide.TicksPerSecond);
        _referee?.SetTourney(_tourney);
        Note($"match {next} of the tournament goes to {winner.Name}");
        if (_tourney.Champion is not (>= 0 and var champion)) return null;
        ulong best = _tourney.People[champion];
        var there = _tourney.People.Select(k => (Key: k, Chair: SeatOf(k))).Where(p => p.Chair != null).Select(p => new Companion(p.Key, p.Chair!.Name, p.Chair.Country, p.Chair.Colour));
        return (new Played(Way.Tournament, NewCoast.OwnCoast.Card(match.Setup.Map), match.Setup.Seed, _tourney.Duels.Sum(d => d.Seconds < 100_000 ? d.Seconds : 0), [.. _tourney.People], [best]), [.. there]);
    }

    private readonly Dictionary<ulong, string> _names = [];         // of all who have sat here tonight

    // The table has no keys, and the list of the persons in a match lacks those who only watch.
    private Chair? SeatOf(ulong key) => _names.TryGetValue(key, out string? name) ? Table?.Chairs.FirstOrDefault(c => c.Kind == ChairKind.Person && c.Name == name) : null;
    /// <summary>The name of somebody who has sat here tonight.</summary>
    public string? NameOf(ulong key) => _names.GetValueOrDefault(key) ?? Evening?.Find(key)?.Name;
}
