using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=forts: every map looks as the rules say, and an army drives into the great fortress of Storm Coast, through a gate or the broken wall and nowhere else.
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
        // Looked at every fifth of a second: the fastest of them drives 3 m in that time, and no wall is thinner than 4 m.
        int[][] ways = [.. fort.Gates!, .. fort.Weak!.Select(w => w.Place)];
        float[] missed = [.. sent.Select(_ => float.MaxValue)]; // how near each of them came to a way in
        int inWall = 0, end = battle.Now.Tick + 160 * Tide.TicksPerSecond;
        while (sent.Length > 0 && sent.Max(Away) > 40 && battle.Now.Tick < end)
        {
            for (int look = 0; look < 5; look++)
            {
                battle.SkipTo(battle.Now.Tick + 4);
                inWall += sent.Count(i => world.Alive[i] && world.Map.IsBarred(Mover.Land, world.Map.CellAt(world.X[i], world.Y[i])));
                for (int n = 0; n < sent.Length; n++) missed[n] = Math.Min(missed[n], ways.Min(w => new Vector2(world.X[sent[n]] - w[0], world.Y[sent[n]] - w[1]).Length() / 1000));
            }
            await Frames(1);
        }
        Check("the whole army, tank and all, stands in the court of the fortress", sent.Any(i => world.Kind[i] == Mover.Land) && sent.All(i => world.Alive[i] && Away(i) <= 40), $"{string.Join(" ", sent.Select(i => $"{world.TypeOf(i).Id} {Away(i):F0} m"))} at tick {battle.Now.Tick}");
        Check("each of them came through a gate or the broken wall", missed.All(m => m < 14), string.Join(" ", missed.Select(m => $"{m:F0} m")));
        Check("and nobody drove through a wall", inWall == 0, $"{inWall} times");
        Shoot("forts-army");
    }
}
