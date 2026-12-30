using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

/// <summary>Development only: a record of invented matches for pictures and tests, always the same ones. It never touches the file of the player.</summary>
internal static class SampleRecord
{
    public const string Path = "user://record-test.jsonl";

    /// <summary>Puts these matches in the place of the test file and opens it.</summary>
    public static void Use(params PlayedMatch[] matches)
    {
        Records.Use(Path);
        string file = ProjectSettings.GlobalizePath(Path);
        File.Delete(file);
        File.Delete(file.Replace(".jsonl", "-copy.jsonl")); // the second one is of the matches before
        if (matches.Length > 0) File.WriteAllLines(file, matches.Select(m => m.Line()));
        Records.Reload();
    }

    /// <summary>One match against a computer.</summary>
    public static PlayedMatch Match(DateTime ended, ulong seed, string country, string enemy, string map, string level, string kind, bool won, double seconds, int lostToSea = 0, int theirsToSea = 0) => new()
    {
        Ended = ended, Seed = seed, Game = Main.Version, Kind = kind, Map = map, Result = won ? PlayedMatch.Win : PlayedMatch.Loss, Seconds = seconds,
        Players = [new(0, country), new(1, enemy, level)], Teams = [new(LostInBattle: 30, LostToSea: lostToSea), new(LostInBattle: 40, LostToSea: theirsToSea)],
    };

    /// <summary>The same matches and then two hard wins, so that some medals of each kind are won and others are near.</summary>
    public static PlayedMatch[] SomeMedals()
    {
        DateTime day = new(2026, 11, 14, 19, 0, 0, DateTimeKind.Utc);
        PlayedMatch vents = Match(day, 1000, "germany", "china", MatchChoice.Maps[1].Title, nameof(BotLevel.Admiral), nameof(MatchMode.Vents), true, 612, 2, 4), bases = Match(day.AddHours(26), 1001, "germany", "russia", MatchChoice.Maps[0].Title, nameof(BotLevel.Hard), nameof(MatchMode.Bases), true, 850, 1, 5);
        return [.. Varied(37), vents with { Teams = [vents.Teams[0] with { Points = 1000 }, vents.Teams[1] with { Points = 640 }], Deeds = new PlayedDeeds { EbbVents = 3, FloodVents = 1, EbbKills = 12, FloodKills = 9, HeldFlood = 3, TopRank = 2, Behind = 130 } },
            bases with { Deeds = new PlayedDeeds { EbbVents = 2, EbbKills = 11, FloodKills = 13, HeldFlood = 4, FloodRaid = 3, AtSea = 3, Wrecks = 6, TopRank = 2, BuildingsLost = 4 } }];
    }

