using TidebreakWars.Rules;

/// <summary>
/// Plays each match twice: as it is, and with the halves of the map exchanged and the other player first. When nothing in
/// the code prefers a side, both are the same match the other way round. Shows when and with whom they part.
/// </summary>
internal static class Mirror
{
    public static int Show(string map, SeaSpeed sea, MatchMode mode, BotLevel level, int count, int ticks, ParallelOptions parallel)
    {
        var lines = new string[count];
        Parallel.For(0, count, parallel, n =>
        {
            MatchSetup setup = MatchSetup.Duel((ulong)n + 1, level, level) with { Map = map, Sea = sea, Mode = mode };
            Match one = new(setup with { First = 0 }), other = new(setup with { First = 1, Turned = true });
            lines[n] = $"  seed {n + 1,3}: the same for {ticks} ticks";
            for (int t = 0; t < ticks; t++)
            {
                one.Step();
                other.Step();
                List<string> a = Units(one, false), b = Units(other, true);
                if (a.SequenceEqual(b)) continue;
                lines[n] = $"  seed {n + 1,3}: tick {one.World.Tick,5}  {string.Join(" ; ", a.Except(b).Take(2))}  <>  {string.Join(" ; ", b.Except(a).Take(2))}";
                break;
            }
        });
        Console.WriteLine($"{map}, {sea}, {mode}, {level}");
        foreach (string line in lines) Console.WriteLine(line);
        return 0;
    }

    private static List<string> Units(Match match, bool turned)
    {
        World w = match.World;
        int wide = w.Map.Wide * Map.CellSize, high = w.Map.High * Map.CellSize;
        return [.. Enumerable.Range(0, w.Count).Where(i => w.Alive[i]).Select(i => $"{w.TypeOf(i).Id} of {(turned ? 1 - w.Team[i] : w.Team[i])} at {(turned ? wide - w.X[i] : w.X[i])},{(turned && !w.Map.Plan.Facing ? high - w.Y[i] : w.Y[i])} health {w.Health[i]}").Order(StringComparer.Ordinal)];
    }
}
