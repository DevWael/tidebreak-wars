using Godot;
using TidebreakWars.Record;
using TidebreakWars.Rules;

namespace TidebreakWars.Game;

// --only=isle: the walking island, chosen by mouse, its sign, its parts under the mouse, saved and loaded, its three acts and its end.
public partial class SelfTest
{
    private async Task CheckIsle()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        async Task Quietly(Battle battle, Action change)
        {
            battle.Paused = true;
            await Frames(3);
            change();
            battle.Paused = false;
            int tick = battle.Now.Tick;
            await Until(() => battle.Now.Tick > tick + 2 || main.HasScreen, 60);
            await Frames(3);
        }

        // ---- The choice ----

        MatchChoice.SetMap("Storm Coast");
        MatchChoice.SetBases(true);
        MatchChoice.SetLevel(BotLevel.Medium);
        MatchSetup usual = MatchChoice.Setup(7);
        main.ShowStart();
        await Frames(4);
        await Press("The walking island");
        await Frames(4);
        await Click(FindButton(main, "Hard")!.GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(3);
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(5);
            Check($"the foot has room for the kind of match, size {size}", Find<Button>(main).Any(b => b.Name == "Kinds" && b.IsVisibleInTree() && b.GetMeta(ChoiceScreen.Stands).AsString() == "The walking island") && Fits() && Inside());
            Shoot($"isle-start-{size}");
        }
        MatchSetup chosen = MatchChoice.Setup(7);
        Check("the next match is the one against the island, on its own coast", chosen is { Isle: true, Mode: MatchMode.Bases, Survival: false, Harbour: false, Sea: SeaSpeed.Normal } && chosen.Map == NewCoast.SkerryBay.Title && chosen.Players[^1].Computer == BotLevel.Hard);
        MatchChoice.LoadAgain();
        Check("the choice is remembered", MatchChoice.Isle && MatchChoice.Setup(7).Isle);
        MatchChoice.SetBases(true);
        MatchChoice.SetLevel(BotLevel.Medium);
        Check("a match with bases is what it was, with its own shore", MatchChoice.Setup(7) with { Players = usual.Players } == usual);
        MatchChoice.SetIsle();
        MatchChoice.SetLevel(BotLevel.Easy);
        main.ShowStart();
        await Frames(4);
        await Done(() => FindButton(main, "START") is { Disabled: false });
        await Press("START");
        await Frames(2);
        Shoot("isle-loading");
        await Done(() => main.GetChildren().OfType<Battle>().Any(b => !b.Paused));
        Battle battle = Running()!;
        HideWorld(battle);
        await Until(() => battle.Now.Isle != null && battle.Now.Tick > 10, 120);
        await Frames(4);

        // ---- Its sign ----

