using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The part of one computer in an evening: it counts every match by itself, and at the table it finds a new host when the old one
// goes. docs/evening.md
public sealed partial class Session
{
    /// <summary>What was played tonight, as this computer knows it. Another object whenever it has changed.</summary>
    public Evening? Evening { get; private set; }
    /// <summary>The match before, as it was played: the start places are by the number of the player. Null before the first one.</summary>
    public (MatchSetup Setup, int[] Starts, Person[] Persons)? Last { get; private set; }

    /// <summary>The number in the match before of who sits on each chair now, or -1.</summary>
    public int[] LastPlayers
    {
        get
        {
            if (Last is not { } last || Table is not { } table) return [];
            int[] computers = [.. Enumerable.Range(0, last.Setup.Players.Length).Where(p => last.Setup.Players[p].Computer != null)];
            int next = 0;
            return [.. table.Chairs.Select(c => c.Kind switch { ChairKind.Person => last.Persons.FirstOrDefault(p => p.Name == c.Name)?.Player ?? -1, ChairKind.Computer => next < computers.Length ? computers[next++] : -1, _ => -1 })];
        }
    }

    /// <summary>The table still is that of the match before: the same coast, and the same people in the same teams.</summary>
    public bool IsRevenge
    {
        get
        {
            if (Last is not { } last || Table is not { War: null } table || NewCoast.OwnCoast.Card(table.Frame.Map) != NewCoast.OwnCoast.Card(last.Setup.Map) || table.Frame.Mode != last.Setup.Mode || table.Frame.Harbour != last.Setup.Harbour || table.Frame.Survival != last.Setup.Survival || table.Frame.Isle != last.Setup.Isle || table.Frame.Mission != last.Setup.Mission) return false;
            int[] players = LastPlayers;
            var pairs = Enumerable.Range(0, players.Length).Where(n => table.Chairs[n].Plays).Select(n => (Team: table.Chairs[n].Team, Player: players[n])).ToArray();
            if (pairs.Any(p => p.Player < 0) || pairs.Length != last.Setup.Players.Length - (last.Setup.AgainstOne ? 1 : 0)) return last.Setup.Mission != null && pairs.All(p => p.Player >= 0);
            return pairs.All(a => pairs.All(b => (a.Team == b.Team) == (last.Setup.Players[a.Player].Side == last.Setup.Players[b.Player].Side)));
        }
    }

    private bool _counted;                                          // the match that runs is in it already

    /// <summary>The host begins to count.</summary>
    /// <param name="last">His last evening. It goes on when it is not long ago and one of its friends sits down.</param>
    public void Count(long now, Evening? last)
    {
        lock (_door)
        {
            if (_referee is not { Evening: null } referee) return;
            Evening = Evening.New(now);
            referee.Count(Evening, last is { IsEmpty: false } && now - last.Last is >= 0 and < Evening.Ends ? last : null);
        }
    }

    /// <summary>The match is over on this computer: it goes into the evening. Every computer counts the same, and the host tells his.</summary>
    /// <returns>Whether it was counted.</returns>
    public bool FinishMatch(Match match, long now)
    {
        lock (_door)
        {
            if (Evening == null || _counted || Setup == null || match.Setup.Seed != Setup.Seed || Evening.Of(match, Persons) is not { } played) return false;
            _counted = true;
            if ((_runs ?? Table?.Tourney) is { Champion: < 0 } tourney)
            {
                // The matches of a tournament give no cups of their own.
                if (FinishDuel(tourney, match) is not { } whole) return true;
                played = whole;
            }
            Evening = Evening.With(played.Game, played.There, now);
            Last = (match.Setup, [.. Enumerable.Range(0, match.Players.Length).Select(match.World.StartOf)], [.. Persons]);
            _referee?.SetEvening(Evening);
            return true;
        }
    }

    /// <summary>The greatest moment of a match is known.</summary>
    public void NotePeak(ulong seed, Peak peak)
    {
        lock (_door)
        {
            if (Evening == null || Evening.Games.All(g => g.Seed != seed || g.Peak != null)) return;
            Evening = Evening.WithPeak(seed, peak);
            _referee?.SetEvening(Evening);
        }
    }

    /// <summary>The table as it stands at the referee, before it has come back here. Only the host has it.</summary>
    public Table? TableOfHost { get { lock (_door) return _referee?.Table; } }

    /// <summary>The host gives everybody a team and a start place.</summary>
    public void Arrange(IReadOnlyList<(int Team, int Start)> places) { lock (_door) if (Stage == Stage.Table) _referee?.Arrange(places); }

    private void HearEvening(ref Unpacking from)
    {
        Evening = Post.ReadEvening(ref from).WithPeaksOf(Evening);
        _runs = from.Yes() ? Post.ReadTourney(ref from) : null;
        if (_runs == null) return;
        foreach (ulong key in _runs.People) if (from.Text(Post.MostName) is { Length: > 0 } name && _names.Count < 200) _names[key] = name;
    }

    private Tourney? _runs;                                         // the tournament of the match into whose middle I have come: I have not seen it at the table

    // ---- When the host goes from the table ----

    private readonly HashSet<int> _goneFromTable = [];
    private int _tableHeir = -1;
    private long _tableSince;
    /// <summary>The host has left the table, and a new one is looked for.</summary>
    public bool MovesTable => _tableHeir >= 0;

    // Before the first match nobody loses anything when the table closes.
    private bool KeepsTable => Stage == Stage.Table && Setup == null && Table is { War: null } table && (Evening is { IsEmpty: false } || Race is { Over: false } || Evening != null && table.Tourney != null) && Chair > 0;

    private bool LeavesTable(long now)
    {
        if (!KeepsTable) return false;
        Note("the host has left the table");
        _goneFromTable.Clear();
        _goneFromTable.Add(0);
        NextAtTable(now);
        return true;
    }

    // All know the same chairs, so all go to the same one.
    private void NextAtTable(long now)
    {
        if (_tableHeir >= 0) _goneFromTable.Add(_tableHeir);
        (_up, _knock, _farewell, _tableSince) = (null, 0, -1, now);
        _links.Clear();
        int next = Persons.Select(p => p.Player).Where(c => c > 0 && !_goneFromTable.Contains(c) && (c == Chair || _peers.ContainsKey(c))).DefaultIfEmpty(Chair).Min();
        if (next != Chair) { _tableHeir = next; return; }
        Note("the table goes on here");
        _tableHeir = -1;
        Tourney? tourney = Table!.Tourney;
        _referee = Referee.AtTable(Table!, Evening!, [.. Persons], Chair, _goneFromTable, _settings, Note);
        _referee.SetTourney(tourney);
        _referee.TakeRace(Race, _raceEnds, now);
        _hostAt = null;
        SitInside(-1);
    }

    /// <returns>Whether it is at it.</returns>
    private bool LookAtTable(long now)
    {
        if (_tableHeir < 0) return KeepsTable && _referee == null && _up != null && _up.Silence(now) > _settings.Gone && LeavesTable(now);
        if (_up != null) { if (_up.Silence(now) > _settings.Gather) NextAtTable(now); return true; }
        _hostAt = _peers[_tableHeir];
        Knock(_hostAt, now);
        if (now - _tableSince > _settings.Gather) NextAtTable(now);
        return true;
    }
}
