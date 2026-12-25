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
        if (matches.Length > 0) File.WriteAllLines(file, matches.Select(m => m.Line()));
        Records.Reload();
    }

    /// <summary>One match against a computer.</summary>
    public static PlayedMatch Match(DateTime ended, ulong seed, string country, string enemy, string map, string level, string kind, bool won, double seconds, int lostToSea = 0, int theirsToSea = 0) => new()
    {
        Ended = ended, Seed = seed, Game = Main.Version, Kind = kind, Map = map, Result = won ? PlayedMatch.Win : PlayedMatch.Loss, Seconds = seconds,
        Players = [new(0, country), new(1, enemy, level)], Teams = [new(LostInBattle: 30, LostToSea: lostToSea), new(LostInBattle: 40, LostToSea: theirsToSea)],
    };

    /// <summary>Varied matches of somebody who gets better and has a favourite country.</summary>
    public static PlayedMatch[] Varied(int count, bool strange = false)
    {
        var chance = new Random(7);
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
            day = day.AddMinutes(chance.Next(3) == 0 ? 2100 + chance.Next(2400) : 45 + chance.Next(90));
        }
        return matches;
    }
}
