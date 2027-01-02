using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>A race to a hill. The enemy takes the short way over the sea floor and sticks in it, and the sea comes. Pull him out, or win alone: whoever was pulled out comes back when it is needed.</summary>
internal sealed class TowRope : Situation
{
    public override string Id => "rope";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.LongGuns, Twist.Fog, Twist.Stolen, Twist.FewBest];

    public override bool Lay(OrderDraft d)
    {
        // A hill with a dry road for the player and a short way over the sea floor for the other one.
        var found = d.Some(d.Coast.Dry.Where(h => h.Fort < 0 && h.Room >= 14).SelectMany(h => d.Coast.From(h).Where(w => w.Dry is >= 32 and < 75 && w.Wet < 50 && w.To.Room >= 14 && w.To.Fort < 0).SelectMany(w => d.Coast.From(h).Where(s => s.To != w.To && s.Wet > 90 && s.Low is >= 26 and < 75 && Apart(h, w.To, s.To, 0.75)).Select(s => new { Hill = h, Road = w, Sand = s }))));
        if (found == null) return false;
        Spot? back = d.Some(d.Coast.From(found.Hill).Where(w => w.Dry is >= 26 and < 75 && w.To != found.Road.To && w.To != found.Sand.To).Select(w => w.To));
        if (back == null) return false;
        d.Put("camp", found.Road.To);
        d.Put("hill", found.Hill);
        d.Put("start", found.Sand.To);
        d.Put("mud", found.Sand.X, found.Sand.Y, 26);
        d.Put("back", back);
        d.SeaFrom = 20;
        d.Own("camp", 8_500);
        d.Players.Add(new(1, null, Army: d.Roll(2) == 0 ? "Soviet" : "Nato", Colour: 2));
        foreach ((string type, int count) in Army(d.Foe, 5_500, Mixed)) d.Units.Add(new(type, 2, "start", All(count), "racers", MissionTask.Move, "mud", Calm: true, Least: 60));
        foreach ((string type, int count) in Army(d.Third, 2_300 * d.Strength / 100, Foot)) d.Units.Add(new(type, 3, "hill", All(count), "sitters"));
        d.Aim(new("race", d.Words("goal"), "hill"));
        d.Aim(new("pull", d.Words("goal-pull"), "mud", Until: TidePhase.Rising));
        d.Aim(new("hold", d.Words("goal-hold"), "hill"));

        d.On("start-it", [], Goal("race"), d.Say(d.Foe, "start-foe"));
        d.On("rules", [After("start-it", 7)], d.Say(d.Pal, "start"));
        d.On("sit", [After("start-it", 18)], d.Say(d.Pal, "sit"), Show("hill", 14));
        d.Later("first", [After("start-it", 5), Near("hill"), None("hill", "theirs")], 2, [Done("race"), d.Say(d.Pal, "first")]);
        // The sea waits until somebody is on the hill, and then just long enough for a rope.
        d.On("turn", [After("first", 8)], new MissionDeed(Calm: All(75)), Goal("pull"), d.Say(d.Foe, "turn"), Show("mud", 80));
        d.On("advice", [After("turn", 7)], d.Say(d.Pal, "advice"));
        d.Later("helped", [After("turn", 3), Near("mud")], 4, new MissionDeed(Join: "racers", Player: 1), new(Fights: "racers"), new(Order: "racers", Task: MissionTask.Move, To: "start"), d.Say(d.Foe, "helped"));
        d.On("go-up", [After("helped", 7)], new MissionDeed(Calm: All(0)), Done("pull"), Goal("hold"), d.Say(d.Pal, "up"));
        d.On("alone", [After("turn", 74), Not("helped")], new MissionDeed(Done: "pull"), Goal("hold"), new(Gone: "racers"), d.Say(d.Foe, "alone"));
        foreach ((string way, int first) in new[] { ("go-up", 6), ("alone", 8) })
            for (int n = 0; n < 4; n++) d.On($"storm-{way}{n}", [After(way, first + 24 * n)], [.. Army(d.Third, (2_500 + 450 * n) * d.Strength / 100, n % 2 == 0 ? Mixed : Heavy).Select(a => new MissionDeed(Send: new(a.Type, 3, "back", All(a.Count), "storm", MissionTask.Attack, "hill")))]);
        // Who was pulled out comes when it is worst.
        d.On("returns", [After("go-up", 62)], [d.Say(d.Foe, "returns"), .. Army(d.Foe, 5_000, Mixed).Select(a => new MissionDeed(Send: new(a.Type, 1, "start", All(a.Count), "friends", MissionTask.Hunt)))]);
        d.On("returned", [After("returns", 10)], d.Say(d.Pal, "returned"));
        d.Help("camp", 1_600);
        d.Lost("lost", "lost", After("turn", 90), None("hill"), Near("hill", 2, "theirs"));
        d.Lost("slow", "lost-slow", After("start-it", 480), Not("first"));
        d.On("over", [After("go-up", 112)], Done("hold"), new MissionDeed(Peace: true), d.Say(d.Pal, "end"));
        d.On("last1", [After("over", 5)], d.Say(d.Foe, "end-foe"));
        d.On("last2", [After("over", 10)], d.Say(d.Pal, "end-last"));
        d.On("won", [After("over", 16)], new MissionDeed(End: "won"));
        d.On("over2", [After("alone", 112), Not("over")], Done("hold"), new MissionDeed(Peace: true), d.Say(d.Pal, "end-alone"));
        d.On("last3", [After("over2", 5)], d.Say(d.Foe, "end-wet"));
        d.On("won2", [After("over2", 11)], new MissionDeed(End: "won"));
        d.Minutes = 7;
        return true;
    }
}
