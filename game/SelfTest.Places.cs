using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=places: the choice in the set-up, and soldiers who take a lighthouse with mouse and keys, hold it and lose it again.
public partial class SelfTest
{
    private async Task CheckPlaces()
    {
        // The choice: on is the usual one, and only the large maps have it.
        MatchChoice.SetMap("Storm Coast");
        Check("places to capture are on from the start", MatchChoice.Places && MatchChoice.Setup(5).Landmarks);
        await Press("Rules");
        await Frames(3);
        Shoot("places-rules");
        Check("the rules with the places fit the screen", Fits() && Says("PLACES TO CAPTURE") && Says("MAP"));
        // More than one rule can be off: the one under these words.
        Label words = Find<Label>(main).First(l => l.IsVisibleInTree() && l.Text.Equals("Places to capture", StringComparison.OrdinalIgnoreCase));
        Button off = Find<Button>(main).Where(b => b.IsVisibleInTree() && b.Text == "Off").MinBy(b => b.GetGlobalRect().GetCenter().DistanceTo(words.GetGlobalRect().GetCenter()))!;
        await Click(off.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        var kept = new ConfigFile();
        kept.Load("user://match.cfg");
        Check("Off is remembered, and the next match has none", !MatchChoice.Setup(5).Landmarks && !kept.GetValue("match", "places").AsBool());
        await Press("Done");
        MatchChoice.SetPlaces(true);
        MatchChoice.SetMap(Map.WaddenSea);
        Check("a small map has none", !MatchChoice.Setup(5).Landmarks);

        Battle battle = main.StartMatch(MatchSetup.Teams(Seed, "Storm Coast", "1v1", BotLevel.Easy, true) with { Landmarks = true });
        await Frames(6);
        HideWorld(battle);
        World world = battle.Match.World;
        PlaceLabels labels = main.Hud!.Part<PlaceLabels>();
        int light = Array.FindIndex(battle.Places, p => p.Kind == LandmarkKind.Lighthouse), cell = battle.Places[light].Cell;
        Vector3 spot = battle.SpotOf(light);
        Vector2 On(Vector3 place) => battle.Camera.UnprojectPosition(place);
        Check("a place that nobody has seen is not shown", !battle.Now.Places[light].Found && labels.Plates.Count == 0);

        // Four soldiers come, find it, and the card says what it gives.
        int[] squad = [.. Enumerable.Range(0, 4).Select(n => world.Add(world.Types.Find("riflemen"), Battle.Player, cell + 15 + n * Map.Width))];
        battle.LookFrom(new Vector2(spot.X, spot.Z), 130, 0);
        battle.SkipTo(battle.Now.Tick + 4);
        await Frames(4);
        Check("soldiers find the place, and its plate says that it is free", battle.Now.Places[light].Found && labels.Plates.TryGetValue(light, out var plate) && plate.State == "Free", $"{labels.Plates.Count}");
        await Over(On(spot));
        await Until(() => labels.Said != "", 90);
        Check("the card says what it gives and how to take it", labels.Said.StartsWith("Lighthouse") && labels.Said.Contains("170 m") && labels.Said.Contains("Take it with soldiers"), labels.Said);
        Shoot("places-free");

        battle.Selected.Clear();
        battle.Selected.UnionWith(squad);
        await Click(On(spot), MouseButton.Right);
        await Frames(4);
        Check("a right-click on the building sends them beside it", squad.All(i => world.GoalOf(i) is >= 0 and var goal && Away(goal) < Match.LandmarkRadius), string.Join(" ", squad.Select(i => world.GoalOf(i) is >= 0 and var g ? Away(g) : -1)));
        double Away(int goal) => Math.Sqrt(world.Map.Between(goal, cell));
        for (int n = 0; n < 60 && battle.Now.Places[light].Taker < 0; n++) { battle.SkipTo(battle.Now.Tick + 10); await Frames(1); }
        battle.SkipTo(battle.Now.Tick + Match.TakeWork / 2);
        await Frames(3);
        Check("they are taking it", battle.Now.Places[light] is { Taker: 0, Taken: > 0.4f and < 0.95f } && labels.Plates[light].State == "You are taking it", $"{battle.Now.Places[light]}");
        Shoot("places-taking");
        await Until(() => battle.Now.Places[light].Holder == 0, 900);
        await Frames(4);
        Check("then it is yours: the plate, one piece of good news and no other", labels.Plates[light].State == "Yours" && battle.Alerts.Newest.Count(a => a.Kind == AlertKind.PlaceTaken) == 1 && battle.Alerts.Newest.All(a => a.Kind == AlertKind.PlaceTaken || a.Good), string.Join(" ", battle.Alerts.Newest.Select(a => a.Kind)));
        await Until(() => world.Views[0].Sees(cell + 70), 60);
        Check("and it sees far", world.Map.Between(cell, cell + 70) < 170_000L * 170_000 && world.Views[0].Sees(cell + 70));
        // They go home first, so that none of them stands under the mouse.
        int home = world.Map.Home(world.StartOf(0), Mover.Land);
        foreach (int i in squad) (world.X[i], world.Y[i]) = (Map.CentreX(home + 12), Map.CentreY(home + 12));
        battle.SkipTo(battle.Now.Tick + 2);
        await Frames(4);
        await Over(On(spot));
        await Until(() => labels.Said != "", 90);
        Check("now the card says that it can be lost", labels.Said.Contains("Yours. Enemy soldiers can take it."), labels.Said);
        Shoot("places-yours");

        // The enemy takes it back while the player looks elsewhere.
        for (int n = 0; n < 4; n++) world.Add(world.Types.Find("sappers"), 1, cell + 6 + n * Map.Width); // they are quick: the computer may call them away
        battle.LookAt(new Vector2(battle.HomePlace.X, battle.HomePlace.Z));
        await Until(() => battle.Alerts.Newest.Any(a => a.Kind == AlertKind.PlaceThreat), 200);
        Check("a threat to it is news", battle.Alerts.Newest.Any(a => a.Kind == AlertKind.PlaceThreat && a.Spot == light));
        await Until(() => battle.Now.Places[light].Holder == 1, 1200);
        await Frames(4);
        Check("and so is its loss, which everybody hears", battle.Now.Places[light].Holder == 1 && battle.Alerts.Newest.Any(a => a.Kind == AlertKind.PlaceLost && a.Spot == light), string.Join(" ", battle.Alerts.Newest.Select(a => a.Kind)));
        Shoot("places-lost");

        // The guns of a fort cannot be sold.
        int fort = Array.FindIndex(battle.Places, p => p.Kind == LandmarkKind.Fortress);
        int castle = battle.Places[fort].Cell;
        for (int n = 0; n < 6; n++) world.Add(world.Types.Find("engineers"), Battle.Player, castle + 2 + n % 3 + n / 3 * Map.Width);
        battle.LookFrom(new Vector2(battle.SpotOf(fort).X, battle.SpotOf(fort).Z), 190, 0);
        await Until(() => battle.Now.Places[fort].Holder == 0, 600);
        battle.SkipTo(battle.Now.Tick + 2 * 30 * Tide.TicksPerSecond + 40); // the guns come one by one, every 30 s
        await Frames(4);
        int[] guns = [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && world.Types[battle.Now.Type[i]].Id == "fort-gun")];
        Check("engineers take the fortress in a few seconds, and its guns come one by one", battle.Now.Places[fort].Holder == 0 && guns.Length >= 2, $"{guns.Length} guns");
        Shoot("places-fortress");
        await Click(On(battle.Now.Place[guns[0]] + Vector3.Up), MouseButton.Left);
        await Frames(3);
        Check("a gun can be chosen", battle.Selected.SetEquals([guns[0]]), string.Join(" ", battle.Selected));
        Shoot("places-gun");
        await Tap(Key.Z);
        await Frames(4);
        Check("but not sold", battle.Now.Alive[guns[0]]);
        await Tap(Key.Escape);

        bool Says(string text) => Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text == text);

        async Task Over(Vector2 to)
        {
            Input.WarpMouse(Window(to));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(to), GlobalPosition = Window(to) });
            await Frames(3);
        }
    }
}
