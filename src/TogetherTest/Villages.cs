using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;

namespace TidebreakWars.TogetherTest;

/// <summary>All persons of a match in one program, with a clock of its own: so a match with bad letters takes seconds, and the same number brings the same match again.</summary>
internal static class Villages
{
    /// <summary>What the light and the weather of all matches are here.</summary>
    public static DayChoice Hour { get; set; }
    public static WeatherChoice Sky { get; set; } = WeatherChoice.Sometimes;

    /// <summary>The level of the waves, when all play survival together.</summary>
    public static BotLevel? Waves { get; set; }
    /// <summary>What they play against is the walking island, and not the waves.</summary>
    public static bool Isle { get; set; }
    /// <summary>harbour: king of the harbour. vents: a race for vents without bases.</summary>
    public static string Kind { get; set; } = "";
    /// <summary>The persons do not wait for the next wave when this is on.</summary>
    public static bool Hurry { get; set; }
    /// <summary>The mission that two play, or null: --mission=nine4two --level=Hard [--turned].</summary>
    public static StorySide? Story { get; set; }

    public static Table Table(int people, int computers, string map, StorySide? mission = null)
    {
        if ((mission ?? Story) is { } played) return played.Table();
        var frame = new MatchSetup(0, [], Map: map, Mode: MatchMode.Bases, StartMoney: 6000, Sea: SeaSpeed.Slow, SeaFrom: 300, Landmarks: true, Weather: Sky, Boons: true, Giants: true, Hour: Hour, Survival: Waves != null);
        if (Isle) frame = frame with { Survival = false, Isle = true, Map = NewCoast.SkerryBay.Title, Sea = SeaSpeed.Normal, SeaFrom = 0 };
        if (Kind == "harbour") frame = frame with { Harbour = true, SeaFrom = 0 };
        if (Kind == "vents") frame = frame with { Mode = MatchMode.Vents, Landmarks = false, Boons = false, Giants = false };
        Chair[] chairs = [.. Enumerable.Range(0, Referee.RoomOf(frame)).Select(n => new Chair(n < people ? ChairKind.Open : n < people + computers ? ChairKind.Computer : ChairKind.Closed, Waves != null ? 0 : n % 2, Level: BotLevel.Hard))];
        return new Table(frame, chairs, Waves is { } level ? new WaveSide(level) : null);
    }

    /// <summary>Who lives where, as "usual:0,1;each:2;open:3": then the match goes through imitated routers. Empty: all in one house.</summary>
    public static string Homes { get; set; } = "";

    public static int Run(int people, int computers, int matches, int until, int seed, string map, Weather weather, int speed, string story)
    {
        int failed = 0;
        for (int n = 0; n < matches; n++)
        {
            string told = Play(people, computers, until, seed + n, map, weather, speed, story);
            Console.WriteLine($"match {seed + n}: {told}");
            if (told.StartsWith("FAIL")) failed++;
        }
        Console.WriteLine(failed == 0 ? $"TOGETHER PASS {matches} of {matches}" : $"TOGETHER FAIL {failed} of {matches}");
        return failed;
    }

