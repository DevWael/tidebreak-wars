using Godot;
using TidebreakWars.Rules;
using TidebreakWars.Saves;

namespace TidebreakWars.Game;

// --only=firsthour: who has never played gets a first screen with one way in, a first match at once and an easier one with a base. Whoever has played before gets nothing of it.
public partial class SelfTest
{
    private async Task CheckFirstHour()
    {
        SampleRecord.Use();
        SampleSaves.Use(0);
        Campaign.Pretend();
        Battle? Running() => main.GetChildren().OfType<Battle>().LastOrDefault(b => !b.IsQueuedForDeletion());
        async Task<Battle> Begun()
        {
            await Done(() => Running() != null && !main.HasScreen);
            Battle begun = Running()!;
            HideWorld(begun);
            return begun;
        }

        // ---- Who has played before ----

        main.ShowHome();
        await Frames(4);
        Newcomer.Forget();
        Check("and the whole page of the set-up", !Newcomer.HasShortSetup);
        Check("who has played before has the first screen that he knows", !Newcomer.IsNew && FindButton(main, "PLAY") != null && FindButton(main, "DAILY CHALLENGE") != null);
        MatchChoice.SetLevel(BotLevel.Easy);
        MatchChoice.UseMap(MatchChoice.FirstMap);
        MatchSetup usual = MatchChoice.Setup(11);
        Check("and no help in a match", !Newcomer.IsEased(usual) && usual.Players.All(p => p.Aids == null && p.Bonus == null));

        // ---- The first screen of somebody new ----

        Newcomer.Pretends = true;
        Newcomer.Forget(); // that he had played before
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowHome();
            await Frames(5);
            Check($"a new player has two large keys and fits, size {size}", FindButton(main, "PLAY") != null && FindButton(main, "QUICK MATCH") != null && FindButton(main, "DAILY CHALLENGE") == null && Fits() && Inside());
            Check($"PLAY says that a mission comes, and how long, size {size}", Find<SlabFoot>(main).Single() is var foot && Find<Label>(foot).Any(l => Plain(l) == $"Mission, The Mount, ≈ {MissionPlan.Find("nine1")!.Minutes}:00"), string.Join("; ", Find<Label>(main).Select(l => l.Text)));
            Shoot($"first-hour-home-{size}");
        }
        await Press("MORE");
        await Frames(4);
        Shoot("first-hour-home-more");
        Check("and then that it is another way", Find<Label>(Find<SlabFoot>(main).Single()).Any(l => Plain(l) == "Kinds of match"));
        Check("one press brings all the rest, and nothing is locked", new[] { "MISSIONS", "CONQUEST", "DAILY CHALLENGE", "PLAY TOGETHER", "CREDITS", "HOW TO PLAY" }.All(k => FindButton(main, k) is { Disabled: false } key && key.IsVisibleInTree()) && FindButton(main, "DAILY CHALLENGE") != null);
        HomeScreen.Forget();
        main.ShowHome();
        await Frames(4);
        await Press("PLAY");
        Battle mount = await Begun();
        Check("one click, and the first mission runs on Easy", mount.Match.Setup.Mission == Newcomer.First && mount.Match.Setup.Players[1].Computer == BotLevel.Easy, $"{mount.Match.Setup.Mission}");

        // ---- The page of the set-up ----

