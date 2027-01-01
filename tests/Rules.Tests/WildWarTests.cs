using System.Net;
using TidebreakWars.Conquest;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;
using Xunit;
using Xunit.Abstractions;

namespace TidebreakWars.Rules.Tests;

/// <summary>
/// Whole wars for the coast with friends, from the first round until it is won and into the next war, over as many evenings as it takes. Friends come late, crash,
/// go at the table, in a round, or while they look at the result, the host too, and another evening somebody else opens the war with his own copy. Nobody
/// plays a real match here: a round is decided by its number. More of them: WILD_WARS=200 dotnet test --filter Wild_wars, and WILD_FROM=17 for the first number.
/// </summary>
public class WildWarTests(ITestOutputHelper output)
{
    private static int Number(string name, int usual) => int.TryParse(Environment.GetEnvironmentVariable(name), out int n) ? n : usual;

    [Fact]
    public void Wild_wars_come_to_their_end_and_everybody_has_the_same_one()
    {
        int from = Number("WILD_FROM", 1), count = Number("WILD_WARS", 4);
        var faults = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();
        var told = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();
        Parallel.For(from, from + count, new ParallelOptions { MaxDegreeOfParallelism = Number("WILD_BESIDE", 4) }, seed =>
        {
            using var war = new Wild(seed);
            try { told[seed] = war.Run(); }
            catch (Exception problem) { faults[seed] = problem is Fault ? problem.Message : problem.ToString(); if (Environment.GetEnvironmentVariable("WILD_STORIES") is { } folder) File.WriteAllText(Path.Combine(folder, $"war{seed}.txt"), $"{faults[seed]}\n{war.Story}"); }
        });
        foreach ((int seed, string what) in told.OrderBy(f => f.Key)) output.WriteLine($"{seed}: {what}");
        Assert.True(faults.IsEmpty, $"{faults.Count} of {count}: " + string.Join("\n", faults.OrderBy(f => f.Key).Take(12).Select(f => $"{f.Key}: {f.Value}")));
    }

    private sealed class Fault(string what) : Exception(what);

    private sealed class Friend(int number, Session session, BadCarrier way)
    {
        public readonly int Number = number;
        public readonly Session Session = session;
        public readonly BadCarrier Way = way;
        public int Tick = -1, Builds;
        public Arrival? Arrival;
        public bool Counted;
        public long Since;
        public override string ToString() => $"P{Number}";
    }

    private sealed class Wild : IDisposable
    {
        private const int MostSteps = 1500;
        private static readonly Settings Calm = new() { AtOnce = true };
        private readonly Random _dice;
        private readonly int _seed;
        private readonly Village _village = new();
        private readonly List<Friend> _all = [];
        private readonly Passport[] _passports = [.. Enumerable.Range(0, 6).Select(n => Passport.New($"P{n}", Country.All[n].Id))];
        private readonly Dictionary<int, Alliance>[] _kept = [.. Enumerable.Range(0, 6).Select(_ => new Dictionary<int, Alliance>())]; // the folders of all computers, by the number of the war
        private readonly Dictionary<ulong, Match> _matches = [];
        private readonly HashSet<int> _givenUp = [];
        private readonly List<string> _story = [];
        private readonly Weather _weather;
        private long _now, _again = -1;
        private int _ways, _wars, _rounds, _evenings, _apart, _ends;

        public string Story => string.Join("\n", _story) + "\n" + string.Join("\n", _all.Select(f => $"--- {f}, {f.Session.Stage} {f.Session.Refusal}\n" + string.Join("\n", f.Session.Log.TakeLast(60))));

        public Wild(int seed)
        {
            (_dice, _seed) = (new Random(seed), seed);
            _weather = _dice.Next(3) == 0 ? new Weather(0, 0, 0, 0) : new Weather(30, 30, 40, 20);
        }

        private void Tell(string what) => _story.Add($"{_now} {what}");
        private Friend? Host => _all.FirstOrDefault(f => f.Session.IsHost);
        private BadCarrier Way() => new(_village.House(), _weather, 7 + _ways++, () => _now);

        // As Wars.Keep does it: never over a copy in which more was fought.
        private void Keep(Friend one, Alliance war)
        {
            if (war.Rounds.Count == 0) return;
            if (_kept[one.Number].TryGetValue((int)war.Id, out Alliance? old) && !war.IsFurther(old)) return;
            Alliance written = Alliance.Read(war.Write()) ?? throw new Fault($"the war of {one} cannot be read again");
            written.CallOff();
            _kept[one.Number][(int)war.Id] = written;
        }

