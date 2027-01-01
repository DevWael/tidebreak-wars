using System.Net;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>
/// Evenings in which everything happens at any time: friends come late, crash, go and come back, ask for armies, say yes or no, play tournaments, and the host
/// goes. Nobody plays a real match here: the match is a number that every turn changes, so two who do not agree are found at once. More of them:
/// WILD=1000 dotnet test --filter Wild, and WILD_FROM=17 for the first number.
/// WILD_STORIES=FOLDER writes down what happened in those that fail: keys are drawn by chance, so the same number is not the same evening twice.
/// </summary>
public class WildEveningTests(ITestOutputHelper output)
{
    private static int Number(string name, int usual) => int.TryParse(Environment.GetEnvironmentVariable(name), out int n) ? n : usual;

    [Fact]
    public void Wild_evenings_end_with_one_table_and_one_score()
    {
        int from = Number("WILD_FROM", 1), count = Number("WILD", 12);
        var faults = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();
        Parallel.For(from, from + count, new ParallelOptions { MaxDegreeOfParallelism = Number("WILD_BESIDE", 4) }, seed =>
        {
            using var evening = new Wild(seed);
            try { evening.Run(); }
            catch (Exception problem) { faults[seed] = problem is Fault ? problem.Message : problem.ToString(); if (Environment.GetEnvironmentVariable("WILD_STORIES") is { } folder) File.WriteAllText(Path.Combine(folder, $"{seed}.txt"), $"{faults[seed]}\n{evening.Story}"); }
        });
        foreach ((int seed, string fault) in faults.OrderBy(f => f.Key)) output.WriteLine($"{seed}: {fault}");
        Assert.True(faults.IsEmpty, $"{faults.Count} of {count}: " + string.Join("\n", faults.OrderBy(f => f.Key).Take(12).Select(f => $"{f.Key}: {f.Value}")));
    }

    private sealed class Fault(string what) : Exception(what);

    private sealed class Friend(int number, Session session, BadCarrier way)
    {
        public readonly int Number = number;
        public readonly Session Session = session;
        public readonly BadCarrier Way = way;
        public ulong Hash;
        public int Tick = -1, Builds, States;
        public Arrival? Arrival;
        public bool Counted;
        public override string ToString() => $"P{Number}";
    }

    private sealed class Wild : IDisposable
    {
        private static readonly Settings Calm = new() { AtOnce = true }; // the clock here is much quicker than the work beside it
        private readonly Random _dice;
        private readonly Village _village = new();
        private readonly List<Friend> _all = [];
        private readonly Passport[] _passports = [.. Enumerable.Range(0, 7).Select(n => Passport.New($"P{n}", "egypt"))];
        private readonly Dictionary<(ulong Seed, int Tick), (ulong Hash, Friend Who)> _prints = [];
        private readonly Dictionary<ulong, Match> _matches = [];
        private readonly List<string> _story = [];
        // Who has had turns of the old host that nobody else has got plays on with them until the new one sends him his state. So a doubt waits for that.
        private readonly List<(long Since, Friend A, int StatesA, Friend B, int StatesB, string What)> _doubts = [];
        private readonly Weather _weather;
        private long _now;
        private int _ways;
        private ulong _seeds;

        public string Story => string.Join("\n", _story) + "\n" + string.Join("\n", _all.Select(f => $"--- {f}, {f.Session.Stage} {f.Session.Refusal}\n" + string.Join("\n", f.Session.Log.TakeLast(40))));

        public Wild(int seed)
        {
            _dice = new Random(seed);
            _seeds = (ulong)seed * 1000;
            _weather = _dice.Next(3) == 0 ? new Weather(0, 0, 0, 0) : new Weather(30, 30, 40, 20);
            BadCarrier way = Way();
            Session host = Session.Host(way, _passports[0], Villages.Table(_dice.Next(2, 6), _dice.Next(0, 3), _dice.Next(2) == 0 ? "Storm Coast" : "Wadden Sea"), settings: Calm, clock: () => _now, rules: 1);
            host.Count(1000, null);
            _all.Add(new Friend(0, host, way));
            for (int n = 1, people = _dice.Next(2, 5); n < people; n++) { Come(n); Wait(900); }
            Wait(1000);
        }

