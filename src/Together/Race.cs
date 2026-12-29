using TidebreakWars.Rules;

namespace TidebreakWars.Together;

/// <summary>What somebody does while a race runs. Sits: he is at the table.</summary>
public enum RacerState : byte { Sits, Loads, Plays }

/// <summary>One person in a race, with the best of his tries.</summary>
/// <param name="Key">See <see cref="Passport.Print"/>.</param>
/// <param name="Stars">How many, 0 to 3.</param>
/// <param name="Seconds">How long that try took, on the clock of its battle.</param>
/// <param name="Here">He is still at this table.</param>
public sealed record Racer(ulong Key, string Name, string Country, int Colour, RacerState State = RacerState.Loads, int Stars = 0, int Seconds = 0, bool Here = true)
{
    /// <summary>More stars are better, then the shorter time.</summary>
    public bool IsBehind(int stars, int seconds) => stars > Stars || stars == Stars && stars > 0 && seconds < Seconds;
}

/// <summary>A sharp battle that everybody at the table plays at the same time, each on his own computer. docs/evening.md</summary>
/// <param name="Battle">The id of the sharp battle.</param>
/// <param name="List">Everybody who was ever in it.</param>
/// <param name="Left">Milliseconds until its end, when it was told.</param>
/// <param name="Runs">The clock runs: everybody has loaded.</param>
public sealed record Race(string Battle, ulong Seed, Racer[] List, int Left, bool Runs = false, bool Over = false)
{
    public const int Lasts = 8 * 60_000, Most = 16;
    public MissionPlan Plan => MissionPlan.Find(Battle)!;

    /// <summary>The best one first.</summary>
    public IEnumerable<Racer> Ranked => List.OrderByDescending(r => r.Stars).ThenBy(r => r.Stars > 0 ? r.Seconds : 0);

    /// <summary>Who is first of those who are still there. Equal ones have both won, and nobody has without a star.</summary>
    public Racer[] Winners
    {
        get
        {
            Racer? best = Ranked.FirstOrDefault(r => r.Here);
            return best is null or { Stars: 0 } ? [] : [.. List.Where(r => r.Here && r.Stars == best.Stars && r.Seconds == best.Seconds)];
        }
    }
}

public sealed partial record Table
{
    /// <summary>The id of the sharp battle that everybody here plays for himself at the same time, or null in every other match.</summary>
    public string? Race { get; init; }

    private string? MissingInRace => Chairs.Count(c => c.Kind == ChairKind.Person) < 2 ? "enemy" : Chairs.Any(c => c is { Kind: ChairKind.Person, Ready: false }) ? "ready" : null;
}

// Nobody waits for anybody in a race, and no turns are given out: all stay at the table, the referee keeps the clock and the list.
internal sealed partial class Referee
{
    private const int LoadsAtMost = 30_000, Grace = 1000, TellsAfter = 100, TellsEvery = 1000;

    private sealed partial class Member { public (Pipe? Pipe, int Version) Race; }

    private Race? _race;
    private int _raceVersion;
    private long _raceBegan, _raceEnds = -1, _raceGathers = -1, _raceTold = -100_000;

    private bool RaceRuns => _race is { Over: false };

    /// <summary>The host chooses a sharp battle for all. Any other frame ends it.</summary>
    public void SetRace(string battle)
    {
        if (Setup != null || RaceRuns || Table.Story != null || Table.War != null || Table.Waves != null || Table.Race == battle || MissionPlan.Sharp.All(b => b.Id != battle)) return;
        Tourney = null;
        Table = Table with { Race = battle, Tourney = null, Chairs = [.. Table.Chairs.Select((c, n) => c with { Ready = c.Kind == ChairKind.Person && (n == 0 || StaysReady(n)) })] };
        TellTable();
    }

    private bool StartRace(ulong seed, long now)
    {
        if (RaceRuns) return false;
        _race = new Race(Table.Race!, seed, [.. _members.OrderBy(m => m.Chair).Select(m => Dress(new Racer(m.Print, "", Together.Table.Any, -1), m))], Race.Lasts);
        (_raceBegan, _raceEnds, _raceGathers, _peersChanged) = (now, -1, -1, true);
        _raceVersion++;
        return true;
    }

    /// <summary>The old host has gone in the race or after it, and it goes on here.</summary>
    /// <param name="ends">When, on the clock of this computer.</param>
    public void TakeRace(Race? race, long ends, long now)
    {
        if (race == null) return;
        (_race, _raceBegan, _raceEnds, _raceGathers) = (race, now, race.Runs ? ends : -1, race.Over ? -1 : now + _settings.Gather);
        _raceVersion++;
    }

