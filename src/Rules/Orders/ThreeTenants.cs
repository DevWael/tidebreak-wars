using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>A friend lends his fort for one tide. At high water somebody else comes with a key: it is let twice. When the third one comes, and he is the largest, both tenants hold the walls together.</summary>
internal sealed class ThreeTenants : Situation
{
    public override string Id => "fort";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.Night, Twist.Fog, Twist.FewBest, Twist.Stolen, Twist.LongGuns];

    public override bool CanBeLong => true;

    public override bool Lay(OrderDraft d)
    {
        // A fort that high water cuts off, and a shore from which one drives over at low water.
        var found = d.Some(d.Coast.Dry.Where(f => f.Fort >= 0).SelectMany(f => d.Coast.From(f).Where(w => w.Cut && w.Low is >= 22 and < 76 && w.To.Room >= 14 && w.To.Fort < 0).SelectMany(w => d.Coast.From(f).Where(o => o.Cut && o.To != w.To && o.Low < 85 && Apart(f, w.To, o.To, 0.7)).Select(o => new { Fort = f, Way = w, Other = o.To }))));
        if (found == null) return false;
        d.Put("fort", found.Fort.X, found.Fort.Y, 26);
        d.Put("shore", found.Way.To);
        d.Put("other", found.Other);
        d.SeaFrom = 430;
        d.Places["look"] = [found.Way.X, found.Way.Y, 20];
        d.Forts = true;
        d.Own("shore", 8_500);
        d.Players.Add(new(1, null, Army: d.Roll(2) == 0 ? "Soviet" : "Nato", Colour: 2));
        d.Aim(new("in", d.Words("goal-in"), "fort"));
        d.Aim(new("keep", d.Words("goal-keep"), "fort", Until: TidePhase.Flood));
        d.Aim(new("tenant", d.Words("goal-tenant"), "fort"));
        d.Aim(new("all", d.Words("goal-all"), "fort", Until: TidePhase.Ebb));

        d.On("start", [], Goal("in"), d.Say(d.Pal, "start"));
        d.On("key", [After("start", 7)], d.Say(d.Pal, "key"));
        d.Later("inside", [After("start", 5), Near("fort", 2)], 2, new MissionDeed(Take: "fort", Player: 0), Done("in"), Goal("keep"), d.Say(d.Pal, "inside"));
        d.On("test", [After("inside", 12)], d.Foes("other", 1_900, "fort", "raiders"));
        for (int n = 0; n < (d.Long ? 5 : 2); n++) d.On($"test{n}-", [After("inside", 42 + 30 * n), Not("second")], d.Foes("other", 1_900, "fort", "raiders"));
        d.On("dry", [After("inside", 30), Sea(TidePhase.Ebb)], new MissionDeed(Skip: All(d.Long ? 180 : 75)));
        d.On("second", [After("inside", 20), Sea(TidePhase.Flood)], [Done("keep"), Goal("tenant"), d.Say(d.Foe, "second"), .. d.Foes("other", 2_600, "fort", "raiders", swims: true)]);
        d.On("sorry", [After("second", 8)], d.Say(d.Pal, "sorry"));
        d.On("boats", [After("second", 26)], d.Foes("other", 2_700, "fort", "raiders", swims: true));
        if (d.Long) for (int n = 0; n < 2; n++) d.On($"boats{n}", [After("second", 54 + 28 * n)], d.Foes("other", 2_800, "fort", "raiders", swims: true));
        d.On("turn", [After("second", d.Long ? 120 : 62)], [Done("tenant"), Goal("all"), d.Say(d.Foe, "turn"), new(Join: "raiders", Player: 0), Show("other", 20), .. Army(d.Foe, 3_000, [("hover", 100)]).Select(a => new MissionDeed(Send: new(a.Type, 0, "fort", All(a.Count))))]);
        d.On("three", [After("turn", 7)], d.Say(d.Pal, "three"));
        (string, int)[] swims = [("hover", 100)];
        for (int n = 0; n < (d.Long ? 8 : 4); n++) d.On($"third{n}", [After("turn", 4 + 27 * n)], [.. Army(d.Third, (3_300 + (d.Long ? 220 : 500) * n) * d.Strength / 100, swims).Select(a => new MissionDeed(Send: new(a.Type, 3, n % 2 == 0 ? "other" : "look", All(a.Count), "third", MissionTask.Attack, "fort")))]);
        d.On("soon", [After("turn", 60), Sea(TidePhase.Flood)], new MissionDeed(Skip: All(40)));
        d.Help("shore", 1_500, "second");
        d.Often("help2", [After("second", 5), Left("own", most: 3)], 50, 2, "over", new MissionDeed(Send: new(Kind(d.You, "hover"), 0, "shore", All(3))), d.Say(d.Pal, "help", "any"));
        d.Lost("lost", "lost", After("second", 10), None("fort"), Near("fort", 2, "theirs"));
        d.Lost("slow", "lost-slow", After("start", d.Long ? 480 : 330), Not("inside"));
        d.End([After("turn", d.Long ? 220 : 112)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 9;
        return true;
    }
}
