using System.Diagnostics;
using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

// A match by a code: host --code=772234 --roots=ADDRESS:PORT,… [--router] [--near] [--ways], and join with the same code. book --nodes=20 --at=45.9.0.1: a phone book of our own. Both for tools/routers.py
// check [--time=50] [--out=FILE]: does this network find a friend far away? For tools/far_check.sh
// Nonsense at an open table, in minutes: nonsense --time=60 [--each=60]
// Matches of several programs without a window: docs/together.md.
//   host --port=47816 --people=2 --computers=2 [--minutes=30] [--speed=16] [--seed=1] [--map="Storm Coast"] [--weather=DELAY,WOBBLE,LOST,TWICE] [--hour=night] [--sky=often] [--out=FILE]
//   join --at=127.0.0.1:47816 [...]
//   ... --do="400:pause;900:speed=400;1500:again;2000:leave" [--again=2] [--tick=70] [--builds=4000] [--stranger] [--longest=300]     what this person does at which tick, how many matches in a row, ms for each tick and to build the world,
//                                                    rules that nobody else has, seconds of the clock at most. tools/breaker.py uses it
//   routers [--times=3]                                two friends behind every two kinds of router: who meets. pair --one=usual --other=each: one of them, with its notes. docs/far-friends.md
//   village --homes="usual:0,1;each:2;open:3"              the same matches from many houses with a code: who lives behind which router
//   open --matches=20 --looks=100 --minutes=60             open matches, and people who look for one, come and go. open --list --matches=100 --looks=1000 --minutes=5 [--false=100]: only the list, and how busy the line of a host is. --easy: without the routers that give everybody another door. --brief: the hosts leave after two minutes. open --liars --minutes=30: nonsense at a match that runs. docs/open-matches.md
//   prints FILE FILE                                  two replays of one match, one of each computer: did both have the same match? tools/friends.py prints
//   village --people=2 --computers=2 --matches=50     all of them in one program, on a clock of its own
//   war --people=3 --rounds=6 --wars=5 --minutes=2          the war for the coast together: rounds of so many minutes, and the table between them. --last: only its last battle
//   ... --waves=Medium [--hurry]                        survival together instead of a match against each other
//   ... --kind=harbour|vents                         another kind of match
//   ... --isle=Medium                                  the walking island
//   ... --mission=nine4two --level=Hard [--turned]     a mission for two
string Text(string name, string usual) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..] ?? usual;
int Number(string name, int usual) => int.Parse(Text(name, $"{usual}"));
int people = Number("people", 2), computers = Number("computers", 2), minutes = Number("minutes", 30), speed = Number("speed", 16);
int[] sky = [.. Text("weather", "0,0,0,0").Split(',').Select(int.Parse)];
Villages.Hour = Enum.Parse<DayChoice>(Text("hour", "Day"), true);
Villages.Sky = Enum.Parse<WeatherChoice>(Text("sky", "Sometimes"), true); // the weather of the match, not of the network
Villages.Isle = Text("isle", "") != "";
Villages.Waves = Text(Villages.Isle ? "isle" : "waves", "") is { Length: > 0 } level ? Enum.Parse<BotLevel>(level, true) : null;
Villages.Story = Text("mission", "") is { Length: > 0 } mission ? new StorySide(mission, Enum.Parse<BotLevel>(Text("level", "Medium"), true), args.Contains("--turned")) : null;
Villages.Kind = Text("kind", "");
Villages.Homes = Text("homes", "");
Villages.Hurry = args.Contains("--hurry");
var weather = new Weather(sky[0], sky[1], sky[2], sky[3]);
if (args.Contains("--easy")) Crowds.Homes = [.. Crowds.Homes.Where(h => h != RouterKind.Each)]; // no house whose router gives everybody another door
int until = Number("ticks", minutes * 60 * Tide.TicksPerSecond);

return args.FirstOrDefault() switch
{
    "host" => One(true),
    "join" => One(false),
    "village" => Villages.Run(people, computers, Number("matches", 1), until, Number("seed", 1), Text("map", "Storm Coast"), weather, speed, Text("story", "")),
    "prints" => SameMatch.Compare(args[1], args[2]),
    "war" => WarVillages.Run(people, Number("rounds", 4), until, Number("wars", 1), Number("seed", 1), weather, speed, Text("story", ""), args.Contains("--last")),
    "routers" => FarPairs.Run(Number("times", 3)),
    "pair" => Pair(),
    "nonsense" => Nonsense.Run(double.Parse(Text("time", "1"), System.Globalization.CultureInfo.InvariantCulture), Number("each", 60)),
    "open" => args.Contains("--liars") ? Crowds.Liars(minutes, Number("each", 4), Number("seed", 1), Text("map", "Sunken Harbour")) : args.Contains("--list") ? Crowds.List(Number("matches", 100), Number("looks", 1000), minutes, Number("false", 0), Number("seed", 1)) : Crowds.Hour(Number("matches", 20), Number("looks", 100), minutes, Number("seed", 1), Text("map", "Sunken Harbour"), args.Contains("--brief")),
    "book" => Book(),
    "check" => FarCheck.Run(Text("roots", "").Split(',', StringSplitOptions.RemoveEmptyEntries), Number("time", 50), Text("out", "together.txt")),
    _ => Usage(),
};

