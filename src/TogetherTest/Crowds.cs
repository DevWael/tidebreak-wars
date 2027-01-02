using System.Diagnostics;
using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>Open matches with a whole crowd: many who have one, more who look, and people who come and go. All in imitated houses, on a clock of its own. docs/open-matches.md</summary>
public static partial class Crowds
{
    internal static RouterKind[] Homes { get; set; } = [RouterKind.Usual, RouterKind.Usual, RouterKind.Usual, RouterKind.Provider, RouterKind.Known, RouterKind.Wide, RouterKind.Open, RouterKind.Each];

    /// <summary>Counts what goes through the line of one house.</summary>
    private sealed class Meter(ICarrier inner, Func<long> clock) : ICarrier
    {
        public long Out, In, LettersOut, LettersIn, Most;
        private long _second, _now;
        public int Port => inner.Port;
        public void Send(IPEndPoint to, ReadOnlySpan<byte> letter)
        {
            (Out, LettersOut) = (Out + letter.Length, LettersOut + 1);
            if (clock() / 1000 != _second) (_second, _now) = (clock() / 1000, 0);
            Most = Math.Max(Most, _now += letter.Length);
            inner.Send(to, letter);
        }
        public int Receive(Span<byte> into, out IPEndPoint from) { int length = inner.Receive(into, out from); if (length >= 0) (In, LettersIn) = (In + length, LettersIn + 1); return length; }
        public void Dispose() => inner.Dispose();
    }

    /// <summary>An open match of which only the card is there: for lists that are long.</summary>
    public sealed class Stall : IDisposable
    {
        private readonly FarCarrier _far;
        private readonly byte[] _box = new byte[2048];
        internal Stall(Town town, string[] roots, Func<long> clock, OpenCard card, RouterKind kind = RouterKind.Usual) : this(new Meter(town.Build(kind).Computer(out FarSettings its, roots), clock), its, clock, card) { }
        private Stall(Meter line, FarSettings its, Func<long> clock, OpenCard card)
        {
            TableCode code = TableCode.Draw();
            code.Make();
            (Line, _far) = (line, new FarCarrier(line, code, clock, its with { LetsAllIn = false }));
            _far.Show(card, 1);
        }
        private readonly Meter Line = null!;
        public void Look() { while (_far.Receive(_box, out _) >= 0) { } }
        public void Dispose() => _far.Dispose();
        internal (long Out, long In, long LettersOut, long LettersIn, long Most) Count => (Line.Out, Line.In, Line.LettersOut, Line.LettersIn, Line.Most);
        internal long OpenLetters => _far.OpenLetters;
    }