    /// <summary>Some weeks of daily challenges up to yesterday: some won, some lost, some left out, and the last five won.</summary>
    public static PlayedMatch[] SomeDays()
    {
        var matches = new List<PlayedMatch>(Varied(37));
        for (int back = 24; back > 0; back--)
        {
            DateOnly date = Daily.Today.AddDays(-back);
            if (date < Daily.First || back is 9 or 16 or 17) continue;
            Daily day = Daily.Of(date);
            matches.Add(Match(date.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc), 3000 + (ulong)back, day.Setup.Players[0].Country!, day.Setup.Players[^1].Country!, day.Setup.Map, day.Level.ToString(), PlayedMatch.KindOf(day.Setup), back is not (6 or 13), 900 + back * 37, 2, 4) with { Day = day.Setup.Day });
        }
        return [.. matches];
    }

    /// <summary>The same matches and then twenty great wins, so that every medal is won.</summary>
    public static PlayedMatch[] AllMedals()
    {
        var matches = new List<PlayedMatch>(Varied(37));
        DateTime day = matches[^1].Ended;
        // Ten countries on all maps, first for vents and then with bases, against the best computer.
        for (int n = 0; n < 20; n++)
        {
            Nation own = Nation.All[n % Nation.All.Length], enemy = Nation.All.First(o => o.Union != own.Union);
            bool bases = n >= 10;
            PlayedMatch match = Match(day = day.AddHours(5 + n % 4 * 9), (ulong)n + 1000, own.Id, enemy.Id, MatchChoice.Maps[n % MatchChoice.Maps.Length].Title, nameof(BotLevel.Admiral), bases ? nameof(MatchMode.Bases) : nameof(MatchMode.Vents), true, bases ? n == 12 ? 700 : 1500 + n * 20 : 520, 0, 3);
            matches.Add(match with
            {
                Teams = [match.Teams[0] with { Points = bases ? 0 : 1000 }, match.Teams[1] with { Points = bases ? 0 : 430 }],
                Deeds = new PlayedDeeds { EbbVents = 3, FloodVents = 2, EbbKills = 22, FloodKills = 19, HeldFlood = 5, FloodRaid = 5, AtSea = 6, Wrecks = 14, TopRank = World.Ranks, Captured = 1, Behind = bases ? 0 : 120, BuildingsLost = n == 13 ? 6 : 0 },
            });
        }
        return [.. matches];
    }

    /// <summary>A player who comes through the air: eight rivals have met him, two have not. Won and lost in the order in which it was played.</summary>
    public static PlayedMatch[] SomeRivals()
    {
        DateTime day = new(2026, 12, 2, 19, 0, 0, DateTimeKind.Utc);
        var matches = new List<PlayedMatch>();
        ulong seed = 5000;
        foreach ((string rival, string level, bool won) in (ReadOnlySpan<(string, string, bool)>)[
            ("usa", "Easy", true), ("germany", "Easy", true), ("france", "Medium", false), ("germany", "Medium", true), ("egypt", "Easy", false), ("china", "Medium", true), ("usa", "Medium", true), ("russia", "Medium", false),
            ("north-korea", "Medium", true), ("germany", "Hard", true), ("france", "Medium", true), ("iran", "Hard", false), ("russia", "Medium", false), ("usa", "Hard", false), ("france", "Medium", false), ("egypt", "Medium", true), ("china", "Hard", false),
            ("russia", "Easy", true), ("germany", "Admiral", false), ("usa", "Hard", true), ("iran", "Medium", false), ("north-korea", "Hard", false), ("russia", "Medium", false), ("egypt", "Hard", true)]) // no text
        {
            RivalMatch match = RivalMatch.Of(rival)!;
            var seen = new Meeting(First: 420, By: ComesBy.Air, Land: 1500, Air: 9000, Met: 16000, Flew: 9500);
            matches.Add(Match(day, seed++, "usa", rival, match.Map, level, PlayedMatch.KindOf(match.Setup(1, "usa", BotLevel.Easy)), won, 1500) with
            {
                Rivals = [new RivalNote(1, seen)], Deeds = new PlayedDeeds { EbbVents = 3, FloodVents = 2, EbbKills = 22, FloodKills = 19, HeldFlood = 5, FloodRaid = 5, AtSea = 6, Wrecks = 14, TopRank = World.Ranks, Captured = 1 },
            }); // no text
            day = day.AddHours(23.5);
        }
        return [.. matches];
    }

    /// <summary>Every rival is beaten on Easy, but this one.</summary>
    internal static PlayedMatch[] AllBut(string last) => [.. RivalMatch.All.Where(m => m.Country != last).Select((m, n) => Match(new DateTime(2026, 12, 3, 19, 0, 0, DateTimeKind.Utc).AddDays(n), 7000 + (ulong)n, "usa", m.Country, m.Map, nameof(BotLevel.Easy), PlayedMatch.KindOf(m.Setup(1, "usa", BotLevel.Easy)), true, 1500))]; // no text

    /// <summary>As if this computer had seen a whole match in which nearly everything came through the air, or on the ground.</summary>
    public static void Remember(Match match, int player, bool won)
    {
        const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        object builder = typeof(Match).GetMethod("BuilderOf", hidden | System.Reflection.BindingFlags.Public)!.Invoke(match, [player])!;
        void Set(string field, object value) => builder.GetType().GetField(field, hidden)!.SetValue(builder, value);
        Set("_about", 1 - player);
        Set("_met", 16000);
        Set("_flew", won ? 9500 : 0);
        Set("_atDoor", won ? new[] { 0, 1500, 0, 9000 } : [0, 9000, 0, 0]);
    }

    /// <summary>What a witness could have seen in such a match. A generator of its own, so that the matches stay the same.</summary>
    private static PlayedDeeds Deeds(Random chance, bool bases, bool won) => new()
    {
        EbbVents = 1 + chance.Next(4), FloodVents = chance.Next(3), EbbKills = 6 + chance.Next(12), FloodKills = 2 + chance.Next(11), HeldFlood = chance.Next(6), FloodRaid = bases ? chance.Next(4) : 0,
        AtSea = bases ? chance.Next(7) : 0, Wrecks = bases ? chance.Next(13) : 0, TopRank = 1 + chance.Next(3), Captured = bases && chance.Next(5) == 0 ? 1 : 0, BuildingsLost = bases ? (won ? 1 : 6) + chance.Next(7) : 0, Behind = bases ? 0 : chance.Next(won ? 90 : 700),
    };

    /// <summary>Varied matches of somebody who gets better and has a favourite country.</summary>
    public static PlayedMatch[] Varied(int count, bool strange = false)
    {
        Random chance = new(7), deeds = new(4);
        var matches = new PlayedMatch[count];
        // Some countries and the hardest level stay without a match, so that the page shows how that looks.
        string[] own = ["egypt", "egypt", "egypt", "germany", "germany", "ukraine", "usa", "north-korea", "france", "china", "iran"];
        DateTime day = new(2026, 10, 3, 17, 40, 0, DateTimeKind.Utc);
        for (int n = 0; n < count; n++)
        {
            string country = own[chance.Next(own.Length)];
            Nation[] others = [.. Nation.All.Where(o => o.Union != Nation.Find(country)!.Union)];
            int level = Math.Min(2, chance.Next(3) * (n + 6) / Math.Max(6, count) + chance.Next(2));
            bool bases = chance.Next(3) > 0, won = chance.Next(100) < 74 - level * 17;
            double seconds = bases ? 900 + chance.Next(1500) : 380 + chance.Next(260);
            if (n == count / 2) seconds = 3600 + 754;
            string map = MatchChoice.Maps[chance.Next(MatchChoice.Maps.Length)].Title, kind = bases ? nameof(MatchMode.Bases) : nameof(MatchMode.Vents);
            string levelName = ((BotLevel)level).ToString();
            if (strange && n % 9 == 0) (country, map, kind, levelName) = ("the-united-islands-of-the-southern-sea", "The long shore between the two old lighthouses", "King of the harbour with eight teams", "Grand Admiral of the Fleet");
            if (strange && n % 11 == 0) seconds += 360_000;
            matches[n] = Match(day, (ulong)n + 1, country, others[chance.Next(others.Length)].Id, map, levelName, kind, won, seconds, chance.Next(4) == 0 ? chance.Next(9) : chance.Next(3), chance.Next(7));
            // The first ones are from before the medals.
            if (n >= count / 4) matches[n] = matches[n] with { Deeds = Deeds(deeds, bases, won) };
            day = day.AddMinutes(chance.Next(3) == 0 ? 2100 + chance.Next(2400) : 45 + chance.Next(90));
        }
        return matches;
    }
}
