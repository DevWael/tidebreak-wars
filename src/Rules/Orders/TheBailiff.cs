using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>You begin with everything. Then somebody comes with a paper and takes one thing after the other, very politely. When nearly nothing is left he reads the address once more.</summary>
internal sealed class TheBailiff : Situation
{
    public override string Id => "paper";
    public override Twist[] Twists => [Twist.None, Twist.Night, Twist.Fog, Twist.Stolen];

    public override bool CanBeLong => true;

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Dry.Where(h => h.Fort < 0 && h.Room >= 18).SelectMany(h => d.Coast.From(h).Where(w => w.Low is >= 28 and < 75 && w.To.Room >= 14).SelectMany(a => d.Coast.From(h).Where(b => b.To.Id > a.To.Id && b.Low is >= 28 and < 75 && b.To.Room >= 14 && Apart(h, a.To, b.To, 0.4)).Select(b => new { Home = h, A = a.To, B = b.To }))));
        if (found == null) return false;
        d.Put("home", found.Home);
        d.Put("a", found.A);
        d.Put("b", found.B);
        d.SeaFrom = d.Roll(480);
        d.Special = d.Twist == Twist.None ? ("paper", "Everything, and then less and less") : null;
        d.Players.Add(new(1, null, Army: d.Roll(2) == 0 ? "Soviet" : "Nato", Colour: 2));
        string whose = d.Twist == Twist.Stolen ? d.Foe : d.You;
        // What one has, and what goes first.
        List<(string Tag, string Type, int Count)> all = [("heavy", "colossus", 1), ("tanks", Kind(whose, "tank"), 5), ("guns", Kind(whose, "guns"), 4), ("best", Kind(whose, "own"), 4)];
        foreach ((string tag, string type, int count) in all) d.Units.Add(new(type, 0, "home", All(count), tag));
        d.Units.Add(new(Kind(whose, "rifles"), 0, "home", All(5)));
        d.Units.Add(new(Kind(whose, "rockets"), 0, "home", All(5)));
        d.Units.Add(new(Kind(whose, "engineer"), 0, "home", All(2)));
        d.Aim(new("hold", d.Words("goal"), "home"));
        d.Aim(new("last", d.Words("goal-last"), "home"));
        d.On("start", [], Goal("hold"), d.Say(d.Pal, "start"));
        d.On("hello", [After("start", 8)], d.Say(d.Foe, "start-foe"));
        // The enemies of the third one come all the time. They do not grow: you shrink.
        int order = d.Roll(2);
        string[] goes = order == 0 ? ["heavy", "guns", "tanks", "best"] : ["guns", "heavy", "best", "tanks"];
        for (int n = 0; n < 4; n++)
        {
            string tag = goes[n];
            d.On($"takes{n + 1}", [After("start", (d.Long ? 70 : 52) + (d.Long ? 110 : 62) * n)], [d.Say(d.Foe, $"takes-{tag}"), new(Join: tag, Player: 1), new(Order: tag, Task: MissionTask.Move, To: "b"), new(Holds: tag)]);
            d.On($"away{n + 1}", [After($"takes{n + 1}", 22)], new MissionDeed(Gone: tag));
        }
        for (int n = 0; n < (d.Long ? 18 : 10); n++) d.On($"wave{n}", [After("start", 14 + 27 * n), Not("turn")], [.. Army(d.Third, (2_300 - (d.Long ? 35 : 70) * n) * d.Strength / 100, n % 3 == 0 ? Mixed : n % 3 == 1 ? Foot : Swift).Select(a => new MissionDeed(Send: new(a.Type, 3, n % 2 == 0 ? "a" : "b", All(a.Count), "raiders", MissionTask.Attack, "home")))]);
        d.On("sigh", [After("takes3", 9)], d.Say(d.Pal, "sigh"));
        d.On("crowd", [After("takes4", 20)], [d.Say(d.Pal, "crowd"), Goal("last"), Show("a", 20), .. Army(d.Third, 5_500 * d.Strength / 100, Heavy).Concat(Army(d.Third, 2_500 * d.Strength / 100, Foot)).Select(a => new MissionDeed(Send: new(a.Type, 3, "a", All(a.Count), "crowd", MissionTask.Attack, "home")))]);
        // Number twelve, and not number twenty-one.
        d.On("turn", [After("crowd", 11)], [d.Say(d.Foe, "turn"), .. all.Select(a => new MissionDeed(Send: new(a.Type, 0, "home", All(a.Count))))]);
        d.On("sorry", [After("turn", 8)], [d.Say(d.Foe, "sorry"), .. Army(d.Foe, 2_500, Mixed).Select(a => new MissionDeed(Send: new(a.Type, 0, "home", All(a.Count))))]);
        for (int n = 0; n < (d.Long ? 6 : 4); n++) d.On($"late{n}", [After("turn", 16 + 24 * n)], [.. Army(d.Third, (3_400 + (d.Long ? 250 : 400) * n) * d.Strength / 100, n == 1 ? Foot : Heavy).Select(a => new MissionDeed(Send: new(a.Type, 3, n % 2 == 0 ? "b" : "a", All(a.Count), "crowd", MissionTask.Attack, "home")))]);
        d.Help("home", 1_500, "turn");
        d.Lost("lost", "lost", After("start", 30), None("home"), Near("home", 2, "theirs"));
        d.End([After("turn", d.Long ? 172 : 118)], d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end"), d.Say(d.Foe, "end-last"));
        d.Minutes = 7;
        return true;
    }
}