        private Session Dress(Session session, int n)
        {
            session.KeptWar = id => _kept[n].GetValueOrDefault((int)id) is { } war ? Alliance.Read(war.Write()) : null;
            session.Seats = Alliance.Seats;
            return session;
        }

        // An evening begins: somebody opens the newest war that he has, or a new one.
        private void Open(int n)
        {
            Alliance war = _kept[n].Values.LastOrDefault(w => !w.War.Over) is { } old ? Alliance.Read(old.Write())! : NewWar(n);
            Tell($"evening {++_evenings}: P{n} opens war {war.Id}, round {war.War.Round}");
            BadCarrier way = Way();
            _all.Add(new Friend(n, Dress(Session.Host(way, _passports[n], Table.OfWar(war, new Chair(ChairKind.Open, 0, _passports[n].Country, n)), settings: Calm, clock: () => _now, rules: 1), n), way));
        }

        private Alliance NewWar(int n) => Alliance.Begin((ulong)(_seed * 100 + ++_wars), _passports[n].Country, (BotLevel)_dice.Next(4));

        private void Come(int n)
        {
            if (Host is not { } host || _all.Any(f => f.Number == n)) return;
            Tell($"P{n} comes to {host}");
            BadCarrier way = Way();
            _all.Add(new Friend(n, Dress(Session.Join(way, new IPEndPoint(IPAddress.Loopback, host.Session.Port), _passports[n], settings: Calm, clock: () => _now, rules: 1), n), way));
        }

        private void Wait(int ms)
        {
            for (int n = 0; n < ms; n += 10)
            {
                _now += 10;
                foreach (Friend one in _all) Look(one);
                if (_again >= 0 && _now >= _again) { _again = -1; if (Host is { Counted: true, Session.Stage: Stage.Playing } host) { Tell($"{host} goes on"); host.Session.Again(); } }
            }
            foreach (Friend one in _all.Where(f => f.Session.Stage == Stage.Refused).ToArray()) { Tell($"{one} was refused: {one.Session.Refusal}"); End(one); }
        }

        private void End(Friend one) { _apart += one.Session.WarsApart; one.Session.Dispose(); _all.Remove(one); }

        private void Look(Friend one)
        {
            Session session = one.Session;
            session.Look();
            if (one.Number % 3 != 0 || _now % 4000 < 10) session.SitsDown(); // some read for longer how the last round went
            if (session.Stage == Stage.Table)
            {
                one.Tick = -1;
                if (session.War is { } seen) Keep(one, seen);
                if (_now % 70 == 0) session.Point((int)(_now / 1000 + one.Number) % Coast.Regions.Length, (int)(_now / 7 % Coast.Wide), (int)(_now / 11 % Coast.High));
                return;
            }
            if (session.TakeArrival() is { } arrival) (one.Arrival, one.Builds) = (arrival, _dice.Next(4) == 0 ? 1500 : 200);
            if (one.Arrival is { } next && (one.Builds -= 10) <= 0)
            {
                (one.Arrival, one.Tick, one.Counted) = (null, next.State == null ? 0 : next.Tick, false);
                session.Loaded();
            }
            while (session.NextNews() != null) { }
            if (session.Stage != Stage.Playing || one.Tick < 0 || one.Arrival != null) return;
            for (int n = 0; n < 6 && one.Tick < Length(session.Setup!.Seed) && session.TurnFor(one.Tick) is { } turn; n++)
            {
                if (turn.Keep) session.Offer(one.Tick, BitConverter.GetBytes((ulong)one.Tick), new Chronicle());
                session.Took(one.Tick);
                one.Tick++;
                ulong hash = (ulong)one.Tick;
                session.Did(one.Tick, () => hash);
            }
            if (one.Counted || one.Tick < Length(session.Setup!.Seed)) return;
            one.Counted = true;
            Match match = MatchOf(session.Setup);
            if (!session.FinishRound(match, Won(session.Setup.Seed))) throw new Fault($"{one} sees the end of round {session.Setup.War % 200}, and it does not count for him: his war is at round {session.War?.War.Round}");
            Keep(one, session.War!);
            session.IsOver();
            if (session.IsHost) _again = _now + _dice.Next(4) switch { 0 => 100, 1 => 1500, 2 => 5000, _ => 15_000 };
        }

