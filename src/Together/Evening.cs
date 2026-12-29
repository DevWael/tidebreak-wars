using System.Text.Json;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Together;

/// <summary>What was played in a match of an evening.</summary>
public enum Way : byte { Versus, Computers, Survival, Mission, Harbour, Vents, Tournament, Sharp, Isle }

/// <summary>A person of an evening.</summary>
/// <param name="Key">Not the key itself, but what follows from it: see <see cref="Passport.Print"/>.</param>
public sealed record Companion(ulong Key, string Name, string Country = Table.Any, int Colour = -1);

/// <summary>The greatest moment of a match: when, what (a number that the game knows), and where in mm.</summary>
/// <param name="By">Who gained by it, or 0.</param>
public sealed record Peak(int Tick, int Kind, int X, int Y, long Worth, ulong By = 0);

/// <summary>One match of an evening. It gives a cup to each person who won it.</summary>
/// <param name="Map">Its title, or its short one when somebody has drawn it himself.</param>
/// <param name="There">Who was there at its end.</param>
public sealed record Played(Way Way, string Map, ulong Seed, int Seconds, ulong[] There, ulong[] Won, Peak? Peak = null);

/// <summary>
/// What friends have played tonight, and who won it. Every computer has the whole of it and counts each match by itself; what
/// the host has counts. Nothing of it changes: a new match makes a new evening out of the old one. docs/evening.md
/// </summary>
/// <param name="Id">Drawn by chance.</param>
/// <param name="Last">When its last match ended, in seconds since 1970.</param>
public sealed record Evening(ulong Id, long Last, Companion[] Friends, Played[] Games)
{
    public const int MostFriends = 32, MostGames = 200;
    /// <summary>So many seconds without a match, and it is another evening.</summary>
    public const long Ends = 5 * 3600;

    public static Evening New(long now) => new(BitConverter.ToUInt64(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8)), now, [], []);

    public bool IsEmpty => Games.Length == 0;
    public int CupsOf(ulong key) => Games.Count(g => g.Won.Contains(key));
    public Companion? Find(ulong key) => Friends.FirstOrDefault(f => f.Key == key);

    /// <summary>Who has the most cups. Two with the same number have both won. Nobody has when all matches were lost together.</summary>
    public ulong[] Winners
    {
        get
        {
            int most = Friends.Select(f => CupsOf(f.Key)).DefaultIfEmpty().Max();
            return most == 0 ? [] : [.. Friends.Where(f => CupsOf(f.Key) == most).Select(f => f.Key)];
        }
    }

    /// <summary>The match with the greatest moment, or null when none is known.</summary>
    public Played? Greatest => Games.Where(g => g.Peak != null).MaxBy(g => g.Peak!.Worth);

    /// <summary>One more match. The same one counts once.</summary>
    /// <param name="there">Everybody who was there at its end, as he was in it.</param>
    public Evening With(Played game, IEnumerable<Companion> there, long now)
    {
        if (Games.Length >= MostGames || Games.Any(g => g.Seed == game.Seed && g.Way == game.Way)) return this;
        List<Companion> friends = [.. Friends];
        foreach (Companion one in there)
            if (friends.FindIndex(f => f.Key == one.Key) is >= 0 and var at) friends[at] = one;
            else if (friends.Count < MostFriends) friends.Add(one);
        return this with { Last = Math.Max(Last, now), Friends = [.. friends], Games = [.. Games, game] };
    }

    /// <summary>The greatest moment of a match is known a little later than its end.</summary>
    public Evening WithPeak(ulong seed, Peak peak) => this with { Games = [.. Games.Select(g => g.Seed == seed && g.Peak == null ? g with { Peak = peak } : g)] };

    /// <summary>What that one knows of the moments and I do not.</summary>
    internal Evening WithPeaksOf(Evening? other) => other == null || other.Id != Id ? this : other.Games.Where(g => g.Peak != null).Aggregate(this, (all, g) => all.WithPeak(g.Seed, g.Peak!));

    /// <summary>The match as it stands in an evening, or null when it gives no cups: it is not over, or it is a round of the war.</summary>
    public static (Played Game, Companion[] There)? Of(Match match, IEnumerable<Person> persons)
    {
        MatchSetup setup = match.Setup;
        if (match.Winner < 0 || setup.War != 0) return null;
        // Who has left did not lose, and who is led by a computer did not win.
        Person[] here = [.. persons.Where(p => p.Presence != Presence.Led && p.Player < setup.Players.Length)];
        if (here.Length == 0) return null;
        bool Won(Person p) => match.Survival is { } waves ? waves.Won : setup.Players[p.Player].Side == match.Winner;
        Way way = setup.Mission != null ? Way.Mission : setup.Survival ? Way.Survival : setup.Isle ? Way.Isle : setup.Harbour ? Way.Harbour : setup.Mode == MatchMode.Vents ? Way.Vents
            : here.Select(p => setup.Players[p.Player].Side).Distinct().Count() > 1 ? Way.Versus : Way.Computers;
        return (new Played(way, NewCoast.OwnCoast.Card(setup.Map), setup.Seed, match.World.Tick / Tide.TicksPerSecond, [.. here.Select(p => p.Key)], [.. here.Where(Won).Select(p => p.Key)]),
            [.. here.Select(p => new Companion(p.Key, p.Name, setup.Players[p.Player].Country ?? Table.Any, setup.Players[p.Player].Colour ?? -1))]);
    }

    // ---- As a file ----

    private static readonly JsonSerializerOptions Form = new() { WriteIndented = true };
    public string Write() => JsonSerializer.Serialize(this, Form);

    /// <summary>Null when it makes no sense.</summary>
    public static Evening? Read(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<Evening>(text, Form) is { Friends: { Length: <= MostFriends } friends, Games: { Length: <= MostGames } games } evening && friends.All(f => f is { Name: not null, Country: not null })
                && games.All(g => g is { Map: not null, There: not null, Won: not null } && Enum.IsDefined(g.Way)) ? evening : null;
        }
        catch (JsonException) { return null; }
    }
}

