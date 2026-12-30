using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A place for a computer in a match of several players.</summary>
/// <param name="Level">How well it plays, or null when the place is closed.</param>
/// <param name="Country">Its id, or <see cref="MatchChoice.Any"/>.</param>
/// <param name="Team">From 0 on. The player is always in team 0.</param>
/// <param name="Start">The start place on the map from 0 on, or null for chance.</param>
/// <param name="Colour">One of the colours of <see cref="Sides"/>, or null for chance.</param>
public sealed record Seat(BotLevel? Level, string Country, int Team, int? Start = null, int? Colour = null);

// Up to seven computers beside the player: who plays, for which country and in which team. docs/teams.md, "The choice before the match".
public static partial class MatchChoice
{
    /// <summary>On a map with one start place for each side, allies build their bases beside each other. There is room for this many.</summary>
    public const int Shared = 2;

    /// <summary>The match has more than the player and one computer against him.</summary>
    public static bool Many => _several && Lone == null && !Survival && !Isle;
    /// <summary>A computer plays on the side of the player, so he has somebody to plan with.</summary>
    public static bool HasAlly => Survival ? Friend != null : Many && Bases && Seats.Any(s => s is { Level: not null, Team: 0 });
    private static bool _several; // what is in _seats counts, and not only _enemy and _level

    /// <summary>The one computer that is left when all others are closed or have no place on this map. Then it is a match of two like any other.</summary>
    private static Seat? Lone => _several && Seats.Where(s => s.Level != null).ToArray() is [var one] ? one : null;

    // What was chosen last, also for places that the map of the moment does not have.
    private static readonly Seat[] _seats = [.. Enumerable.Range(1, World.MostPlayers - 1).Select(n => new Seat(null, Any, n))];

    /// <summary>The map of the moment. A coast that is not drawn yet has its start places already, and nothing else.</summary>
    public static MapPlan Plan => PlanOf(Map);
    /// <summary>How many players the map has room for, the player included.</summary>
    public static int Room => RoomOn(Plan);
    public static int RoomOn(MapPlan plan) => plan.Starts.Length == 2 ? 2 * Shared : plan.Starts.Length;
    /// <summary>How many teams there can be.</summary>
    public static int Teams => Plan.Starts.Length;

    /// <summary>The computers as this map can have them: no more than it has room for, on a map with two sides in one of two teams, and always one against the player.</summary>
    public static Seat[] Seats
    {
        get
        {
            Seat[] seats = _several ? _seats[..(Room - 1)] : [_seats[0] with { Level = _level, Country = _enemy, Team = 1 }, .. _seats[1..(Room - 1)].Select(s => s with { Level = null })];
            for (int n = 0; n < seats.Length; n++) if (seats[n].Team >= Teams) seats[n] = seats[n] with { Team = Teams == 2 ? 1 : n + 1 };
            for (int n = 0; n < seats.Length; n++) seats[n] = seats[n] with { Country = Other(seats[n].Country) };
            Fit(seats, -1);
            if (!HasEnemy(seats)) seats[^1] = seats[^1] with { Level = seats[^1].Level ?? _level, Team = 1 };
            Settle(seats);
            return seats;
        }
    }

    /// <summary>On a map with two sides: who does not fit beside the others any more goes to the other side.</summary>
    /// <param name="first">The place that keeps its team whatever the others have, or -1.</param>
    private static void Fit(Seat[] seats, int first)
    {
        if (Teams > 2) return;
        int own = 1, other = 0;
        foreach (int n in Enumerable.Range(0, seats.Length).OrderBy(n => n == first ? 0 : 1))
        {
            if (seats[n].Level == null) continue;
            int team = seats[n].Team == 0 ? own < Shared ? 0 : 1 : other < Shared ? 1 : 0;
            if (team == 0) own++; else other++;
            seats[n] = seats[n] with { Team = team };
        }
    }

    /// <summary>The match in a few words: "You against all 7", "2 against 2".</summary>
    public static string Line
    {
        get
        {
            Seat[] seats = [.. Seats.Where(s => s.Level != null)];
            int[] others = [.. seats.Where(s => s.Team != 0).GroupBy(s => s.Team).Select(t => t.Count())];
            int own = 1 + seats.Count(s => s.Team == 0);
            return others.Length > 1 && own == 1 && others.All(n => n == 1) ? P(others.Length + 1, $"All against all, {others.Length + 1} teams", $"All against all, {others.Length + 1} teams")
                : others.Length == 1 && own == 1 && others[0] > 1 ? P(others[0], $"You against all {others[0]}", $"You against all {others[0]}")
                : others.Aggregate($"{own}", (some, team) => T($"{some} against {team}"));
        }
    }

    private static bool HasEnemy(Seat[] seats) => seats.Any(s => s.Level != null && s.Team != 0);

    /// <summary>Changes one place.</summary>
    /// <returns>What the player should know: that nobody would be left to fight against, and so nothing has changed, or that a computer had to change sides. Or nothing.</returns>
    public static string SetSeat(int seat, Seat to)
    {
        Seat[] seats = Seats;
        bool opens = seats[seat].Level == null;
        seats[seat] = to;
        if (!HasEnemy(seats)) return T("Somebody has to play against you");
        Seat[] wanted = [.. seats];
        Fit(seats, opens ? -1 : seat); // a new one takes the room that is left, and who is sent to a team gets there
        Take(seats);
        int moved = Array.FindIndex([.. seats.Select((s, n) => s.Team != wanted[n].Team)], changed => changed);
        return moved < 0 ? "" : seats[moved].Team == 0 ? T($"Computer {moved + 1} plays for you now: there is room for two on each side") : T($"Computer {moved + 1} plays against you now: there is room for two on each side");
    }