    /// <summary>How busy the line of a host is while so many look for a match, and what they find.</summary>
    /// <param name="wrong">So many false addresses does the phone book name beside the true ones.</param>
    public static int List(int matches, int looks, int minutes, int wrong, int seed)
    {
        long now = 0;
        var wall = Stopwatch.StartNew();
        var dice = new Random(seed);
        var town = new Town(() => now, seed, wobble: 20);
        (string[] roots, BookNode[] book) = BookNode.In(town, 40, seed);
        long[] victims = new long[wrong];
        for (int n = 0; n < wrong; n++) { int who = n; IPEndPoint at = town.Stand((_, _) => { victims[who]++; return null; }); foreach (BookNode one in book) one.Lies.Add(at); }
        Stall[] stalls = [.. Enumerable.Range(0, matches).Select(n => new Stall(town, roots, () => now, new OpenCard([], $"H{n}", "Storm Coast", 1 + n % 3, 3, 3, n % 60, false), Homes[dice.Next(Homes.Length)]))];
        var all = new List<(OpenSearch Search, long Ends)>();
        var (found, first, left, asked) = (new List<int>(), new List<long>(), 0, 0L);
        var seen = new HashSet<OpenSearch>();
        var began = new Dictionary<OpenSearch, long>();
        for (; now < minutes * 60_000L; now += 20)
        {
            town.Look();
            foreach (Stall one in stalls) one.Look();
            // So many look at any time; each of them for a minute or two, and then somebody else does.
            while (now >= 15_000 && all.Count < looks * Math.Min(1, (now - 14_000) / 30_000.0))
            {
                var one = new OpenSearch(town.Build(Homes[dice.Next(Homes.Length)]).Computer(out FarSettings its, roots), 1, () => now, its);
                all.Add((one, now + dice.Next(40_000, 120_000)));
                began[one] = now;
            }
            for (int n = all.Count - 1; n >= 0; n--)
            {
                (OpenSearch one, long ends) = all[n];
                if ((now / 20 + n) % 3 == 0) one.Look();
                if (one.Found.Count > 0 && seen.Add(one)) first.Add(now - began[one]);
                if (now < ends) continue;
                (left, asked) = (left + 1, asked + one.Questions);
                found.Add(one.Found.Count);
                one.Dispose();
                all.RemoveAt(n);
            }
        }
        double seconds = now / 1000.0;
        var counts = stalls.Select(s => s.Count).ToArray();
        first.Sort(); found.Sort();
        Console.WriteLine($"{matches} open matches, {looks} who look at any time ({left} in all), {wrong} false addresses, {minutes} minutes in {wall.Elapsed.TotalSeconds:F0} s");
        Console.WriteLine($"a host sends {counts.Average(c => c.Out) / seconds:F0} bytes and {counts.Average(c => c.LettersOut) / seconds:F1} letters a second, the busiest {counts.Max(c => c.Out) / seconds:F0} and {counts.Max(c => c.LettersOut) / seconds:F1}, and never more than {counts.Max(c => c.Most)} bytes in a second; he gets {counts.Average(c => c.In) / seconds:F0} bytes a second, the busiest {counts.Max(c => c.In) / seconds:F0}");
        Console.WriteLine($"who looks sees the first match after {Part(first, 0.5) / 1000.0:F1} s (nine of ten after {Part(first, 0.9) / 1000.0:F1} s) and {Part(found, 0.5)} matches at the end, the unluckiest {found[0]}; {found.Count(f => f == 0)} of {left} saw none; {asked / (double)left:F0} questions each");
        if (wrong > 0) Console.WriteLine($"a false address gets {victims.Average():F0} letters from {left + all.Count} people, at most {victims.Max()}");
        foreach (Stall one in stalls) one.Dispose();
        bool good = found.Count(f => f == 0) <= left / 50 && counts.Max(c => c.Most) < 20_000 && (wrong == 0 || victims.Max() <= 2 * (left + all.Count + matches));
        Console.WriteLine(good ? "LIST PASS" : "LIST FAIL");
        return good ? 0 : 1;

        static long Part<T>(List<T> sorted, double part) where T : struct => sorted.Count == 0 ? -1 : Convert.ToInt64(sorted[(int)((sorted.Count - 1) * part)]);
    }

    private static readonly List<string> Notes = [];

    private sealed class Room(int number)
    {
        public readonly int Number = number;
        public readonly List<Person> In = [];
        /// <summary>When the host has left and two do not reach each other, both play on: then there are two matches, and each of them has to be one.</summary>
        public readonly List<Dictionary<int, ulong>> Lines = [];
        public readonly HashSet<string> Hosts = [];
        public long Began, Ends;
        public Participant? Any => In.Where(p => p.Plays?.Session is { Stage: Stage.Playing, IsHost: true }).Select(p => p.Plays).FirstOrDefault();
    }

    private sealed class Person(int number, Town.House home)
    {
        public readonly int Number = number;
        public readonly Town.House Home = home;
        public Meter? Line;
        public OpenSearch? Search;
        public Participant? Plays;
        public Room? Room;
        public bool IsHost, Crashes, Asked;
        public long Until;
    }

