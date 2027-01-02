using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>At night ships sail only while the lamp burns, and everybody comes to it who sees it. So one puts it on and off. The fourth ship is one of the enemy, and he asks very politely to leave the light on.</summary>
internal sealed class RedLight : Situation
{
    public override string Id => "lamp";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.FewBest, Twist.Stolen, Twist.LongGuns];

    public override bool CanBeLong => true;
    // They have to be slow, or the lamp burns for twenty seconds.
    private static string Slowly(string country) => IsNato(country) ? "dovecote" : "groundswell";

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Docks.Where(p => p.Land.Fort < 0 && p.Land.Room >= 14 && p.Lanes.Any(l => l.Far is > 330 and < 690)).SelectMany(p => d.Coast.From(p.Land).Where(w => w.Dry is >= 30 and < 75 && w.Wet < 60)
            .SelectMany(w => d.Coast.From(p.Land).Where(o => o.To.Id > w.To.Id && o.Dry is >= 30 and < 80 && o.Wet < 80 && Apart(p.Land, w.To, o.To, 0.5)).Select(o => new { Pier = p, One = w.To, Two = o.To }))));
        if (found == null) return false;
        Spot lamp = found.Pier.Land;
        (Spot sea, _) = d.Any(found.Pier.Lanes.Where(l => l.Far is > 330 and < 690).ToArray());
        d.Put("lamp", lamp.X, lamp.Y, 17);
        d.Put("camp", lamp, 30);
        d.Put("dock", found.Pier.X, found.Pier.Y, 40);
        d.Put("sea", sea.X, sea.Y, 50);
        d.Put("one", found.One);
        d.Put("two", found.Two);
        d.Things.Add(new("lamp", "lamp"));
        d.Hour = DayChoice.Night;
        d.Special = ("lighthouse", "Light calls friends and enemies");
        d.SeaFrom = d.Roll(480);
        d.Own("camp", 9_000);
        string ferry = Slowly(d.Pal);
        d.Aim(new("ships", d.Words("goal"), "lamp", Who: "ships", There: "dock", Need: All(3)));
        d.Aim(new("fourth", d.Words("goal-fourth"), "lamp"));

        d.On("start", [], [Goal("ships"), d.Say(d.Pal, "start")]);
        for (int n = 1; n <= 3; n++)
        {
            string ship = $"ship{n}";
            MissionQuestion[] comes = n == 1 ? [After("start", 2)] : [After($"in{n - 1}", 4)];
            d.On($"sent{n}", comes, new MissionDeed(Send: new(ferry, 1, "sea", Tag: ship, Calm: true, Least: 40)), Show("sea", 8));
            d.Often($"go{n}", [After($"sent{n}", 1), Near("lamp"), Not($"in{n}")], 6, 200, $"in{n}", new MissionDeed(Order: ship, Task: MissionTask.Move, To: "dock"));
            d.Often($"stop{n}", [After($"sent{n}", 1), None("lamp"), Not($"in{n}")], 4, 300, $"in{n}", new MissionDeed(Order: ship, Task: MissionTask.Stand));
            d.On($"in{n}", [After($"sent{n}", 5), Near("dock", 1, ship)], [d.Say(d.Pal, $"in{n}"), new(Gone: ship), new(Send: new(ferry, 1, "dock", Tag: "ships", Calm: true, Least: 90)), .. n == 2 ? (MissionDeed[])[new(Send: new(Kind(d.You, "tank"), 0, "camp"))] : n == 1 ? [new(Send: new(Kind(d.You, "rockets"), 0, "camp", All(2)))] : []]);
        }
        d.On("rule", [After("start", 7)], d.Say(d.Pal, "rule"));
        d.On("seen", [After("start", 24)], d.Say(d.Foe, "start-foe"));
        // They come as long as they see it. When it is dark they stop where they are.
        int waves = d.Long ? 26 : 15;
        for (int n = 0; n < waves; n++) d.On($"wave{n}", [After(n == 0 ? "start" : $"wave{n - 1}", n == 0 ? 18 : d.Long ? 30 : 27), Near("lamp"), Not("turn")], d.Foes(n % 2 == 0 ? "one" : "two", 1_750 + 60 * n, "camp", "raiders"));
        d.Often("dark", [After("start", 20), None("lamp"), Not("turn"), Left("raiders", 1)], 10, 200, "turn", new MissionDeed(Order: "raiders", Task: MissionTask.Guard));
        d.Often("bright", [After("start", 20), Near("lamp"), Not("turn"), Left("raiders", 1)], 10, 200, "turn", new MissionDeed(Order: "raiders", Task: MissionTask.Attack, To: "camp"));

        d.Players.Add(new(1, null, Army: d.Roll(2) == 0 ? "Soviet" : "Nato", Colour: 2));
        string strange = Slowly(d.Foe);
        d.On("turn", [After("in3", 5)], [Done("ships"), d.Say(d.Pal, "turn"), new(Send: new(strange, 1, "sea", Tag: "fourth", Calm: true, Least: 30)), Show("sea", 20), new(Holds: "raiders"), new(Order: "raiders", Task: MissionTask.Guard)]);
        d.On("asks", [After("turn", 7)], [Goal("fourth"), d.Say(d.Foe, "asks"), new(Join: "raiders", Player: 0)]);
        d.Often("go4", [After("asks", 1), Near("lamp")], 6, 200, "over", new MissionDeed(Order: "fourth", Task: MissionTask.Move, To: "dock"));
        d.Often("stop4", [After("asks", 1), None("lamp")], 4, 300, "over", new MissionDeed(Order: "fourth", Task: MissionTask.Stand));
        d.On("gift", [After("asks", 6)], [.. Army(d.Foe, 2_600, Mixed).Select(a => new MissionDeed(Send: new(a.Type, 0, "camp", All(a.Count))))]);
        for (int n = 0; n < (d.Long ? 7 : 4); n++) d.On($"late{n}", [After("asks", 10 + 26 * n), Not("over")], [.. Army(d.Third, (2_600 + 350 * n) * d.Strength / 100, n % 2 == 0 ? Mixed : Foot).Select(a => new MissionDeed(Send: new(a.Type, 3, n % 2 == 0 ? "two" : "one", All(a.Count), "pirates", MissionTask.Attack, "camp")))]);
        d.On("who", [After("asks", 18)], d.Say(d.Foe, "who"));
        d.Help("camp", 1_500);
        d.Lost("dark-end", "lost", None("camp"), Near("camp", 2, "theirs"));
        d.Lost("old", "lost-old", After("start", d.Long ? 2000 : 1100), Not("in3"));
        d.End([After("asks", 20), Near("dock", 1, "fourth")], d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end"), d.Say(d.Foe, "end-last"));
        d.Minutes = 10;
        return true;
    }
}
