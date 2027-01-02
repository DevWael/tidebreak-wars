using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>Two people on the radio, and one of them lies, always the same one. Three times one has to choose. The third time both say the same: the liar is in trouble, and nobody believes him any more.</summary>
internal sealed class TwoVoices : Situation
{
    public override string Id => "liar";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.Night, Twist.Fog, Twist.Stolen, Twist.FewBest];

    public override bool Lay(OrderDraft d)
    {
        // A camp with two pairs of places around it, each pair about equally far.
        var found = d.Some(d.Coast.Dry.Where(c => c.Room >= 16 && c.Fort < 0).Select(c =>
        {
            Way[] near = [.. d.Coast.From(c).Where(w => w.Low is >= 24 and < 62 && w.To.Room >= 12 && w.To.Fort < 0 && (w.Dry > 0 && w.Dry < 90))];
            var pairs = near.SelectMany(a => near.Where(b => b.To.Id > a.To.Id && Math.Abs(a.Dry - b.Dry) < 16 && Math.Abs(a.To.Y - b.To.Y) > 70 && Apart(c, a.To, b.To, 0.25)).Select(b => (A: a.To, B: b.To))).ToArray();
            return new { Camp = c, Near = near, Pairs = pairs };
        }).Where(f => f.Pairs.Length > 0 && f.Near.Length >= 5));
        if (found == null) return false;
        (Spot A, Spot B) one = d.Any(found.Pairs), two = d.Any(found.Pairs.Where(p => p.A != one.A && p.B != one.B && p.A != one.B && p.B != one.A).DefaultIfEmpty(one).ToArray());
        if (two == one) return false;
        Spot last = d.Any(found.Near.Where(w => w.To != one.A && w.To != one.B && w.To != two.A && w.To != two.B).ToArray()).To;
        Spot? behind = d.Some(d.Coast.From(last).Where(w => w.Dry is >= 16 and < 60 && w.To != found.Camp).Select(w => w.To));
        if (behind == null) return false;
        bool friendLies = d.Roll(2) == 0;
        string honest = friendLies ? d.Foe : d.Pal, liar = friendLies ? d.Pal : d.Foe;
        d.Put("camp", found.Camp);
        // A is the one in the north or the west: the voices say which by a sign that everybody sees on the small map.
        void Pair(string name, (Spot A, Spot B) pair)
        {
            (Spot up, Spot down) = pair.A.Y <= pair.B.Y ? pair : (pair.B, pair.A);
            d.Put($"{name}-up", up, 22);
            d.Put($"{name}-down", down, 22);
        }
        Pair("one", one);
        Pair("two", two);
        d.Put("last", last, 26);
        d.Put("behind", behind);
        d.SeaFrom = d.Roll(480);
        d.Own("camp", 9_500);
        d.Special = d.Twist == Twist.None ? ("eye", "One of the two lies") : null;
        d.Players.Add(new(1, null, Army: d.Roll(2) == 0 ? "Soviet" : "Nato", Colour: 2));
        d.On("start", [], d.Say(d.Pal, "start"));
        d.On("start2", [After("start", 7)], d.Say(d.Foe, "start-foe"));
        for (int round = 1; round <= 2; round++)
        {
            string pair = round == 1 ? "one" : "two";
            bool up = d.Roll(2) == 0;
            string right = $"{pair}-{(up ? "up" : "down")}", wrong = $"{pair}-{(up ? "down" : "up")}";
            d.Things.Add(new("parcel", right));
            d.Things.Add(new("parcel", wrong));
            d.Aim(new($"choose{round}", d.Words("goal-choose"), right, Choice: true));
            d.Aim(new($"other{round}", d.Words("goal-other"), right));
            bool honestFirst = d.Roll(2) == 0;
            MissionDeed Advice(string who, bool tells) => d.Say(who, tells == up ? "says-up" : "says-down");
            d.On($"tip{round}", round == 1 ? [After("start2", 8)] : [After("open1", 14)], [Advice(honestFirst ? honest : liar, honestFirst), Goal($"choose{round}"), Show(right, 20), Show(wrong, 20)]);
            d.On($"tip{round}b", [After($"tip{round}", 6)], Advice(honestFirst ? liar : honest, !honestFirst));
            foreach (string place in (ReadOnlySpan<string>)[right, wrong]) d.On($"guard-{place}", [After($"tip{round}", 1)], d.Foes(place, 1_300 + 500 * round, place, $"guards-{place}", MissionTask.Hold, parts: Foot));
            // At the wrong one they have waited.
            d.On($"trap{round}", [After($"tip{round}", 8), Near(wrong), Not($"open{round}")], [d.Say(liar, "caught"), Goal($"other{round}"), .. d.Foes("behind", 2_600 + 700 * round, wrong, "raiders")]);
            d.On($"open{round}", [After($"tip{round}", 8), Near(right)], [Done($"choose{round}"), d.Say(honest, $"right{round}"), new(Send: new(Kind(d.You, round == 1 ? "rockets" : "tank"), 0, right, All(2))), new(Send: new(Kind(d.You, "engineer"), 0, right))]);
            d.Waves($"wave{round}-", $"open{round}", 12, 30, 1, 2_200, [round == 1 ? "behind" : "last"], right, $"tip{round + 1}");
        }
        d.Aim(new("go", d.Words("goal-same"), "last", Choice: false));
        d.Aim(new("save", d.Words("goal-save"), "last", Seconds: d.Long ? All(150) : All(90)));
        d.On("tip3", [After("open2", 16)], [d.Say(liar, "same-liar")]);
        d.On("tip3b", [After("tip3", 7)], [d.Say(honest, "same-honest"), Goal("go"), Show("last", 20)]);
        d.On("alone", [After("tip3", 2)], [.. Army(liar, 2_600, Mixed).Select(a => new MissionDeed(Send: new(a.Type, 1, "last", All(a.Count), "alone", MissionTask.Guard, Least: 15)))]);
        d.On("hunters", [After("tip3b", 3)], [.. Army(d.Third, 2_400 * d.Strength / 100, Mixed).Select(a => new MissionDeed(Send: new(a.Type, 3, "behind", All(a.Count), "hunters", MissionTask.Attack, "last")))]);
        d.On("turn", [After("tip3b", 5), Near("last")], [Done("go"), Goal("save"), new(Join: "alone", Player: 0), d.Say(liar, "turn")]);
        for (int n = 0; n < (d.Long ? 5 : 3); n++) d.On($"hunt{n}", [After("turn", 6 + 26 * n)], [.. Army(d.Third, (2_500 + 400 * n) * d.Strength / 100, n % 2 == 0 ? Heavy : Foot).Select(a => new MissionDeed(Send: new(a.Type, 3, "behind", All(a.Count), "hunters", MissionTask.Attack, "last")))]);
        d.On("why", [After("turn", 12)], d.Say(liar, "why"));
        d.Help("camp", 1_600);
        d.Lost("away", "lost", After("turn", 20), None("last"), Near("last", 2, "theirs"));
        d.Lost("slow", "lost-slow", After("start", d.Long ? 1900 : 1300), Not("turn"));
        d.End([After("turn", d.Long ? 150 : 90)], d.Say(honest, "end-honest"), d.Say(liar, "end-liar"), d.Say(honest, "end-last"));
        d.Minutes = 10;
        return true;
    }
}