int Pair()
{
    (string, RouterKind, bool) House(string name) => FarPairs.Houses.First(h => h.Name == name);
    (long after, string[] notes, long letters) = FarPairs.Meet(House(Text("one", "usual")), House(Text("other", "usual")), Number("seed", 1));
    Console.WriteLine($"{after} ms, {letters} letters to the phone book\n{string.Join("\n", notes)}");
    return after >= 0 ? 0 : 1;
}

int Book()
{
    // Each of them has an address of its own, as in the world: --at=45.9.0.1 is the first of --nodes=20.
    byte[] first = IPAddress.Parse(Text("at", "45.9.0.1")).GetAddressBytes();
    BookNode[] all = [.. Enumerable.Range(7000, Number("nodes", 20)).Select(n => new BookNode(n))];
    IPEndPoint[] at = [.. all.Select((_, n) => new IPEndPoint(new IPAddress([first[0], first[1], first[2], (byte)(first[3] + n)]), 6881))];
    for (int n = 0; n < all.Length; n++) for (int m = 1; m < all.Length; m = m * 2 + 1) all[n].Knows(all[(n + m) % all.Length], at[(n + m) % all.Length]);
    System.Net.Sockets.UdpClient[] ways = [.. at.Select(a => new System.Net.Sockets.UdpClient(a))];
    Task.WaitAll([.. ways.Select((way, n) => Task.Run(async () => { while (true) { var one = await way.ReceiveAsync(); byte[]? answer; lock (all[n]) answer = all[n].Answer(one.Buffer, one.RemoteEndPoint); if (answer != null) await way.SendAsync(answer, one.RemoteEndPoint); } }))]);
    return 0;
}

int Usage() { Console.WriteLine("host, join or village: see the head of src/TogetherTest/Program.cs"); return 2; }

