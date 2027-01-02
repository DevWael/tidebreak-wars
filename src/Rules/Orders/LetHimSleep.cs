using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>A giant sleeps beside the way, and every shot near it is one too many. The enemy comes with an orchestra of guns. Whoever wakes it up stands near it, and whoever is clever does not.</summary>
internal sealed class LetHimSleep : Situation
{
    public override string Id => "sleep";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.Night, Twist.Stolen, Twist.FewBest];

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Dry.Where(g => g.Fort < 0 && g.Room >= 20).SelectMany(g => d.Coast.From(g).Where(w => w.Dry is >= 26 and < 62 && w.To.Room >= 14 && w.To.Fort < 0).SelectMany(h => d.Coast.From(g).Where(t => t.To != h.To && t.Dry is >= 20 and < 55 && Apart(g, h.To, t.To, -0.3)).Select(t => new { Bed = g, Home = h.To, Goal = t.To }))));
        if (found == null) return false;
        Spot? enemy = d.Some(d.Coast.From(found.Bed).Where(w => w.Dry is >= 20 and < 60 && w.To != found.Home && w.To != found.Goal).Select(w => w.To));
        if (enemy == null) return false;
        d.Put("bed", found.Bed.X, found.Bed.Y, 62);
        d.Put("home", found.Home);
        d.Put("goal", found.Goal);
        d.Put("enemy", enemy);
        d.SeaFrom = d.Roll(480);
        d.Special = ("s-quiet", "Quiet, somebody sleeps here");
        string giant = d.Roll(2) == 0 ? "domna" : "longlight";
        d.Players.Add(new(2, null, Army: giant == "domna" ? "Soviet" : "Nato", Colour: 6));
        d.Units.Add(new(giant, 3, "bed", Tag: "giant", Asleep: true, Least: 60));
        d.Quiet = new("bed", All(d.Code.Hard < 4 ? 30 : 22), 5);
        d.Own("home", 8_500);
        d.Guards("goal", 1_600, "guards", parts: Foot);
        d.Things.Add(new("parcel", "goal"));
        d.Aim(new("fetch", d.Words("goal"), "goal"));
        d.Aim(new("home", d.Words("goal-home"), "home", Runs: true));
        d.Aim(new("far", d.Words("goal-far"), "home"));

        d.On("start", [], Goal("fetch"), d.Say(d.Pal, "start"));
        d.On("warn", [After("start", 7)], d.Say(d.Pal, "warn"), Show("bed", 14));
        d.On("got", [After("start", 5), new(Opened: 1)], Done("fetch"), d.Say(d.Pal, "got"), Goal("home"));
        d.On("come", [After("got", 7)], [d.Say(d.Foe, "come"), .. d.Foes("enemy", 4_000, "bed", "band"), .. d.Foes("enemy", 2_500, "bed", "band", parts: Foot)]);
        d.On("hush", [After("come", 9)], d.Say(d.Pal, "hush"));
        d.On("band2", [After("come", 25)], d.Foes("enemy", 3_000, "bed", "band"));
        // They salute him, and that is enough, whoever shot before.
        d.On("turn", [After("come", 42)], [d.Say(d.Foe, "turn"), new(Wake: "giant"), new(Order: "giant", Task: MissionTask.Hunt), Done("home"), Goal("far"), Show("bed", 60)]);
        d.On("early", [new(Counts: MissionCount.Windows, Least: 5), Not("turn"), Not("come")], [d.Say(d.Pal, "early"), new(Wake: "giant"), new(Order: "giant", Task: MissionTask.Hunt), Show("bed", 30)]);
        d.On("awake", [After("turn", 8)], d.Say(d.Pal, "awake"));
        d.On("more", [After("turn", 12)], d.Foes("enemy", 2_800, "home", "band", MissionTask.Hunt));
        d.On("song", [After("turn", 66)], new MissionDeed(Sleep: "giant"), new(Holds: "giant"), d.Say(d.Pal, "song"));
        d.On("rest", [After("song", 6)], d.Foes("enemy", 2_200, "home", "band", MissionTask.Hunt));
        d.Help("home", 1_600);
        d.Lost("lost", "lost", After("turn", 20), None("home"), Near("home", 2, "theirs"));
        d.Lost("slow", "lost-slow", After("start", 420), Not("got"));
        d.End([After("song", 42), Near("home")], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 6;
        return true;
    }
}