    /// <summary>One level better or worse, as far as there is one.</summary>
    public static BotLevel Beside(BotLevel level, int by) => (BotLevel)Math.Clamp((int)level + by, (int)BotLevel.Easy, (int)BotLevel.Admiral);

    /// <summary>For the next match: every enemy one level better after a win, or worse after a defeat. Friends stay as they are.</summary>
    public static void Raise(int by)
    {
        Seat[] seats = Seats;
        for (int n = 0; n < seats.Length; n++) if (seats[n].Level is { } level && seats[n].Team != 0) seats[n] = seats[n] with { Level = Beside(level, by) };
        Take(seats);
    }

    /// <summary>The usual matches with one press. The computers keep their countries.</summary>
    /// <param name="teams">The team of each computer, one after the other. The places behind them are closed.</param>
    public static void Arrange(params int[] teams)
    {
        Seat[] seats = Seats;
        for (int n = 0; n < seats.Length; n++) seats[n] = n < teams.Length ? seats[n] with { Level = seats[n].Level ?? _level, Team = teams[n] } : seats[n] with { Level = null };
        for (int n = seats.Length; n < _seats.Length; n++) _seats[n] = _seats[n] with { Level = null, Start = null, Colour = null }; // also those that this map does not have
        Take(seats);
    }

    private static void Take(Seat[] seats)
    {
        // A place or colour that this map or somebody else hides is not forgotten by a change of something else.
        Seat[] shown = Seats;
        for (int n = 0; n < seats.Length; n++)
        {
            Seat raw = _seats[n];
            bool plays = seats[n].Level != null;
            _seats[n] = seats[n] with
            {
                Start = !plays ? null : seats[n].Start ?? (shown[n].Start == null ? raw.Start : null),
                Colour = !plays ? null : seats[n].Colour ?? (shown[n].Colour == null ? raw.Colour : null),
            };
        }
        _several = seats[0] is not { Level: not null, Team: not 0 } || seats.Count(s => s.Level != null) > 1;
        if (!_several) (_level, _enemy) = (seats[0].Level!.Value, seats[0].Country);
        SuitCoast();
        Save();
    }

    /// <summary>The set-up of a match of several players. Sides are numbered in the order in which they appear, the player's own first.</summary>
    private static MatchSetup Together(ulong seed)
    {
        Seat[] seats = [.. Seats.Where(s => s.Level != null)];
        int[] sides = [0, .. seats.Select(s => s.Team).Where(t => t != 0).Distinct()];
        // Who is left to chance gets a country that nobody else has: an enemy one of the other union first, an ally one of the own.
        Union own = Rules.Country.Find(Country)!.Union;
        ulong dice = seed * 0x9E3779B97F4A7C15UL + 25;
        List<Rules.Country> free = [.. Rules.Country.All.Where(c => c.Id != Country && seats.All(s => s.Country != c.Id)).OrderBy(c => (dice ^ c.Id.Aggregate(7UL, (sum, letter) => sum * 31 + letter)) * 0xD6E8FEB86659FD93UL).ThenBy(c => c.Id, StringComparer.Ordinal)];
        string Drawn(Seat seat)
        {
            if (seat.Country != Any) return seat.Country;
            Rules.Country one = free.FirstOrDefault(c => c.Union == own == (seat.Team == 0)) ?? free[0];
            free.Remove(one);
            return one.Id;
        }
        PlayerSetup[] players = [new(0, Country: Country), .. seats.Select(s => new PlayerSetup((byte)Array.IndexOf(sides, s.Team), s.Level, Country: Drawn(s)))];
        return new MatchSetup(seed, players, Mode: Bases ? MatchMode.Bases : MatchMode.Vents);
    }

    // One word for each place, like "Hard:france:2" or "Closed:any:3". Start place and colour stand behind it when somebody chose one of them: "Hard:france:2:4:-".
    private static string WriteSeats() => string.Join(",", _seats.Select(s => $"{s.Level?.ToString() ?? "Closed"}:{s.Country}:{s.Team}{(s.Start == null && s.Colour == null ? "" : $":{s.Start?.ToString() ?? "-"}:{s.Colour?.ToString() ?? "-"}")}")); // no text

    private static void ReadSeats(string text)
    {
        string[] words = text.Split(',');
        for (int n = 0; n < Math.Min(words.Length, _seats.Length); n++)
        {
            if (words[n].Split(':') is not [var level, var country, var team, .. var wishes] || !int.TryParse(team, out int number) || (uint)number >= World.MostPlayers) continue;
            _seats[n] = new(Enum.TryParse(level, out BotLevel saved) && Enum.IsDefined(saved) ? saved : null, Rules.Country.Find(country)?.Id ?? Any, number, Wish(0, World.MostPlayers), Wish(1, Sides.Colours));

            int? Wish(int which, int most) => wishes.Length == 2 && int.TryParse(wishes[which], out int wish) && (uint)wish < most ? wish : null;
        }
    }
}
