using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=land: what people have made of the land is the same each time, keeps away from bases, vents and ways, and gives way to whoever drives or builds there.
public partial class SelfTest
{
    private async Task CheckLand()
    {
        var wrong = new List<string>();
        int things = 0, fields = 0;
        foreach (MapPlan plan in MapFile.All.Where(m => !m.Practice))
        {
            await Frames(1);
            Landscape land = Landscape.Of(plan.Title);
            LandPlan made = land.Worked;
            things += made.Things.Count;
            fields += made.Fields.Count;
            if (made.Things.Any(t => !LandShapes.Knows(t.Shape)) || made.Dressed.Values.Any(s => !LandShapes.Knows(s))) wrong.Add($"{plan.Title} wants a shape that is not there");
            if (made.Things.Any(t => !float.IsFinite(t.Y + t.Turn + t.Tilt))) wrong.Add($"{plan.Title} has a broken number");
            foreach (StartPlace start in plan.Starts)
                if (made.Things.Any(t => new Vector2(t.X - start.Land[0] / 1000f, t.Z - start.Land[1] / 1000f).Length() < 30)) wrong.Add($"{plan.Title}: something stands in the base at {start.Land[0] / 1000}, {start.Land[1] / 1000}");
            foreach (int[] vent in plan.Vents.SelectMany(v => v.Places).SelectMany(p => p))
                if (made.Things.Any(t => new Vector2(t.X - vent[0] / 1000f, t.Z - vent[1] / 1000f).Length() < 6)) wrong.Add($"{plan.Title}: something stands on the vent at {vent[0] / 1000}, {vent[1] / 1000}");
            foreach (var pair in made.Homes.Where(h => h.Shape != "").GroupBy(h => h.Village).SelectMany(v => v.SelectMany(a => v.Where(b => b.Thing > a.Thing && (b.Place - a.Place).Length() < 13 && a.Shape == b.Shape)))) wrong.Add($"{plan.Title}: two houses alike side by side at {pair.Place}");
        }
        Check("fields, hedges and small things keep away from bases and vents, and no neighbours have the same house", wrong.Count == 0 && things > 40_000 && fields > 1000, wrong.Count == 0 ? $"{things} things, {fields} fields" : $"{wrong.Count}: {string.Join("; ", wrong.Take(8))}");

        Landscape one = Landscape.Of("Storm Coast");
        var again = new LandPlan(one, "Storm Coast");
        Check("the land is the same each time it is worked out", again.Things.SequenceEqual(one.Worked.Things) && again.Paint.AsSpan().SequenceEqual(one.Worked.Paint) && again.Trees.SequenceEqual(one.Worked.Trees), $"{again.Things.Count} and {one.Worked.Things.Count}");

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = "Storm Coast" }, open: true);
        HideWorld(battle);
        await Frames(6);
        battle.Paused = true;
        Scenery wood = battle.GetChildren().OfType<Terrain>().Single().Scenery!;
        Landscape.Thing tree = one.Worked.Trees.First(t => t.Name == "orchard" && t.X > 40 && t.Z > 40);
        var place = new Vector3(tree.X, 0, tree.Z);
        wood.DriveOver(place, 1.5f);
        Check("a fruit tree falls before a tank, because no rule knows of it", wood.Harmed().Fallen == 1, $"{wood.Harmed().Fallen}");
        wood.StandUp();
        wood.MakeRoom(place, 8, 8);
        Check("trees that people planted are gone where somebody builds", wood.Harmed().Fallen > 1, $"{wood.Harmed().Fallen}");
        wood.StandUp();
        Check("in the next battle they stand again", wood.Harmed().Fallen == 0);
    }
}