    public static string Play(int people, int computers, int until, int seed, string map, Weather weather, int speed, string story, bool atOnce = true, StorySide? mission = null, string? far = null)
    {
        far ??= Homes; // a test says it here: the tests run beside each other, and what one sets for all would reach the others
        long now = 0;
        long Clock() => now;
        var settings = new Settings(AtOnce: atOnce);
        var village = new Village();
        var carriers = new List<BadCarrier>();
        var all = new List<Participant>();
        var gone = new HashSet<Participant>();
        ICarrier House() { var one = new BadCarrier(village.House(), weather, seed * 31 + carriers.Count, Clock); carriers.Add(one); return one; }
        // The same friends far from each other: each house behind a router of its own, a phone book, and a code. The weather lies over every computer.
        Town? town = far == "" ? null : new Town(Clock, seed);
        (RouterKind Kind, int[] Who)[] homes = [.. far.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h => h.Split(':')).Select(h => (Enum.Parse<RouterKind>(h[0], true), h[1].Split(',').Select(int.Parse).ToArray()))];
        string[] roots = town == null ? [] : BookNode.In(town, seed: seed % 1000).Roots;
        Town.House[] built = [.. homes.Select(h => town!.Build(h.Kind))];
        TableCode code = TableCode.Draw();
        if (town != null) code.Make();
        FarCarrier Away(int who)
        {
            Town.House house = built[Array.FindIndex(homes, h => h.Who.Contains(who))];
            IPEndPoint[] beside = house.Neighbours();               // who types a code calls into his own house too
            ICarrier inner = house.Computer(out FarSettings its, roots);
            var one = new BadCarrier(inner, weather, seed * 31 + carriers.Count, Clock);
            carriers.Add(one);
            return new FarCarrier(one, code, Clock, its, beside);
        }
        ICarrier first = town == null ? House() : Away(0);
        var passports = Enumerable.Range(0, World.MostPlayers + 1).Select(n => Passport.New($"P{n}")).ToArray();
        all.Add(new Participant("P0", Session.Host(first, passports[0], Table(people, computers, map, mission), settings: settings, clock: Clock), BotLevel.Hard));
        var at = new IPEndPoint(IPAddress.Loopback, first.Port);
        Session Come(int n) => town != null ? Session.Join(Away(n), passports[n], settings, Clock) : Session.Join(House(), all.Count < people ? at : new IPEndPoint(IPAddress.Loopback, all.First(p => !gone.Contains(p) && p.Session.IsHost).Session.Port), passports[n], settings: settings, clock: Clock);
        for (int n = 1; n < people; n++) all.Add(new Participant($"P{n}", Come(n), BotLevel.Hard));
        bool paced = false;
        var events = new List<string>();
        long began = 0;
        var plan = new Story(story, all, carriers, gone, events, Come);
        for (; ; now += 5)
        {
            // The letters one after the other, so that a number brings the same match again; the rules beside each other.
            Participant[] awake = [.. all.Where(p => !gone.Contains(p))];
            town?.Look();
            foreach (Participant one in awake) one.Listen(now);
            if (awake.Count(p => p.Works) > 1) Parallel.ForEach(awake, one => one.Go(now, until)); else foreach (Participant one in awake) one.Go(now, until);
            foreach (Participant one in awake)
            {
                Session session = one.Session;
                if (session.Stage == Stage.Refused) return $"FAIL {one.Name} refused: {session.Refusal}\n{string.Join("\n", all.SelectMany(p => p.Session.Log.TakeLast(15).Select(l => p.Name + " " + l)))}";
                if (session.Stage == Stage.Table && !session.IsHost && now % 500 == 0 && !session.Table!.Chairs[session.Chair].Ready) session.Wish(session.Table.Chairs[session.Chair] with { Ready = true });
            }
            Session host = all[0].Session;
            if (host.Stage == Stage.Table && host.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) host.Start((ulong)seed);
            if (host.Stage == Stage.Playing && !paced) { host.SetPace(speed * 100, false); paced = true; began = now; }
            plan.Look(now);
            Participant[] here = [.. all.Where(p => !gone.Contains(p))];
            if (here.All(p => p.Match != null && p.Session.Stage == Stage.Playing && (p.Over || p.Match.World.Tick >= until))) break;
            if (now > 3_600_000) return $"FAIL it stands still at {string.Join(", ", here.Select(p => $"{p.Name} {p.Match?.World.Tick} {p.Session.Stage} {p.Session.Waiting}"))}\n{string.Join("\n", here.SelectMany(p => p.Session.Log.TakeLast(12).Select(l => p.Name + " " + l)))}";
        }
        Participant[] end = [.. all.Where(p => !gone.Contains(p))];
        // Every fingerprint that anybody has made, also before he had to take the state of another.
        var bad = new List<string>();
        foreach (Participant other in end.Skip(1))
        {
            foreach ((int tick, ulong print) in other.Prints) if (end[0].Prints.TryGetValue(tick, out ulong own) && own != print && !(other.Repairs > 0 || end[0].Repairs > 0)) { bad.Add($"{other.Name} at {tick}"); break; }
            // Who came in with a state has made his robots anew, and they leave notes in the map that count for nothing.
            if (end[0].FromState || other.FromState) { if (end[0].Match!.Fingerprint() != other.Match!.Fingerprint()) bad.Add($"{other.Name} at the end"); }
            else if (MatchState.Difference(end[0].Match!, other.Match!) is { } way) bad.Add($"{other.Name} at the end: {way}");
        }
        foreach (Participant other in end.Skip(1)) if (!end[0].Sunken.Until(int.MaxValue).SequenceEqual(other.Sunken.Until(int.MaxValue))) bad.Add($"{other.Name} knows of {other.Sunken.Until(int.MaxValue).Length} sunken ships and not of {end[0].Sunken.Until(int.MaxValue).Length}");
        // No order is lost and none is done twice, whoever is the host.
        foreach (Participant one in end) if (!one.WasLed && one.Loads == 1 && one.Given != one.Heard + one.Session.Unheard) bad.Add($"{one.Name} gave {one.Given} orders, {one.Heard} came back and {one.Session.Unheard} are on their way");
        string? wrong = plan.Wrong();
        if (wrong != null) bad.Add(wrong);
        Match match = end[0].Match!;
        // The replay of it comes out the same.
        var tape = Tape.Of(match, end[^1].Chronicle);
        (MatchState state, Projector projector) = Projector.Begin(tape);
        while (state.Match.World.Tick < match.World.Tick) { projector.Step(state.Match); state.Match.World.Events.Clear(); }
        if (state.Match.Fingerprint() != match.Fingerprint()) bad.Add("the replay is another match");
        double seconds = match.World.Tick / 20.0;
        string facts = $"{match.World.Tick} ticks, winner {match.Winner}, {(Enumerable.Range(0, match.World.Sides).Any(match.ShowsLast) ? "last buildings shown, " : "")}{(match.Survival is { } waves ? $"{waves.Survived} waves, " : "")}{match.Log.Count} orders ({match.Log.Count(l => match.Setup.Players[l.Command.Player].Computer == null)} of persons), {match.Log.Count(l => l.Command.Kind == OrderKind.Draw)} drawings, {end[0].Sunken.Until(int.MaxValue).Length} ships sank, {string.Join(" ", end.Select(p => p.Hands))} hands seen, {(now - began) / 1000} s, bytes/s {string.Join(" ", carriers.Select(c => $"{c.Sent / Math.Max(1.0, (now - began) / 1000.0):F0}"))}, delay {string.Join(" ", end.Select(p => $"{p.Session.Delay:F0}"))} ms, stood {string.Join(" ", end.Select(p => p.Stood))} ms{(events.Count > 0 ? "; " + string.Join("; ", events) : "")}";
        if (town != null) facts += $"; ways: {string.Join(" / ", end.Select(p => $"{p.Name} {string.Join(", ", p.Session.FarReport().Where(l => l.StartsWith("friend") && l.Contains(": ")).Select(l => l[(l.IndexOf(": ") + 2)..]))}"))}";
        foreach (Participant one in all) one.Dispose();
        return bad.Count == 0 ? "ok, " + facts : $"FAIL {string.Join("; ", bad)}, {facts}\n{string.Join("\n", all.SelectMany(p => p.Session.Log.TakeLast(15).Select(l => p.Name + " " + l)))}";
    }
}

