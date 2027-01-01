using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// Which start place and which colour everybody has: chosen before the match, or left to chance. docs/teams.md, "Your place and your colour".
public static partial class MatchChoice
{
    /// <summary>Two start places that are not further apart than this, in mm, count as near: a tank needs 83 to 136 seconds from one to the other, and to all others 157 or more.</summary>
    public const int NearReach = 800_000;

    private static int? _start;
    /// <summary>The place that the player chose, from 0 on, or null for chance. A smaller map may not have it.</summary>
    public static int? Start => _start < Plan.Starts.Length && CanPlace ? _start : null;
    /// <summary>One of the colours of <see cref="Sides"/>. The player always has one.</summary>
    public static int Colour { get; private set; }

    /// <summary>On a map with two start places each side has its own, so there is nothing to choose.</summary>
    public static bool CanPlace => !Isle && Plan.Starts.Length > 2;

    // Players are counted as in a match: 0 is the person, and then the computers with their places in Seats.
    public static int? StartOf(int player) => player == 0 ? Start : Seats[player - 1].Start;
    public static int? ColourOf(int player) => player == 0 ? Colour : Seats[player - 1].Colour;
    /// <summary>Who has chosen this start place, or -1.</summary>
    public static int HolderOfStart(int start) => Holder(s => s.Start == start, Start == start);
    /// <summary>Who has chosen this colour, or -1.</summary>
    public static int HolderOfColour(int colour) => Holder(s => s.Colour == colour, Colour == colour);
    private static int Holder(Predicate<Seat> has, bool own) => own ? 0 : Survival || Isle || Array.FindIndex(Seats, s => s.Level != null && has(s)) is var n && n < 0 ? -1 : n + 1;

    /// <summary>How the set-up calls a player: by the country, as in its row, and one that is left to chance by the number. Two of the same country have a number too.</summary>
    public static string NameOf(int player)
    {
        if (player == 0) return T("You");
        if (Nation.Find(Seats[player - 1].Country) is not { } nation) return T($"Computer {player}");
        return Seats.Count(s => s.Level != null && s.Country == nation.Id) > 1 ? $"{Shown(nation.Name)} {player}" : nation.Name; // no text
    }

    /// <summary>Puts a player on a start place, or leaves it to chance. Whoever is there already changes places with him, so two never share one.</summary>
    /// <returns>What the player should know about the other one, or nothing.</returns>
    public static string SetStart(int player, int? start)
    {
        if (!CanPlace || start is { } n && (uint)n >= Plan.Starts.Length || StartOf(player) == start) return "";
        int? before = StartOf(player);
        int holder = start is { } wanted ? HolderOfStart(wanted) : -1;
        Seat[] seats = Seats;
        Put(player, start);
        if (holder >= 0) Put(holder, before);
        if (player > 0 || holder > 0) Take(seats); else Save();
        if (holder < 0) return "";
        if (before is not { } left) return holder == 0 ? T("You go to a place by chance") : T($"{NameOf(holder)} goes to a place by chance");
        return holder == 0 ? T($"You go to place {left + 1}") : T($"{NameOf(holder)} goes to place {left + 1}");

        void Put(int who, int? where) { if (who == 0) _start = where; else seats[who - 1] = seats[who - 1] with { Start = where }; }
    }

    /// <summary>Gives a player a colour, or for a computer chance. Nothing changes when somebody else has it.</summary>
    public static void SetColour(int player, int? colour)
    {
        if (colour is { } wanted ? (uint)wanted >= Sides.Colours || HolderOfColour(wanted) is var holder && holder >= 0 && holder != player : player == 0) return;
        if (player == 0) { Colour = colour!.Value; Save(); return; }
        Seat[] seats = Seats;
        seats[player - 1] = seats[player - 1] with { Colour = colour };
        Take(seats);
    }

    /// <summary>What two have, what the map does not have and what a closed place had goes back to chance. The player comes first, and then the computers in their order.</summary>
    private static void Settle(Seat[] seats)
    {
        var starts = new HashSet<int>();
        var colours = new HashSet<int> { Colour };
        if (Start is { } own) starts.Add(own);
        for (int n = 0; n < seats.Length; n++)
        {
            bool plays = seats[n].Level != null;
            seats[n] = seats[n] with
            {
                Start = plays && CanPlace && seats[n].Start is { } start && start < Plan.Starts.Length && starts.Add(start) ? start : null,
                Colour = plays && seats[n].Colour is { } colour && colours.Add(colour) ? colour : null,
            };
        }
    }

    // ---- For the match ----

    /// <summary>Two start places close to each other: whoever sits on one has the other at his door.</summary>
    public static bool AreNear(MapPlan plan, int one, int other)
    {
        if (NewCoast.Coast.Knows(plan.Title)) return CoastStarts.AreNear(plan.Starts.Length, one, other);
        long x = plan.Starts[one].Land[0] - plan.Starts[other].Land[0], y = plan.Starts[one].Land[1] - plan.Starts[other].Land[1];
        return x * x + y * y <= (long)NearReach * NearReach;
    }

    /// <summary>The computers whose chosen place is near that of the player and who play against him.</summary>
    public static int[] AtTheDoor()
    {
        if (Survival || Isle || Start is not { } own) return [];
        Seat[] seats = Seats;
        return [.. Enumerable.Range(1, seats.Length).Where(p => seats[p - 1] is { Level: not null, Start: { } start, Team: not 0 } && AreNear(Plan, own, start))];
    }

