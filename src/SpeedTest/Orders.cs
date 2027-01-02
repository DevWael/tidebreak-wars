using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Field orders: docs/field-orders.md. orders ground | play NUMBER [story] [trace] | make COUNT [only=ID] [hard=N] [from=N] [run] [quick]</summary>
internal static class Orders
{
    public static int Run(string[] words)
    {
        string? Word(string name) => words.FirstOrDefault(w => w.StartsWith(name + "="))?[(name.Length + 1)..];
        if (words is ["ground", ..]) { OrderGround.Write(words.Length > 1 ? words[1] : "data/orders/ground.json"); return 0; }
        if (words is ["play", ..]) { foreach (string number in words.Skip(1).Where(w => w.All(char.IsDigit))) Missions.PlayOrder(FieldOrder.Find(int.Parse(number))!, words.Contains("story"), words.Contains("trace"), int.Parse(Word("skill") ?? "100")); return 0; }
        if (words is ["places", var which]) { MissionPlan plan = FieldOrder.Find(int.Parse(which))!; Console.WriteLine($"{plan.Title}, {plan.Map}: " + string.Join("  ", plan.Places.Select(p => $"{p.Key} {string.Join(",", p.Value)}"))); return 0; }
        if (words is ["make", var many, ..]) return Make(int.Parse(many), Word("only"), int.Parse(Word("hard") ?? "-1"), int.Parse(Word("from") ?? "0"), words.Contains("run"), words.Contains("all"), int.Parse(Word("skill") ?? "100"));
        return 1;
    }

    // Makes so many, and with "run" the pilot plays them all: how many it wins, how long they take, for each situation.
    private static int Make(int many, string? only, int hard, int from, bool run, bool all, int skill)
    {
        List<MissionPlan> plans = [];
        long clock = Stopwatch.GetTimestamp();
        for (int seed = from; plans.Count < many; seed++)
        {
            MissionPlan plan = FieldOrder.Find(new OrderCode(seed, hard < 0 ? seed * 7 % 10 : hard).Number)!;
            if (only == null || plan.Order!.Situation == only) plans.Add(plan);
        }
        Console.WriteLine($"{many} made in {Stopwatch.GetElapsedTime(clock).TotalSeconds:F1} s");
        foreach (var kind in plans.GroupBy(p => p.Order!.Situation)) Console.WriteLine($"  {kind.Key,-8} {kind.Count(),4}  " + string.Join("  ", kind.GroupBy(p => p.Map).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")));
        if (!run) return 0;
        var results = new (bool Won, string Why, double Minutes, double Empty)[plans.Count];
        Parallel.For(0, plans.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
        {
            OrderTrial trial = OrderTrial.Play(plans[n], skill);
            results[n] = (trial.Won, trial.Why, trial.Seconds / 60.0, trial.Gap);
            if (all || !trial.Won || trial.Gap > 75) Console.WriteLine($"{plans[n].Order!.Number:00000000} {plans[n].Order!.Situation,-8} {plans[n].Map,-16} hard {plans[n].Order!.Hard} {(plans[n].Sea == SeaSpeed.Slow ? "long " : "short")} {plans[n].Order!.Special,-26} {(trial.Won ? "won " : "LOST")} {trial.Seconds / 60}:{trial.Seconds % 60:00} {trial.Why}  lost {trial.Lost} and {trial.Fell}, sea {trial.Drowned}, longest gap {trial.Gap} s in {trial.GapIn}");
        });
        foreach (var kind in plans.Select((p, n) => (p.Order!.Situation, Result: results[n])).GroupBy(r => r.Situation))
            Console.WriteLine($"{kind.Key,-8} won {kind.Count(r => r.Result.Won)} of {kind.Count()}, minutes {kind.Min(r => r.Result.Minutes):F1} to {kind.Max(r => r.Result.Minutes):F1}, {kind.Average(r => r.Result.Minutes):F1} on average; lost: {string.Join(", ", kind.Where(r => !r.Result.Won).GroupBy(r => r.Result.Why).Select(g => $"{g.Key} {g.Count()}"))}");
        return 0;
    }
}
