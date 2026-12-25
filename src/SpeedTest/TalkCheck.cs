using TidebreakWars.Commanders;
using TidebreakWars.Rules;

/// <summary>How often and when the enemy commanders speak: whole matches of computers, heard from the side of the first.</summary>
internal static class TalkCheck
{
    public static int Show(int count, string map, SeaSpeed sea, bool bases, bool story, ParallelOptions parallel)
    {
        var heard = new (int Minutes, string Country, List<(int Tick, Line Line)> Lines)[count];
        Parallel.For(0, count, parallel, n =>
        {
            ulong seed = (ulong)n + 1;
            // Every country is the enemy equally often, each against somebody of the other union.
            Country enemy = Country.All[n % Country.All.Count];
            Country[] others = [.. Country.All.Where(c => c.Union != enemy.Union)];
            MatchSetup setup = (bases ? MatchSetup.Bases(seed, BotLevel.Medium, n % 3 == 0 ? BotLevel.Easy : BotLevel.Medium) : MatchSetup.Duel(seed, BotLevel.Medium, BotLevel.Medium)).With(others[n / Country.All.Count % others.Length].Id, enemy.Id) with { Map = map, Sea = sea };
            var match = new Match(setup);
            match.World.KeepEvents = true;
            var talk = new Talk(match, 0);
            var lines = new List<(int, Line)>();
            while (match.Winner < 0 && match.World.Tick < 90 * 60 * Tide.TicksPerSecond)
            {
                match.Step();
                Event[] noticed = [.. match.World.Events.Where(e => match.World.Views[0].Notices(e))];
                match.World.Events.Clear();
                if (talk.Look(match, noticed, new TalkMoment(1.0 / Tide.TicksPerSecond, 1, true, true)) is { } said) lines.Add((match.World.Tick, said.Line));
            }
            if (talk.LastWord(match) is { } last) lines.Add((match.World.Tick, last.Line));
            heard[n] = (match.World.Tick / Tide.TicksPerSecond / 60, enemy.Id, lines);
        });
        foreach (var (minutes, country, lines) in story ? heard : [])
        {
            Console.WriteLine($"{country}, {minutes} minutes");
            foreach ((int tick, Line line) in lines) Console.WriteLine($"  {tick / Tide.TicksPerSecond / 60,2}:{tick / Tide.TicksPerSecond % 60:00}  {Commander.NameOf(line.On),-10} {line.Text}");
        }
        Console.WriteLine($"{count} matches {(bases ? "with bases" : "for the vents")} on {map}, sea {sea}: {heard.Average(h => h.Minutes):F0} minutes, {heard.Average(h => h.Lines.Count):F1} lines, from {heard.Min(h => h.Lines.Count)} to {heard.Max(h => h.Lines.Count)}");
        Console.WriteLine("  lines in a match   " + string.Join("  ", heard.GroupBy(h => h.Lines.Count).OrderBy(g => g.Key).Select(g => $"{g.Key}: {g.Count()}")));
        Console.WriteLine("  in each third      " + string.Join("  ", Enumerable.Range(0, 3).Select(third => heard.Sum(h => h.Lines.SkipLast(1).Count(l => Math.Min(2, l.Tick * 3 / Math.Max(1, h.Lines[^1].Tick)) == third)))));
        Console.WriteLine($"  shortest pause     {heard.SelectMany(h => h.Lines.SkipLast(1).Zip(h.Lines.SkipLast(1).Skip(1), (a, b) => b.Tick - a.Tick)).DefaultIfEmpty().Min() / Tide.TicksPerSecond} s");
        Occasion[] all = Enum.GetValues<Occasion>();
        Console.WriteLine($"  {"of 100 matches",-14}{string.Concat(all.Select(o => $"{Commander.NameOf(o),10}"))}");
        foreach (var group in heard.GroupBy(h => h.Country)) Console.WriteLine($"  {group.Key,-14}{string.Concat(all.Select(o => $"{100 * group.Sum(h => h.Lines.Count(l => l.Line.On == o)) / group.Count(),10}"))}");
        return 0;
    }
}
