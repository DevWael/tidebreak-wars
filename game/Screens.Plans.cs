using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The plan that friends draw, near and far, by day and at night, on sand and on the sea: to judge whether it looks like chalk and says what it means.
public partial class Screens
{
    private async Task Plans()
    {
        foreach (string name in (string[])["plan", "plan-night", "plan-story"]) if (Wants(name)) await PlanAt(name, name == "plan-night");
        if (Wants("plan-loading"))
        {
            var loading = new LoadingScreen(new MatchSetup(4, Six(), Map: "Great Delta", Mode: MatchMode.Bases, MapKnown: true), plans: true); // no text
            SketchEarly("Great Delta"); // no text
            main.Show(loading);
            loading.Show(0.3f);
            await Save("plan-loading");
            main.Show(new LoadingScreen(MatchSetup.AgainstIsle(8, NewCoast.SkerryBay.Title, BotLevel.Medium, [null, BotLevel.Hard]).With("egypt", "france", "russia"), plans: true));
            await Save("plan-loading-isle");
        }
        if (Wants("plan-setup"))
        {
            MatchChoice.SetBases(true);
            MatchChoice.SetMap("Great Delta"); // no text
            MatchChoice.Arrange(0, 0, 1, 1, 1);
            main.Preview("start");
            await Frames(4);
            SketchEarly("Great Delta"); // no text
            await Save("plan-setup");
        }
        foreach (bool isle in (bool[])[false, true]) if (Wants(isle ? "plan-isle" : "plan-wave")) await PlanThreat(isle);
    }

    private static PlayerSetup[] Six() => [.. ((string[])["germany", "usa", "france", "russia", "china", "iran"]).Select((c, n) => new PlayerSetup((byte)(n / 3), n == 0 ? null : n < 3 ? BotLevel.Hard : BotLevel.Medium, Country: c, Colour: ((int[])[0, 4, 2, 1, 6, 7])[n]))];

    private static void SketchEarly(string map)
    {
        EarlyPlan.For(map);
        EarlyPlan.Forget();
        EarlyPlan.Add(new EarlyPlan.Drawn(0, PlanKind.Go, [new(1010, 1180), new(960, 900), new(760, 720)]), true);
        EarlyPlan.Add(new EarlyPlan.Drawn(0, PlanKind.Hold, [.. Enumerable.Range(0, 12).Select(n => new Vector2(620, 620) + Vector2.FromAngle(n * Mathf.Tau / 12) * 110)]), true);
        EarlyPlan.Add(new EarlyPlan.Drawn(0, PlanKind.Avoid, [new(1150, 500), new(1250, 610), new(1245, 500), new(1150, 605)]), true);
    }

    /// <summary>Where the next wave comes from, and where the island walks.</summary>
    private async Task PlanThreat(bool isle)
    {
        GetViewport().Disable3D = true;
        _battle = main.StartMatch((isle ? MatchSetup.AgainstIsle(8, NewCoast.SkerryBay.Title, BotLevel.Medium, [null]).With("egypt", "russia") : MatchSetup.Survive(8, "Storm Coast", BotLevel.Medium, friend: BotLevel.Hard)) with { MapKnown = true });
        await Settle();
        _battle.SkipTo((isle ? 200 : 5) * Tide.TicksPerSecond);
        await Frames(10);
        for (int n = 0; n < 200 && _battle.Threats.Count == 0; n++) await Frames(1);
        await Frames(12);
        Vector2[] way = _battle.Threats[0].Points;
        _battle.LookFrom(way[^1].Lerp(way[^2], 0.4f), 190, 0);
        await Mouse(960, 1060);
        await Save(isle ? "plan-isle" : "plan-wave");
        _battle.LookFrom(way[way.Length / 2], 420, 0);
        await Save(isle ? "plan-isle-far" : "plan-wave-far");
    }

    /// <summary>The match so far as a story, at the time of the plan.</summary>
    private async Task PlanStory()
    {
        _battle.SkipTo(_battle.Match.World.Tick + 60 * Tide.TicksPerSecond);
        (TidebreakWars.Saves.ReplayHead head, TidebreakWars.Saves.Tape tape) = _battle.PhotoTape();
        (TidebreakWars.Film.Saga saga, _, _) = StoryLook.Read(head, tape);
        var page = new StoryPage(new StoryWork(head, tape, false), saga, false);
        main.Show(page);
        await Frames(3);
        page.Hold(saga.Clock.SecondsAt(saga.Plans[0].From + 15 * Tide.TicksPerSecond));
        await Save("plan-story");
    }

