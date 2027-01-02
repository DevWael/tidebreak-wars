using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>It begins with a lost battle: home over the sea floor, and whoever follows is caught by the sea. Then somebody is missing, and you go back with the water to the place where you ran away.</summary>
internal sealed class WrongWay : Situation
{
    public override string Id => "back";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.LongGuns, Twist.Night, Twist.Fog, Twist.Stolen, Twist.FewBest];

    public override bool Lay(OrderDraft d)
    {
        // Two shores with sea floor between them, and land behind the far one where the enemy comes from.
        var found = d.Some(d.Coast.Dry.Where(b => b.Fort < 0 && b.Room >= 14).SelectMany(b => d.Coast.From(b).Where(w => w.Cut && w.Wet > 130 && w.Low is >= 30 and < 72 && w.To.Room >= 14 && w.To.Fort < 0)
            .SelectMany(w => d.Coast.From(b).Where(r => r.Dry is >= 14 and < 60 && r.To != w.To && Apart(b, r.To, w.To, 0.35)).Select(r => new { Far = b, Way = w, Behind = r.To }))));
        if (found == null) return false;
        d.Put("far", found.Far);
        d.Put("home", found.Way.To);
        d.Put("behind", found.Behind);
        d.Put("sand", found.Way.X, found.Way.Y, 40);
        // At low water, with just enough time for soldiers.
        d.SeaFrom = Math.Max(0, 92 - found.Way.Low);
        d.Own("far", 8_500);
        d.Units.Add(new(Kind(d.Pal, "rifles"), 1, "far", All(2), "missing", MissionTask.Guard, Least: 35));
        d.Aim(new("home", d.Words("goal-home"), "home", Until: TidePhase.Rising, Runs: true));
        d.Aim(new("back", d.Words("goal-back"), "far"));
        d.Aim(new("stay", d.Words("goal-stay"), "far"));

        d.On("start", [], Goal("home"), d.Say(d.Pal, "start"));
        d.On("they", [After("start", 7)], [d.Say(d.Foe, "start-foe"), Show("behind", 12)]);
        d.On("first", [After("start", 12)], d.Foes("behind", 2_200, "far", "raiders", parts: Swift));
        // The great crowd never looks at the sea.
        d.On("crowd", [After("start", 34)], d.Foes("behind", 6_500, "home", "crowd", bold: true, parts: Heavy));
        for (int n = 1; n <= 3; n++) d.On($"crowd{n}", [After("crowd", n * 8)], d.Foes("behind", 7_000, "home", "crowd", bold: true, parts: n == 2 ? Mixed : Heavy));
        d.On("wet", [After("start", 20), Sea(TidePhase.Rising)], [d.Say(d.Pal, "sea"), Show("sand", 50)]);
        d.On("shore", [After("wet", 42)], [Done("home"), d.Say(d.Pal, "count")]);
        d.On("sorry", [After("shore", 6)], d.Say(d.Foe, "count-foe"));
        string boat = Kind(d.You, "hover");
        d.On("turn", [After("shore", 12)], [Goal("back"), d.Say(d.Pal, "turn"), new(Send: new(boat, 0, "home", All(d.Code.Hard < 6 ? 6 : 5))), new(Send: new(Kind(d.You, "ferry"), 0, "sand", All(1))), .. d.Foes("far", 2_600, "far", "guards", MissionTask.Hold, parts: Foot)]);
        d.On("landed", [After("turn", 8), Near("far")], [Done("back"), Goal("stay"), d.Say(d.Pal, "found"), new(Join: "missing", Player: 0)]);
        d.Waves("again", "landed", 8, 28, 3, 1_900, ["behind"], "far", "over");
        d.Help("home", 1_500);
        d.Lost("cut", "lost", After("wet", 40), None("home"), Not("turn"));
        d.Lost("late", "lost-late", After("turn", 300), Not("landed"));
        d.End([After("landed", 84), new(Near: "far", Who: "theirs", Most: 1)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 8;
        return true;
    }
}
