using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>The table of the drills, and what one of them looked like from above: see docs/drills.md.</summary>
internal static class DrillShow
{
    public static int Show(string[] args)
    {
        string Word(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..] ?? "";
        string[] drills = Word("drill").Split(',', StringSplitOptions.RemoveEmptyEntries), units = Word("unit").Split(',', StringSplitOptions.RemoveEmptyEntries);
        int count = int.TryParse(Word("n"), out int n) ? n : 0, most = int.TryParse(Word("top"), out int top) ? top : int.MaxValue;
        Wit without = Enum.TryParse(Word("without"), out Wit wit) ? wit : Wit.None;
        if (Word("track") is { Length: > 0 } file) { Track(file, drills[0], units[0], count, without); return 0; }
        if (Word("maps") is { Length: > 0 } maps) return Marches(maps.Split(','), units.Length > 0 ? units : ["halberd", "gun-truck", "skiff-lancer", "riflemen"], count > 0 ? count : 20, int.TryParse(Word("seeds"), out int seeds) ? seeds : 3, without, int.TryParse(Word("from"), out int first) ? first : 1);
        long start = Stopwatch.GetTimestamp();
        List<DrillResult> all = Drill.RunAll((d, u, k) => (drills.Length == 0 || drills.Contains(d)) && (units.Length == 0 || units.Contains(u)) && (count == 0 || k == count), without, start: int.Parse(args.FirstOrDefault(a => a.StartsWith("start="))?[6..] ?? "0"));
        Console.WriteLine(DrillResult.Head);
        foreach (DrillResult one in all.Take(most)) Console.WriteLine(one);
        Console.WriteLine($"{all.Count} drills in {Stopwatch.GetElapsedTime(start).TotalSeconds:F0} s, silly points {all.Sum(r => r.Silly):F0}, on average {all.Average(r => r.Silly):F1}; drowned {all.Sum(r => r.Drowned)}, never came {all.Sum(r => r.Missing)}; print {all.OrderBy(r => (r.Drill, r.Unit, r.Count)).Aggregate(0UL, (sum, r) => sum * 1099511628211UL ^ r.Print):X16}");
        return 0;
    }

    /// <summary>Three groups at once over a long way: maps="Storm Coast,Malacca" [unit=] [n=20 in each group] [seeds=3] [from=1].</summary>
    private static int Marches(string[] maps, string[] units, int each, int seeds, Wit without, int first = 1)
    {
        long start = Stopwatch.GetTimestamp();
        var jobs = (from m in maps from u in units from s in Enumerable.Range(first, seeds) select (m, u, s)).ToList();
        var all = new DrillResult?[jobs.Count];
        Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n => all[n] = Drill.March(jobs[n].m, jobs[n].u, each, (ulong)jobs[n].s, without: without));
        Console.WriteLine(DrillResult.Head);
        for (int n = 0; n < all.Length; n++) if (all[n] is { } one) Console.WriteLine(one with { Drill = $"{one.Drill.Replace(" ", "")}-{jobs[n].s}" }); else Console.WriteLine($"{jobs[n]}: no room");
        DrillResult[] done = [.. all.OfType<DrillResult>()];
        Console.WriteLine($"{done.Length} marches in {Stopwatch.GetElapsedTime(start).TotalSeconds:F0} s, silly points {done.Sum(r => r.Silly):F0}; free way {done.Average(r => r.Free):F0} s, took {done.Average(r => r.Took):F0}; back and forth {done.Average(r => r.Swings):F2}; drowned {done.Sum(r => r.Drowned)}, never came {done.Sum(r => r.Missing)}");
        return 0;
    }

    /// <summary>Where everybody is, five times a second, for tools/drill_film.py.</summary>
    private static void Track(string file, string drill, string unit, int count, Wit without)
    {
        using var to = new StreamWriter(file);
        bool first = true;
        DrillResult? result = Drill.Run(drill, unit, count, world =>
        {
            if (first)
            {
                first = false;
                to.WriteLine($"map {world.Map.Wide} {world.Map.High}");
                for (int y = 0; y < world.Map.High; y++) to.WriteLine(string.Join(' ', Enumerable.Range(0, world.Map.Wide).Select(x => world.Map.Floor[y * world.Map.Width + x] / 100)));
            }
            if (world.Tick % 4 != 0) return;
            to.WriteLine($"tick {world.Tick} {world.Map.Clock.Level(world.Tick)}");
            for (int i = 0; i < world.Count; i++)
                if (world.Alive[i]) to.WriteLine($"{i} {world.Player[i]} {world.X[i]} {world.Y[i]} {world.FaceX[i]} {world.FaceY[i]} {world.TypeOf(i).Radius} {world.TypeOf(i).Reach} {world.TypeOf(i).Wide} {world.TypeOf(i).Deep} {(world.IsMoving(i) ? 1 : 0)} {(world.Aim[i] >= 0 ? 1 : 0)}");
            foreach (Wall wall in world.Walls) if (!wall.Gone) to.WriteLine($"wall {world.MiddleOf(wall).X} {world.MiddleOf(wall).Y} {(wall.Gate ? 1 : 0)}");
        }, without);
        Console.WriteLine(DrillResult.Head);
        Console.WriteLine(result);
    }
}
