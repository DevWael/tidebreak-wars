using System.Diagnostics;
using TidebreakWars.Rules;

/// <summary>Compares the quick search for ways on large maps with one that looks everywhere: when they arrive, and what they cost.</summary>
internal static class Ways
{
    public static int Show(string name, int trips, int least)
    {
        var map = new Map(name);
        Catalogue types = Catalogue.Standard;
        var dice = new Random64(7);
        Console.WriteLine($"{trips} trips of {least} m and more on {name} for each kind and each part of the tide. Late: how much later the quick way arrives, in percent");
        foreach (string id in new[] { "halberd", "skiff-lancer", "lamplighter", "rifle-squad" })
        {
            UnitType type = types.All.FirstOrDefault(t => t.Id == id) ?? types.All.First(t => t.Mover == Mover.Foot);
            foreach (TidePhase phase in Enum.GetValues<TidePhase>())
            {
                PathFinder quick = new(map) { Margin = 100 }, whole = new(map) { Margin = 100, Everywhere = true };
                if (Environment.GetEnvironmentVariable("ONLY") is { } o && !o.Contains(id[0])) continue;
                List<PathFinder.Stop> a = [], b = [];
                var late = new List<double>();
                int none = 0, missed = 0, only = 0;
                long cells = 0, most = 0, all = 0;
                double time = 0, slowest = 0, full = 0, hope = 0;
                for (int n = 0; n < trips; n++)
                {
                    int tick = Tide.Cycle + Tide.TicksUntil(phase, 0) + (phase == TidePhase.Ebb ? 0 : 0) + dice.Next(1700), start, goal;
                    do start = dice.Next(map.Cells); while (!map.CanPark(type.Mover, start) || map.IsClosed(type.Mover, start, tick));
                    do goal = dice.Next(map.Cells); while (!map.CanPark(type.Mover, goal) || map.Region(type.Mover, goal) != map.Region(type.Mover, start) || !map.EverOpen(type.Mover, goal) || map.Between(start, goal) < least * 1000L * least * 1000);
                    long clock = Stopwatch.GetTimestamp();
                    bool one = quick.Find(0, type.Tread, type.Speed, start, goal, tick, a);
                    double took = Stopwatch.GetElapsedTime(clock).TotalMilliseconds;
                    time += took;
                    slowest = Math.Max(slowest, took);
                    cells += quick.Opened;
                    most = Math.Max(most, quick.Opened);
                    clock = Stopwatch.GetTimestamp();
                    bool other = whole.Find(0, type.Tread, type.Speed, start, goal, tick, b);
                    full += Stopwatch.GetElapsedTime(clock).TotalMilliseconds;
                    all += whole.Opened;
                    if (!one && !other) none++;
                    else if (!one) { missed++; if (Environment.GetEnvironmentVariable("SHOW") != null) Console.WriteLine($"    missed {start % map.Width},{start / map.Width} to {goal % map.Width},{goal / map.Width} at {tick}: {whole.Duration}"); }
                    else if (!other) only++;
                    else
                    {
                        late.Add(100.0 * (quick.Duration - whole.Duration) / Math.Max(1, whole.Duration));
                        hope += 100.0 * (quick.Expected - whole.Duration) / Math.Max(1, whole.Duration);
                        if (late[^1] > 15 && Environment.GetEnvironmentVariable("SHOW") != null) Console.WriteLine($"    {start % map.Width},{start / map.Width} to {goal % map.Width},{goal / map.Width} at {tick}: {quick.Duration} for {whole.Duration}, expected {quick.Expected}, opened {quick.Opened}");
                    }
                }
                late.Sort();
                if (late.Count == 0) { Console.WriteLine($"  {type.Id,-14} {phase,-8} no way at all"); continue; }
                Console.WriteLine($"  {type.Id,-14} {phase,-8} late {late.Average(),5:F1} on average, {late[late.Count * 95 / 100],5:F1} of 20, {late[^1],5:F1} at worst; blocks {quick.Looked / trips,5}, cells {cells / trips,6} (most {most,6}) for {all / trips,7}; ms {time / trips,5:F2} (most {slowest,5:F1}) for {full / trips,6:F1}; expected {hope / late.Count,4:F0}; again {quick.Again}, lost {quick.Lost}, no way {none}, missed {missed}, only quick {only}");
            }
        }
        return 0;
    }
}