        private BadCarrier Way() => new(_village.House(), _weather, 7 + _ways++, () => _now);
        private void Tell(string what) => _story.Add($"{_now} {what}");
        private Friend? Host => _all.FirstOrDefault(f => f.Session.IsHost);
        private Friend Any(Func<Friend, bool>? which = null) { Friend[] some = [.. _all.Where(which ?? (_ => true))]; return some.Length == 0 ? _all[0] : some[_dice.Next(some.Length)]; }

        private void Come(int n)
        {
            if (Host is not { } host || _all.Any(f => f.Number == n)) return;
            Tell($"P{n} comes to {host}");
            BadCarrier way = Way();
            _all.Add(new Friend(n, Session.Join(way, new IPEndPoint(IPAddress.Loopback, host.Session.Port), _passports[n], settings: Calm, clock: () => _now, rules: 1), way));
        }

        private void Wait(int ms)
        {
            for (int n = 0; n < ms; n += 10)
            {
                _now += 10;
                foreach (Friend one in _all) Look(one);
                _doubts.RemoveAll(d => d.A.States != d.StatesA || d.B.States != d.StatesB || !_all.Contains(d.A) || !_all.Contains(d.B));
                if (_doubts.Count > 0 && _now - _doubts[0].Since > 8000) throw new Fault(_doubts[0].What);
            }
            // Whoever finds nobody any more goes home. He can come again.
            foreach (Friend one in _all.Where(f => f.Session.Stage == Stage.Refused).ToArray()) { Tell($"{one} was refused: {one.Session.Refusal}"); one.Session.Dispose(); _all.Remove(one); }
        }

        private void Look(Friend one)
        {
            Session session = one.Session;
            session.Look();
            if (one.Number % 3 != 0 || _now % 4000 < 10) session.SitsDown(); // some read for longer how the last match went
            if (session.TakeArrival() is { } arrival) (one.Arrival, one.Builds) = (arrival, _dice.Next(4) == 0 ? 1500 : 200);
            if (one.Arrival is { } next && (one.Builds -= 10) <= 0)
            {
                (one.Arrival, one.States) = (null, one.States + 1);
                foreach (var key in _prints.Where(p => p.Value.Who == one).Select(p => p.Key).ToArray()) _prints.Remove(key); // he may have had turns that nobody else has got
                (one.Tick, one.Hash, one.Counted) = next.State == null ? (0, next.Setup.Seed, false) : (next.Tick, BitConverter.ToUInt64(next.State), false);
                session.Loaded();
            }
            session.TakeArmy();
            while (session.NextNews() != null) { }
            if (session.Stage != Stage.Playing || one.Tick < 0 || one.Arrival != null) return;
            for (int n = 0; n < 6 && one.Tick < Length(session.Setup!.Seed) && session.TurnFor(one.Tick) is { } turn; n++)
            {
                if (turn.Keep) session.Offer(one.Tick, BitConverter.GetBytes(one.Hash), new Chronicle());
                foreach (Command order in turn.Orders) one.Hash = unchecked((one.Hash ^ order.Player ^ (ulong)order.Units.Sum() << 8) * 1_099_511_628_211);
                foreach (Change change in turn.Changes) one.Hash = unchecked((one.Hash ^ 77 ^ change.Player ^ (ulong)change.Kind << 8) * 1_099_511_628_211);
                one.Hash = unchecked(one.Hash * 31 + 7);
                session.Took(one.Tick);
                one.Tick++;
                ulong hash = one.Hash;
                session.Did(one.Tick, () => hash);
                if (_prints.TryGetValue((session.Setup!.Seed, one.Tick), out var other) && _all.Contains(other.Who)) { if (other.Hash != hash) _doubts.Add((_now, one, one.States, other.Who, other.Who.States, $"{one} and {other.Who} do not agree at tick {one.Tick} of match {session.Setup.Seed}")); }
                else _prints[(session.Setup.Seed, one.Tick)] = (hash, one); // who is gone may have had turns that nobody else has got
            }
            if (one.Counted || one.Tick < Length(session.Setup!.Seed)) return;
            one.Counted = true;
            if (!_matches.TryGetValue(session.Setup.Seed, out Match? match))
            {
                _matches[session.Setup.Seed] = match = new Match(session.Setup);
                typeof(Match).GetProperty(nameof(Match.Winner))!.SetValue(match, (int)(session.Setup.Seed % (ulong)match.World.Sides));
            }
            session.FinishMatch(match, 2000);
            session.IsOver();
        }