    /// <summary>Matches that run, and people who look, come in, take an army, play for some minutes, and go or are suddenly gone. At the end of each match all have had the same one, and its replay is the same too.</summary>
    public static int Hour(int matches, int people, int minutes, int seed, string map, bool brief = false)
    {
        long now = 0;
        var wall = Stopwatch.StartNew();
        var dice = new Random(seed);
        var town = new Town(() => now, seed, wobble: 15, lost: 5);
        string[] roots = BookNode.In(town, 30, seed).Roots;
        var rooms = new List<Room>();
        var bad = new List<string>();
        var ends = new SortedDictionary<string, int>();
        var (visits, armies, moved, over, replays, checks, tries, next) = (0, 0, 0, 0, 0, 0L, 0, 0);
        int told2 = 0, halves = 0;
        long hostOut = 0, hostFor = 0, hostMost = 0, longest = 0;
        void Note(string what) => ends[what] = ends.GetValueOrDefault(what) + 1;

        Room Open()
        {
            var room = new Room(next++) { Began = now, Ends = now + (brief ? dice.Next(90, 240) * 1000 : dice.Next(8, 25) * 60_000) };
            var one = new Person(1000 + room.Number, town.Build(Homes[dice.Next(Homes.Length)])) { IsHost = true, Room = room, Until = room.Ends };
            one.Line = new Meter(one.Home.Computer(out FarSettings its, roots), () => now);
            TableCode code = TableCode.Draw();
            code.Make();
            Session session = Session.Host(new FarCarrier(one.Line, code, () => now, its with { LetsAllIn = false }), Passport.New($"H{room.Number}"), Villages.Table(1, 3, map), clock: () => now, rules: 1);
            session.SetOpen(true);
            one.Plays = new Participant($"H{room.Number}", session, BotLevel.Medium);
            room.In.Add(one);
            rooms.Add(room);
            return room;
        }

        // What he had is the same as what the others had, as far as he was there.
        void Compare(Person one)
        {
            if (one.Plays?.Match == null || one.Room == null || one.Plays.Repairs > 0) return;
            bool Fits(Dictionary<int, ulong> line) => one.Plays.Prints.All(p => !line.TryGetValue(p.Key, out ulong known) || known == p.Value);
            Dictionary<int, ulong>? mine = one.Room.Lines.Where(Fits).MaxBy(l => one.Plays.Prints.Keys.Count(l.ContainsKey));
            if (mine == null && one.Room.Lines.Count < one.Room.Hosts.Count) { if (one.Room.Lines.Count > 0) { halves++; if (halves < 3) foreach (Person each in one.Room.In) Console.WriteLine($"HALF {now} match {one.Room.Number} {(each == one ? "*" : " ")}{each.Plays!.Name} {each.Plays.Session.Player} {(each.Plays.Session.IsHost ? "HOST" : "")}\n   {string.Join("\n   ", each.Plays.Session.Log.Where(l => !l.Contains("state of")).TakeLast(16).Concat(each.Plays.Session.FarReport()))}"); } one.Room.Lines.Add(mine = []); }
            foreach ((int tick, ulong print) in one.Plays.Prints)
                if (!(mine ??= one.Room.Lines[0]).TryGetValue(tick, out ulong known)) mine[tick] = print;
                else { checks++; if (known != print) { bad.Add($"match {one.Room.Number}: {one.Plays.Name} had another one at {tick}"); Tell(one.Room, one); break; } }
        }

        // What each of them knows, while it is still there.
        void Tell(Room room, Person who)
        {
            if (told2++ > 3) return;
            Console.WriteLine($"{bad[^1]}, {now / 1000.0:F1} s");
            foreach (Person one in room.In) Console.WriteLine($"  {(one == who ? "*" : " ")}{one.Plays!.Name} player {one.Plays.Session.Player} {one.Plays.Session.Stage} {(one.Plays.Session.IsHost ? "HOST" : "")} tick {one.Plays.Match?.World.Tick}, loads {one.Plays.Loads}, repairs {one.Plays.Repairs} {one.Plays.Differed}\n     {string.Join("\n     ", one.Plays.Session.Log.TakeLast(14))}");
        }

        void Leaves(Person one, string how)
        {
            Note(how);
            if (one.IsHost) (hostOut, hostMost) = (hostOut + one.Line!.Out, Math.Max(hostMost, one.Line.Most));
            Compare(one);
            one.Room?.In.Remove(one);
            if (!one.Crashes) one.Plays?.Dispose(); else one.Line?.Dispose();
            (one.Plays, one.Room, one.Crashes, one.Asked) = (null, null, false, false);
            one.Until = now + dice.Next(5, 120) * 1000;
        }

        void Close(Room room)
        {
            Person[] all = [.. room.In.Where(p => p.Plays?.Match != null)];
            foreach (Person one in all) Compare(one);
            // The replay of whoever leads the match at the end, also when he came in late.
            if (room.Any is { Match: { } match } last)
            {
                replays++;
                (MatchState state, Projector projector) = Projector.Begin(Tape.Of(match, last.Chronicle));
                while (state.Match.World.Tick < match.World.Tick) { projector.Step(state.Match); state.Match.World.Events.Clear(); }
                if (state.Match.Fingerprint() != match.Fingerprint()) bad.Add($"match {room.Number}: its replay is another one");
            }
            foreach (Person one in all) { one.Crashes = false; Leaves(one, one.IsHost ? "host at the end" : "to the end"); }
            rooms.Remove(room);
        }

        for (int n = 0; n < matches; n++) Open();
        Person[] crowd = [.. Enumerable.Range(0, people).Select(n => new Person(n, town.Build(Homes[dice.Next(Homes.Length)])) { Until = 20_000 + dice.Next(120_000) })];
        long told = 0;
        for (; now < minutes * 60_000L; now += 10)
        {
            town.Look();
            Person[] play = [.. rooms.SelectMany(r => r.In)];
            foreach (Person one in play) one.Plays!.Listen(now);
            Parallel.ForEach(play, one => one.Plays!.Go(now, int.MaxValue));
            foreach (Room room in rooms.ToArray())
            {
                foreach (Person one in room.In) if (one.Plays!.Session is { IsHost: true }) room.Hosts.Add(one.Plays.Name);
                if (room.In.FirstOrDefault(p => p.IsHost) is { } host)
                {
                    if (host.Plays!.Session.Stage == Stage.Table && now - room.Began > 3000) host.Plays.Session.Start((ulong)(seed * 1000 + room.Number));
                    if (host.Plays.Session.Stage == Stage.Playing) { hostFor += 10; }
                    if (now >= host.Until || host.Plays.Session.Stage == Stage.Refused)
                    {
                        if (host.Plays.Session.Stage == Stage.Refused) bad.Add($"match {room.Number}: its host was refused, {host.Plays.Session.Refusal}");
                        // He goes home. Whoever plays goes on without him, for some minutes.
                        if (room.In.Any(p => p != host && p.Plays!.Session is { Stage: Stage.Playing, Watches: false }) && dice.Next(3) > 0) { moved++; room.Ends = now + dice.Next(2, 6) * 60_000; Leaves(host, "host left"); }
                        else { Close(room); Open(); continue; }
                    }
                }
                if (room.Any is { Over: true }) { over++; Close(room); Open(); }
                else if (now >= room.Ends + 30_000 || room.In.Count == 0) { Close(room); Open(); }
            }
            foreach (Person one in crowd)
            {
                if (one.Plays is { } guest)
                {
                    Session session = guest.Session;
                    if (session.Stage == Stage.Refused && session.Refusal == Refusal.NoAnswer && Notes.Count < 3) Notes.Add($"{guest.Name} in match {one.Room!.Number} at {now}, {one.Room.In.Count(p => p.Plays!.Session.Stage == Stage.Playing)} play\n  " + string.Join("\n  ", session.Log.Concat(session.FarReport()).TakeLast(25)) + "\n  host\n  " + string.Join("\n  ", one.Room.In[0].Plays!.Session.FarReport().TakeLast(25)));
                    if (session.Stage == Stage.Refused) { Leaves(one, $"refused: {session.Refusal}"); continue; }
                    if (session.Stage == Stage.Playing && session.Watches && now % 1000 == 0 && session.FreeArmies.ToArray() is { Length: > 0 } free) { session.Ask(free[dice.Next(free.Length)]); if (!one.Asked) { one.Asked = true; visits++; } }
                    if (session.Stage == Stage.Playing && !session.Watches && one.Until > now + 1_000_000) { armies++; longest = Math.Max(longest, now - (one.Until - 2_000_000)); one.Until = now + dice.Next(40, 600) * 1000; }
                    if (now >= one.Until || one.Until > now + 1_000_000 && now - (one.Until - 2_000_000) > 90_000) { one.Crashes = dice.Next(4) == 0; Leaves(one, one.Until > now + 1_000_000 ? "never came in" : one.Crashes ? "suddenly gone" : "left"); }
                    continue;
                }
                if (now < one.Until) continue;
                if (one.Search == null) { one.Line = new Meter(one.Home.Computer(out FarSettings its, roots), () => now); one.Search = new OpenSearch(one.Line, 1, () => now, its); one.Until = now + dice.Next(3, 15) * 1000; continue; }
                if ((now / 10 + one.Number) % 5 == 0) one.Search.Look();
                if (now % 500 != 0 || one.Search.Found.Count == 0) { if (now > one.Until + 60_000) { Note("found nothing for a minute"); one.Search.Dispose(); one.Search = null; one.Until = now + 20_000; } continue; }
                OpenMatch match = one.Search.Found[dice.Next(one.Search.Found.Count)];
                if (rooms.FirstOrDefault(r => r.In.Any(p => p.Plays!.Name == match.Card.Host)) is not { } there) continue;
                tries++;
                string name = $"P{one.Number}.{tries}";
                one.Plays = new Participant(name, Session.Join(one.Search, match, Passport.New(name), clock: () => now, rules: 1), BotLevel.Medium);
                (one.Search, one.Room, one.Until) = (null, there, now + 2_000_000);
                there.In.Add(one);
            }
            if (now % 1000 == 0) Thread.Sleep(5);                   // a host packs his match beside the game
            if (wall.ElapsedMilliseconds >= told)
            {
                told += 20_000;
                Console.WriteLine($"{now / 60_000.0:F1} min after {wall.Elapsed.TotalSeconds:F0} s: {play.Length} play in {rooms.Count} matches, {armies} armies taken, {bad.Count} wrong");
                Console.Out.Flush();
            }
        }
        foreach (Room room in rooms.ToArray()) Close(room);
        Console.WriteLine($"{matches} open matches at a time ({next} in all) and {people} people for {minutes} minutes, in {wall.Elapsed.TotalSeconds:F0} s");
        Console.WriteLine($"{tries} pressed JOIN, {visits} saw the armies, {armies} took one (the slowest after {longest / 1000.0:F1} s), {moved} times the host left and the match went on, {halves} times in two halves that do not reach each other, {over} were won");
        Console.WriteLine($"{checks} fingerprints of two people compared, {replays} replays played; a host sent {hostOut / Math.Max(1, hostFor / 1000.0):F0} bytes a second and never more than {hostMost} in one");
        Console.WriteLine(string.Join(", ", ends.Select(e => $"{e.Key} {e.Value}")));
        foreach (string one in Notes) Console.WriteLine(one);
        foreach (string one in bad.Take(20)) Console.WriteLine(one);
        Console.WriteLine(bad.Count == 0 && armies > 0 ? "OPEN PASS" : "OPEN FAIL");
        return bad.Count == 0 && armies > 0 ? 0 : 1;
    }
}
