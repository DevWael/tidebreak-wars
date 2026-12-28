using TidebreakWars.Rules;

namespace TidebreakWars.Together;

// The tournament of an evening: who plays next, and who only watches. docs/evening.md
internal sealed partial class Referee
{
    /// <summary>The tournament of this table, also while a match of it is played.</summary>
    public Course? Course { get; private set; }

    /// <summary>The host begins a tournament, or ends it.</summary>
    public void SetCourse(bool on)
    {
        if (Setup != null) return;
        if (!on) { if (Course != null) { Course = null; TellTable(); } return; }
        if (Course is { Champion: < 0 }) return;
        if (_members.Count is < Course.Least or > Course.Most || !Table.MayHaveCourse(Table.Frame)) return;
        // Whoever has the fewest cups tonight plays first. Among equals chance decides.
        ulong[] people = [.. _members.Select(m => m.Print)];
        _dice.Shuffle(people);
        Course = Course.Of([.. people.OrderBy(k => Evening?.CupsOf(k) ?? 0)]);
        for (int n = 0; n < Table.Chairs.Length; n++) if (Table.Chairs[n].Kind != ChairKind.Person) Table.Chairs[n] = new Chair(ChairKind.Closed, n);
        TellTable();
    }

    /// <summary>A match of it is over. The host tells it, and a new host brings what he has counted himself.</summary>
    public void SetCourse(Course? course) => Course = course;

    // The table always says which match comes next, and whoever has gone home has lost.
    private void FollowCourse()
    {
        if (Course != null && !Table.MayHaveCourse(Table.Frame)) Course = null;
        if (Course is { Champion: < 0 }) Course = Course.Without(k => _members.Any(m => m.Print == k) || _places.ContainsKey(k));
        if (!ReferenceEquals(Table.Course, Course)) Table = Table with { Course = Course };
    }

    // The two who play next sit at the table. After a change of the host they may still be on their way.
    private bool HasBoth => Table.Course == null || _members.Count(m => Table.Course.SideOf(m.Print) >= 0) == 2;

    private MatchSetup Deal(ulong seed, out int[] players) =>
        Table.Course == null ? Table.Deal(seed, out players) : Table.DealCourse(seed, chair => _members.Find(m => m.Chair == chair) is { } member ? Table.Course.SideOf(member.Print) : -1, out players);
}