        SetupScreen Page() => Find<SetupScreen>(main).Single();
        int Keys() => Find<Button>(main).Count(b => b.IsVisibleInTree());
        bool Has(string name) => Find<Button>(main).Any(b => b.Name == name && b.IsVisibleInTree());
        Newcomer.Forget();
        Newcomer.Meet();
        foreach (int size in (int[])[4, 2])
        {
            Video.Set(Setting.InterfaceSize, size);
            main.ShowStart();
            await Frames(6);
            Check($"the short page fits, size {size}", Fits() && Inside());
            Shoot($"first-hour-setup-{size}");
        }
        int few = Keys();
        Check("the short page has the country, the coasts, the level, the teams and START", few < 26 && Has("OwnCountry") && Has("Coast") && Has("AllHard") && Has("Usual1") && Has("Go") && !Has("Rules") && Find<SidesScreen.Band>(main).All(b => !b.IsVisibleInTree() || !b.HasDisc) && !Find<Button>(main).Any(b => b.Name == "Country1" && !b.Disabled), $"{few}: {string.Join(" ", Find<Button>(main).Where(b => b.IsVisibleInTree()).Select(b => b.Name))}");
        await Click(Find<Button>(main).Single(b => b.Name == "Coast").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("the name of the coast opens all of them", Has("NewCoast") && Has("OwnCoast") && Page().MapNamesFit && Fits() && Inside());
        await Tap(Key.Escape);
        await Frames(4);
        await Click(Find<Button>(main).Single(b => b.Name == "OwnCountry").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        await Click(Page().KeyOf("germany").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(4);
        Check("one key opens the countries", MatchChoice.Country == "germany" && Has("OwnCountry"));
        await Tap(Key.Escape);
        await Frames(4);
        MatchChoice.SetCountry(usual.Players[0].Country!);
        await Click(Find<Button>(main).Single(b => b.Name == "AllHard").GetGlobalRect().GetCenter(), MouseButton.Left);
        await Frames(6);
        await Press("More");
        await Frames(6);
        Check("MORE opens the whole page and keeps what was chosen", !Has("AllHard") && Has("TeamForm") && Has("AddComputer") && Has("Rules") && KindNow == "With bases" && Find<SidesScreen.Band>(main).Any(b => b.IsVisibleInTree() && b.HasDisc) && Has("Country1") && MatchChoice.Level == BotLevel.Hard && Fits() && Inside(), $"{few} {Keys()}");
        main.ShowHome();
        await Frames(4);
        main.ShowStart();
        await Frames(6);
        Check("and it stays open", Has("Rules"));
        MatchChoice.SetLevel(BotLevel.Easy);

        // ---- The first match with a base ----

        main.ShowHome();
        await Frames(4);
        MatchSetup eased = MatchChoice.Setup(11);
        Check("the first match with a base gives two tanks and has a poorer enemy", Newcomer.IsEased(eased) && eased.Players[0].Aids?.Length == 2 && eased.Players[1].Bonus is { Income: < 60, Damage: < 90 });
        main.ShowStart();
        await Frames(6);
        Check("also behind PLAY, where the page writes down what is chosen", Godot.FileAccess.FileExists("user://match.cfg") && Newcomer.IsEased(MatchChoice.Setup(12)) && MatchChoice.Setup(12) is { Weather: WeatherChoice.None, Wild: false });
        MatchChoice.SetBoons(false);
        Check("but whoever has changed a rule gets what he chose", !Newcomer.IsEased(MatchChoice.Setup(12)));
        MatchChoice.SetBoons(true);
        main.ShowHome();
        await Frames(4);
        Check("only against Easy", new[] { BotLevel.Medium, BotLevel.Hard }.All(level => !Newcomer.IsEased(Newcomer.Ease(usual with { Players = [usual.Players[0], usual.Players[1] with { Computer = level }] }))));
        Check("a table with other people has none of it", TogetherScreen.FrameNow() is { MapKnown: false } frame && frame.SeaFrom == usual.SeaFrom && usual.SeaFrom is (0 or UsualMatch.SeaAtFirst or UsualMatch.SeaAtFirstForTwo) && frame.Weapons == usual.Weapons && frame.Boons == usual.Boons && frame.Giants == usual.Giants);
        MatchState state = MatchState.Begin(new Match(eased));
        for (int i = 0; i < 400; i++) state.Match.Step();
        Match copy = MatchState.Load(state.Save()).Match;
        for (int i = 0; i < 400; i++) { state.Match.Step(); copy.Step(); }
        Check("it is saved with all of that", copy.Fingerprint() == state.Match.Fingerprint() && copy.Setup.Players[1].Bonus == eased.Players[1].Bonus);

        await Press("QUICK MATCH");
        Battle battle = await Begun();
        await Until(() => !battle.Opening, 600);
        Check("no card stands there before the mouse is moved", main.Hud!.TipShown == null);
        int[] offers = battle.Base!.Offers(battle.OpenTab);
        int hidden = offers.Count(t => battle.Base.Lack[t] == Lack.NeedsBuilding);
        await Frames(3);
        Check("what cannot be built yet is not in the menu", hidden > 0 && Newcomer.IsEased(battle.Match.Setup), $"{hidden}");
        Vector2 plant = main.Hud.Part<BuildMenu>().Pictures[battle.Match.Own(Battle.Player, Role.Power)].GetCenter();
        Input.WarpMouse(Window(plant));
        await Until(() => main.Hud.TipShown != null, 60);
        bool card = main.Hud.TipShown != null;
        await Click(plant, MouseButton.Left);
        await Frames(2);
        Check("the card of a picture goes when it is clicked", card && main.Hud.TipShown == null && battle.Base.Jobs.Any(), $"{card} {main.Hud.TipShown != null}");
        battle.SkipTo(2 * 60 * Tide.TicksPerSecond);
        World world = battle.Match.World;

        // ---- A card keeps its place when others come ----

        await Frames(2);
        BuildMenu menu = main.Hud.Part<BuildMenu>();
        int[] early = battle.Offered(battle.OpenTab);
        Dictionary<int, Rect2> places = new(menu.Pictures);
        int root = world.CellOf(Enumerable.Range(0, world.Count).First(i => world.Alive[i] && world.Player[i] == 0 && world.TypeOf(i).Role == Role.Command));
        foreach (int type in battle.Base.Offers(Tab.Structures).Where(t => world.Types[t] is { Upgrade: null, OnVent: false } && !early.Contains(t) || world.Types[t].Role == Role.Power)) world.Add(type, 0, root);
        battle.SkipTo(battle.Now.Tick + 20);
        await Frames(3);
        int[] late = battle.Offered(battle.OpenTab);
        Check("new cards stand behind those that were there", late.Length > early.Length && late[..early.Length].SequenceEqual(early) && early.All(t => menu.Pictures[t].Position == places[t].Position), $"{string.Join(" ", early)} > {string.Join(" ", late)}");
        BattleMemory kept = TidebreakWars.Saves.Things.Read<BattleMemory>(TidebreakWars.Saves.Things.Write(battle.Remember()));
        Check("and a save knows their order", late.All(kept.Came.Contains) && late.OrderBy(kept.Came.IndexOf).SequenceEqual(late), string.Join(" ", kept.Came));
        Settings.Set(Habit.Hints, false);
        await Frames(3);
        Check("also when the hints end and everything is there", battle.Offered(battle.OpenTab) is var full && full[..late.Length].SequenceEqual(late) && full.Length == battle.Base.Offers(battle.OpenTab).Length, string.Join(" ", battle.Offered(battle.OpenTab)));
        Settings.Set(Habit.Hints, true);

        Check("one light vehicle of the enemy has come to him", battle.Match.Log.Count(l => l.Tick is < 2600 && l.Tick % 200 is >= 100 and < 104 && l.Command is { Kind: OrderKind.Move, Player: 1, Units.Length: 1 }) >= 3, $"{battle.Match.Log.Count}");
        Vector3 enemy = battle.GroundOf(battle.EnemyHome);
        Check("the enemy base is no secret of the map", battle.Match.Setup.MapKnown && enemy.IsFinite() && world.Count > 0);
        Check("the sea leaves as it begins", battle.Match.Setup.SeaFrom > 0 && new Match(eased).World.Map.Clock.From > 0);
        Newcomer.Pretends = null;
        Newcomer.Forget();
        main.ShowHome();
        await Frames(4);
        Check("afterwards the first screen is the usual one", FindButton(main, "DAILY CHALLENGE") != null);
    }
}