        private Match MatchOf(MatchSetup setup)
        {
            if (_matches.TryGetValue(setup.Seed, out Match? match)) return match;
            _matches.Clear(); // each of them is large
            _matches[setup.Seed] = match = new Match(setup);
            _rounds++;
            for (int p = 0; p < setup.Players.Length; p++) (match.World.Beaten[p], match.World.Losses[p]) = ((int)(setup.Seed % 97) + p, (int)(setup.Seed % 41) + 2 * p);
            return match;
        }

        private static int Length(ulong seed) => 300 + (int)(seed * 2_654_435_761 % 900);
        private static bool Won(ulong seed) => seed * 2_654_435_761 % 100 < 76;

        public string Run()
        {
            int steps = 0;
            for (; steps < MostSteps && _ends < 2; steps++)
            {
                if (_all.Count == 0) Open(_dice.Next(_passports.Length));
                Do();
                Wait(_dice.Next(5) switch { 0 => 50, 1 => 400, 2 => 1500, 3 => 4000, _ => 9000 });
                if (Rests(steps)) Rest();
            }
            if (_all.Count > 0) Rest();
            foreach (Friend one in _all) _apart += one.Session.WarsApart;
            if (_apart > 0 && _givenUp.Count == 0) throw new Fault($"{_apart} wars apart");
            if (Environment.GetEnvironmentVariable("WILD_STORIES") is { } folder) File.WriteAllText(Path.Combine(folder, $"war{_seed}-good.txt"), Story);
            return $"{_ends} wars won and {_rounds} rounds in {_evenings} evenings and {steps} steps, {_givenUp.Count} rounds given up, {_apart} apart";

            static bool Rests(int step) => step % 25 == 24;
        }

        private void Do()
        {
            int what = _dice.Next(100);
            Friend? host = Host;
            if (what < 22) Come(_dice.Next(_passports.Length));
            else if (what < 27 && _all.Count > 0) { Friend goes = _all[_dice.Next(_all.Count)]; Tell($"{goes} goes{(goes.Session.IsHost ? ", the host" : "")}, {goes.Session.Stage}{(goes.Counted ? ", at the result" : "")}"); End(goes); }
            else if (what < 32 && _all.Count > 0) { Friend goes = _all[_dice.Next(_all.Count)]; Tell($"{goes} crashes{(goes.Session.IsHost ? ", the host" : "")}, {goes.Session.Stage}{(goes.Counted ? ", at the result" : "")}"); _apart += goes.Session.WarsApart; goes.Way.Cut = true; _all.Remove(goes); }
            else if (what < 34 && host is { Counted: false, Session: { Stage: Stage.Playing, Setup: { } setup } })
            {
                // He gives the round up for all: it is lost, whatever the others would have seen.
                Tell($"{host} gives the round up");
                _givenUp.Add(setup.War);
                if (!host.Session.FinishRound(MatchOf(setup), false)) throw new Fault("a round cannot be given up");
                Keep(host, host.Session.War!);
                host.Counted = true;
                host.Session.IsOver();
                host.Session.Again();
            }
            else if (what < 37) { if (_all.Count > 0) { Friend one = _all[_dice.Next(_all.Count)]; one.Session.SetPace(_dice.Next(2) == 0 ? 100 : 400, _dice.Next(3) == 0); } }
            else if (what < 40) { foreach (Friend one in _all) if (one.Session is { Stage: Stage.Table, Table: { } table, Chair: >= 0 and var chair }) one.Session.Wish(table.Chairs[chair] with { Colour = _dice.Next(8), Country = Country.All[_dice.Next(Country.All.Count)].Id }); }
            else if (what < 80) Begin();
            else if (host is { Counted: true }) host.Session.Again();
        }

