using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>One match of a tournament.</summary>
/// <param name="A">The number of a person in <see cref="Tourney.People"/>, or -1 while nobody knows who comes here.</param>
/// <param name="Won">The number of who won, or -1.</param>
/// <param name="FromA">The match whose winner comes here as A, or -1.</param>
/// <param name="Seconds">How long it took.</param>
public sealed record Duel(int A, int B, int Won = -1, int FromA = -1, int FromB = -1, int Seconds = 0)
{
    public bool IsOpen => Won < 0;
    public bool CanBegin => IsOpen && A >= 0 && B >= 0;
}

/// <summary>
/// A tournament of an evening: three play everybody against everybody, four to eight play knock-out. Always one match after the
/// other, and who waits watches. Nothing of it changes: each result makes a new one. docs/evening.md
/// </summary>
/// <param name="People">By their keys, in the order in which they were drawn.</param>
public sealed record Tourney(ulong[] People, Duel[] Duels)
{
    public const int Least = 3, Most = World.MostPlayers;

    /// <summary>Lays the matches out.</summary>
    /// <param name="people">Whoever has fewer cups tonight comes first: he plays earlier. Those behind have a free first round when there are any.</param>
    public static Tourney Of(IReadOnlyList<ulong> people)
    {
        if (people.Count is < Least or > Most) throw new ArgumentException("So many cannot play a tournament");
        if (people.Count == 3) return new([.. people], [new(0, 1), new(1, 2), new(2, 0)]);
        int size = 4;
        while (size < people.Count) size *= 2;
        // The first ones fill the matches of the first round, all others wait in the second one.
        int early = people.Count - size / 2;                 // so many matches in the first round
        var duels = new List<Duel>();
        for (int n = 0; n < early; n++) duels.Add(new(2 * n, 2 * n + 1));
        // The second round: first everybody with a free round, each against the winner of an early match as far as these go.
        List<(int Person, int From)> waits = [];
        List<int> free = [.. Enumerable.Range(2 * early, people.Count - 2 * early)], won = [.. Enumerable.Range(0, early)];
        while (free.Count > 0 || won.Count > 0)
        {
            if (won.Count > 0) { waits.Add((-1, won[0])); won.RemoveAt(0); }
            if (free.Count > 0) { waits.Add((free[0], -1)); free.RemoveAt(0); }
        }
        while (waits.Count > 1)
        {
            List<(int, int)> next = [];
            for (int n = 0; n < waits.Count; n += 2)
            {
                duels.Add(new(waits[n].Person, waits[n + 1].Person, FromA: waits[n].From, FromB: waits[n + 1].From));
                next.Add((-1, duels.Count - 1));
            }
            waits = next;
        }
        return new([.. people], [.. duels]);
    }

    public bool IsRound => People.Length == 3;
    /// <summary>The number of the match that comes next, or -1 when it is over.</summary>
    public int Next => Champion >= 0 ? -1 : Array.FindIndex(Duels, d => d.CanBegin);

    /// <summary>The number of who has won it all, or -1.</summary>
    public int Champion
    {
        get
        {
            if (!IsRound) return Duels[^1].Won;
            if (Duels.Any(d => d.IsOpen)) return -1;
            // When all three have won once, the quickest win counts.
            return Enumerable.Range(0, 3).OrderByDescending(p => Duels.Count(d => d.Won == p)).ThenBy(p => Duels.Where(d => d.Won == p).Select(d => d.Seconds).DefaultIfEmpty(int.MaxValue).Min()).First();
        }
    }

    public Tourney With(int duel, int won, int seconds = 0)
    {
        if ((uint)duel >= (uint)Duels.Length || !Duels[duel].CanBegin || won != Duels[duel].A && won != Duels[duel].B) return this;
        return this with { Duels = [.. Duels.Select((d, n) => n == duel ? d with { Won = won, Seconds = seconds } : d with { A = d.FromA == duel ? won : d.A, B = d.FromB == duel ? won : d.B })] };
    }

    /// <summary>Whoever has gone home loses what he has not played.</summary>
    /// <param name="here">Whether a person is still there.</param>
    public Tourney Without(Func<ulong, bool> here)
    {
        Tourney tourney = this;
        for (int next; (next = tourney.Next) >= 0;)
        {
            Duel duel = tourney.Duels[next];
            bool a = here(People[duel.A]), b = here(People[duel.B]);
            if (a && b) break;
            tourney = tourney.With(next, a || !b ? duel.A : duel.B, int.MaxValue / 2); // when both are gone it does not matter
        }
        return tourney;
    }

    /// <summary>The chair of a person in the match that comes next: 0 or 1, or -1 when he waits.</summary>
    public int SideOf(ulong key) => Next is >= 0 and var next ? People[Duels[next].A] == key ? 0 : People[Duels[next].B] == key ? 1 : -1 : -1;
}

public static partial class Post
{
    public static Parcel Put(this Parcel to, Tourney tourney)
    {
        to.Num(tourney.People.Length);
        foreach (ulong key in tourney.People) to.Long(key);
        foreach (Duel duel in tourney.Duels) to.Num(duel.Won).Num(duel.Seconds);
        return to;
    }

    /// <summary>Only the people and the results travel: everything else follows from them.</summary>
    public static Tourney ReadTourney(ref Unpacking from)
    {
        var people = new ulong[from.Num(Tourney.Least, Tourney.Most)];
        for (int n = 0; n < people.Length; n++) people[n] = from.Long();
        if (people.Distinct().Count() < people.Length) throw new BadParcelException("Somebody plays twice");
        Tourney tourney = Tourney.Of(people);
        for (int n = 0; n < tourney.Duels.Length; n++)
        {
            int won = from.Num(-1, people.Length - 1), seconds = from.Num(0);
            if (won < 0) continue;
            Tourney next = tourney.With(n, won, seconds);
            tourney = !ReferenceEquals(next, tourney) ? next : throw new BadParcelException("Such a result does not exist");
        }
        return tourney;
    }
}
