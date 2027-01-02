using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>The sea has gone and does not come back, and crates lie on its floor. Each one further out is better. In the fifth is no present but a tap, and now somebody has turned it on.</summary>
internal sealed class TheTap : Situation
{
    public override string Id => "tap";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.Hunted, Twist.Stolen, Twist.FewBest, Twist.Fog];

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Dry.Where(a => a.Fort < 0 && a.Room >= 14).Select(a => new { Shore = a, Flats = d.Coast.Flats(a).Where(f => f.Seconds is >= 9 and <= 52).OrderBy(f => f.Seconds).ToArray() }).Where(f => f.Flats.Length >= 6 && f.Flats[^1].Seconds >= 34)
            .SelectMany(f => d.Coast.From(f.Shore).Where(w => w.Low is >= 40 and < 90 && w.Wet > 60 && w.To.Fort < 0).Select(w => new { f.Shore, f.Flats, Other = w.To })));
        if (found == null) return false;
        d.Put("shore", found.Shore);
        d.Put("other", found.Other);
        // The nearest, the furthest, and between them every second one.
        (Spot Sand, int Seconds)[] all = found.Flats;
        Spot[] crates = [.. Enumerable.Range(0, 6).Select(n => all[n * (all.Length - 1) / 5].Sand).Distinct()];
        if (crates.Length < 6) return false;
        for (int n = 0; n < crates.Length; n++)
        {
            d.Put($"crate{n + 1}", crates[n].X, crates[n].Y, 13);
            d.Things.Add(new("parcel", $"crate{n + 1}"));
        }
        d.Own("shore", 7_500);
        d.Aim(new("open", d.Words("goal"), "parcels", Counts: MissionCount.Opened, Need: All(5)));
        d.Aim(new("run", d.Words("goal-run"), "shore", Until: TidePhase.Flood, Runs: true));
        d.Aim(new("hold", d.Words("goal-hold"), "shore", Seconds: All(75)));

        d.On("start", [], new(Calm: All(3600)), Goal("open"), d.Say(d.Pal, "start"));
        d.On("foe", [After("start", 7)], d.Say(d.Foe, "start-foe"));
        MissionDeed Comes(string role, int count) => new(Send: new(Kind(d.You, role), 0, "opened", All(count)));
        d.On("box1", [new(Opened: 1)], [d.Say(d.Pal, "box1"), Comes("rockets", 3), .. d.Foes("other", 1_700, "crate3", "raiders")]);
        d.On("box2", [new(Opened: 2)], [d.Say(d.Pal, "box2"), Comes("tank", 2)]);
        // One of them is a bad surprise.
        d.On("box3", [new(Opened: 3)], [d.Say(d.Foe, "box3"), .. d.Foes("opened", 1_900, "shore", "raiders", MissionTask.Hunt, parts: Foot), .. d.Foes("other", 1_900, "crate4", "raiders")]);
        d.On("box4", [new(Opened: 4)], [d.Say(d.Pal, "box4"), Comes("own", 2), Comes("engineer", 1)]);
        d.Waves("more", "start", 25, 32, 6, 1_500, ["other"], "crate4", "turn");
        d.Later("crowd", [new(Opened: 4)], 6, d.Foes("other", 6_500, "crate5", "crowd", bold: true, parts: Heavy));
        d.On("turn", [new(Opened: 5)], new(Calm: All(0)), new(Skip: All(150)), d.Say(d.Pal, "turn"), Done("open"), Goal("run"));
        d.On("turn-foe", [After("turn", 7)], [d.Say(d.Foe, "turn-foe"), .. d.Foes("other", 5_500, "crate5", "crowd", bold: true, parts: Heavy)]);
        d.On("water", [After("turn", 20), Sea(TidePhase.Flood)], [Done("run"), Goal("hold"), d.Say(d.Pal, "water")]);
        d.On("boats", [After("water", 4)], d.Foes("other", 2_800, "shore", "raiders", swims: true));
        d.On("boats2", [After("water", 32)], d.Foes("other", 3_200, "shore", "raiders", swims: true));
        d.Help("shore", 1_500);
        d.Lost("lost", "lost", After("water", 10), None("shore"), Near("shore", 2, "theirs"));
        d.Lost("old", "lost-old", After("start", 780), Not("turn"));
        d.End([After("water", 76)], d.Say(d.Pal, "end"), d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end-last"));
        d.Minutes = 9;
        return true;
    }
}
