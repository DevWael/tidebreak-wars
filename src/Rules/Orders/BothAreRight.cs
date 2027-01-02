using static TidebreakWars.Rules.OrderDraft;

namespace TidebreakWars.Rules;

/// <summary>Two enemies fight each other, and neither may win. So one always shoots at the stronger one, and each time the weaker one believes that he has found a friend, and says thank you with a tank.</summary>
internal sealed class BothAreRight : Situation
{
    public override string Id => "both";
    public override Twist[] Twists => [Twist.None, Twist.NoTanks, Twist.LongGuns, Twist.Night, Twist.FewBest];

    public override bool CanBeLong => true;

    public override bool Lay(OrderDraft d)
    {
        var found = d.Some(d.Coast.Dry.Where(m => m.Fort < 0 && m.Room >= 16).SelectMany(m =>
        {
            Way[] near = [.. d.Coast.From(m).Where(w => w.Dry is >= 20 and < 52 && w.Wet < 60 && w.To.Room >= 14 && w.To.Fort < 0)];
            return near.SelectMany(a => near.Where(b => b.To.Id > a.To.Id && Math.Abs(a.Dry - b.Dry) < 14 && Apart(m, a.To, b.To, -0.2)).SelectMany(b => near.Where(c => c != a && c != b && Apart(m, a.To, c.To, 0.55) && Apart(m, b.To, c.To, 0.55)).Select(c => new { Field = m, A = a.To, B = b.To, Camp = c.To })));
        }));
        if (found == null) return false;
        d.Put("field", found.Field);
        d.Put("a", found.A);
        d.Put("b", found.B);
        d.Put("camp", found.Camp);
        d.Players.Add(new(2, d.Third, Colour: 2));
        d.SeaFrom = 420; // they fight until the water is high
        d.Special = ("balance", "Two enemies, and neither may win");
        d.Own("camp", 7_500);
        // Nobody knows who is stronger today, and it changes.
        int first = d.Roll(2);
        void Side(string who, string tag, int player, string at, int strong)
        {
            foreach ((string type, int count) in Army(who, 5_500 * strong / 100, Mixed)) d.Units.Add(new(type, player, at, All(count), tag, MissionTask.Attack, "field"));
            for (int n = 0; n < (d.Long ? 24 : 11); n++)
            {
                // Each has a good quarter of an hour in turn.
                int now = (n / (d.Long ? 4 : 3) + first + player) % 2 == 0 ? 130 : 85;
                d.On($"{tag}{n}", [After("start", 20 + 24 * n), Not("over")], [.. Army(who, 1_600 * now / 100, n % 3 == 0 ? Foot : n % 3 == 1 ? Mixed : Swift).Select(a => new MissionDeed(Send: new(a.Type, player, at, All(a.Count), tag, MissionTask.Attack, "field")))]);
            }
        }
        d.Aim(new("wait", d.Words("goal"), "camp", Until: TidePhase.Flood));
        d.Aim(new("hit-a", OrderWords.Pick("both", "goal-hit", d.Foe, ref d.Dice).Text, "team-a", Until: TidePhase.Flood));
        d.Aim(new("hit-b", OrderWords.Pick("both", "goal-hit", d.Third, ref d.Dice).Text, "team-b", Until: TidePhase.Flood));
        d.On("start", [], Goal("wait"), d.Say(d.Pal, "start"));
        d.On("offer-a", [After("start", 7)], d.Say(d.Foe, "offer"));
        d.On("offer-b", [After("start", 14)], d.Say(d.Third, "offer"));
        Side(d.Foe, "team-a", 2, "a", first == 0 ? 120 : 85);
        Side(d.Third, "team-b", 3, "b", first == 0 ? 85 : 120);
        const int apart = 2;
        foreach ((string strong, string weak, string goal, string who) in new[] { ("team-a", "team-b", "hit-a", d.Third), ("team-b", "team-a", "hit-b", d.Foe) })
        {
            string other = goal == "hit-a" ? "hit-b" : "hit-a";
            d.Often($"now-{goal}", [After("start", 20), new(Ahead: strong, Of: weak, Least: apart), Not("over")], 9, 99, "over", Goal(goal));
            // Whoever is helped says thank you, twice, and each time with a tank.
            for (int n = 1; n <= 2; n++) d.On($"thanks-{goal}{n}", [After($"now-{goal}", 8), After("start", (d.Long ? 90 : 50) + (d.Long ? 180 : 90) * n)], d.Say(who, $"thanks{n}"), new MissionDeed(Send: new(Kind(who, n == 1 ? "tank" : "own"), 0, "camp", All(2))));
        }
        d.On("turn", [After("start", d.Long ? 330 : 165)], d.Say(d.Pal, "turn"));
        d.On("toast-a", [After("start", d.Long ? 520 : 235)], d.Say(d.Foe, "toast"));
        d.On("toast-b", [After("start", d.Long ? 527 : 242)], d.Say(d.Third, "toast"));
        d.Help("camp", 1_600);
        d.Later("lost-a", [After("start", 40), Left("team-a", most: 0), Not("over")], 14, new MissionDeed(End: "lost", Text: d.Words("lost")));
        d.Later("lost-b", [After("start", 40), Left("team-b", most: 0), Not("over")], 14, new MissionDeed(End: "lost", Text: d.Words("lost")));
        d.On("over", [After("start", 120), Sea(TidePhase.Flood)], new MissionDeed(Peace: true), d.Say(d.Foe, "end"));
        d.On("last1", [After("over", 5)], d.Say(d.Third, "end"));
        d.On("last2", [After("over", 10)], d.Say(d.Pal, "end-last"));
        d.On("won", [After("over", 16)], new MissionDeed(End: "won"));
        d.Minutes = 6;
        return true;
    }
}
