using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>Peace is to be signed at a table on the sand, in the middle between both, because neither goes to the other. Nobody shoots near it, until somebody comes who was not invited. And then the sea comes, and the table has to get home.</summary>
internal sealed class TheTable : Situation
{
    public override string Id => "table";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.LongGuns, Twist.FewBest, Twist.Fog, Twist.Stolen];

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Dry.Where(h => h.Fort < 0 && h.Room >= 14).SelectMany(h => d.Coast.From(h).Where(w => w.Wet > 110 && w.Low is >= 30 and < 72 && w.To.Room >= 14 && w.To.Fort < 0).SelectMany(w => d.Coast.From(h).Where(s => s.To != w.To && s.Low is >= 30 and < 85 && Apart(h, w.To, s.To, 0.8) && Far(s.To, w.To) > 150).Select(s => new { Home = h, Way = w, Side = s.To }))));
        if (found == null) return false;
        d.Put("home", found.Home);
        d.Put("sand", found.Way.X, found.Way.Y, 30);
        d.Put("theirs", found.Way.To);
        d.Put("side", found.Side);
        d.SeaFrom = 15;
        d.Players.Add(new(1, null, Army: d.Roll(2) == 0 ? "Soviet" : "Nato", Colour: 2));
        d.Units.Add(new("gold-runner", 1, "sand", Tag: "table", Name: d.Words("name"), Model: "tea-cart", Calm: true, Least: 25));
        d.Truce = new("table", 48, "turn");
        d.Own("home", 8_500);
        foreach ((string type, int count) in Army(d.Foe, 4_500, Mixed)) d.Units.Add(new(type, 2, "theirs", All(count), "guests", MissionTask.Move, "sand", Calm: true));
        d.Aim(new("go", d.Words("goal"), "sand"));
        d.Aim(new("wait", d.Words("goal-wait"), "sand", Seconds: All(42)));
        d.Aim(new("guard", d.Words("goal-guard"), "sand", Until: TidePhase.Rising));
        d.Aim(new("bring", d.Words("goal-bring"), "home", Escort: "table"));
        d.Aim(new("hold", d.Words("goal-hold"), "home"));
        MissionDeed[] Others(string at, int money, string to, (string, int)[] parts, bool bold = false) => [.. Army(d.Third, money * d.Strength / 100, parts).Select(a => new MissionDeed(Send: new(a.Type, 3, at, All(a.Count), "others", MissionTask.Attack, to, Bold: bold)))];

        d.On("start", [], new(Calm: All(900)), Goal("go"), d.Say(d.Pal, "start"));
        d.On("foe", [After("start", 7)], d.Say(d.Foe, "start-foe"));
        d.On("there", [After("start", 6), Near("sand", 2)], Done("go"), Goal("wait"), d.Say(d.Pal, "sit"));
        d.On("talk1", [After("there", 8)], d.Say(d.Foe, "talk1"));
        d.On("talk2", [After("there", 16)], d.Say(d.Pal, "talk2"));
        d.On("talk3", [After("there", 28)], d.Say(d.Foe, "talk3"));
        d.On("turn", [After("there", 42)], [Done("wait"), Goal("guard"), d.Say(d.Pal, "turn"), new(Calm: All(66)), .. Others("side", 2_600, "sand", Swift), .. Others("theirs", 1_800, "sand", Foot)]);
        d.On("join", [After("turn", 7)], new MissionDeed(Join: "guests", Player: 0), d.Say(d.Foe, "join"));
        d.On("second", [After("turn", 22)], Others("side", 2_900, "sand", Mixed));
        d.On("hurry", [After("turn", 40), Sea(TidePhase.Ebb)], new MissionDeed(Calm: All(0)), new(Skip: All(150)));
        d.On("crowd", [After("turn", 30)], Others("theirs", 6_000, "sand", Heavy, bold: true));
        d.On("water", [After("turn", 42)], [Done("guard"), Goal("bring"), new(Order: "table", Task: MissionTask.Move, To: "home"), d.Say(d.Pal, "water")]);
        d.On("wheel", [After("water", 8)], d.Say(d.Foe, "wheel"));
        d.Later("dry", [After("water", 10), new(Near: "home", Who: "table", Least: 1)], 3, [Done("bring"), Goal("hold"), d.Say(d.Foe, "dry"), .. Others("side", 2_800, "home", Mixed)]);
        d.On("dry2", [After("dry", 26)], Others("side", 3_300, "home", Foot));
        d.On("dry3", [After("dry", 54)], Others("side", 3_600, "home", Mixed));
        d.On("pen", [After("dry", 20)], d.Say(d.Pal, "pen"));
        d.Help("home", 1_500);
        d.Lost("lost", "lost", After("start", 20), Left("table", most: 0));
        d.Lost("beach", "lost", After("dry", 10), None("home"), Near("home", 2, "theirs"));
        d.Lost("slow", "lost-slow", After("start", 330), Not("there"));
        d.End([After("dry", 96)], d.Say(d.Foe, "end-foe"), d.Say(d.Pal, "end"), d.Say(d.Foe, "end-last"));
        d.Minutes = 6;
        return true;
    }
}
