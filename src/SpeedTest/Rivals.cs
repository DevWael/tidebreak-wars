using System.Globalization;
using TidebreakWars.Rules;

/// <summary>
/// What a memory is worth. In the place of the player sits a computer with a fixed habit: always by air, by sea, an early rush, behind walls, or none.
/// Each match is played twice with the same seed: the rival as if they had never met, and with a memory. row=10 plays so many matches in a row,
/// in which the rival learns from what it has really seen.
/// </summary>
internal static class Rivals
{
    private const int Second = Tide.TicksPerSecond;

    /// <summary>Somebody who always does the same. The numbers are those of a character, much stronger than any commander has them.</summary>
    internal static Character HabitOf(string name) => name switch
    {
        "air" => new("", Heavy: 60, Light: 60, Foot: 60, Ships: 30, Float: 60, Air: 400, First: [(Role.Airfield, 4), (Role.Airfield, 7), (Role.Airfield, 10)]),
        "sea" => new("", Heavy: 60, Light: 60, Foot: 60, Ships: 260, Air: 50, Float: 160, First: [(Role.Yard, 5), (Role.Yard, 9)], Moment: Moment.High, Landings: 60),
        "rush" => new("", Foot: 130, Light: 115, Army: 45, Guards: 50, Grows: 130, First: [(Role.Barracks, 1), (Role.Factory, 2)]),
        "walls" => new("", Heavy: 110, Far: 130, Army: 330, Guards: 100, Guns: 9, Vents: 1, Raid: 0, Late: 2),
        "none" => new(""),
        _ => throw new ArgumentException($"habit={name}?"),
    };

    private sealed class Tie(Character habit) { public readonly Character Habit = habit; }

