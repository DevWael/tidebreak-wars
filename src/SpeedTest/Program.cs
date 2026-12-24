using System.Diagnostics;
using TidebreakWars.Rules;

// Runs matches without graphics.
//   dotnet run -c Release --project src/SpeedTest -- crowd [units] [minutes] [replays]   speed, and whether replays agree
//   dotnet run -c Release --project src/SpeedTest -- bots [matches] [blue level] [red level]   computer against computer
string mode = args.Length > 0 ? args[0] : "crowd";
int Number(int index, int normal) => args.Length > index ? int.Parse(args[index]) : normal;
var parallel = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) };
return mode == "bots" ? Bots(Number(1, 20), Level(2), Level(3)) : Crowds(Number(1, 300), Number(2, 20), Number(3, 10));

BotLevel Level(int index) => args.Length > index ? Enum.Parse<BotLevel>(args[index], true) : BotLevel.Medium;

int Crowds(int units, int minutes, int replays)
{
    int ticks = minutes * 60 * Tide.TicksPerSecond;
    var results = new (Crowd Crowd, double[] Times, int Searches, int LongestQueue)[replays];
    // The first match runs alone, so its timing is not disturbed. The replays then share the processor.
    results[0] = Play();
    Parallel.For(1, replays, parallel, r => results[r] = Play());
    var first = results[0];
    World world = first.Crowd.World;
    ulong print = world.Fingerprint();
    double[] sorted = [.. first.Times.Order()];
    Console.WriteLine($"{world.Count} units, {minutes} minute match, {replays} replays");
    Console.WriteLine($"  time per tick      average {sorted.Average():F2} ms, 99% under {sorted[(int)(ticks * 0.99)]:F2} ms, worst {sorted[^1]:F2} ms (limit 50 ms)");
    Console.WriteLine($"  path searches      {first.Searches} ({(double)first.Searches / ticks:F1} a tick), longest queue {first.LongestQueue}");
    Console.WriteLine($"  caught by water    {100.0 * world.CaughtByWater / world.UnitTicks:F3}% of unit time");
    Console.WriteLine($"  stuck              {100.0 * world.Stuck / world.UnitTicks:F3}% of unit time");
    Console.WriteLine($"  hulls overlap      {world.Overlap / world.UnitTicks} mm on average");
    Console.WriteLine($"  orders finished    {100.0 * world.OrdersDone / first.Crowd.OrdersGiven:F0}% of {first.Crowd.OrdersGiven}");
    int same = results.Count(r => r.Crowd.World.Fingerprint() == print);
    Console.WriteLine($"  same result        {same} of {replays} replays, fingerprint {print:X16}");
    return same == replays ? 0 : 1;

    (Crowd, double[], int, int) Play()
    {
        var crowd = new Crowd(units, 1961);
        var times = new double[ticks];
        int searches = 0, longest = 0;
        for (int t = 0; t < ticks; t++)
        {
            long start = Stopwatch.GetTimestamp();
            crowd.Step();
            times[t] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            searches += crowd.World.Searches;
            longest = Math.Max(longest, crowd.World.Waiting);
        }
        return (crowd, times, searches, longest);
    }
}

int Bots(int count, BotLevel blue, BotLevel red)
{
    var results = new Match[count];
    Parallel.For(0, count, parallel, n =>
    {
        var match = new Match((ulong)n + 1);
        match.AddBot(0, blue);
        match.AddBot(1, red);
        while (match.Winner < 0 && match.World.Tick < 40 * 60 * Tide.TicksPerSecond) match.Step();
        results[n] = match;
    });
    double Minutes(Match m) => m.World.Tick / 60.0 / Tide.TicksPerSecond;
    double Each(Func<Match, double> value) => results.Average(value);
    Console.WriteLine($"{count} matches, {blue} against {red}");
    Console.WriteLine($"  blue wins          {100.0 * results.Count(m => m.Winner == 0) / count:F0}%   not finished {results.Count(m => m.Winner < 0)}");
    Console.WriteLine($"  length             {results.Min(Minutes):F1} to {results.Max(Minutes):F1} minutes, average {Each(Minutes):F1}");
    Console.WriteLine($"  final score        winner {Each(m => m.Points.Max() / 20.0):F0}, loser {Each(m => m.Points.Min() / 20.0):F0}");
    Console.WriteLine($"  vents change hands {Each(m => m.VentsTaken.Sum()):F0} times, lead changes {Each(m => m.LeadChanges):F1}");
    Console.WriteLine($"  lost in battle     {Each(m => m.World.LostInBattle.Sum()):F0} units");
    Console.WriteLine($"  lost to water      {Each(m => m.World.LostToWater.Sum()):F1} units; caught: tanks {Each(m => 100.0 * m.World.CaughtByKind[0] / m.World.UnitTicks):F2}%, ships {Each(m => 100.0 * m.World.CaughtByKind[2] / m.World.UnitTicks):F2}% of all unit time");
    Console.WriteLine($"  stuck              {Each(m => 100.0 * m.World.Stuck / m.World.UnitTicks):F1}% of unit time, hulls overlap {Each(m => m.World.Overlap / (double)m.World.UnitTicks):F0} mm");
    return 0;
}
