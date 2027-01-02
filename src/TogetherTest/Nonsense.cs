using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>Throws nonsense at an open table for as long as somebody wants, over real sockets: random letters, real ones with changes, old ones again, and a phone book that lies. docs/far-friends.md</summary>
public static class Nonsense
{
    private sealed class Listens(ICarrier inner) : ICarrier
    {
        public readonly List<byte[]> Heard = [];
        public int Port => inner.Port;
        public void Send(IPEndPoint to, ReadOnlySpan<byte> letter) => inner.Send(to, letter);
        public int Receive(Span<byte> into, out IPEndPoint from) { int length = inner.Receive(into, out from); if (length > 0) { if (Heard.Count < 500) Heard.Add(into[..length].ToArray()); else if (length % 7 == 0) Heard[length % 500] = into[..length].ToArray(); } return length; }
        public void Dispose() => inner.Dispose();
    }

    public static int Run(double minutes, int each)
    {
        var dice = new Random(4);
        var clock = Stopwatch.StartNew();
        // A phone book of liars: each answers, and most answers are damaged or send us to somebody else.
        UdpClient[] book = [.. Enumerable.Range(0, 12).Select(_ => new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))];
        BookNode[] nodes = [.. Enumerable.Range(0, 12).Select(n => new BookNode(n))];
        string roots = string.Join(",", book.Select(b => b.Client.LocalEndPoint!.ToString()));
        var settings = new FarSettings { LetsAllIn = true, Roots = roots.Split(','), Everywhere = true, CallsHouse = false };
        TableCode code = TableCode.Draw();
        code.Make();
        var ears = new Listens(new UdpCarrier(onlyHere: true));
        Table table = Villages.Table(4, 0, "Storm Coast");
        using Session host = Session.Host(new FarCarrier(ears, code, settings: settings with { LetsAllIn = false }), Passport.New("Host"), table, rules: 1);
        using Session guest = Session.Join(new FarCarrier(new UdpCarrier(onlyHere: true), code, settings: settings, knocks: [new IPEndPoint(IPAddress.Loopback, host.Port)]), Passport.New("Guest"), rules: 1);
        var at = new IPEndPoint(IPAddress.Loopback, host.Port);
        for (int n = 0; n < 1000 && guest.Stage != Stage.Table; n++) { host.Look(); guest.Look(); foreach (FarKnock knock in host.Knocks) host.Answer(knock, true); Thread.Sleep(10); }
        // Strangers who know the code and have changed their program: what they say has the right lock and makes no sense. Nobody lets them in.
        FarCarrier Liar() => new(new UdpCarrier(onlyHere: true), code, settings: new FarSettings(), knocks: [at]) { Leads = dice.Next(3) == 0, Called = "Liar" };
        FarCarrier[] liars = [.. Enumerable.Range(0, 4).Select(_ => Liar())];
        var box = new byte[2048];
        long changed = 0, lies = 0;
        UdpClient[] bad = [.. Enumerable.Range(0, 8).Select(_ => new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))];
        long sent = 0, answers = 0, answered = 0, told = 0;
        double longest = 0, sum = 0;
        long looks = 0, memory = 0;
        while (clock.Elapsed.TotalMinutes < minutes)
        {
            for (int n = 0; n < each; n++)
            {
                byte[] letter;
                if (n % 2 == 0 && ears.Heard.Count > 20)
                {
                    letter = [.. ears.Heard[dice.Next(ears.Heard.Count)]];
                    if (n % 4 == 0) for (int k = dice.Next(1, 4); k > 0; k--) letter[dice.Next(letter.Length)] ^= (byte)(1 << dice.Next(8));
                    if (n % 12 == 0) letter = letter[..dice.Next(letter.Length)];
                }
                else { letter = new byte[dice.Next(1400)]; dice.NextBytes(letter); if (letter.Length > 0) letter[0] = (dice.Next(5)) switch { 0 => 0xE1, 1 => 0xE2, 2 => (byte)'d', 3 => (byte)'T', _ => letter[0] }; }
                bad[n % bad.Length].Send(letter, at);
                sent++;
            }
            foreach (UdpClient one in bad) while (one.Available > 0) { IPEndPoint? from = null; answers++; answered += one.Receive(ref from).Length; }
            for (int n = 0; n < book.Length; n++)
                while (book[n].Available > 0)
                {
                    IPEndPoint? from = null;
                    byte[] question = book[n].Receive(ref from);
                    if (nodes[n].Answer(question, from) is not { } answer) continue;
                    for (int k = dice.Next(4); k > 0; k--) answer[dice.Next(answer.Length)] = (byte)dice.Next(256);
                    if (dice.Next(3) > 0) book[n].Send(answer, from);
                }
            foreach (FarCarrier liar in liars)
            {
                while (liar.Receive(box, out _) >= 0) { }
                var lie = new byte[1 + dice.Next(dice.Next(4) == 0 ? 1200 : 60)];
                dice.NextBytes(lie);
                lie[0] = (byte)dice.Next(11);
                for (int k = 1; k < lie.Length && dice.Next(2) == 0; k++) lie[k] = (byte)dice.Next(3); // small numbers are read further
                liar.Shout(lie);
                lies++;
            }
            if (clock.ElapsedMilliseconds - changed > 3000) { changed = clock.ElapsedMilliseconds; int n = dice.Next(liars.Length); liars[n].Dispose(); liars[n] = Liar(); }
            long began = Stopwatch.GetTimestamp();
            host.Look();
            double took = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
            (longest, sum, looks) = (Math.Max(longest, took), sum + took, looks + 1);
            guest.Look();
            if (clock.ElapsedMilliseconds > told)
            {
                told += (long)Math.Clamp(minutes * 6000, 5000, 300_000);
                memory = GC.GetTotalMemory(true) / 1024;
                Console.WriteLine($"{clock.Elapsed.TotalMinutes:F1} min: {sent} letters and {lies} lies, {answers} answers with {answered} bytes, a look takes {sum / looks:F2} ms, the longest {longest:F1}, {memory} KB, {host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person)} at the table");
                Console.Out.Flush();
            }
            Thread.Sleep(10);
        }
        foreach (FarCarrier liar in liars) liar.Dispose();
        bool good = host.Table!.Chairs.Count(c => c.Kind == ChairKind.Person) == 2 && guest.Stage == Stage.Table;
        Console.WriteLine(good ? "NONSENSE PASS" : $"NONSENSE FAIL {guest.Stage} {guest.Refusal}\n{string.Join("\n", host.FarReport())}");
        return good ? 0 : 1;
    }
}