    private Racer Dress(Racer racer, Member member) => Table.Chairs[member.Chair] is var chair ? racer with { Name = member.Name, Country = chair.Country, Colour = chair.Colour, Here = true } : racer;

    private void TakeTry(Member member, ref Unpacking from)
    {
        (ulong seed, RacerState state, int stars, int seconds) = Post.ReadTry(ref from);
        if (_race is not { Over: false } race || race.Seed != seed || Array.FindIndex(race.List, r => r.Key == member.Print) is not (>= 0 and var at)) return;
        Racer old = race.List[at], racer = old with { State = state };
        if (old.IsBehind(stars, seconds)) racer = racer with { Stars = stars, Seconds = seconds };
        if (racer == old) return;
        race.List[at] = racer;
        _raceVersion++;
    }

    private void LookRace(long now)
    {
        if (_race is not { } race) return;
        if (!race.Over)
        {
            List<Racer> list = [.. race.List.Select(r => _members.Find(m => m.Print == r.Key) is { } member ? Dress(r, member) : r with { Here = false })];
            foreach (Member late in _members) if (list.Count < Race.Most && list.All(r => r.Key != late.Print)) list.Add(Dress(new Racer(late.Print, "", Together.Table.Any, -1, RacerState.Sits), late));
            // The clock waits until everybody stands in his battle, but not for ever.
            bool runs = race.Runs || now - _raceBegan > LoadsAtMost || now > _raceGathers && !list.Any(r => r is { Here: true, State: RacerState.Loads });
            if (runs && !race.Runs) _raceEnds = now + Race.Lasts;
            // It ends with the clock, or when nobody plays any more. A last try gets a moment to arrive, and a new host waits for the others.
            bool over = runs && now > _raceGathers && (now > _raceEnds + Grace || !list.Any(r => r.Here && r.State != RacerState.Sits));
            if (runs != race.Runs || over || !list.SequenceEqual(race.List)) _raceVersion++;
            _race = race = race with { List = [.. list], Runs = runs, Over = over };
            if (over) CountRace(race, now);
        }
        TellRace(race, now);
    }

    private void CountRace(Race race, long now)
    {
        Racer[] here = [.. race.List.Where(r => r.Here).Take(World.MostPlayers)], won = race.Winners;
        if (Evening != null && won.Length > 0)
            Evening = Evening.With(new Played(Way.Sharp, race.Plan.Map, race.Seed, (int)((now - _raceBegan) / 1000), [.. here.Select(r => r.Key)], [.. won.Select(r => r.Key)]),
                here.Select(r => new Companion(r.Key, r.Name, r.Country, r.Colour)), DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        Rest();
        TellTable();
    }

    private void TellRace(Race race, long now)
    {
        if (now - _raceTold < TellsAfter) return;
        bool all = !race.Over && now - _raceTold >= TellsEvery; // so that all clocks stay together
        Parcel? parcel = null;
        foreach (Member member in _members)
        {
            if (!all && member.Race == (member.Pipe, _raceVersion)) continue;
            member.Pipe?.Send(parcel ??= Post.Put(race with { Left = race.Runs ? (int)Math.Clamp(_raceEnds - now, 0, Race.Lasts) : Race.Lasts }));
            (member.Race, _raceTold) = ((member.Pipe, _raceVersion), now);
        }
    }
}

public sealed partial class Session
{
    private (ulong Seed, RacerState State, int Stars, int Seconds) _own;
    private long _raceEnds;

    /// <summary>The race that runs, or the last one that was over. Another object whenever something has changed.</summary>
    public Race? Race { get; private set; }

    /// <summary>Milliseconds until the race ends.</summary>
    public int RaceLeft => Race switch { null or { Over: true } => 0, { Runs: false } => Race.Lasts, _ => (int)Math.Clamp(_raceEnds - _clock(), 0, Race.Lasts) };

    /// <summary>This person is in the race and not at the table, or shall be.</summary>
    public bool Races => Stage == Stage.Table && Race is { Over: false } race && _own.Seed == race.Seed && _own.State != RacerState.Sits && RaceLeft > 0;

    /// <summary>The host chooses the sharp battle for all.</summary>
    public void SetRace(string battle) { lock (_door) if (Stage == Stage.Table) _referee?.SetRace(battle); }