public static partial class Post
{
    public static Parcel Put(Evening evening)
    {
        Parcel to = new Parcel(Word.Evening).Long(evening.Id).Long((ulong)evening.Last).Num(evening.Friends.Length);
        foreach (Companion one in evening.Friends) to.Long(one.Key).Text(one.Name).Text(one.Country).Num(one.Colour);
        to.Num(evening.Games.Length);
        foreach (Played game in evening.Games)
        {
            to.Byte((byte)game.Way).Text(game.Map).Long(game.Seed).Num(game.Seconds).Num(game.There.Length);
            foreach (ulong key in game.There) to.Long(key).Yes(game.Won.Contains(key));
            to.Yes(game.Peak != null);
            if (game.Peak is { } peak) to.Num(peak.Tick).Num(peak.Kind).Num(peak.X).Num(peak.Y).Long((ulong)peak.Worth).Long(peak.By);
        }
        return to;
    }

    public static Evening ReadEvening(ref Unpacking from)
    {
        (ulong id, long last) = (from.Long(), (long)from.Long());
        var friends = new Companion[from.Num(0, Evening.MostFriends)];
        for (int n = 0; n < friends.Length; n++) friends[n] = new Companion(from.Long(), from.Text(MostName), CountryOf(from.Text(20)), from.Num(-1, Table.Colours - 1));
        var games = new Played[from.Num(0, Evening.MostGames)];
        for (int n = 0; n < games.Length; n++)
        {
            Way kind = from.One<Way>();
            string map = from.Text(60);
            ulong seed = from.Long();
            int seconds = from.Num(0);
            List<ulong> there = [], won = [];
            for (int one = from.Num(0, World.MostPlayers); one > 0; one--) { there.Add(from.Long()); if (from.Yes()) won.Add(there[^1]); }
            games[n] = new Played(kind, map, seed, seconds, [.. there], [.. won], from.Yes() ? new Peak(from.Num(0), from.Num(0, 255), from.Num(), from.Num(), (long)from.Long(), from.Long()) : null);
        }
        return new Evening(id, last, friends, games);
    }
}
