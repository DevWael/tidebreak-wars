using System.Diagnostics;
using TidebreakWars.Rules;

// Runs matches without graphics and reports speed, and whether every replay ends the same.
//   dotnet run -c Release --project src/SpeedTest -- [units] [minutes] [replays]
int units = args.Length > 0 ? int.Parse(args[0]) : 300;
int minutes = args.Length > 1 ? int.Parse(args[1]) : 20;
int replays = args.Length > 2 ? int.Parse(args[2]) : 10;
int ticks = minutes * 60 * Tide.TicksPerSecond;

var results = new Result[replays];
// The first match runs alone, so its timing is not disturbed. The replays then share the processor.
results[0] = Play();
Parallel.For(1, replays, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, r => results[r] = Play());

Result first = results[0];
World world = first.World;
double[] sorted = [.. first.Times.Order()];
Console.WriteLine($"{world.Count} units, {minutes} minute match, {replays} replays");
Console.WriteLine($"  time per tick      average {sorted.Average():F2} ms, 99% under {sorted[(int)(ticks * 0.99)]:F2} ms, worst {sorted[^1]:F2} ms (limit 50 ms)");
Console.WriteLine($"  path searches      {first.Searches} ({(double)first.Searches / ticks:F1} a tick), longest queue {first.LongestQueue}");
Console.WriteLine($"  caught by water    {100.0 * world.CaughtByWater / world.UnitTicks:F3}% of unit time");
Console.WriteLine($"  stuck              {100.0 * world.Stuck / world.UnitTicks:F3}% of unit time");
Console.WriteLine($"  orders finished    {100.0 * world.OrdersDone / world.OrdersGiven:F0}% of {world.OrdersGiven}");
int same = results.Count(r => r.Fingerprint == first.Fingerprint);
Console.WriteLine($"  same result        {same} of {replays} replays, fingerprint {first.Fingerprint:X16}");
return same == replays ? 0 : 1;

Result Play()
{
    var match = new World(units, 1961);
    var times = new double[ticks];
    int searches = 0, longest = 0;
    for (int t = 0; t < ticks; t++)
    {
        long start = Stopwatch.GetTimestamp();
        match.Step();
        times[t] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        searches += match.Searches;
        longest = Math.Max(longest, match.Waiting);
    }
    return new Result(match, times, searches, longest, match.Fingerprint());
}

internal sealed record Result(World World, double[] Times, int Searches, int LongestQueue, ulong Fingerprint);