    /// <summary>This person goes into the race, stands in his battle, or is back at the table.</summary>
    public void BeInRace(RacerState state)
    {
        lock (_door)
        {
            if (Race is not { Over: false } race || _own.Seed != race.Seed || _own.State == state) return;
            _own.State = state;
            SendTry();
        }
    }

    /// <summary>A battle of the race is won.</summary>
    /// <returns>Whether it is better than those before.</returns>
    public bool Try(int stars, int seconds)
    {
        lock (_door)
        {
            if (Race is not { Over: false } race || _own.Seed != race.Seed || stars is < 1 or > 3 || RaceLeft <= 0) return false;
            seconds = Math.Clamp(seconds, 1, Post.MostSeconds);
            if (stars < _own.Stars || stars == _own.Stars && seconds >= _own.Seconds) return false;
            (_own.Stars, _own.Seconds) = (stars, seconds);
            SendTry();
            return true;
        }
    }

    private void SendTry() => _up?.Send(new Parcel(Word.Try).Long(_own.Seed).Byte((byte)_own.State).Num(_own.Stars).Num(_own.Seconds));

    private void HearRace(ref Unpacking from)
    {
        Race race = Post.ReadRace(ref from);
        long ends = _clock() + race.Left;
        // The letter that was the quickest is the nearest to the truth.
        _raceEnds = Race is { Runs: true } before && before.Seed == race.Seed && Math.Abs(ends - _raceEnds) < 1500 ? Math.Min(ends, _raceEnds) : ends;
        bool same = Race is { } old && old with { Left = 0, List = race.List } == race with { Left = 0 } && old.List.SequenceEqual(race.List);
        if (!same) Race = race;
        Racer? me = race.List.FirstOrDefault(r => r.Key == _me.Print);
        // Who has started his program anew sits at the table first, whatever the others think.
        if (_own.Seed != race.Seed) _own = (race.Seed, me?.State == RacerState.Loads ? RacerState.Loads : RacerState.Sits, me?.Stars ?? 0, me?.Seconds ?? 0);
        // What did not arrive, or was only known to the old host, is said again.
        if (!race.Over && me != null && (me.State != _own.State || me.IsBehind(_own.Stars, _own.Seconds))) SendTry();
    }
}

public static partial class Post
{
    internal const int MostSeconds = 36_000;

    private static string SharpOf(string id) => MissionPlan.Sharp.Any(b => b.Id == id) ? id : throw new BadParcelException("There is no such sharp battle");

    /// <summary>Behind every table that is not that of a mission.</summary>
    private static Parcel PutRace(this Parcel to, Table table) => to.Text(table.Race ?? "");

    private static Table ReadRaceOf(ref Unpacking from, Table table) => from.Text(20) is not { Length: > 0 } id ? table
        : table.Waves != null || table.War != null ? throw new BadParcelException("A race has no waves and no war") : table with { Race = SharpOf(id) };

    public static Parcel Put(Race race)
    {
        Parcel to = new Parcel(Word.Race).Text(race.Battle).Long(race.Seed).Num(race.Left).Yes(race.Runs).Yes(race.Over).Num(race.List.Length);
        foreach (Racer one in race.List) to.Long(one.Key).Text(one.Name).Text(one.Country).Num(one.Colour).Byte((byte)one.State).Num(one.Stars).Num(one.Seconds).Yes(one.Here);
        return to;
    }

    public static Race ReadRace(ref Unpacking from)
    {
        string battle = SharpOf(from.Text(20));
        ulong seed = from.Long();
        int left = from.Num(0, Race.Lasts);
        bool runs = from.Yes(), over = from.Yes();
        var list = new Racer[from.Num(0, Race.Most)];
        for (int n = 0; n < list.Length; n++) list[n] = new Racer(from.Long(), from.Text(MostName), CountryOf(from.Text(20)), from.Num(-1, Table.Colours - 1), from.One<RacerState>(), from.Num(0, 3), from.Num(0, MostSeconds), from.Yes());
        return new Race(battle, seed, list, left, runs, over);
    }

    public static (ulong Seed, RacerState State, int Stars, int Seconds) ReadTry(ref Unpacking from)
    {
        var said = (Seed: from.Long(), from.One<RacerState>(), Stars: from.Num(0, 3), Seconds: from.Num(0, MostSeconds));
        return said.Stars > 0 == said.Seconds > 0 ? said : throw new BadParcelException("A star without a time");
    }
}