int One(bool host)
{
    var clock = Stopwatch.StartNew();
    long Now() => clock.ElapsedMilliseconds;
    ICarrier way = new BadCarrier(new UdpCarrier(host || Text("code", "") != "" && args.Contains("--usual-port") ? Number("port", UdpCarrier.UsualPort) : 0, onlyHere: args.Contains("--here")), weather, Environment.ProcessId, Now), carrier = way;
    if (TableCode.Read(Text("code", "")) is { } code) carrier = new FarCarrier(way, code, Now, new FarSettings { LetsAllIn = true, Roots = Text("roots", "").Split(',', StringSplitOptions.RemoveEmptyEntries), AsksRouter = args.Contains("--router"), CallsHouse = true }) { Near = args.Contains("--near") };
    Passport me = Passport.New(Text("name", host ? "Host" : $"Guest {Environment.ProcessId}"));
    if (Text("key", "") is { Length: > 0 } key) me = me with { Key = ulong.Parse(key) }; // who begins his program anew is the same person
    ulong? rules = args.Contains("--stranger") ? 1 : null;
    Session session = host ? Session.Host(carrier, me, Villages.Table(people, computers, Text("map", "Storm Coast")), clock: Now, version: "test", rules: rules) : carrier is FarCarrier far ? Session.Join(far, me, clock: Now, version: "test", rules: rules) : Session.Join(carrier, IPEndPoint.Parse(Text("at", $"127.0.0.1:{UdpCarrier.UsualPort}")), me, clock: Now, version: "test", rules: rules);
    using var one = new Participant(me.Name, session, BotLevel.Hard) { TickTakes = Number("tick", 0), BuildsFor = Number("builds", 0) };
    using HouseDoor? door = carrier is FarCarrier ? new HouseDoor(session) : null;
    if (args.Contains("--breathe")) session.Breathe(); // as the game does
    (int Tick, string What)[] steps = [.. Text("do", "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(':')).Select(s => (int.Parse(s[0]), s[1]))];
    long over = -1, began = -1, wishedAt = -10_000, toldAt = 0;
    int step = 0, round = 0, rounds = Number("again", 1);
    var prints = new List<string>();
    var thefts = new HashSet<(int, int)>(); // of the spies
    Stage before = Stage.Knocking;
    void Say(string what) { Console.WriteLine($"{Now()} {what}"); Console.Out.Flush(); }
    void Keep() { foreach ((int tick, ulong print) in one.Prints) prints.Add($"{round} {tick} {print:x16}"); one.Prints.Clear(); }
    while (over < 0 || Now() - over < 1500)
    {
        one.Look(Now(), until);
        door?.Look();
        while (session.NextNews() is { } news) Say($"news {news.Kind} {news.Player}");
        if (session.Stage != before) Say($"stage {before = session.Stage}{(session.Stage == Stage.Refused ? $" {session.Refusal} {session.OtherVersion}" : "")}");
        if (Now() - toldAt >= 1000) { toldAt = Now(); Say($"tick {one.Match?.World.Tick ?? -1} {(session.IsHost ? "host" : "guest")} here {session.Persons.Count(p => p.Presence is Presence.Here or Presence.Slow)} awaited {session.Awaited.Count()} paused {session.PausedBy} speed {session.Percent} led {session.PersonOf(session.Player)?.Presence == Presence.Led}"); }
        if (session.Stage == Stage.Refused) break;
        if (session.Stage == Stage.Table && args.Contains("--sits")) { if (wishedAt < 0) wishedAt = Now(); if (!host && Now() - wishedAt > 3000) break; Rest(); continue; }
        if (session.Stage == Stage.Table && round < rounds)
        {
            // From the last match back to the table: the next one begins with nothing.
            if (one.Match != null && over < 0 && one.Match.World.Tick >= until) { Keep(); round++; (began, step) = (-1, 0); one.Forget(); if (round == rounds) break; }
            if (!session.IsHost && Now() - wishedAt > 500 && !session.Table!.Chairs[session.Chair].Ready) { session.Wish(session.Table!.Chairs[session.Chair] with { Ready = true }); wishedAt = Now(); }
            if (session.IsHost && session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) session.Start((ulong)(Number("seed", 1) + round));
        }
        if (session.Stage == Stage.Playing && began < 0) { began = Now(); if (session.IsHost) session.SetPace(speed * 100, false); }
        if (one.Match is not { } match) { Rest(); continue; }
        foreach (Theft theft in match.Thefts) thefts.Add((theft.Building, theft.Since));
        for (; step < steps.Length && match.World.Tick >= steps[step].Tick; step++)
        {
            Say($"does {steps[step].What} at {match.World.Tick}");
            switch (steps[step].What.Split('='))
            {
                case ["pause"]: session.SetPace(session.Percent, true); break;
                case ["go"]: session.SetPace(session.Percent, false); break;
                case ["go", var after]: int wait = int.Parse(after); long at = Now() + wait; while (Now() < at) { one.Look(Now(), until); Thread.Sleep(1); } session.SetPace(session.Percent, false); break;
                case ["speed", var percent]: session.SetPace(int.Parse(percent), session.PausedBy >= 0); break;
                case ["leave"]: Keep(); goto end;
                case ["tick", var ms]: one.TickTakes = int.Parse(ms); break;
                case var other: throw new ArgumentException(other[0]);
            }
        }
        if (over < 0 && (one.Over || match.World.Tick >= until))
        {
            if (round + 1 >= rounds) over = Now();
            else if (session.Stage == Stage.Playing) { session.IsOver(); if (Now() % 500 < 5) session.Again(); }
        }
        if (Now() > Number("longest", 900) * 1000L) { Say("FAIL it takes too long"); break; }
        Rest();
    }
end:
    Keep();
    Match? end = one.Match;
    double seconds = (over - began) / 1000.0;
    if (args.Contains("--ways")) foreach (string line in session.FarReport()) Say(line);
    session.Dispose();
    FarCarrier.LastWords(3000); // the router closes its door
    if (end != null) Say($"{me.Name}: player {session.Player}, {end.World.Tick} ticks, winner {end.Winner}, {end.Log.Count} orders, {thefts.Count} thefts, print {end.Fingerprint():x16}, loads {one.Loads}, repairs {one.Repairs}, {seconds:F0} s, sent {((BadCarrier)way).Sent / Math.Max(1, end.World.Tick / 20.0):F0} bytes per second of the match, delay of an order {session.Delay:F0} ms, stood {one.Stood} ms");
    if (Text("out", "") is { Length: > 0 } file) File.WriteAllLines(file, prints.Concat(session.Log.Concat(session.FarReport()).Select(l => "# " + l)));
    return session.Stage == Stage.Refused ? 1 : 0;

    static void Rest() => Thread.Sleep(1);
}