        IslePanel panel = main.Hud!.Part<IslePanel>();
        Check("the sign says when it wakes, and has every part that can be hit", panel.Said.StartsWith("IT WAKES 2:") && panel.Keys_.Count == IslePlan.Parts.Length, $"{panel.Said} {panel.Keys_.Count}");
        battle.SkipTo(IslePlan.RisesFor + Tide.RisingAt + 200);
        await Frames(4);
        IsleView isle = battle.Now.Isle!;
        Check("it has got up and walks", isle.State == IsleState.Walks && panel.Said.StartsWith("IT KNEELS DOWN "), $"{isle.State} {panel.Said}");
        await Click(panel.Keys_[0].GetCenter(), MouseButton.Left);
        await Frames(4);
        Vector3 gun = battle.Now.Place[isle.Slots[0]];
        Check("a click on a gun shows it", GetViewport().GetVisibleRect().HasPoint(battle.Camera.UnprojectPosition(gun)), $"{battle.Camera.UnprojectPosition(gun)}");
        foreach (int part in (int[])[0, 6, 8])
        {
            battle.LookAt(battle.Now.Isle!.SpotOf(part));
            await Frames(3);
            Vector2 spot = Window(battle.Camera.UnprojectPosition(battle.PlaceOf(isle.Slots[part])));
            Input.WarpMouse(spot);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = spot, GlobalPosition = spot });
            await Frames(3);
            Check($"part {part} is found under the mouse, high above the sea", battle.HoverUnit == isle.Slots[part], $"{battle.HoverUnit} and not {isle.Slots[part]}, at {spot}");
        }
        int tank = Enumerable.Range(0, battle.Now.Count).First(i => battle.Now.Alive[i] && battle.Now.Player[i] == 0 && battle.Match.World.TypeOf(i) is { Damage: > 0, IsBuilding: false });
        battle.SelectOnly(tank);
        await Click(panel.Keys_[8].GetCenter(), MouseButton.Right);
        Check("a right click on a part sends the chosen units against it", battle.LastOrder is { Kind: OrderKind.Attack } order && order.Target == battle.Now.Isle!.Slots[8], $"{battle.LastOrder} {battle.Selected.Count} {panel.Covers(panel.Keys_[8].GetCenter())}");
        battle.Selected.Clear();
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            await Frames(4);
            Rect2 sea = main.Hud.Part<TideClock>().Box;
            Check($"the sign and the clock of the sea do not touch, size {size}", panel.Keys_.Values.All(k => !k.Intersects(sea)) && main.Hud.LeftBottom >= panel.Bottom);
            Shoot($"isle-sign-{size}");
        }

        // ---- Its acts ----

        await Quietly(battle, () => { for (int part = 0; part < IslePlan.Breaks; part++) battle.Match.LosePart(part); });
        Check("five parts are gone: the second act", battle.Now.Isle is { Act: 2, Gone: 5, Broke: > 0 } && panel.Keys_.Count == IslePlan.Parts.Length - 5, $"{battle.Now.Isle!.Act} {panel.Keys_.Count}");
        await Tap(Key.S, ctrl: true);
        await Until(() => Saves.Shelf.QuickSave() != null, 600);
        Check("the match can be saved, and nothing of it is forgotten", battle.CanSave && battle.Unfilled().Length == 0 && Battle.Forgotten().Length == 0, string.Join(", ", battle.Unfilled().Concat(Battle.Forgotten())));
        await Tap(Key.O, ctrl: true);
        await Done(() => Running() is { } b && b != battle && !main.HasScreen);
        Vector2 stood = battle.Now.Isle.Place;
        battle = Running()!;
        HideWorld(battle);
        await Until(() => battle.Now.Isle != null, 60);
        await Frames(4);
        panel = main.Hud!.Part<IslePanel>();
        Check("a loaded match has the same island", battle.Now.Isle is { Act: 2, Gone: 5 } same && same.Place.DistanceTo(stood) < 30 && Saves.Shelf.QuickSave()!.Head!.Mode == PlayedMatch.Isle, $"{battle.Now.Isle!.Place} {stood}");
        await Tap(Key.Escape);
        await Frames(4);
        Check("the menu names the kind of match", Find<Label>(main).Any(l => l.IsVisibleInTree() && l.Text == "The walking island") && Fits() && Inside());
        Shoot("isle-pause");
        await Tap(Key.Escape);
        await Frames(2);
        await Quietly(battle, () => { for (int part = 0; part < IslePlan.Opens; part++) battle.Match.LosePart(part); });
        Check("nine parts are gone: its heart is open", battle.Now.Isle!.Act == 3 && panel.Said == "ITS HEART IS OPEN", $"{battle.Now.Isle.Act} {panel.Said}");
        Shoot("isle-heart");

        // ---- The end ----

        await Quietly(battle, () => battle.Match.LosePart(IslePlan.Heart));
        Check("it falls, and the match waits until it lies in the sea", battle.Now.Isle!.FellAt > 0 && battle.Now.Winner < 0);
        string why = "";
        battle.SkipTo(battle.Now.Isle.FellAt + IslePlan.FallsFor - 20);
        await Until(() => { if (why == "" && battle.Now.Winner >= 0) why = ResultScreen.Reason(battle); return main.HasScreen; }, 1200);
        await Frames(4);
        Check("then it is won, and the record has the kind", battle.Now.Winner == 0 && Records.Book.Matches.SingleOrDefault() is { Won: true, Kind: PlayedMatch.Isle }, $"{battle.Now.Winner}");
        Check("the result says why, and fits", Fits() && Inside() && why == "The island lies in the sea", $"{Fits()} {Inside()}");
        Shoot("isle-won");
        main.ShowRecord();
        await Frames(4);
        Check("the page of the record has room for the new kind", Fits() && Inside());
        Shoot("isle-record");
        MatchChoice.SetBases(true);
    }
}
