using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>Two friends behind every two kinds of router: who meets, how quickly, and by which way. docs/far-friends.md</summary>
public static class FarPairs
{
    public static readonly (string Name, RouterKind Kind, bool Six)[] Houses =
    [
        ("open", RouterKind.Open, false), ("wide", RouterKind.Wide, false), ("known", RouterKind.Known, false), ("usual", RouterKind.Usual, false), ("provider", RouterKind.Provider, false),
        ("counting", RouterKind.Counting, false), ("each", RouterKind.Each, false), ("provider each", RouterKind.ProviderEach, false), ("usual, IPv6", RouterKind.Usual, true), ("each, IPv6", RouterKind.Each, true), ("deaf", RouterKind.Deaf, false),
    ];

    /// <summary>The time in milliseconds until the guest sits at the table of the host, or -1, and what both wrote down.</summary>
    public static (long After, string[] Notes, long Letters) Meet((string, RouterKind Kind, bool Six) one, (string, RouterKind Kind, bool Six) other, int seed)
    {
        long now = 0;
        var town = new Town(() => now, seed);
        (string[] roots, BookNode[] book) = BookNode.In(town, seed: seed);
        TableCode code = TableCode.Draw();
        code.Keys.Wait();
        FarCarrier Way(RouterKind kind, bool six) { ICarrier inner = town.Build(kind, six).Computer(out FarSettings settings, roots); return new FarCarrier(inner, code, () => now, settings); }
        using Session host = Session.Host(Way(one.Kind, one.Six), Passport.New("Host"), Villages.Table(2, 0, "Storm Coast"), clock: () => now, rules: 1);
        void Step() { now += 5; town.Look(); host.Look(); }
        while (now < 7000 + seed * 137) Step(); // the friend comes later
        long began = now;
        using Session guest = Session.Join(Way(other.Kind, other.Six), Passport.New("Guest"), clock: () => now, rules: 1);
        while (guest.Stage == Stage.Knocking) { Step(); guest.Look(); }
        long after = guest.Stage == Stage.Table ? now - began : -1;
        return (after, [.. host.FarReport(), "---", .. guest.FarReport()], book.Sum(b => (long)b.Asked));
    }

    public static int Run(int times)
    {
        Console.WriteLine("| | " + string.Join(" | ", Houses.Select(h => h.Name)) + " |");
        Console.WriteLine("| --- |" + string.Concat(Houses.Select(_ => " --- |")));
        foreach (var one in Houses)
        {
            string[] row = [.. Houses.AsParallel().AsOrdered().Select(other =>
            {
                long[] all = [.. Enumerable.Range(1, times).Select(n => Meet(one, other, n).After)];
                int met = all.Count(a => a >= 0);
                return met == 0 ? "–" : $"{(met < times ? $"{met}/{times}, " : "")}{all.Where(a => a >= 0).Average() / 1000:F1} s";
            })];
            Console.WriteLine($"| {one.Name} | {string.Join(" | ", row)} |");
        }
        return 0;
    }
}
