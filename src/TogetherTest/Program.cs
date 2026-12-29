using System.Diagnostics;
using System.Net;
using TidebreakWars.Rules;
using TidebreakWars.Saves;
using TidebreakWars.Together;
using TidebreakWars.TogetherTest;

// Matches of several programs without a window: docs/together.md.
//   host --port=47816 --people=2 --computers=2 [--minutes=30] [--speed=16] [--seed=1] [--map="Storm Coast"] [--weather=DELAY,WOBBLE,LOST,TWICE] [--hour=night] [--sky=often] [--out=FILE]
//   join --at=127.0.0.1:47816 [...]
//   village --people=2 --computers=2 --matches=50     all of them in one program, on a clock of its own
//   war --people=3 --rounds=6 --wars=5 --minutes=2          the war for the coast together: rounds of so many minutes, and the table between them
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
Villages.Hurry = args.Contains("--hurry");
var weather = new Weather(sky[0], sky[1], sky[2], sky[3]);
int until = Number("ticks", minutes * 60 * Tide.TicksPerSecond);

return args.FirstOrDefault() switch
{
    "host" => One(true),
    "join" => One(false),
    "village" => Villages.Run(people, computers, Number("matches", 1), until, Number("seed", 1), Text("map", "Storm Coast"), weather, speed, Text("story", "")),
    "war" => WarVillages.Run(people, Number("rounds", 4), until, Number("wars", 1), Number("seed", 1), weather, speed, Text("story", "")),
    _ => Usage(),
};

int Usage() { Console.WriteLine("host, join or village: see the head of src/TogetherTest/Program.cs"); return 2; }

int One(bool host)
{
    var clock = Stopwatch.StartNew();
    long Now() => clock.ElapsedMilliseconds;
    ICarrier carrier = new BadCarrier(new UdpCarrier(host ? Number("port", UdpCarrier.UsualPort) : 0, onlyHere: args.Contains("--here")), weather, Environment.ProcessId, Now);
    Passport me = Passport.New(host ? "Host" : $"Guest {Environment.ProcessId}");
    Session session = host ? Session.Host(carrier, me, Villages.Table(people, computers, Text("map", "Storm Coast")), clock: Now) : Session.Join(carrier, IPEndPoint.Parse(Text("at", $"127.0.0.1:{UdpCarrier.UsualPort}")), me, clock: Now);
    using var one = new Participant(me.Name, session, BotLevel.Hard);
    bool wished = false;
    long over = -1, began = -1;
    while (over < 0 || Now() - over < 1500)
    {
        one.Look(Now(), until);
        if (session.Stage == Stage.Refused) { Console.WriteLine($"FAIL refused: {session.Refusal}"); return 1; }
        if (session.Stage == Stage.Table && !host && !wished) { session.Wish(session.Table!.Chairs[session.Chair] with { Ready = true }); wished = true; }
        if (session.Stage == Stage.Table && host && session.Table!.Chairs.All(c => c.Kind != ChairKind.Open)) session.Start((ulong)Number("seed", 1));
        if (session.Stage == Stage.Playing && began < 0) { began = Now(); if (host) session.SetPace(speed * 100, false); }
        if (over < 0 && one.Match is { } match && (one.Over || match.World.Tick >= until)) over = Now();
        if (Now() > 900_000) { Console.WriteLine("FAIL it takes too long"); break; }
        Thread.Sleep(1);
    }
    Match end = one.Match!;
    double seconds = (over - began) / 1000.0;
    Console.WriteLine($"{me.Name}: player {session.Player}, {end.World.Tick} ticks, winner {end.Winner}, {end.Log.Count} orders, print {end.Fingerprint():x16}, {one.Prints.Count} prints, loads {one.Loads}, {seconds:F0} s, sent {((BadCarrier)carrier).Sent / Math.Max(1, end.World.Tick / 20.0):F0} bytes per second of the match, delay of an order {session.Delay:F0} ms");
    if (Text("out", "") is { Length: > 0 } file) File.WriteAllLines(file, one.Prints.Select(p => $"{p.Key} {p.Value:x16}").Concat(session.Log.Select(l => "# " + l)));
    return 0;
}
