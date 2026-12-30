using Godot;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=vehicle: the base vehicle, played with mouse and keys.
public partial class SelfTest
{
    private async Task CheckVehicle()
    {
        await Press("Easy");
        MatchChoice.SetCountry("france");
        MatchChoice.SetEnemy("china");
        await Press("START");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = main.GetChildren().OfType<Battle>().Single(b => !b.IsQueuedForDeletion());
        if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--shots"))) HideWorld(battle);
        await Frames(4);
        Match match = battle.Match;
        World world = match.World;
        BaseView own = battle.Base!;
        BuildMenu menu = main.Hud!.Part<BuildMenu>();
        PlacementView view = main.Hud!.Part<PlacementView>();
        SelectionPanel panel = main.Hud!.Part<SelectionPanel>();
        int home = world.Map.Home(world.StartOf(0), Mover.Land), carrier = world.Types.Find("base-carrier"), command = own.Command, plant = world.Types.Find("fusion-plant");
        int[] Mine(int type) => [.. Enumerable.Range(0, battle.Now.Count).Where(i => battle.Now.Alive[i] && battle.Now.Player[i] == Battle.Player && battle.Now.Type[i] == type)];
        Vector2 At(int cell) => battle.Camera.UnprojectPosition(battle.GroundOf(cell));
        // A place on the screen for which the rules say yes, asked while the match stands still.
        async Task<int> Free(int middle, int from, Func<int, bool> fine)
        {
            battle.Freeze();
            await Frames(3);
            int found = -1;
            for (int ring = from; ring < 60 && found < 0; ring++)
                for (int turn = 0; turn < 32 && found < 0; turn++)
                    if (middle + (int)(ring * Math.Sin(turn * Math.PI / 16)) + (int)(ring * Math.Cos(turn * Math.PI / 16)) * world.Map.Width is var cell && world.Map.InGrid(cell) && new Rect2(460, 180, 900, 480).HasPoint(At(cell)) && fine(cell)) found = cell;
            battle.Freeze();
            await Frames(2);
            return found;
        }
        async Task Point(Vector2 place)
        {
            Input.WarpMouse(Window(place));
            Input.ParseInputEvent(new InputEventMouseMotion { Position = Window(place), GlobalPosition = Window(place) });
            await Frames(4);
        }

        await Tap(Key.Y);
        await Frames(3);
        Check("the page for vehicles has the base vehicle, and it says what it needs", own.Offers(Tab.Vehicles).Contains(carrier) && menu.Pictures.ContainsKey(carrier) && own.Why(carrier) == "Needs War Hangar", own.Why(carrier));

        battle.Paused = true;
        await Frames(3);
        int slot = world.Add(carrier, 0, home + 24 * world.Map.Width);
        battle.Paused = false;
        await Until(() => battle.Now.Count > slot && battle.Now.Alive[slot], 60);
        battle.LookFrom(Flat(battle.PlaceOf(slot)), 210, 0);
        battle.SelectOnly(slot);
        await Frames(6);
        Check("its card has the button to unfold", panel.Buttons.ContainsKey(Act.Ability));
        Shoot("vehicle-card");
        await Tap(Key.F);
        int there = await Free(world.CellOf(slot), 4, c => match.CheckUnfold(0, slot, c, false) == Site.Fine);
        Check("there is a place for it", there >= 0);
        await Point(At(home));
        await Until(() => view.Said.Contains("Something is in the way"), 60);
        bool taken = battle.PlaceState == Site.Taken;
        await Click(At(home), MouseButton.Left);
        bool stays = battle.Unfolding == slot && match.Settlers.Count == 0;
        await Point(At(there));
        await Until(() => battle.PlaceState == Site.Fine, 60);
        Shoot("vehicle-place");
        Check("the key shows the base where the mouse is, and a wrong place is refused", taken && stays && battle.Placing == command && battle.PlaceState == Site.Fine, $"{battle.PlaceState} {view.Said}");
        await Click(At(there), MouseButton.Left);
        Check("a click ends the search", battle.Placing < 0 && battle.Unfolding < 0);
        for (int n = 0; n < 60 && Mine(command).Length < 2; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        int second = Mine(command).FirstOrDefault(i => world.CellOf(i) == there, -1);
        Check("the vehicle drives there and begins to unfold", second >= 0 && Mine(carrier).Length == 0 && battle.Now.Unfolded[second] < 1, $"{second}");
        if (second < 0) return;
        battle.SelectOnly(second);
        for (int n = 0; n < 8 && battle.Now.Unfolded[second] < 0.5f; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        await Frames(4);
        Shoot("vehicle-unfolds");
        for (int n = 0; n < 12 && battle.Now.Unfolded[second] < 1; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        await Frames(4);
        Check("after ten seconds the base works", battle.Now.Unfolded[second] >= 1 && !battle.Now.Asleep[second]);
        Shoot("vehicle-base");

        // Two circles now, and the card folds it up again.
        await Click(panel.Buttons[Act.Ability].GetCenter(), MouseButton.Left);
        await Until(() => battle.Now.FoldsUp[second], 60);
        bool folds = battle.Now.FoldsUp[second];
        await Tap(Key.F);
        await Until(() => !battle.Now.FoldsUp[second], 60);
        Check("the button folds it up, and the key lets it stay", folds && !battle.Now.FoldsUp[second]);
        for (int n = 0; n < 12 && battle.Now.Unfolded[second] < 1; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        await Tap(Key.F);
        battle.SkipTo(world.Tick + 170); // what happens while it skips is not told, so it stops before the end
        await Until(() => Mine(carrier).Length == 1, 600);
        await Frames(4);
        Check("and then it is a vehicle again, and still selected", Mine(carrier).Length == 1 && Mine(command).Length == 1 && battle.Selected.SetEquals(Mine(carrier)), $"{Mine(carrier).Length} {battle.Selected.Count}");

        // Without a headquarters the base is where its other buildings are, and not at an extractor far out.
        int last = Mine(command)[0], well = Enumerable.Range(0, world.Map.Vents.Length).First(v => !world.Map.IsBlocked(world.Map.Vents[v].Cell));
        battle.Paused = true;
        await Frames(3);
        world.Add(match.Own(Battle.Player, Role.Extractor), 0, world.Map.Vents[well].Cell);
        int hall = world.Add(match.Own(Battle.Player, Role.Factory), 0, there);
        battle.Paused = false;
        await Until(() => battle.Now.Count > hall && battle.Now.Alive[hall], 60);
        bool first = battle.HomePlace == battle.Now.Place[last];
        battle.SelectOnly(last);
        await Tap(Key.F);
        for (int n = 0; n < 20 && Mine(command).Length > 0; n++) { battle.SkipTo(world.Tick + 20); await Frames(3); }
        Check("H goes to the headquarters, and without one to the factory and not to an extractor", first && Mine(command).Length == 0 && battle.HomePlace == battle.Now.Place[hall], $"{first} {Mine(command).Length} {battle.HomePlace} {battle.Now.Place[hall]}");

        // An army behind the panel at the right has one sign for all, a few units have one for each kind.
        battle.Paused = true;
        await Frames(3);
        int[] kinds = [match.Own(Battle.Player, Role.Tank), match.Own(Battle.Player, Role.Scout), match.Own(Battle.Player, Role.Rifles)];
        int[] army = [.. Enumerable.Range(0, 12).Select(n => world.Add(kinds[n % 3], 0, there + (n % 4 * 5 - 8) + (n / 4 * 5 + 8) * world.Map.Width))];
        battle.Paused = false;
        await Until(() => battle.Now.Count > army[^1] && battle.Now.Alive[army[^1]], 60);
        UnitBars bars = main.Hud!.Part<UnitBars>();
        async Task<int> Signs(int count)
        {
            battle.SelectAll(null);
            battle.SelectOnly(i => Array.IndexOf(army, i) is >= 0 and var at && at < count);
            int most = 0;
            for (int away = 60; away < 150; away += 10)
            {
                battle.LookFrom(Flat(battle.PlaceOf(army[5])) - new Vector2(away, 0), 210, 0);
                await Frames(3);
                most = Math.Max(most, bars.SignsAtPanel);
            }
            return most;
        }
        (int all, int few) = (await Signs(12), await Signs(3));
        Check("an army behind the panel has one sign, a few units one for each kind", all == 1 && few > 1, $"{all} {few}");
    }
}
