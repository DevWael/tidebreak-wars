using System.Collections.Concurrent;

namespace TidebreakWars.Rules;

/// <summary>What the page and the result say of a mission that the game made from a number: docs/field-orders.md.</summary>
/// <param name="Hard">0 to 9.</param>
/// <param name="Sign">The name of a sign for what is different in it, and Special its words.</param>
/// <param name="Wear">How much was fought on this coast before, 0 to 3.</param>
/// <param name="Rival">The country of the enemy, and Pal that of the friend.</param>
/// <param name="Coast">The number of the map.</param>
public sealed record MissionOrder(int Number, string Situation, int Hard, int Mood, int Wear, string Sign, string Special, string Rival, string Pal, int Coast);

/// <summary>
/// What a number of eight digits means. Every one of them is an order, and the same one on every computer with the same version:
/// so how hard it is, how the last meeting went and how the coast looks stand in the number too.
/// </summary>
/// <param name="Hard">0 to 9: from Easy to Admiral.</param>
/// <param name="Mood">How it stands with the enemy: 0 nothing, 1 the player has beaten him, 2 he has beaten the player, 3 the player has beaten him twice, and he has a better army.</param>
/// <param name="Wear">0 to 3: how often this coast was fought over just before.</param>
public readonly record struct OrderCode(int Seed, int Hard, int Mood = 0, int Wear = 0)
{
    public const int Seeds = 625_000, Numbers = 100_000_000;
    // Neighbours in the list are no neighbours as numbers: a prime number apart, and back with its inverse.
    private const long Apart = 61_803_399, Back = 82_636_599;

    public int Number => (int)((Seed * 160L + Hard * 16 + Mood * 4 + Wear) * Apart % Numbers);

    public static OrderCode Of(int number)
    {
        int all = (int)(number * Back % Numbers);
        return new(all / 160, all / 16 % 10, all / 4 % 4, all % 4);
    }

    public BotLevel Level => Hard switch { < 3 => BotLevel.Easy, < 6 => BotLevel.Medium, < 8 => BotLevel.Hard, _ => BotLevel.Admiral };
}

/// <summary>Missions that the game makes itself. Each is a mission like all others, made from a number.</summary>
public static class FieldOrder
{
    private const string Mark = "order-", Both = "-two";
    /// <summary>Goes up when a number makes another order than before: then an old number means nothing any more.</summary>
    public const int Version = 1;

    // Made again from the number at any time, so it is no part of a match.
    private static readonly ConcurrentDictionary<string, MissionPlan?> _made = new();

    public static bool Is(string id) => id.StartsWith(Mark, StringComparison.Ordinal);
    public static string IdOf(int number, bool two = false) => $"{Mark}{number:00000000}{(two ? Both : "")}";

    public static MissionPlan? Find(string id)
    {
        if (_made.TryGetValue(id, out MissionPlan? plan)) return plan;
        bool two = id.EndsWith(Both, StringComparison.Ordinal);
        if (!int.TryParse(id.AsSpan(Mark.Length, id.Length - Mark.Length - (two ? Both.Length : 0)), System.Globalization.NumberStyles.None, null, out int number) || number >= OrderCode.Numbers) return null;
        if (_made.Count > 400) _made.Clear(); // whoever looks for good ones makes many
        return _made[id] = Make(number, two);
    }

    /// <summary>The order of a number, or null when it is none.</summary>
    public static MissionPlan? Find(int number, bool two = false) => Find(IdOf(number, two));

    /// <summary>Which situation and which coast a number has, without making it.</summary>
    public static (string Situation, string Map, string Rival) Glance(int number) => Find(number) is { Order: { } order } plan ? (order.Situation, plan.Map, order.Rival) : ("", "", "");

    private static MissionPlan Make(int number, bool two)
    {
        OrderCode code = OrderCode.Of(number);
        var dice = new Random64((ulong)(code.Seed + 1) * 0x9E3779B97F4A7C15UL);
        for (int n = 0; n < 12; n++) dice.Next(10); // small seeds begin alike
        Situation situation = Situation.All[code.Seed % Situation.All.Length];
        for (int tries = 0; ; tries++)
        {
            // A coast that has no such ground gives way to another one.
            var draft = new OrderDraft(number, code, situation, ref dice);
            if (situation.Lay(draft) && draft.Finish(two) is { } plan) return MissionPlan.Wrong(plan) is { } wrong ? throw new FormatException($"The order {number} ({situation.Id}): {wrong}") : plan;
            dice = draft.Dice;
            if (tries > 400) throw new InvalidOperationException($"No coast has the ground for the order {number} ({situation.Id})");
        }
    }
}
