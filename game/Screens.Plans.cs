using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// The plan that friends draw, near and far, by day and at night, on sand and on the sea: to judge whether it looks like chalk and says what it means.
public partial class Screens
{
    private async Task Plans()
    {
        foreach (string name in (string[])["plan", "plan-night"]) if (Wants(name)) await PlanAt(name, name == "plan-night");
    }

    private async Task PlanAt(string name, bool night)
    {
        string[] countries = ["germany", "usa", "france", "russia", "china", "iran"];
        GetViewport().Disable3D = true;
        _battle = main.StartMatch(new MatchSetup(4, [.. countries.Select((c, n) => new PlayerSetup((byte)(n / 3), n == 0 ? null : n < 3 ? BotLevel.Hard : BotLevel.Medium, Country: c, Colour: ((int[])[0, 4, 2, 1, 6, 7])[n]))], Map: "Great Delta", Mode: MatchMode.Bases, MapKnown: true) { SeaFrom = 235, StartMoney = 20000, Hour = night ? DayChoice.Night : DayChoice.Day });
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
        (Vector2 Look, float Zoom, string Name)[] views = [(a.Lerp(b, 0.55f), 175, "arrow"), (a.Lerp(b, 0.55f), 75, "near"), (c, 100, "ring"), (a.Lerp(b, 0.5f), 330, "far")];
        foreach ((Vector2 look, float zoom, string view) in views)
        {
            _battle.LookFrom(look, zoom, 0);
            await Mouse(960, 1060);
            await Save($"{name}-{view}");
        }
    }
}