    /// <summary>The chosen places and colours. A colour that is left to chance is one that nobody has.</summary>
    private static MatchSetup Wished(MatchSetup match)
    {
        Seat[] seats = Survival || Isle ? [] : [.. Seats.Where(s => s.Level != null)];
        PlayerSetup[] players = [.. match.Players];
        players[0] = players[0] with { Start = Start ?? players[0].Start, Colour = Colour };
        for (int n = 0; n < seats.Length; n++) players[n + 1] = players[n + 1] with { Start = seats[n].Start, Colour = seats[n].Colour };
        // The waves are red, and blue when the player is red. A friend gets something else.
        if (Survival || Isle) players[^1] = players[^1] with { Colour = Colour == 1 ? 0 : 1 };
        ulong dice = match.Seed * 0x9E3779B97F4A7C15UL + 3208;
        var free = new Queue<int>(Enumerable.Range(0, Sides.Colours).Where(c => players.All(p => p.Colour != c)).OrderBy(c => Sides.IsLikeTheSea(c)).ThenBy(c => Mixed(dice + (ulong)c))); // shallow water is mint: nobody gets that by chance while another one is free
        for (int p = 0; p < players.Length; p++) if (players[p].Colour == null) players[p] = players[p] with { Colour = free.Dequeue() };
        if (players.Select(p => p.Side).Distinct().Count() < players.Length) TellTeamsApart(players, [.. seats.Select(s => s.Colour == null)]);
        return match with { Players = players };
    }

    /// <summary>
    /// Chance may give a friend brown and an enemy yellow, and on the small map they are one. So players without a wish change
    /// their colours with each other, or for one that is free, as long as that sets the teams further apart.
    /// </summary>
    /// <param name="open">Of each computer: whether its colour was left to chance.</param>
    private static void TellTeamsApart(PlayerSetup[] players, bool[] open)
    {
        bool Changes(int p) => p > 0 && p <= open.Length && open[p - 1];
        for (int round = 0; round < 8; round++)
        {
            (double best, int one, int other, int colour) = (Nearest(), -1, -1, -1);
            for (int p = 1; p < players.Length; p++)
            {
                if (!Changes(p)) continue;
                int own = players[p].Colour!.Value;
                for (int c = 0; c < Sides.Colours; c++)
                {
                    int has = Array.FindIndex(players, q => q.Colour == c);
                    if (has == p || has >= 0 && !Changes(has) || Sides.IsLikeTheSea(c)) continue;
                    Give(p, c, has, own);
                    if (Nearest() is var now && now > best + 0.001) (best, one, other, colour) = (now, p, has, c);
                    Give(p, own, has, c);
                }
            }
            if (one < 0) return;
            Give(one, colour, other, players[one].Colour!.Value);
        }

        void Give(int p, int colour, int had, int instead)
        {
            players[p] = players[p] with { Colour = colour };
            if (had >= 0) players[had] = players[had] with { Colour = instead };
        }

        // How far apart the two colours of different teams are that look most alike, and a little for all the others.
        double Nearest()
        {
            double least = double.MaxValue, sum = 0;
            for (int a = 0; a < players.Length; a++)
                for (int b = 0; b < a; b++)
                    if (players[a].Side != players[b].Side) { double far = Sides.Apart(players[a].Colour!.Value, players[b].Colour!.Value); least = Math.Min(least, far); sum += Math.Min(far, 0.3); }
            return least + sum / 1000;
        }
    }

    private static ulong Mixed(ulong x)
    {
        x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9UL;
        x = (x ^ x >> 27) * 0x94D049BB133111EBUL;
        return x ^ x >> 31;
    }

    /// <summary>
    /// One against one or two against two in which some have chosen a place: the others start near them, as they would without a
    /// choice. First come the even places of docs/maps.md, then any neighbours. When nothing fits the rules deal out the rest.
    /// </summary>
    private static MatchSetup Around(MatchSetup match, int[][] even)
    {
        PlayerSetup[] players = match.Players;
        if (players.All(p => p.Start != null)) return match;
        int count = players.Length, places = Plan.Starts.Length, half = count / 2;
        int[] order = [.. Enumerable.Range(0, count).OrderBy(p => players[p].Side)]; // stable: first the one side, then the other
        int[][] any = count == 2
            ? [.. from one in Enumerable.Range(0, places) from other in Enumerable.Range(0, places) where one < other && AreNear(Plan, one, other) select new[] { one, other }]
            : [.. Enumerable.Range(0, places).Select(first => Enumerable.Range(0, 4).Select(n => (first + n) % places).ToArray())];
        foreach (int[][] rows in (int[][][])[even, any])
        {
            int[][] fit = [.. rows.SelectMany(Turned).Where(row => Enumerable.Range(0, count).All(n => players[order[n]].Start is not { } start || start == row[n]))];
            if (fit.Length == 0) continue;
            int[] row = fit[(int)(Mixed(match.Seed + 3209) % (ulong)fit.Length)];
            return match with { Players = [.. players.Select((p, n) => p with { Start = row[Array.IndexOf(order, n)] })] };
        }
        return match;

        // The sides can change places, and so can two allies.
        IEnumerable<int[]> Turned(int[] row)
        {
            foreach (int[] sides in (int[][])[row, [.. row[half..], .. row[..half]]])
                for (int swap = 0; swap < (half == 2 ? 4 : 1); swap++)
                {
                    int[] turned = [.. sides];
                    if ((swap & 1) != 0) (turned[0], turned[1]) = (turned[1], turned[0]);
                    if ((swap & 2) != 0) (turned[2], turned[3]) = (turned[3], turned[2]);
                    yield return turned;
                }
        }
    }
}
