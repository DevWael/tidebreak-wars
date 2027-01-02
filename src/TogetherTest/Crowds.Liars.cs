using System.Diagnostics;
using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

public static partial class Crowds
{
    /// <summary>Hears what comes to one house, so that it can be said again later.</summary>
    private sealed class Ears(ICarrier inner) : ICarrier
    {
        public readonly List<(byte[] Letter, IPEndPoint From)> Heard = [];
        public int Port => inner.Port;
        public void Send(IPEndPoint to, ReadOnlySpan<byte> letter) => inner.Send(to, letter);
        public int Receive(Span<byte> into, out IPEndPoint from)
        {
            int length = inner.Receive(into, out from);
            if (length > 0) { if (Heard.Count < 800) Heard.Add((into[..length].ToArray(), from)); else if (length % 5 == 0) Heard[length * 7 % 800] = (into[..length].ToArray(), from); }
            return length;
        }
        public void Dispose() => inner.Dispose();
    }

    /// <summary>
    /// An open match and two honest guests, and for as long as somebody wants all others lie: letters with false senders, old ones once more, right locks with nonsense behind them,
    /// people who come in by the open door and say what makes no sense, also below the match. The match has to go on as if nobody was there.
    /// </summary>
    public static int Liars(int minutes, int each, int seed, string map)
    {
        long now = 0;
        var wall = Stopwatch.StartNew();
        var dice = new Random(seed);
        var town = new Town(() => now, seed, wobble: 10);
        string[] roots = BookNode.In(town, 24, seed).Roots;
        Ears ears = null!;
        (ICarrier Way, FarSettings Its) House(RouterKind kind) { ICarrier way = town.Build(kind).Computer(out FarSettings its, roots); return (way, its); }
        (ICarrier Way, FarSettings Its) first = House(RouterKind.Open);
        ears = new Ears(first.Way);
        IPEndPoint door = new(first.Its.Own!().First(), first.Way.Port);
        TableCode code = TableCode.Draw();
        code.Make();
        Session session = Session.Host(new FarCarrier(ears, code, () => now, first.Its with { LetsAllIn = false }), Passport.New("Host"), Villages.Table(1, 3, map), clock: () => now, rules: 1);
        session.SetOpen(true);
        var honest = new List<Participant> { new("Host", session, BotLevel.Medium) };
        OpenSearch Look() { (ICarrier way, FarSettings its) = House(RouterKind.Usual); return new OpenSearch(way, 1, () => now, its); }
        var liars = new List<(Participant? Seat, FarCarrier? Below, OpenSearch? Looks, long Until)>();
        var ends = new SortedDictionary<string, int>();
        var (sent, lies, thrown, longest, sum, looks) = (0L, 0L, new List<string>(), 0.0, 0.0, 0L);
        using var locks = new OpenLetter(1);
        OpenSearch? one = null;
        long played = -1, told = 0;
        int startedAt = 0;
        bool bad = false;
        for (; played < 0 ? now < 180_000 : now - played < minutes * 60_000L; now += 10)
        {
            town.Look();
            if (session.Stage == Stage.Table && now > 2000) session.Start(7);
            // First the two honest ones come in, one after the other.
            if (played < 0 && session.Stage == Stage.Playing)
            {
                if (honest.Count < 3 && one == null) one = Look();
                one?.Look();
                if (one is { Found: [var match, ..] } && honest.All(h => h.Session.IsHost || !h.Session.Watches && h.Session.Player >= 0)) { honest.Add(new Participant($"Guest{honest.Count}", Session.Join(one, match, Passport.New($"Guest{honest.Count}"), clock: () => now, rules: 1), BotLevel.Medium)); one = null; }
                foreach (Participant guest in honest.Skip(1)) if (guest.Session is { Stage: Stage.Playing, Watches: true } && now % 1000 == 0) guest.Session.Ask(guest.Session.FreeArmies.First());
                if (honest.Count == 3 && honest.All(h => !h.Session.Watches && h.Session.Stage == Stage.Playing)) (played, startedAt) = (now, honest[0].Match!.World.Tick);
                if (now % 1000 == 0) Thread.Sleep(5);
            }
            if (played >= 0)
            {
                IPEndPoint Somebody() => dice.Next(3) == 0 && ears.Heard.Count > 0 ? ears.Heard[dice.Next(ears.Heard.Count)].From : new IPEndPoint(new IPAddress([(byte)dice.Next(20, 90), 7, (byte)dice.Next(3), (byte)dice.Next(1, 250)]), dice.Next(3) == 0 ? 47816 : dice.Next(1024, 65536));
                for (int n = 0; n < each; n++)
                {
                    byte[] letter;
                    int kind = dice.Next(10);
                    if (kind < 5 && ears.Heard.Count > 20)
                    {
                        letter = [.. ears.Heard[dice.Next(ears.Heard.Count)].Letter];
                        if (kind < 3) for (int k = dice.Next(1, 4); k > 0; k--) letter[dice.Next(letter.Length)] ^= (byte)(1 << dice.Next(8));
                        if (kind == 0) letter = letter[..dice.Next(letter.Length)];
                    }
                    else if (kind < 7)
                    {
                        // The lock of the list is known to everybody who has the game.
                        var inside = new byte[kind == 5 ? OpenLetter.Plain : dice.Next(300)];
                        dice.NextBytes(inside);
                        if (inside.Length > 0) inside[0] = (byte)dice.Next(4);
                        letter = locks.Seal(inside);
                    }
                    else { letter = new byte[dice.Next(1400)]; dice.NextBytes(letter); if (letter.Length > 0) letter[0] = dice.Next(6) switch { 0 => 0xE1, 1 => 0xE2, 2 => OpenLetter.Mark, 3 => (byte)'d', 4 => (byte)'T', _ => letter[0] }; } // no text
                    town.Throw(Somebody(), door, letter);
                    sent++;
                }
                if (now % 5000 == 0 && liars.Count < 6) liars.Add((null, null, Look(), now + dice.Next(20_000, 90_000)));
                for (int n = liars.Count - 1; n >= 0; n--)
                {
                    (Participant? seat, FarCarrier? below, OpenSearch? search, long until) = liars[n];
                    if (now >= until || seat?.Session.Stage == Stage.Refused)
                    {
                        string how = seat == null ? below == null ? "found nothing" : "lied below the match" : seat.Session.Stage == Stage.Refused ? $"sent away: {seat.Session.Refusal}" : $"stayed to his end as {seat.Session.Stage}"; // no text
                        ends[how] = ends.GetValueOrDefault(how) + 1;
                        seat?.Dispose(); below?.Dispose(); search?.Dispose();
                        liars.RemoveAt(n);
                        continue;
                    }
                    if (search != null)
                    {
                        search.Look();
                        if (search.Found is [var match, ..])
                            liars[n] = dice.Next(3) == 0 ? (null, search.To(match), null, until) : (new Participant($"L{now}", Session.Join(search, match, Passport.New($"L{now}"), clock: () => now, rules: 1), BotLevel.Medium), null, null, until);
                        continue;
                    }
                    if (below != null)
                    {
                        var box = new byte[2048];
                        while (below.Receive(box, out _) >= 0) { }
                        var lie = new byte[1 + dice.Next(dice.Next(4) == 0 ? 1200 : 60)];
                        dice.NextBytes(lie);
                        lie[0] = (byte)dice.Next(11);
                        for (int k = 1; k < lie.Length && dice.Next(2) == 0; k++) lie[k] = (byte)dice.Next(3);
                        below.Shout(lie);
                        lies++;
                        continue;
                    }
                    seat!.Listen(now);
                    if (seat.Session.Stage != Stage.Playing) continue;
                    if (seat.Session.Watches && now % 1000 == 0 && seat.Session.FreeArmies.Any()) seat.Session.Ask(seat.Session.FreeArmies.First());
                    // Some talk slowly and stay long, and some say everything at once.
                    if (dice.Next(until % 3 == 0 ? 1 : 12) != 0) continue;
                    var word = new Parcel((Word)dice.Next(Enum.GetValues<Word>().Length + 2));
                    for (int k = dice.Next(9); k > 0; k--) _ = dice.Next(6) switch { 0 => word.Num(dice.Next(-3, 12)), 1 => word.Num(dice.Next(int.MinValue, int.MaxValue)), 2 => word.Byte((byte)dice.Next(256)), 3 => word.Long((ulong)dice.NextInt64()), 4 => word.Text(new string('?', dice.Next(200))), _ => word.Yes(true) };
                    seat.Session.Say(word);
                    lies++;
                    if (dice.Next(20) == 0) seat.Shout(dice.Next(2) == 0 ? FarCarrier.SaysHeLeads() : word.ToArray());
                }
            }
            (long began, TimeSpan paused) = (Stopwatch.GetTimestamp(), GC.GetTotalPauseDuration());
            try { honest[0].Listen(now); }
            catch (Exception problem) { if (thrown.Count < 5) thrown.Add(problem.ToString()); bad = true; }
            double took = (Stopwatch.GetElapsedTime(began) - (GC.GetTotalPauseDuration() - paused)).TotalMilliseconds; // the collector tidies up the matches of all of them here
            if (played >= 0) (longest, sum, looks) = (Math.Max(longest, took), sum + took, looks + 1);
            foreach (Participant guest in honest.Skip(1))
                try { guest.Listen(now); }
                catch (Exception problem) { if (thrown.Count < 5) thrown.Add($"{guest.Name}: {problem}"); bad = true; }
            Parallel.ForEach(honest, h => h.Go(now, int.MaxValue));
            if (honest.Any(h => h.Session.Stage == Stage.Refused)) { bad = true; break; }
            if (honest[0].Over) break;
            if (wall.ElapsedMilliseconds >= told) { told += 20_000; Console.WriteLine($"{now / 60_000.0:F1} min after {wall.Elapsed.TotalSeconds:F0} s: {sent} letters, {lies} lies, {liars.Count(l => l.Seat != null)} liars in the match, tick {honest[0].Match?.World.Tick}, {GC.GetTotalMemory(false) >> 20} MB"); Console.Out.Flush(); }
        }
        if (played < 0) { Console.WriteLine($"LIARS FAIL the honest ones did not come in: {string.Join(", ", honest.Select(h => $"{h.Name} {h.Session.Stage} {h.Session.Refusal}"))}"); return 1; }
        int ticks = honest[0].Match!.World.Tick - startedAt, awaited = (int)((now - played) / 50);
        foreach (Participant guest in honest.Skip(1))
        {
            if (guest.Session.Stage != Stage.Playing || guest.Session.Watches || guest.WasLed) { bad = true; thrown.Add($"{guest.Name}: {guest.Session.Stage} {guest.Session.Refusal}, led by a computer: {guest.WasLed}"); }
            foreach ((int tick, ulong print) in guest.Prints) if (honest[0].Prints.TryGetValue(tick, out ulong own) && own != print) { bad = true; thrown.Add($"{guest.Name} had another match at {tick}"); break; }
        }
        bad |= ticks < awaited * 0.98;
        Console.WriteLine($"{(now - played) / 60_000.0:F1} minutes in {wall.Elapsed.TotalSeconds:F0} s: {sent} false letters, {lies} lies of {ends.Values.Sum()} liars; {ticks} ticks of {awaited}{(honest[0].Over ? ", it was won" : "")}; a look of the host takes {sum / looks:F2} ms, the longest {longest:F0}");
        Console.WriteLine(string.Join(", ", ends.Select(e => $"{e.Key} {e.Value}")));
        foreach (string what in thrown) Console.WriteLine(what);
        if (bad) foreach (Participant h in honest) Console.WriteLine($"{h.Name}\n  {string.Join("\n  ", h.Session.Log.TakeLast(20))}");
        Console.WriteLine(bad ? "LIARS FAIL" : "LIARS PASS");
        return bad ? 1 : 0;
    }
}
