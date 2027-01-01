using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=nature: plants stand where the map says, always the same ones, and what war does to them can be taken back.
public partial class SelfTest
{
    private async Task CheckNature()
    {
        var wrong = new List<string>();
        int plants = 0, kinds = 0;
        foreach (string title in MapFile.All.Select(m => m.Title))
        {
            await Frames(1);
            Landscape land = Landscape.Of(title);
            Planting planting = Planting.Of(land);
            Planting.Plant[] grown = [.. planting.Groups.Where(g => g.Kind is not ("drift" or "kelp")).SelectMany(g => g.Plants)];
            // Beyond the edge a village has a clearing. Inside of the map no tree may be missing.
            HashSet<Landscape.Thing> cleared = Planting.Cleared(land);
            if (cleared.Any(t => t.X >= 0 && t.Z >= 0 && t.X <= land.MapWide && t.Z <= land.MapHigh)) wrong.Add($"{title} has lost a tree inside of the map");
            Landscape.Thing[] wanted = [.. land.Things.Where(t => Flora.IsPlant(t.Name) && !cleared.Contains(t)), .. land.Worked.Trees];
            plants += grown.Length;
            kinds = Math.Max(kinds, planting.Groups.Select(g => g.Kind).Distinct().Count());
            // The same number, and each of them on its own spot: units see and hide as the map says, so the picture may not differ.
            var spots = grown.Select(p => new Vector2(p.Where.Origin.X, p.Where.Origin.Z)).ToHashSet();
            if (grown.Length != wanted.Length || wanted.Any(t => !spots.Contains(new Vector2(t.X, t.Z)))) wrong.Add($"{title} has {grown.Length} plants of {wanted.Length}");
            if (planting.Groups.Any(g => g.List.Any(n => !float.IsFinite(n)))) wrong.Add($"{title} has a broken number");
            if (land.Things.Any(t => Flora.IsPlant(t.Name) && (Flora.Of(land.Id, t) is not { } one || Flora.Of(land.Id, t) != one))) wrong.Add($"{title} does not know what grows there");
            if (Flora.KindsOf(land).Any(k => !Godot.FileAccess.FileExists($"res://assets/nature/{k}.plant"))) wrong.Add($"{title} wants a plant without a file");
        }
        Check("every plant of every map stands where the map says", wrong.Count == 0 && plants > 10_000, wrong.Count == 0 ? $"{plants} plants, up to {kinds} kinds on a map" : string.Join("; ", wrong));

        Battle battle = main.StartMatch(MatchSetup.Bases(Seed) with { Map = "Great Delta" }, open: true);
        HideWorld(battle);
        await Frames(6);
        battle.Paused = true;
        Scenery wood = battle.GetChildren().OfType<Terrain>().Single().Scenery!;
        var place = new Vector3(920, 0, 60);
        (int fallen, int torn) = wood.Harmed();
        Check("a wood is whole at the beginning", fallen + torn == 0);
        wood.Fell(place, 30, true);
        (fallen, torn) = wood.Harmed();
        Check("a blast throws trees down, and those around it lose leaves", fallen > 10 && torn > 5, $"{fallen} fell, {torn} lost leaves");
        wood.StandUp();
        (fallen, torn) = wood.Harmed();
        Check("in the next battle on this ground they stand again", fallen + torn == 0, $"{fallen} lie, {torn} are bare");
        Vector3 bush = wood.AnyBush();
        wood.DriveOver(bush, 1.5f);
        Check("a vehicle presses the bushes in its way flat", wood.Harmed().Fallen > 0);
        wood.StandUp();
        wood.Sweep(place, Vector3.Right, 30, 12, 1000);
        Check("a wave throws down the trees that it reaches", wood.Harmed().Fallen > 3, $"{wood.Harmed().Fallen} fell");
        wood.StandUp();
        FilmSet.Measure(Landscape.Of("Great Delta")); // a film knows the plants, which have no model file
    }
}
