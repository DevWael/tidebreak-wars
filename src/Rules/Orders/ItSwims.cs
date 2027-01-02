using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>A new tank is stolen and has to get home over the sea floor. In the middle it stops, the sea comes, and everybody has to leave it. Then it comes home by itself: it swims, and nobody had read that page.</summary>
internal sealed class ItSwims : Situation
{
    public override string Id => "swims";
    public override Twist[] Twists => [Twist.Night, Twist.Night, Twist.NoTanks, Twist.Fog, Twist.FewBest];

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Dry.Where(b => b.Room >= 14).SelectMany(b => d.Coast.From(b).Where(w => w.Cut && w.Wet > 140 && w.Low is >= 32 and < 78 && w.To.Room >= 14 && w.To.Fort < 0)
            .SelectMany(w => d.Coast.From(b).Where(r => r.Dry is >= 14 and < 60 && r.To != w.To && Apart(b, r.To, w.To, 0.5)).Select(r => new { Yard = b, Way = w, Behind = r.To }))));
        if (found == null) return false;
        d.Put("yard", found.Yard);
        d.Put("shed", found.Yard.X, found.Yard.Y, 15);
        d.Put("home", found.Way.To);
        d.Put("behind", found.Behind);
        d.Put("sand", found.Way.X, found.Way.Y, 32);
        d.SeaFrom = 410;
        d.Own("home", 6_500);
        string tank = d.Any(IsNato(d.Foe) ? ["indus"] : new[] { "turtle", "icebreaker", "turtle" });
        d.Units.Add(new(tank, 2, "shed", Tag: "tank", Name: d.Words("name"), Calm: true, Least: 45));
        d.Guards("yard", 2_200, "guards");
        d.Aim(new("get", d.Words("goal-get"), "shed"));
        d.Aim(new("home", d.Words("goal-home"), "sand", Escort: "tank", Carry: "tank"));
        d.Aim(new("guard", d.Words("goal-guard"), "sand", Until: TidePhase.Rising));
        d.Aim(new("leave", d.Words("goal-leave"), "home", Until: TidePhase.Flood, Runs: true));
        d.Aim(new("wait", d.Words("goal-wait"), "home"));

        d.On("start", [], Goal("get"), d.Say(d.Pal, "start"));
        d.On("sleepy", [After("start", 8)], d.Say(d.Foe, "start-foe"));
        d.On("got", [After("start", 5), Near("shed"), None("shed", "guards")], Done("get"), Goal("home"), new(Join: "tank", Player: 0), d.Say(d.Pal, "got"));
        d.On("alarm", [After("got", 8)], [d.Say(d.Foe, "alarm"), .. d.Foes("behind", 2_400, "yard", "raiders", MissionTask.Hunt, parts: Swift)]);
        // It stops for its own reasons, in the middle of the sea floor.
        d.On("turn", [After("got", 4), new(Near: "sand", Who: "tank", Least: 1)], Done("home"), Goal("guard"), new(Join: "tank", Player: 1), new(Order: "tank", Task: MissionTask.Guard), d.Say(d.Pal, "turn"));
        d.On("why", [After("turn", 7)], d.Say(d.Pal, "why"));
        d.Waves("chase", "turn", 5, 20, 3, 1_800, ["behind"], "sand", "leave-it");
        // The great crowd is on its way before the sea turns, and never looks at it.
        d.On("crowd", [After("turn", 12)], d.Foes("behind", 7_500, "sand", "crowd", bold: true, parts: Heavy));
        d.On("crowd-too", [After("turn", 20)], d.Foes("behind", 7_500, "sand", "crowd", bold: true, parts: Heavy));
        d.On("leave-it", [After("turn", Math.Clamp(found.Yard == null ? 0 : d.Coast.Between(found.Behind, found.Yard)!.Dry + found.Way.Low / 2 - 4, 32, 66))], [new(Skip: All(150)), Done("guard"), Goal("leave"), d.Say(d.Pal, "leave"), Show("sand", 100)]);
        d.On("laughs", [After("leave-it", 8)], d.Say(d.Foe, "leave-foe"));
        d.On("swims", [After("leave-it"), Sea(TidePhase.Flood)], [Done("leave"), Goal("wait"), new(Order: "tank", Task: MissionTask.Move, To: "home"), d.Say(d.Pal, "swims"), .. d.Foes("behind", 2_600, "home", "raiders", swims: true)]);
        d.On("swims-foe", [After("swims", 7)], d.Say(d.Foe, "swims-foe"));
        d.Help("home", 1_500);
        d.Lost("nobody", "lost", After("swims", 40), None("home"), Near("home", 2, "theirs"));
        d.Lost("slow", "lost-slow", After("start", 420), Not("got"));
        d.Lost("cold", "lost-slow", After("got", 420), Not("turn"));
        d.End([After("swims", 20), new(Near: "home", Who: "tank", Least: 1)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 9;
        return true;
    }
}
