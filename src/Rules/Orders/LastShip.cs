using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>Four ships take people home. Three leave in time. The fourth sits on a sandbank, and low water opens a second way to the pier. At the end the one who waits for nobody has waited.</summary>
internal sealed class LastShip : Situation
{
    public override string Id => "late";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.LongGuns, Twist.Night, Twist.Fog, Twist.FewBest, Twist.Stolen];

    public override bool CanBeLong => true;

    public override bool Lay(OrderDraft d)
    {
        // A pier with a road that is always dry, and if the coast has it a second one that only low water opens.
        var found = d.Some(d.Coast.Docks.Where(p => p.Land.Fort < 0 && p.Land.Room >= 16 && p.Lanes.Any(l => l.Far is > 240 and < 620)).SelectMany(p => d.Coast.From(p.Land).Where(w => w.Dry is >= 34 and < 75 && w.Wet < 60 && w.To.Room >= 14)
            .Select(w => new { Pier = p, Road = w, Flat = d.Coast.From(p.Land).Where(f => f.Wet > 70 && f.Low is >= 26 and < 75 && (f.Dry == 0 || f.Dry > f.Low * 3 / 2) && f.To != w.To && Apart(p.Land, w.To, f.To, 0.6)).MinBy(f => f.Low) })).Where(f => f.Flat != null));
        if (found == null) return false;
        Spot pier = found.Pier.Land;
        (Spot sea, _) = d.Any(found.Pier.Lanes.Where(l => l.Far is > 240 and < 620).ToArray());
        d.Put("pier", pier);
        d.Put("dock", found.Pier.X, found.Pier.Y, 34);
        d.Put("out", sea.X, sea.Y, 90);
        d.Put("road", found.Road.To);
        d.Put("sand", found.Flat!.To);
        d.Put("middle", found.Flat.X, found.Flat.Y, 30);
        bool isLong = d.Long;
        int Slow(int seconds) => isLong ? seconds * 2 : seconds;
        d.SeaFrom = 245;
        d.Own("pier", 9_500);
        string ferry = Kind(d.Pal, "ferry");
        for (int n = 1; n <= 3; n++) d.Units.Add(new(ferry, 1, "dock", Tag: $"ship{n}", Least: 30));
        d.Units.Add(new(Kind(d.Pal, "truck"), 1, "pier", All(3), "trucks", Least: 20));
        string hold = d.Words("goal"), wait = d.Words("goal-wait");
        d.Aim(new("hold", hold, "pier"));
        d.Aim(new("wait", wait, "pier", Until: TidePhase.Flood));
        d.Aim(new("load", hold, "pier"));

        d.On("start", [], Goal("hold"), d.Say(d.Pal, "start"));
        for (int n = 1; n <= 3; n++)
        {
            d.On($"away{n}", [After("start", Slow(25 + n * 45))], new MissionDeed(Order: $"ship{n}", Task: MissionTask.Move, To: "out"), d.Say(d.Pal, $"away{n}"));
            d.On($"gone{n}", [Near("out", 1, $"ship{n}")], new MissionDeed(Gone: $"ship{n}"));
        }
        d.Waves("wave", "start", 10, 46, 4, 1_700, ["road"], "pier", "turn");
        d.On("turn", [After("away3", Slow(12)), Sea(TidePhase.Ebb)], Done("hold"), Goal("wait"), d.Say(d.Pal, "turn"), new(Send: new(ferry, 1, "out", Tag: "last", Least: 25)), Show("out", 16));
        d.On("taunt", [After("turn", 8)], d.Say(d.Foe, "turn-foe"));
        d.On("flat", [After("turn", 20)], d.Say(d.Pal, "flat"), Show("middle", 14));
        d.Waves("ebb", "turn", 16, 32, 6, 1_750, ["sand", "road", "sand"], "pier", "free", 5);
        d.On("help-ebb", [After("turn", Slow(70))], new MissionDeed(Send: new(Kind(d.You, "rockets"), 0, "pier", All(d.Code.Hard < 5 ? 3 : 2))), new MissionDeed(Send: new(Kind(d.You, "tank"), 0, "pier", All(1))));
        d.On("free", [After("turn", 30), Sea(TidePhase.Flood)], Done("wait"), Goal("load"), new(Order: "last", Task: MissionTask.Move, To: "dock"), d.Say(d.Pal, "free"));
        d.Waves("late", "free", 6, 34, 2, 2_100, ["road"], "pier", "over", 5);
        d.On("there", [After("free", 12), Near("dock", 1, "last")], new MissionDeed(Gone: "trucks"), d.Say(d.Pal, "there"));
        d.On("sails", [After("there", 22)], new MissionDeed(Order: "last", Task: MissionTask.Move, To: "out"));
        d.Lost("taken", "lost", None("pier"), Near("pier", 2, "theirs"));
        d.Help("pier", 1_500);
        d.End([After("sails", 14)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Parts = [d.Words("part1"), d.Words("part2")];
        return true;
    }
}
