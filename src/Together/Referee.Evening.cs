using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The table between two matches of an evening: everybody stays ready, the next match is laid out with one press, and when the
// host has gone the table goes on at another computer. docs/evening.md
internal sealed partial class Referee
{
    private sealed partial class Member
    {
        /// <summary>He has played tonight. A change of the coast or of the rules does not take his READY away.</summary>
        public bool Stays;
        public (Pipe? Pipe, Evening? Evening, Tourney? Tourney) Evening;      // the last one that he was told, and the way that it took
    }

    /// <summary>What was played tonight, or null when nobody counts.</summary>
    public Evening? Evening { get; private set; }
    private Evening? _lastEvening;                              // the last evening of the host, when it is not long ago
    private Dictionary<ulong, Chair> _places = [];          // who sat where when the old host went
    private long _placesSince = -1;

    /// <param name="last">An evening of the host that may go on when one of its friends sits down.</param>
    public void Count(Evening now, Evening? last) => (Evening, _lastEvening) = (now, last);

    /// <summary>The host has counted a match, or knows more about one.</summary>
    public void SetEvening(Evening evening) { Evening = evening; if (Setup == null) TellTable(); }

    private bool PlaysOn => Evening is { IsEmpty: false } || Tourney != null || RaceRuns;

    private void TellEvening(Member member)
    {
        // Whoever comes into the middle of a match has never seen the table, and has to know that it is a match of a tournament. All others have it from there.
        Tourney? running = Setup != null && Tourney is { Champion: < 0 } ? Tourney : null;
        if (Open || Evening == null || member.Pipe == null || member.Evening == (member.Pipe, Evening, running)) return;
        Parcel parcel = Post.Put(Evening).Yes(running != null);
        if (running != null)
        {
            parcel.Put(running);
            foreach (ulong key in running.People) parcel.Text(Everybody.FirstOrDefault(m => m.Print == key)?.Name ?? ""); // who only watches stands in no other list
        }
        member.Pipe.Send(parcel);
        member.Evening = (member.Pipe, Evening, running);
    }

    private bool StaysReady(int chair) => _members.Find(m => m.Chair == chair) is { Stays: true } && Table.Chairs[chair].Ready;

    /// <summary>All come back from a match and are ready for the next one.</summary>
    private void Rest()
    {
        if (!PlaysOn) return;
        foreach (Member member in _members)
        {
            member.Stays = true;
            if (member.Chair >= 0) Table.Chairs[member.Chair] = Table.Chairs[member.Chair] with { Ready = true };
        }
    }

    /// <summary>Who has pressed is at the table, and nobody else is pulled away from his result.</summary>
    private void LetThemLook()
    {
        foreach (Member member in _members) if (member.Chair >= 0) Table.Chairs[member.Chair] = Table.Chairs[member.Chair] with { Away = !_back.Contains(member) };
        _back.Clear();
    }

    /// <summary>The host gives everybody who plays another team and start place at once.</summary>
    public void Arrange(IReadOnlyList<(int Team, int Start)> places)
    {
        if (Setup != null || RaceRuns || Table.Story != null || Table.War != null) return;
        int teams = MapFile.PlacesOf(Table.Frame.Map);
        for (int n = 0; n < Math.Min(places.Count, Table.Chairs.Length); n++)
            if (Table.Chairs[n].Kind != ChairKind.Closed && (uint)places[n].Team < (uint)teams) Table.Chairs[n] = Table.Chairs[n] with { Team = Table.Waves != null ? 0 : places[n].Team, Start = places[n].Start < teams && teams > 2 ? places[n].Start : -1 };
        for (int n = 0; n < Table.Chairs.Length; n++) if (Table.Chairs[n].Start is >= 0 and var start && Table.Chairs.Take(n).Any(c => c.Plays && c.Start == start)) Table.Chairs[n] = Table.Chairs[n] with { Start = -1 };
        TellTable();
    }

    // ---- When the host goes from the table ----

    /// <summary>The host has left the table of an evening, and this computer goes on in his place. The others come back to their places.</summary>
    /// <param name="me">My chair until now.</param>
    /// <param name="gone">The chairs of those who are gone.</param>
    public static Referee AtTable(Table table, Evening evening, Person[] persons, int me, IReadOnlySet<int> gone, Settings settings, Action<string> note)
    {
        Chair[] chairs = [.. table.Chairs];
        var places = persons.Where(p => !gone.Contains(p.Player) && p.Player < chairs.Length && chairs[p.Player].Kind == ChairKind.Person).ToDictionary(p => p.Key, p => chairs[p.Player]);
        (chairs[0], chairs[me]) = (chairs[me], chairs[0]);
        for (int n = 0; n < chairs.Length; n++) if (chairs[n].Kind == ChairKind.Person) chairs[n] = chairs[n] with { Kind = ChairKind.Open, Name = "", Ready = false };
        var referee = new Referee(table with { Chairs = chairs }, settings, note) { Evening = evening, _places = places };
        return referee;
    }

    /// <summary>Whoever was at this table before finds his place again.</summary>
    /// <returns>The chair for him.</returns>
    private int FindPlace(ulong print, int chair)
    {
        if (!_places.TryGetValue(print, out Chair? old) || chair <= 0) return chair;
        int own = Array.FindIndex(Table.Chairs, c => c.Kind == ChairKind.Open && c.Team == old.Team && c.Colour == old.Colour && c.Country == old.Country);
        return own > 0 ? own : chair;
    }

    private void TakePlace(Member member)
    {
        if (_places.Remove(member.Print, out Chair? old))
        {
            Table.Chairs[member.Chair] = Table.Chairs[member.Chair] with { Country = old.Country, Colour = old.Colour, Start = old.Start, Team = old.Team, Extra = old.Extra, Away = old.Away, Ready = member.Chair == 0 || old.Ready };
            member.Stays = true;
        }
        _peersChanged = true;
        // A crash or a supper does not end an evening.
        if (member.Chair != 0 && Evening is { IsEmpty: true } && _lastEvening?.Find(member.Print) != null) (Evening, _lastEvening) = (_lastEvening, null);
    }

    // At the table of an evening everybody knows where the others are, as in a match.
    private void TellPeersAtTable()
    {
        // Whoever has not come to the new host by now has gone too.
        if (_places.Count == 0) _placesSince = -1; else if (_placesSince < 0) _placesSince = _now; else if (_now - _placesSince > 2 * _settings.Gather) { _places.Clear(); TellTable(); }
        if (!_peersChanged || Evening == null && !PlaysOn) return;
        TellPeers(m => m.Chair);
        ToAll(new Parcel(Word.Folk).Put(PersonsAtTable()));
    }

    private Person[] PersonsAtTable() => [.. Persons().Select((p, n) => p with { Player = Math.Max(0, _members[n].Chair) })];
}