        private void Begin()
        {
            if (Host?.Session is not { Stage: Stage.Table, War: { } war } host) return;
            if (war.War.Over)
            {
                Wait(20_000);
                if (Host?.Session != host || host.Stage != Stage.Table || !ReferenceEquals(host.War, war)) return;
                _ends++;
                Alike("at the end of the war");
                foreach (Friend one in _all) if (one.Session.War!.Rounds.Sum(r => r.Deeds.Length) != Enumerable.Range(0, war.Friends.Count).Sum(f => war.SumOf(f).Rounds)) throw new Fault($"{one} counts other rounds at the end");
                Tell($"war {war.Id} is won after {war.Rounds.Count} rounds");
                if (_dice.Next(3) == 0) { End(Host!); return; }
                _kept[Host!.Number].Remove((int)war.Id);
                host.SetWar(NewWar(Host.Number));
                Wait(2000);
                foreach (Friend one in _all.Where(f => f.Session.Stage == Stage.Table)) if (one.Session.War!.Rounds.Count > 0) throw new Fault($"{one} still sees the old war");
                return;
            }
            int[] open = [.. Coast.Regions.Select(r => r.Number).Where(r => war.War.FightFor(r) != null)];
            int region = open.OrderByDescending(r => war.War.FallAlong(r).Length + _dice.Next(3)).First();
            bool can = host.StartRound(region);
            if (!can && host.Table?.Missing == "away") { Tell("somebody still reads how the last round went"); return; }
            Tell($"{(can ? "round" : "no round")} {war.War.Round} at {region} with {string.Join(", ", _all.Select(f => $"{f} {f.Session.Stage}"))}");
            if (!can) throw new Fault($"round {war.War.Round} does not begin");
        }

        // Nobody does anything any more. After a while all sit at the map, or look at the same round, and have the same war.
        private void Rest()
        {
            Tell("rest");
            for (int n = 0; n < 2; n++)
            {
                foreach (Friend one in _all) if (one.Session.PausedBy >= 0) one.Session.SetPace(100, false);
                Wait(70_000); // whoever crashes while he loads is waited for a minute
            }
            if (_all.Count == 0) return;
            if (_all.Any(f => f.Session.Stage == Stage.Playing))
            {
                if (_all.FirstOrDefault(f => f.Session.Stage == Stage.Playing && !f.Counted) is { } stands) throw new Fault($"{stands} stands at tick {stands.Tick} of {Length(stands.Session.Setup!.Seed)}, for {string.Join(",", stands.Session.Awaited.Select(p => p.Name))} paused by {stands.Session.PausedBy}");
                Host?.Session.Again();
                Wait(4000);
            }
            Alike("after the rest");
        }

        private void Alike(string when)
        {
            if (_all.Count == 0) return;
            if (_all.Count(f => f.Session.IsHost) != 1) throw new Fault($"{when} there are {_all.Count(f => f.Session.IsHost)} hosts among {string.Join(", ", _all.Select(f => $"{f} {f.Session.Stage}"))}");
            Alliance map = Host!.Session.War!;
            foreach (Friend one in _all)
            {
                if (one.Session.Stage != Stage.Table) throw new Fault($"{when} {one} is {one.Session.Stage}");
                if (one.Session.War?.Print() != map.Print()) throw new Fault($"{when} the war of {one} is another one: round {one.Session.War?.War.Round}, that of the host {map.War.Round}");
                if (_kept[one.Number].GetValueOrDefault((int)map.Id) is { } kept && kept.IsFurther(map) && kept.Known(_passports[one.Number].Print) is not null && map.Known(_passports[one.Number].Print) != null) throw new Fault($"{when} {one} has kept round {kept.War.Round}, and round {map.War.Round} lies on the table");
                if (map.Rounds.Count > 0 && !_kept[one.Number].ContainsKey((int)map.Id)) throw new Fault($"{when} {one} has not kept the war");
            }
            Chair[] chairs = [.. Host.Session.Table!.Chairs.Where(c => c.Kind == ChairKind.Person)];
            if (chairs.Any(c => c.Away)) throw new Fault($"{when} nobody reads any more, and {chairs.First(c => c.Away).Name} is not at the table");
            if (chairs.Length != _all.Count) throw new Fault($"{when} {chairs.Length} sit at the table and {_all.Count} are here");
            if (chairs.Select(c => c.Colour).Distinct().Count() < chairs.Length || chairs.Any(c => map.IsTaken(c.Colour) || map.IsEnemy(c.Country))) throw new Fault($"{when} two have the same colour, or that of an enemy: {string.Join(", ", chairs.Select(c => $"{c.Name} {c.Colour} {c.Country}"))}");
        }

        public void Dispose() { foreach (Friend one in _all) one.Session.Dispose(); }
    }
}
