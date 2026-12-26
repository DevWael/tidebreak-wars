using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>A place for a computer in a match of several players.</summary>
/// <param name="Level">How well it plays, or null when the place is closed.</param>
/// <param name="Country">Its id, or <see cref="MatchChoice.Any"/>.</param>
/// <param name="Team">From 0 on. The player is always in team 0.</param>
public sealed record Seat(BotLevel? Level, string Country, int Team);

// Up to seven computers beside the player: who plays, for which country and in which team. docs/teams.md, "The choice before the match".
public static partial class MatchChoice
{
    /// <summary>On a map with one start place for each side, allies build their bases beside each other. There is room for this many.</summary>
    public const int Shared = 2;

    /// <summary>The match has more than the player and one computer against him.</summary>
    public static bool Many { get; private set; }

    // What was chosen last, also for places that the map of the moment does not have.
    private static readonly Seat[] _seats = [.. Enumerable.Range(1, World.MostPlayers - 1).Select(n => new Seat(null, Any, n))];

    private static MapPlan Plan => MapFile.All.First(m => m.Title == Map);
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
            Seat[] seats = Many ? _seats[..(Room - 1)] : [new(Level, Enemy, 1), .. _seats[1..(Room - 1)].Select(s => s with { Level = null })];
            for (int n = 0; n < seats.Length; n++) if (seats[n].Team >= Teams) seats[n] = seats[n] with { Team = Teams == 2 ? 1 : n + 1 };
            if (Teams == 2)
                // A shore has room for two bases. Who does not fit any more goes to the other one.
                for (int n = 0, own = 1, other = 0; n < seats.Length; n++)
                {
                    if (seats[n].Level == null) continue;
                    int team = seats[n].Team == 0 ? own < Shared ? 0 : 1 : other < Shared ? 1 : 0;
                    if (team == 0) own++; else other++;
                    seats[n] = seats[n] with { Team = team };
                }
            if (!HasEnemy(seats)) seats[^1] = seats[^1] with { Level = seats[^1].Level ?? Level, Team = 1 };
            return seats;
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
            return others.Length > 1 && own == 1 && others.All(n => n == 1) ? $"All against all, {others.Length + 1} teams"
                : others.Length == 1 && own == 1 && others[0] > 1 ? $"You against all {others[0]}"
                : string.Join(" against ", [own, .. others]);
        }
    }

    private static bool HasEnemy(Seat[] seats) => seats.Any(s => s.Level != null && s.Team != 0);

    /// <summary>Changes one place. False when nobody would be left to fight against: then nothing changes.</summary>
    public static bool SetSeat(int seat, Seat to)
    {
        Seat[] seats = Seats;
        seats[seat] = to;
        if (!HasEnemy(seats)) return false;
        Take(seats);
        return true;
    }

    /// <summary>The usual matches with one press. The computers keep their countries.</summary>
    /// <param name="teams">The team of each computer, one after the other. The places behind them are closed.</param>
    public static void Arrange(params int[] teams)
    {
        Seat[] seats = Seats;
        for (int n = 0; n < seats.Length; n++) seats[n] = n < teams.Length ? seats[n] with { Level = seats[n].Level ?? Level, Team = teams[n] } : seats[n] with { Level = null };
        Take(seats);
    }

    private static void Take(Seat[] seats)
    {
        seats.CopyTo(_seats, 0);
        Many = seats[0] is not { Level: not null, Team: not 0 } || seats.Count(s => s.Level != null) > 1;
        (Level, Enemy) = Many ? (Level, Enemy) : (seats[0].Level!.Value, seats[0].Country);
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

    // One word for each place, like "Hard:france:2" or "Closed:any:3".
    private static string WriteSeats() => string.Join(",", _seats.Select(s => $"{s.Level?.ToString() ?? "Closed"}:{s.Country}:{s.Team}"));

    private static void ReadSeats(string text)
    {
        string[] words = text.Split(',');
        for (int n = 0; n < Math.Min(words.Length, _seats.Length); n++)
            if (words[n].Split(':') is [var level, var country, var team] && int.TryParse(team, out int number) && (uint)number < World.MostPlayers)
                _seats[n] = new(Enum.TryParse(level, out BotLevel saved) && Enum.IsDefined(saved) ? saved : null, Rules.Country.Find(country)?.Id ?? Any, number);
    }
}
