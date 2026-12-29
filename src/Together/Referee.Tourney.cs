using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The tournament of an evening: who plays next, and who only watches. docs/evening.md
internal sealed partial class Referee
{
    /// <summary>The tournament of this table, also while a match of it is played.</summary>
    public Tourney? Tourney { get; private set; }

    /// <summary>The host begins a tournament, or ends it.</summary>
    public void SetTourney(bool on)
    {
        if (Setup != null || RaceRuns) return;
        if (!on) { if (Tourney != null) { Tourney = null; TellTable(); } return; }
        if (Tourney is { Champion: < 0 }) return;
        if (_members.Count is < Tourney.Least or > Tourney.Most || !Table.MayHaveTourney(Table.Frame)) return;
        Table = Table with { Race = null };
        // Whoever has the fewest cups tonight plays first. Among equals chance decides.
        ulong[] people = [.. _members.Select(m => m.Print)];
        _dice.Shuffle(people);
        Tourney = Tourney.Of([.. people.OrderBy(k => Evening?.CupsOf(k) ?? 0)]);
        for (int n = 0; n < Table.Chairs.Length; n++) if (Table.Chairs[n].Kind != ChairKind.Person) Table.Chairs[n] = new Chair(ChairKind.Closed, n);
        TellTable();
    }

    /// <summary>A match of it is over. The host tells it, and a new host brings what he has counted himself.</summary>
    public void SetTourney(Tourney? tourney) => Tourney = tourney;

    // The table always says which match comes next, and whoever has gone home has lost.
    private void FollowTourney()
    {
        if (Tourney != null && !Table.MayHaveTourney(Table.Frame)) Tourney = null;
        if (Tourney is { Champion: < 0 })
        {
            Tourney = Tourney.Without(k => _members.Any(m => m.Print == k) || _places.ContainsKey(k));
            if (Tourney.Champion >= 0) CountTourney(Tourney);
        }
        if (!ReferenceEquals(Table.Tourney, Tourney)) Table = Table with { Tourney = Tourney };
    }

    // It is decided because somebody has gone home: no match tells the cup, so the host does it here.
    private void CountTourney(Tourney tourney)
    {
        Companion[] here = [.. _members.Where(m => tourney.People.Contains(m.Print)).Select(m => new Companion(m.Print, m.Name, Table.Chairs[m.Chair].Country, Table.Chairs[m.Chair].Colour))];
        ulong best = tourney.People[tourney.Champion], seed = tourney.People.Aggregate((ulong)(Evening?.Games.Length ?? 0) + 1, (all, key) => unchecked(all * 1_000_003 + key));
        if (Evening == null || here.All(c => c.Key != best)) return;
        int seconds = tourney.Duels.Sum(d => d.Seconds is var s && s < 100_000 ? s : 0);
        Evening = Evening.With(new Played(Way.Tournament, NewCoast.OwnCoast.Card(Table.Frame.Map), seed, seconds, [.. here.Select(c => c.Key)], [best]), here, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    // The two who play next sit at the table. After a change of the host they may still be on their way.
    private bool HasBoth => Table.Running == null || _members.Count(m => Table.Running.SideOf(m.Print) >= 0) == 2;

    private MatchSetup Deal(ulong seed, out int[] players) =>
        Table.Running == null ? (Table with { Tourney = Tourney = null }).Deal(seed, out players) : Table.DealTourney(seed, chair => _members.Find(m => m.Chair == chair) is { } member ? Table.Running.SideOf(member.Print) : -1, out players);
}