        /// <summary>How long a match is, in ticks: 15 to 60 seconds.</summary>
        private static int Length(ulong seed) => 300 + (int)(seed * 2_654_435_761 % 900);

        public void Run()
        {
            for (int n = 0; n < 60; n++)
            {
                Do();
                if (_all.Count == 0) return;
                Wait(_dice.Next(5) switch { 0 => 50, 1 => 400, 2 => 1500, 3 => 4000, _ => 9000 });
                if (_all.Count == 0) return;
            }
            Rest();
        }

        private void Do()
        {
            int what = _dice.Next(100);
            Session? host = Host?.Session;
            if (what < 14) Come(_dice.Next(_passports.Length));
            else if (what < 20 && _all.Count > 2) { Friend goes = Any(); Tell($"{goes} goes{(goes.Session.IsHost ? ", the host" : "")}"); goes.Session.Dispose(); _all.Remove(goes); }
            else if (what < 25 && _all.Count > 2) { Friend goes = Any(); Tell($"{goes} crashes{(goes.Session.IsHost ? ", the host" : "")}"); goes.Way.Cut = true; _all.Remove(goes); }
            else if (what < 33) { Friend asks = Any(f => f.Session.Watches); int[] free = [.. asks.Session.FreeArmies]; if (asks.Session.Watches && free.Length > 0) { Tell($"{asks} asks for {free[0]}"); asks.Session.Ask(free[0]); } }
            else if (what < 48) { bool yes = _dice.Next(6) > 0; foreach (Friend one in _all.Where(f => f.Session.Asking != null)) { Tell($"{one} says {yes}"); one.Session.Answer(yes); } }
            else if (what < 60) foreach (Friend one in _all.Where(f => f.Session is { Stage: Stage.Playing, Watches: false })) one.Session.Give(new Command(0, OrderKind.Scatter, 0, -1, [_dice.Next(50)]));
            else if (what < 66) { if (host is { Stage: Stage.Table }) { bool on = _dice.Next(4) > 0; Tell($"tournament {on}"); host.SetTourney(on); } }
            else if (what < 69) { if (host is { Stage: Stage.Table }) Change(host); }
            else if (what < 72) { if (host is { Stage: Stage.Table, Table: { } table }) { int n = _dice.Next(table.Chairs.Length); if (table.Chairs[n].Kind != ChairKind.Person) { Tell($"chair {n} for a computer"); host.SetChair(n, new Chair(_dice.Next(2) == 0 ? ChairKind.Computer : ChairKind.Open, n)); } } }
            else if (what < 74) { Friend one = Any(); one.Session.SetPace(_dice.Next(2) == 0 ? 100 : 200, _dice.Next(3) == 0); }
            else if (what < 88) Begin();
            else { Friend one = Any(); one.Session.Again(); }
        }

        // Another coast or another kind of match.
        private void Change(Session host)
        {
            MatchSetup usual = Villages.Table(2, 0, _dice.Next(3) switch { 0 => "Storm Coast", 1 => "Wadden Sea", _ => "Great Delta" }).Frame;
            int kind = _dice.Next(6);
            Tell(kind switch { 0 => "survival", 1 => "the walking island", 2 => "a mission for two", _ => usual.Map });
            if (kind == 2) host.SetStory(new StorySide("nine4two"));
            else host.SetFrame(kind switch { 0 => usual with { Survival = true }, 1 => usual with { Isle = true, Map = NewCoast.SkerryBay.Title, Sea = SeaSpeed.Normal }, _ => usual });
        }

