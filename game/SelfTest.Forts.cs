using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=forts: every map looks as the rules say, and an army drives into the great fortress of Storm Coast, through a gate and not through a wall.
public partial class SelfTest
{
    private async Task CheckForts()
    {
        foreach (MapPlan plan in MatchChoice.Maps)
        {
            List<string> misread = Landscape.Of(plan.Title).Check(new Map(plan.Title));
            Check($"{plan.Title} looks as the rules say", misread.Count == 0, string.Join("; ", misread));
            await Frames(1);
        }

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = "Storm Coast" });
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        FortPlace fort = world.Map.Plan.Forts!.Single(f => f.Great);
        var middle = new Vector2(fort.Place[0], fort.Place[1]) / 1000;
        Rect2 box = main.Hud!.MapBox;
        Vector2 court = box.Position + box.Size * middle / new Vector2(world.Map.Wide * 2, world.Map.High * 2);
        await Tap(Key.Q);
        await Click(court, MouseButton.Left);
        await Frames(2);
        Check("a click on the minimap shows the fortress", new Vector2(battle.Focus.X, battle.Focus.Z).DistanceTo(middle) < 25, $"{battle.Focus} {middle}");
        Shoot("forts-court");
        await Click(court, MouseButton.Right);
        await Frames(3);
        int[] sent = [.. battle.Selected.Where(i => battle.Now.Team[i] == Battle.Player && world.GoalOf(i) >= 0)];
        Check("a right-click there sends the army", sent.Length > 0, $"{battle.Selected.Count} chosen, {sent.Length} sent");
        float Away(int i) => new Vector2(battle.Now.Place[i].X, battle.Now.Place[i].Z).DistanceTo(middle);
        int inWall = 0, end = battle.Now.Tick + 140 * Tide.TicksPerSecond;
        while (sent.Length > 0 && sent.Min(Away) > 25 && battle.Now.Tick < end)
        {
            battle.SkipTo(battle.Now.Tick + 20);
            await Frames(1);
            inWall += sent.Count(i => world.Alive[i] && world.Map.IsBarred(Mover.Land, world.Map.CellAt(world.X[i], world.Y[i])));
        }
        Check("the army stands in the court of the fortress", sent.Length > 0 && sent.Min(Away) <= 25, $"{(sent.Length > 0 ? sent.Min(Away) : -1):F0} m away at tick {battle.Now.Tick}");
        Check("and nobody drove through a wall", inWall == 0, $"{inWall} times");
        Shoot("forts-army");
    }
}