    public static int Show(string map, int matches, BotLevel level, SeaSpeed sea, string[] args)
    {
        string? Said(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        string[] habits = (Said("habit") ?? "air,rush,sea,walls").Split(','), only = Said("only")?.Split(',') ?? [.. Country.All.Select(c => c.Id)];
        if (args.Contains("own")) return Own(matches, level, only, int.Parse(Said("minutes") ?? "60"), int.Parse(Said("threads") ?? "4"));
        string? brings = Said("brings");            // another memory than the right one: somebody who has changed
        int sure = int.Parse(Said("sure") ?? "100"), begin = int.Parse(Said("from") ?? "0"), row = int.Parse(Said("row") ?? "0"), minutes = int.Parse(Said("minutes") ?? "60");
        BotLevel other = Said("player") is { } p ? Enum.Parse<BotLevel>(p, true) : level;
        int gift = int.Parse(Said("gift") ?? "0"); // a little more money and force for the player, so that both win about as often without a memory
        bool rich = args.Contains("rich"), both = !args.Contains("alone"), onlyWith = args.Contains("with");
        var players = new System.Runtime.CompilerServices.ConditionalWeakTable<MatchSetup, Tie>();
        Builder.CharacterFor = (match, player) => { Usual.Note(match.Setup); return player != match.Setup.Players.Length - 1 && players.TryGetValue(match.Setup, out Tie? tie) ? tie.Habit : null; };
        Builder.Studies = (match, player) => player == 1 ? 0 : -1;
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = int.Parse(Said("threads") ?? "4") };
        var results = new List<string>();
        foreach (string habit in habits)
        {
            if (row > 0) { InARow(habit); continue; }
            var played = new (double Without, double With, Meeting Seen, double Minutes)[matches];
            Parallel.For(0, matches, parallel, n =>
            {
                Recall memory = Sure(brings ?? habit, sure);
                (double without, Meeting seen, double time) = Play(habit, begin + n, onlyWith ? memory : null);
                played[n] = (without, both && !onlyWith ? Play(habit, begin + n, memory).Won : 0, seen, time);
            });
            if (Said("to") is { } to) File.WriteAllLines(to, played.Select((x, n) => string.Create(CultureInfo.InvariantCulture, $"{habit},{begin + n},{x.Without},{x.With}")));
            double before = played.Average(x => x.Without) * 100, after = played.Average(x => x.With) * 100, mean = after - before;
            double error = Math.Sqrt(played.Sum(x => Math.Pow((x.With - x.Without) * 100 - mean, 2)) / Math.Max(1, matches - 1) / matches);
            string Middle(Func<Meeting, double> of) => played.Average(x => of(x.Seen)).ToString("0", CultureInfo.InvariantCulture);
            Console.WriteLine($"{map} {level} {(rich ? "rich " : "")}habit {habit}{(brings == null ? "" : $" but expected {brings}")}: the rival wins {before:0.0} without and {after:0.0} with a memory, {mean:+0.0;-0.0} (error {error:0.0}) of {matches} pairs, {played.Average(x => x.Minutes):0} minutes. " +
                $"Seen: first {Middle(m => m.First)} s, land {Middle(m => m.Land)} sea {Middle(m => m.Sea)} air {Middle(m => m.Air)}, met {Middle(m => m.Met)} walls {Middle(m => m.Walls)}. Shows air {Middle(m => m.Shows(Habit.Air))} sea {Middle(m => m.Shows(Habit.Sea))} rush {Middle(m => m.Shows(Habit.Rush))} walls {Middle(m => m.Shows(Habit.Walls))}");
        }
        (Builder.CharacterFor, Builder.Studies) = (null, null);
        return 0;

        static Recall Sure(string habit, int how) => habit switch { "air" => new(0, Air: how), "sea" => new(0, Sea: how), "rush" => new(0, Rush: how), "walls" => new(0, Walls: how), _ => new(0) };

        (double Won, Meeting Seen, double Minutes) Play(string habit, int m, Recall? memory)
        {
            Country rival = Country.Find(only[m % only.Length])!;
            Country[] others = [.. Country.All.Where(c => c.Union != rival.Union)];
            MatchSetup setup = MatchSetup.Teams((ulong)m + 1, map, "1v1", level) with { Sea = sea, UnlimitedMoney = rich };
            setup = setup with { Players = [setup.Players[0] with { Computer = other, Bonus = gift == 0 ? null : new(Income: 100 + gift, Damage: 100 + gift / 3, Taken: 100 - gift / 3), Country = others[m / only.Length % others.Length].Id }, setup.Players[1] with { Country = rival.Id, Memory = memory }] };
            players.Add(setup, new(HabitOf(habit)));
            var match = new Match(setup);
            while (match.Winner < 0 && match.World.Tick < minutes * 60 * Second) match.Step();
            return (match.Winner == 1 ? 1 : match.Winner < 0 ? 0.5 : 0, match.NotesOf(1)!, match.World.Tick / 60.0 / Second);
        }

        // Each row is a player and a rival who meet again and again.
        void InARow(string habit)
        {
            var won = new double[matches, row];
            var sure = new int[matches, row];
            string[] each = habit.Split('+');       // air+rush: changes from match to match
            Parallel.For(0, matches, parallel, n =>
            {
                var past = new List<(Meeting, bool)>();
                for (int k = 0; k < row; k++)
                {
                    Recall? memory = Recall.From(0, past);
                    (won[n, k], Meeting seen, _) = Play(each[k % each.Length], begin + n + k * matches / only.Length * only.Length, memory);
                    sure[n, k] = memory?.Main is { } main ? memory.Of(main) : 0;
                    past.Insert(0, (seen, won[n, k] == 1));
                }
            });
            Console.WriteLine($"{map} {level} {(rich ? "rich " : "")}habit {habit}, {matches} rows: the rival wins " + string.Join(" ", Enumerable.Range(0, row).Select(k => (Enumerable.Range(0, matches).Average(n => won[n, k]) * 100).ToString("0"))) +
                "; how sure it was " + string.Join(" ", Enumerable.Range(0, row).Select(k => Enumerable.Range(0, matches).Average(n => sure[n, k]).ToString("0"))));
        }
    }

    /// <summary>own: the match of each rival (the last columns of rivals.csv) with a computer in the place of the player: how long it is, and who wins.</summary>
    private static int Own(int matches, BotLevel level, string[] only, int minutes, int threads)
    {
        var all = (from id in only from m in Enumerable.Range(0, matches) select (id, m)).ToArray();
        var ends = new (double Won, double Minutes)[all.Length];
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = threads }, n =>
        {
            (string id, int m) = all[n];
            Country[] others = [.. Country.All.Where(c => c.Union != Country.Find(id)!.Union)];
            MatchSetup setup = RivalMatch.Of(id)!.Setup((ulong)m + 1, others[m % others.Length].Id, level);
            var match = new Match(setup with { Players = [setup.Players[0] with { Computer = level }, setup.Players[1]] });
            while (match.Winner < 0 && match.World.Tick < minutes * 60 * Second) match.Step();
            ends[n] = (match.Winner == 1 ? 1 : match.Winner < 0 ? 0.5 : 0, match.World.Tick / 60.0 / Second);
        });
        foreach (string id in only)
        {
            var own = ends.Where((_, n) => all[n].id == id).ToArray();
            Console.WriteLine($"{id,-12} {RivalMatch.Of(id)!.Map,-16} the rival wins {own.Average(e => e.Won) * 100:0} of 100, minutes {string.Join(' ', own.Select(e => e.Minutes.ToString("0")).Order())}{(own.Any(e => e.Won == 0.5) ? ", not all came to an end" : "")}");
        }
        return 0;
    }
}