        private void Begin()
        {
            if (Host?.Session is not { Stage: Stage.Table } host) return;
            foreach (Friend one in _all.Where(f => f.Session is { Stage: Stage.Table, IsHost: false })) if (one.Session.Chair >= 0) one.Session.Wish(one.Session.Table!.Chairs[one.Session.Chair] with { Ready = true });
            Wait(500);
            if (Host?.Session != host || host.Stage != Stage.Table) return;
            bool can = host.Start(++_seeds);
            Tell($"{(can ? "match" : "no match")} {_seeds} with {string.Join(", ", _all)}; {host.Table!.Missing}");
        }

        // Nobody does anything any more. After a while all sit at one table, or play one match, and know the same score.
        private void Rest()
        {
            Tell("rest");
            foreach (Friend one in _all) if (one.Session.PausedBy >= 0) one.Session.SetPace(100, false);
            Wait(60_000);
            foreach (Friend one in _all) if (one.Session.PausedBy >= 0) one.Session.SetPace(100, false);
            Wait(70_000);
            if (_all.Count == 0) return;
            // All numbers were the same, or it would have ended before. So nobody may have been told that his match is another one.
            foreach (Friend one in _all) if (one.Session.Log.FirstOrDefault(l => l.Contains("not agree")) is { } wrong) throw new Fault($"{one} says without a reason: {wrong}");
            Alike("after the rest");
            if (_all.Any(f => f.Session.Stage == Stage.Playing))
            {
                if (_all.FirstOrDefault(f => f.Session.Stage == Stage.Playing && f.Tick < Length(f.Session.Setup!.Seed)) is { } stands) throw new Fault($"{stands} stands at tick {stands.Tick} of {Length(stands.Session.Setup!.Seed)}, for {string.Join(",", stands.Session.Awaited.Select(p => p.Name))} paused by {stands.Session.PausedBy}");
                Any(f => f.Session.Stage == Stage.Playing).Session.Again();
                Wait(4000);
                Alike("back at the table");
            }
            if (_all.FirstOrDefault(f => f.Session.Stage != Stage.Table) is { } missing) throw new Fault($"{missing} is not at the table but {missing.Session.Stage}");
            Table table = Host!.Session.Table!;
            foreach (Friend one in _all)
                if (table.Chairs.Count(c => c.Kind == ChairKind.Person && c.Name == one.ToString()) != 1) throw new Fault($"{one} has not one chair: {string.Join(", ", table.Chairs.Select(c => $"{c.Kind} {c.Name}"))}");
            if (table.Chairs.FirstOrDefault(c => c.Kind == ChairKind.Person && _all.All(f => f.ToString() != c.Name)) is { } ghost) throw new Fault($"nobody sits on the chair of {ghost.Name}");
        }

        private void Alike(string when)
        {
            if (_all.Count(f => f.Session.IsHost) != 1) throw new Fault($"{when} there are {_all.Count(f => f.Session.IsHost)} hosts among {string.Join(", ", _all.Select(f => $"{f} {f.Session.Stage}"))}");
            Session host = Host!.Session;
            foreach (Friend one in _all)
            {
                if (one.Session is { Stage: Stage.Loading } && host.Stage == Stage.Playing) continue; // he came in the last moment of the match, and sees the table soon
                if (one.Session.Stage != host.Stage) throw new Fault($"{when} {one} is {one.Session.Stage} and the host {host.Stage}");
                string Score(Session of) => of.Evening == null ? "none" : string.Join("; ", of.Evening.Games.Select(g => $"{g.Way} {g.Seed} {string.Join(",", g.Won.Select(k => Array.FindIndex(_passports, p => p.Print == k)))}"));
                if (one.Session.Evening is { } counted && counted.Games.SelectMany(g => g.Won).FirstOrDefault(k => counted.Find(k) == null) is > 0 and var nobody) throw new Fault($"{when} {one} knows no name for the winner {Array.FindIndex(_passports, p => p.Print == nobody)}");
                if (host.Stage == Stage.Table && Score(one.Session) != Score(host)) throw new Fault($"{when} the score of {one} is [{Score(one.Session)}] and that of the host [{Score(host)}]");
            }
        }

        public void Dispose() { foreach (Friend one in _all) one.Session.Dispose(); }
    }
}
