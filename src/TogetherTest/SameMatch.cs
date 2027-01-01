using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.TogetherTest;

/// <summary>The replays that two computers have kept of one match: the same orders in the same ticks, and the same fingerprint in every minute. It asks no program, only the files that players have.</summary>
internal static class SameMatch
{
    public static int Compare(string first, string second)
    {
        (SaveTrouble Trouble, ReplayHead? Head, Tape? Tape)[] both = [.. new[] { first, second }.Select(f => Open(File.ReadAllBytes(f)))];
        foreach (var one in both) if (one.Tape == null) { Console.WriteLine($"cannot be read: {one.Trouble}"); return 2; }
        (Tape a, Tape b) = (both[0].Tape!, both[1].Tape!);
        int minutes = Math.Min(a.Chronicle.Prints.Count, b.Chronicle.Prints.Count), ticks = Math.Min(both[0].Head!.Ticks, both[1].Head!.Ticks);
        int other = Enumerable.Range(0, minutes).FirstOrDefault(n => a.Chronicle.Prints[n] != b.Chronicle.Prints[n], -1);
        string[] mine = Orders(a, ticks), his = Orders(b, ticks);
        int order = Enumerable.Range(0, Math.Max(mine.Length, his.Length)).FirstOrDefault(n => n >= mine.Length || n >= his.Length || mine[n] != his[n], -1);
        bool same = other < 0 && order < 0 && minutes > 0 && both[0].Head!.Map == both[1].Head!.Map;
        Console.WriteLine($"{(same ? "SAME" : "NOT THE SAME")}: {both[0].Head!.Map}, {both[0].Head!.Ticks} and {both[1].Head!.Ticks} ticks, {minutes} fingerprints{(other < 0 ? "" : $", the first other one at minute {other}")}, {mine.Length} and {his.Length} orders{(order < 0 ? "" : $", the first other one is number {order}: {mine.ElementAtOrDefault(order)} and {his.ElementAtOrDefault(order)}")}");
        return same ? 0 : 1;
    }

    // The finished game is another build of the same rules: each file is read as what it says it is.
    private static (SaveTrouble, ReplayHead?, Tape?) Open(byte[] file) => ReplayFile.Open(file, ReplayFile.Front(new MemoryStream(file)).Head?.Build ?? "");

    private static string[] Orders(Tape tape, int ticks) => [.. tape.Orders.Where(o => o.Tick < ticks).Select(o => $"{o}")];
}