/// <summary>What goes wrong in a match, written like "3000:cut=1;4000:mend=1;5000:leave=0;6000:back=0;7000:cheat=1". The number before it is the tick, or -2 for the moment when all build the world; the one behind it is the person.</summary>
internal sealed class Story(string text, List<Participant> all, List<BadCarrier> carriers, HashSet<Participant> gone, List<string> events, Func<int, Session> join)
{
    private readonly List<(int Tick, string What, int Who)> _steps = [.. text.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(':', '=')).Select(p => (int.Parse(p[0]), p[1], int.Parse(p[2])))];
    private int _repairs;

    public void Look(long now)
    {
        int tick = all.Where(p => !gone.Contains(p)).Max(p => p.Match?.World.Tick ?? 0);
        if (_asker != null && now % 100 == 0) foreach (Participant one in all.Where(p => !gone.Contains(p) && !p.Session.Watches)) one.Session.Answer(true);
        if (_asker is { Session.Watches: false }) _asker = null;
        // The match goes on in two halves, and he takes the key that brings him back.
        if (_parted is { Session.Reunion: { } there })
        {
            events.Add($"{_parted.Name} goes back at {now / 1000.0:F1} s, there are {there.People}");
            (Participant old, _parted) = (_parted, null);
            old.Dispose();
            gone.Add(old);
            all.Add(new Participant(old.Name, join(int.Parse(old.Name[1..])), BotLevel.Hard) { BuildsFor = 2000 });
        }
        if (_goes != null && now >= _goesAt) { _goes.Session.SetPace(_goes.Session.Percent, false); _goes = null; }
        while (_steps.Count > 0 && (_steps[0].Tick == -2 ? all.Any(p => p.Session.Stage == Stage.Loading) : tick >= _steps[0].Tick))
        {
            (_, string what, int who) = _steps[0];
            _steps.RemoveAt(0);
            events.Add($"{tick} {what} {who} at {now / 1000.0:F1} s");
            if (what == "watch") { all.Add(new Participant($"P{who}", join(who), BotLevel.Hard) { BuildsFor = 2000 }); continue; } // somebody who comes late
            Participant one = all.Last(p => p.Name == $"P{who}");
            switch (what)
            {
                case "cut": carriers[all.IndexOf(one)].Cut = true; break;
                case "ask": _asker = one; one.Session.Ask(one.Session.FreeArmies.First()); break; // for the army of a computer, and all say yes
                case "mend": carriers[all.IndexOf(one)].Cut = false; break;
                case "leave": one.Dispose(); gone.Add(one); break;
                case "crash": carriers[all.IndexOf(one)].Cut = true; gone.Add(one); break;
                case "back": all.Add(new Participant(one.Name, join(who), BotLevel.Hard) { BuildsFor = 4000 }); break;
                case "cheat": one.CheatsAt = one.Match!.World.Tick + 5; _repairs++; break;
                case "reunite": _parted = one; break; // as soon as he hears of the others again
                case "pause": one.Session.SetPace(one.Session.Percent, true); break;
                case "go": _goes = one; _goesAt = now + 5000; break; // five seconds later all go on
                case "loads": one.BuildsFor = 4000; break;
                case "late": one.TellsLate = true; break;
                case "jam": one.Jam(6000); break;
                case "crawl": one.TickTakes = 70; break; // more than a tick lasts at normal speed
                case "slow": one.MostTicks = 1; break;
                case "freeze": one.MostTicks = 0; break;
                case "thaw": one.MostTicks = 400; break;
                default: throw new ArgumentException(what);
            }
        }
    }

    private Participant? _asker, _goes, _parted;
    private long _goesAt;
    public string? Wrong() => _asker != null ? $"{_asker.Name} has got no army" : _parted != null ? $"{_parted.Name} has heard nothing of the others" : _steps.Count > 0 ? "the story was not told to its end" : all.Sum(p => p.Repairs) != _repairs ? $"{all.Sum(p => p.Repairs)} repairs instead of {_repairs}, for {string.Join(" and ", all.Where(p => p.Differed != null).Select(p => p.Differed))}" : _repairs > 0 && all.All(p => p.Differed == null) ? "nobody says in what they differed" : null;
}
