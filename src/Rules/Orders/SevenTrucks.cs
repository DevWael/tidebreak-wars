using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>Six trucks leave, and at the first stop there are seven. Somebody has to stand beside each of them to find out which one is too many.</summary>
internal sealed class SevenTrucks : Situation
{
    public override string Id => "seven";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.Night, Twist.Fog, Twist.Stolen, Twist.FewBest, Twist.Afloat];

    public override bool Lay(OrderDraft d)
    {
        // A road with two stops. Every part of it is always dry.
        bool Road(Way w) => w.Dry is >= 24 and < 62 && w.To.Room >= 14 && w.To.Fort < 0;
        var found = d.Some(d.Coast.Dry.Where(s => s.Fort < 0 && s.Room >= 16).SelectMany(s => d.Coast.From(s).Where(Road).SelectMany(one => d.Coast.From(one.To).Where(w => Road(w) && w.To != s && Apart(one.To, s, w.To, 0.1)).SelectMany(two => d.Coast.From(two.To).Where(w => Road(w) && w.To != one.To && Apart(two.To, one.To, w.To, 0.1)).Take(2)
            .Select(three => new { From = s, One = one.To, Two = two.To, To = three.To })))));
        if (found == null) return false;
        Spot? side = d.Some(d.Coast.From(found.One).Where(w => w.Low is >= 26 and < 70 && w.To != found.From && w.To != found.Two).Select(w => w.To)), gate = d.Some(d.Coast.From(found.To).Where(w => w.Low is >= 26 and < 70 && w.To != found.Two && w.To != found.One).Select(w => w.To));
        if (side == null || gate == null) return false;
        d.Put("from", found.From);
        d.Put("stop", found.One, 34);
        d.Put("bend", found.Two);
        d.Put("to", found.To, 34);
        d.Put("side", side);
        d.Put("gate", gate);
        d.SeaFrom = d.Roll(480);
        d.Own("from", 9_000);
        string truck = IsNato(d.Pal) ? "gold-runner" : "gold-crawler", name = d.Words("name");
        for (int n = 1; n <= 2; n++) d.Units.Add(new(truck, 1, "from", Tag: $"truck{n}", Name: name, Least: 30));
        d.Units.Add(new(truck, 1, "from", All(4), "trucks", Name: name, Least: 40));
        void Drive(string id, MissionQuestion[] when, string to, params MissionDeed[] more) => d.On(id, when, [.. new[] { "truck1", "truck2", "trucks" }.Select(t => new MissionDeed(Order: t, Task: MissionTask.Move, To: to)), .. more]);

        d.Aim(new("stop", d.Words("goal"), "stop"));
        d.Aim(new("look", d.Words("goal-look"), "stop"));
        d.Aim(new("catch", d.Words("goal-catch"), "seventh"));
        d.Aim(new("bend", d.Words("goal"), "bend"));
        d.Aim(new("to", d.Words("goal"), "to"));
        d.Aim(new("gate", d.Words("goal-hold"), "to", Seconds: All(90)));

        d.On("start", [], Goal("stop"), d.Say(d.Pal, "start"));
        Drive("go", [After("start", 14)], "stop");
        d.On("first", [After("start", 12)], d.Foes("side", 1_700, "stop", "raiders"));
        d.On("first2", [After("start", 46)], d.Foes("bend", 1_700, "stop", "raiders"));
        d.On("arrive", [After("go", 5), Near("stop"), new(Near: "stop", Who: "trucks", Least: 2)], Done("stop"), d.Say(d.Pal, "arrive"));
        d.On("turn", [After("arrive", 9)], new(Send: new(truck, 1, "stop", Tag: "seventh", Name: name, Least: 40)), d.Say(d.Pal, "turn"), Goal("look"));
        d.On("how", [After("turn", 7)], d.Say(d.Pal, "how"));
        // Whoever stands beside one of them for a moment has looked into it.
        for (int n = 1; n <= 2; n++) d.Later($"honest{n}", [After("turn", 4), new(Near: $"truck{n}", Reach: 10, Least: 1), Not("found")], 2, d.Say(d.Pal, $"honest{n}"));
        d.Later("found", [After("turn", 10), new(Near: "seventh", Reach: 10, Least: 1)], 2, d.Say(d.Foe, "found"), new(Join: "seventh", Player: 2), new(Frail: "seventh"), new(Order: "seventh", Task: MissionTask.Move, To: "side"), Done("look"), Goal("catch"));
        d.On("gone", [After("turn", 75), Not("found")], [d.Say(d.Foe, "gone"), new(Gone: "seventh"), Done("look"), Goal("bend"), .. d.Foes("side", 3_400, "stop", "raiders")]);
        d.Later("caught", [After("found", 1), Left("seventh", most: 0)], 1, [d.Say(d.Pal, "caught"), Done("catch"), new(Send: new(Kind(d.You, "tank"), 0, "stop", All(2)))]);
        d.On("fled", [After("found", 4), new(Near: "side", Who: "seventh", Least: 1), Not("caught")], [d.Say(d.Foe, "gone"), new(Gone: "seventh"), Done("catch"), .. d.Foes("side", 3_000, "stop", "raiders")]);
        d.Waves("busy", "turn", 12, 26, 3, 1_500, ["side", "bend"], "stop", "on");
        // On it goes, a little later, whatever became of it.
        d.On("road", [Near("bend"), None("bend", "theirs")], d.Foes("gate", 2_000, "bend", "raiders"));
        foreach (string end in (ReadOnlySpan<string>)["gone", "caught", "fled"]) Drive($"on-{end}", [After(end, 8)], "bend", Goal("bend"));
        d.Later("on", [Near("bend"), new(Near: "bend", Who: "trucks", Least: 1)], 5, [Done("bend"), new(Frail: "trucks"), Goal("to"), d.Say(d.Pal, "bend"), .. new[] { "truck1", "truck2", "trucks" }.Select(t => new MissionDeed(Order: t, Task: MissionTask.Move, To: "to"))]);
        d.On("ambush", [After("on", 4)], d.Foes("gate", 2_500, "to", "raiders"));
        d.On("ambush2", [After("on", 16)], d.Foes("bend", 2_000, "to", "raiders", MissionTask.Hunt));
        d.Later("in", [After("on", 26), Near("to"), new(Near: "to", Who: "trucks", Least: 1)], 3, [Done("to"), Goal("gate"), d.Say(d.Pal, "in"), .. d.Foes("gate", 3_000, "to", "raiders")]);
        d.On("last-try", [After("in", 28)], d.Foes("gate", 3_200, "to", "raiders"));
        d.On("last-try2", [After("in", 54)], d.Foes("side", 3_200, "to", "raiders", MissionTask.Hunt));
        d.Help("from", 1_600);
        d.Lost("trucks-gone", "lost", After("start", 5), Left("trucks", most: 0));
        d.Lost("slow", "lost-slow", After("start", 900), Not("in"));
        d.End([After("in", 91)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 10;
        return true;
    }
}
