using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>For four minutes the money has no end. Then the bank calls: both commanders had the same account, and the enemy has bought exactly what you have bought.</summary>
internal sealed class SameAccount : Situation
{
    public override string Id => "bank";
    public override Twist[] Twists => [Twist.None];
    private const int Rich = 240; // seconds

    public override bool Lay(OrderDraft d)
    {
        MapPlan map = MapFile.Plan(d.Coast.Map);
        var found = d.Some(Enumerable.Range(0, map.Starts.Length).SelectMany(s =>
        {
            int x = map.Starts[s].Land[0] / 1000, y = map.Starts[s].Land[1] / 1000;
            var home = new Spot(-1, x, y, 30);
            Spot? near = d.Coast.Dry.Where(p => Far(p, home) < 130).MinBy(p => Far(p, home));
            if (near == null) return [];
            Spot[] away = [.. d.Coast.From(near).Where(w => w.Dry is >= 40 and < 92 && w.To.Room >= 14 && Far(w.To, home) > 230).Select(w => w.To)];
            return away.SelectMany(a => away.Where(b => b.Id > a.Id && Apart(home, a, b, 0.4)).Select(b => new { Start = s, Home = home, A = a, B = b }));
        }));
        if (found == null) return false;
        d.Put("home", found.Home, 60);
        d.Put("a", found.A);
        d.Put("b", found.B);
        d.Players[0] = d.Players[0] with { Base = true, Start = found.Start };
        d.Money = 14_000;
        d.SeaFrom = d.Roll(480);
        d.Special = ("loot-money", "Money without end, for four minutes");
        d.Own("home", 2_500);
        d.Aim(new("buy", d.Words("goal"), null, Seconds: All(Rich)));
        d.Aim(new("bill", d.Words("goal-bill"), "home"));
        d.On("start", [], Goal("buy"), d.Say(d.Pal, "start"));
        d.On("hint", [After("start", 7)], d.Say(d.Pal, "hint"));
        d.Often("flows", [After("start", 5), Not("turn")], 10, 30, "turn", new MissionDeed(Give: All(4_000)));
        d.On("foe", [After("start", 60)], d.Say(d.Foe, "start-foe"));
        d.On("test", [After("start", 110)], d.Foes("a", 1_900, "home", "raiders"));
        d.On("test2", [After("start", 175)], d.Foes("b", 2_300, "home", "raiders"));
        d.On("soon", [After("start", Rich - 20)], d.Say(d.Pal, "soon"));
        d.On("turn", [After("start", Rich)], new MissionDeed(Pay: All(500_000)), Done("buy"), Goal("bill"), d.Say(d.Pal, "turn"));
        d.On("turn-foe", [After("turn", 7)], d.Say(d.Foe, "turn-foe"));
        // The same army, in three parts, and what one builds meanwhile comes too.
        int share = 22 + d.Code.Hard * 4;
        for (int n = 0; n < 4; n++) d.On($"same{n}", [After("turn", 14 + 58 * n)], new MissionDeed(Mirror: share, Player: 2, At: n % 2 == 0 ? "a" : "b", To: "home"));
        d.On("mine", [After("same0", 12)], d.Say(d.Foe, "mine"), Show("home", 10));
        d.Often("drip", [After("turn", 20), Not("over")], 20, 30, "over", new MissionDeed(Give: All(300)));
        d.On("last-foe", [After("same3", 8)], d.Say(d.Foe, "last"));
        d.End([After("same3", 95), new(Near: "home", Who: "theirs", Most: 1)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 11;
        return true;
    }
}