    private async Task PlanAt(string name, bool night)
    {
        GetViewport().Disable3D = true;
        _battle = main.StartMatch(new MatchSetup(4, Six(), Map: "Great Delta", Mode: MatchMode.Bases, MapKnown: true) { SeaFrom = 235, StartMoney = 20000, Hour = night ? DayChoice.Night : DayChoice.Day });
        await Settle();
        Match match = _battle.Match;
        Map map = match.World.Map;
        _battle.Paused = true;
        // The match begins shortly before the Flood, so nothing has to be played first.
        _battle.SkipTo(75 * 20);
        int home = map.Home(match.World.StartOf(0), Mover.Land);
        int[] dry = [.. Enumerable.Range(0, map.High / 12).SelectMany(y => Enumerable.Range(0, map.Wide / 12).Select(x => y * 12 * map.Width + x * 12)).Where(cell => map.NeverCloses(Mover.Land, cell) && map.CanPark(Mover.Land, cell) && map.Region(Mover.Land, cell) == map.Region(Mover.Land, home))];
        int over = dry.Where(c => map.Between(c, home) is > 200_000L * 200_000 and < 420_000L * 420_000 && map.CrossesFlatsFrom(home, c)).OrderBy(c => map.Between(c, home)).First();
        int stay = dry.Where(c => map.Between(c, home) is > 90_000L * 90_000 and < 260_000L * 260_000 && map.Between(c, over) > 160_000L * 160_000).OrderBy(c => map.Between(c, home)).First();
        Vector2 At(int cell) => new Vector2(map.CentreX(cell), map.CentreY(cell)) / 1000;
        Vector2 a = At(home), b = At(over), c = At(stay), side = (b - a).Orthogonal() * 0.16f;
        // Armies that can come along: of the player, and of both allies.
        for (int p = 0; p < 3; p++)
            foreach (int cell in dry.Where(cell => map.Between(cell, CellOf(a.Lerp(b, 0.02f * p))) > 30_000L * 30_000).OrderBy(cell => map.Between(cell, CellOf(a.Lerp(b, 0.1f * p)))).Take(9)) match.World.Add(match.Own(p, Role.Tank), (byte)p, cell);
        int CellOf(Vector2 p) => map.CellAt((int)(p.X * 1000), (int)(p.Y * 1000));
        match.Give(Match.Draw(0, PlanKind.Go, [CellOf(a.Lerp(b, 0.12f)), CellOf(a.Lerp(b, 0.4f) + side), CellOf(a.Lerp(b, 0.72f) + side * 0.7f), CellOf(b)]));
        match.Give(Match.Draw(0, PlanKind.Hold, [.. Enumerable.Range(0, 14).Select(n => CellOf(c + Vector2.FromAngle(n * Mathf.Tau / 14) * (44 + 7 * Mathf.Sin(n * 2.1f))))]));
        Vector2 cross = a.Lerp(b, 0.55f) - side * 1.3f;
        match.Give(Match.Draw(0, PlanKind.Avoid, [CellOf(cross + new Vector2(-28, -25)), CellOf(cross + new Vector2(27, 26)), CellOf(cross + new Vector2(26, -27)), CellOf(cross + new Vector2(-27, 24))]));
        _battle.SkipTo(match.World.Tick + 25 * 20);
        GD.PrintErr($"{name}: {string.Join(", ", match.Plans.Select(p => $"{p.Kind} due in {(p.Due - match.World.Tick) / 20} s"))}");
        _battle.Paused = false;
        await Frames(12);
        _battle.Paused = true;
        if (name == "plan-story") { await PlanStory(); return; }
        (Vector2 Look, float Zoom, string Name)[] views = [(a.Lerp(b, 0.55f), 175, "arrow"), (a.Lerp(b, 0.55f), 75, "near"), (c, 100, "ring"), (a.Lerp(b, 0.5f), 330, "far")];
        foreach ((Vector2 look, float zoom, string view) in views)
        {
            _battle.LookFrom(look, zoom, 0);
            await Mouse(960, 1060);
            await Save($"{name}-{view}");
        }
    }
}
