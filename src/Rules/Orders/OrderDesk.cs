namespace TidebreakWars.Rules;

/// <summary>An order that is over.</summary>
/// <param name="Easy">It was won, and hardly anybody was lost.</param>
public sealed record OrderPast(int Number, bool Won, bool Easy = false);

/// <summary>
/// What lies on the table next: three orders that know how the last ones went. It only chooses numbers. Whether somebody can win them is for <see cref="OrderTrial"/>.
/// </summary>
public static class OrderDesk
{
    public const int Slots = 3;
    /// <summary>So many orders are remembered.</summary>
    public const int Remembers = 24;
    private const int SituationsApart = 7, LinesApart = 8;

    public static int HardOf(BotLevel level) => level switch { BotLevel.Easy => 1, BotLevel.Medium => 3, BotLevel.Hard => 6, _ => 8 };

    /// <summary>How hard the middle one of the next three is. Nobody says so: it goes up after a win and down after a loss, and faster when it was clear.</summary>
    public static int HardNext(IReadOnlyList<OrderPast> past, int begin)
    {
        int hard = begin, lost = 0;
        foreach (OrderPast one in past)
        {
            int was = OrderCode.Of(one.Number).Hard;
            // A win that cost much says that it is hard enough.
            if (one.Won) (hard, lost) = (Math.Max(hard, was) + (one.Easy && was >= hard - 1 ? 1 : 0), 0);
            else if (was <= hard + 1) hard -= ++lost > 1 ? 2 : 1;
            hard = Math.Clamp(hard, 0, 9);
        }
        return hard;
    }

    /// <summary>How it stands with an enemy: see <see cref="OrderCode"/>. Who came back with the better army once begins anew.</summary>
    public static int MoodOf(IReadOnlyList<OrderPast> past, string rival)
    {
        int mood = 0;
        foreach (OrderPast one in past)
            if (FieldOrder.Glance(one.Number).Rival == rival) mood = !one.Won ? 2 : mood switch { 1 => 3, 3 => 1, _ => 1 };
        return mood;
    }

    /// <summary>How many of the last orders were on this coast, one after the other.</summary>
    public static int WearOf(IReadOnlyList<OrderPast> past, string map)
    {
        int wear = 0;
        while (wear < 3 && wear < past.Count && FieldOrder.Glance(past[^(wear + 1)].Number).Map == map) wear++;
        return wear;
    }

    /// <summary>Numbers for a place on the table, one better chosen than the next would be by chance, without an end.</summary>
    /// <param name="slot">0 is a little easier, 1 in the middle, 2 a little harder. One of the three is on the coast of the last order, and in one the last enemy comes back.</param>
    /// <param name="others">What lies there already, or was kept.</param>
    public static IEnumerable<int> For(int slot, IReadOnlyList<OrderPast> past, int begin, IReadOnlyCollection<int> others, ulong chance)
    {
        var dice = new Random64(chance);
        int hard = Math.Clamp(HardNext(past, begin) + slot - 1, 0, 9);
        MissionPlan[] there = [.. others.Select(n => FieldOrder.Find(n)).OfType<MissionPlan>()], before = [.. past.TakeLast(SituationsApart).Select(p => FieldOrder.Find(p.Number)).OfType<MissionPlan>()];
        HashSet<string> tired = [.. before.Concat(there).Select(p => p.Order!.Situation)], maps = [.. there.Select(p => p.Map)], rivals = [.. there.Select(p => p.Order!.Rival)];
        HashSet<string> heard = [.. past.TakeLast(LinesApart).Select(p => FieldOrder.Find(p.Number)).OfType<MissionPlan>().Concat(there).SelectMany(p => p.Lines).Select(l => l.Line.Text)];
        MissionPlan? last = before.LastOrDefault();
        bool sameCoast = slot == 0 && last != null && WearOf(past, last.Map) < 3, sameRival = slot == 1 && last != null;
        for (int tries = 0; ; tries++)
        {
            int seed = dice.Next(OrderCode.Seeds);
            MissionPlan plan = FieldOrder.Find(new OrderCode(seed, hard).Number)!;
            // The longer it takes, the less it asks for.
            if (tries < 4000 && tired.Contains(plan.Order!.Situation)) continue;
            if (tries < 3000 && (sameCoast ? plan.Map != last!.Map : maps.Contains(plan.Map) || plan.Map == last?.Map)) continue;
            if (tries < 2000 && (sameRival ? plan.Order!.Rival != last!.Order!.Rival : rivals.Contains(plan.Order!.Rival) || plan.Order.Rival == last?.Order!.Rival)) continue;
            int number = new OrderCode(seed, hard, MoodOf(past, plan.Order!.Rival), WearOf(past, plan.Map)).Number;
            if (others.Contains(number) || past.Any(p => p.Number == number)) continue;
            if (tries < 1000 && FieldOrder.Find(number)!.Lines.Count(l => heard.Contains(l.Line.Text)) > 1) continue;
            yield return number;
            tries = Math.Max(0, tries - 400);
        }
    }

    /// <summary>Whether an order can be offered: the pilot has won it, and not in two minutes.</summary>
    public static bool IsGood(OrderTrial trial) => trial is { Won: true, Seconds: >= 170 and < 2400 };
}
